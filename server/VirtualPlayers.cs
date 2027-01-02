using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using DrakesTestLab.Automation;
using HarmonyLib;
using UnityEngine;

namespace DrakesTestLabServer;

/// <summary>
/// Virtual players: a second client that is only a connection, so one real player can test on the server alone. Player 1's
/// lab asks for one (virtual.join); the server connects it through the game's own peer code, with a character, so the server
/// and every mod on it see two players. What the server sends her goes to Player 1's client (DTL_VpGot), which answers
/// for her; what that client sends in her name (DTL_VpSend) comes in through her connection.
/// She leaves when Player 1 says so or is gone.
/// </summary>
internal static class VirtualPlayers
{
    private sealed class Virtual
    {
        public string Name = "";
        public string Host = "";
        public long Uid;
        public long Player1;
        public ZNetPeer Peer = null!;
        public LoopSocket Socket = null!;
        public ZRpc ClientRpc = null!;
        public ZDO Character = null!;
    }

    private const int Max = 4;
    private static readonly List<Virtual> All = new();
    private static readonly MethodInfo? OnNewConnection = AccessTools.Method(typeof(ZNet), "OnNewConnection");
    private static readonly MethodInfo? SendPlayerList = AccessTools.Method(typeof(ZNet), "SendPlayerList");
    private static readonly MethodInfo? CreateZdo = AccessTools.Method(typeof(ZDOMan), "CreateNewZDO", new[] { typeof(ZDOID), typeof(Vector3), typeof(int) });
    private static readonly FieldInfo? PeerPlayerId = AccessTools.Field(typeof(ZNetPeer), "m_playerID");

    public static bool Handles(string cmd) => cmd.StartsWith("virtual.", StringComparison.OrdinalIgnoreCase);

    public static bool IsVirtualHost(string host) => All.Exists(v => v.Host == host || "Steam_" + v.Host == host);

    public static void Register(ZRoutedRpc rpc)
    {
        All.Clear(); // a new world: the old connections went with it
        rpc.Register<string, ZPackage>("DTL_VpSend", OnSend);
    }

    public static (bool, string) Run(long sender, string cmd, Dictionary<string, object?> a)
    {
        var name = Str(a, "name");
        switch (cmd.ToLowerInvariant())
        {
            case "virtual.join": return (true, Join(sender, name, a));
            case "virtual.list": return (true, string.Join(",", All.Select(v => v.Name)));
            case "virtual.leave":
            {
                if (Find(name) is not { } v)
                    return (false, $"no virtual player '{name}'");
                Leave(v, !Str(a, "remove").Equals("false", StringComparison.OrdinalIgnoreCase));
                return (true, name + " left");
            }
            case "virtual.move":
            {
                if (Find(name) is not { } v)
                    return (false, $"no virtual player '{name}'");
                v.Peer.m_refPos = Pos(a);
                v.Character.SetPosition(v.Peer.m_refPos);
                return (true, name + " moved");
            }
        }

        return (false, $"unknown server command '{cmd}' (virtual.join, leave, move, list)");
    }

    private static Virtual? Find(string name) => All.Find(v => v.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string Join(long player1, string name, Dictionary<string, object?> a)
    {
        if (OnNewConnection == null || CreateZdo == null)
            throw new InvalidOperationException("the game's connection code was not found (game update?)");
        if (name.Length == 0 || name.Length > 32)
            throw new InvalidOperationException("a virtual player needs a name (at most 32 letters)");
        if (Find(name) is { } old)
            Leave(old, true);
        if (All.Count >= Max)
            throw new InvalidOperationException($"at most {Max} virtual players at a time");
        if (!long.TryParse(Str(a, "playerId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var playerId))
            throw new InvalidOperationException("virtual.join needs playerId");

        // a fixed fake Steam id per player id (the same one the client half uses)
        var steam = (76561197960265728UL + (ulong)Math.Abs(playerId)).ToString(CultureInfo.InvariantCulture);
        var backend = AccessTools.Field(typeof(ZNet), "m_onlineBackend")?.GetValue(ZNet.instance)?.ToString() ?? "";
        var host = backend == "PlayFab" ? "Steam_" + steam : steam;
        // the id comes from a client: it must not turn out to be a real admin's
        if (!LabConfig.ControlEnabled.Value && ZNet.instance.IsAdmin(host))
            throw new InvalidOperationException("that player id belongs to an admin of this server");

        var pos = Pos(a);
        var (server, client) = LoopSocket.Pair(name);
        server.Latency = client.Latency = Num(a, "latency");
        server.DropRate = client.DropRate = Num(a, "drop");
        server.ReportedQueueSize = Str(a, "streamWorld").Equals("true", StringComparison.OrdinalIgnoreCase) ? 0 : 100000;
        server.HostName = host;

        var peer = new ZNetPeer(server, false);
        OnNewConnection.Invoke(ZNet.instance, new object[] { peer });
        var v = new Virtual
        {
            Name = name, Host = host, Player1 = player1, Peer = peer, Socket = server,
            Uid = 7_000_000_000_000L + (RpcLog.StableHash(name) & 0x7FFFFFFF),
            ClientRpc = new ZRpc(client)
        };
        // what ZNet.RPC_PeerInfo sets for a client that passed the version and password checks
        peer.m_uid = v.Uid;
        peer.m_playerName = name;
        peer.m_serverSyncedPlayerData["platformDisplayName"] = name;
        PeerPlayerId?.SetValue(peer, playerId);
        peer.m_refPos = pos;
        v.ClientRpc.Register<ZPackage>("RoutedRPC", (_, pkg) => ZRoutedRpc.instance.InvokeRoutedRPC(v.Player1, "DTL_VpGot", v.Name, pkg));
        All.Add(v);
        ZDOMan.instance.AddPeer(peer);
        ZRoutedRpc.instance.AddPeer(peer);
        v.Character = Character(v, playerId, pos);
        peer.m_characterID = v.Character.m_uid;
        PlayerList();
        LabServerPlugin.Log?.LogInfo($"Virtual player {name} joined (peer {v.Uid}).");
        return $"{v.Uid}:{v.Character.m_uid.ID}";
    }

    private static ZDO Character(Virtual v, long playerId, Vector3 pos)
    {
        var hash = RpcLog.StableHash("Player");
        var view = ZNetScene.instance.GetPrefab(hash)?.GetComponent<ZNetView>() ?? throw new InvalidOperationException("no Player prefab");
        for (uint n = 1; n < 100000; n++)
        {
            var id = new ZDOID(v.Uid, n);
            if (ZDOMan.instance.GetZDO(id) != null)
                continue;
            var zdo = (ZDO)CreateZdo!.Invoke(ZDOMan.instance, new object[] { id, pos, hash });
            zdo.SetPrefab(hash);
            zdo.Persistent = view.m_persistent;
            zdo.SetType(view.m_type);
            zdo.SetDistant(view.m_distant);
            zdo.Set(ZDOVars.s_playerID, playerId);
            zdo.Set(ZDOVars.s_playerName, v.Name);
            zdo.SetOwner(v.Uid);
            return zdo;
        }

        throw new InvalidOperationException("no free id for her character");
    }

    // what Player 1's client sends in her name, already packed the way a client packs a routed RPC
    private static void OnSend(long sender, string name, ZPackage data)
    {
        if (LabConfig.VirtualPlayers.Value && Roles.IsPlayer1(sender) && Find(name) is { } v)
            v.ClientRpc.Invoke("RoutedRPC", data);
    }

    /// <summary>Every frame: her end of the connection, and whether Player 1 is still there.</summary>
    public static void Tick(float dt)
    {
        for (var i = All.Count - 1; i >= 0; i--)
        {
            var v = All[i];
            if (ZNet.instance == null)
            {
                All.Clear();
                return;
            }

            if (!Roles.IsPlayer1(v.Player1))
                Leave(v, true);
            else if (v.ClientRpc.Update(dt) == ZRpc.ErrorCode.Disconnected)
            {
                LabServerPlugin.Log?.LogInfo($"Virtual player {v.Name} was disconnected by the server.");
                All.RemoveAt(i);
            }
        }
    }

    private static void Leave(Virtual v, bool removeCharacter)
    {
        All.Remove(v);
        if (ZNet.instance == null)
            return;
        if (ZNet.instance.GetPeers().Contains(v.Peer))
            ZNet.instance.Disconnect(v.Peer);
        else
            v.Socket.Close();
        if (removeCharacter && ZDOMan.instance?.GetZDO(v.Character.m_uid) is { } zdo)
        {
            zdo.SetOwner(ZDOMan.GetSessionID());
            ZDOMan.instance.DestroyZDO(zdo);
        }

        LabServerPlugin.Log?.LogInfo($"Virtual player {v.Name} left.");
    }

    private static void PlayerList()
    {
        try { SendPlayerList?.Invoke(ZNet.instance, null); }
        catch (Exception ex) { LabServerPlugin.Log?.LogWarning("Player list not sent: " + (ex.InnerException?.Message ?? ex.Message)); }
    }

    private static string Str(Dictionary<string, object?> a, string key) =>
        a.TryGetValue(key, out var v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) ?? "" : "";

    private static float Num(Dictionary<string, object?> a, string key) =>
        float.TryParse(Str(a, key), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : 0f;

    private static Vector3 Pos(Dictionary<string, object?> a) => new(Num(a, "x"), Num(a, "y"), Num(a, "z"));
}

/// <summary>A virtual player is on nobody's whitelist; without this a server that has one kicks her within seconds.</summary>
[HarmonyPatch(typeof(ZNet), "ListContainsId")]
internal static class ZNet_ListContainsId_VirtualPlayers
{
    private static readonly FieldInfo? Permitted = AccessTools.Field(typeof(ZNet), "m_permittedList");

    private static void Postfix(ZNet __instance, object list, string idString, ref bool __result)
    {
        if (!__result && idString != null && ReferenceEquals(list, Permitted?.GetValue(__instance)) && VirtualPlayers.IsVirtualHost(idString))
            __result = true;
    }
}
