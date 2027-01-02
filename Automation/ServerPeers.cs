using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DrakesTestLab.Bootstrap;
using DrakesTestLab.Cases;
using UnityEngine;

namespace DrakesTestLab.Automation;

/// <summary>
/// Virtual players on a dedicated server, so one real player can test there alone. The server mod (VirtualPlayers.cs) connects
/// her, so the server and every mod on it see a second client; her character reaches this game over the network like any
/// other player's. What she sends goes through the server, and what the server sends her is handed to this client, which
/// answers for her (the same proxy as in the local world). She has no game of her own: nothing that lives only on a
/// second client (its copy of a setting, its UI, a mod's hooks there) can be read from her.
/// </summary>
internal static class ServerPeers
{
    private static readonly Dictionary<string, string> FromVirtualStep = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chat"] = "peerChat", ["pvp"] = "peerPvp", ["attack"] = "peerAttack", ["teleport"] = "peerMove"
    };

    private static VirtualPeer? _standIn;

    /// <summary>The virtual player doing Player 2's steps in this test, when no real Player 2 is there.</summary>
    public static VirtualPeer? StandIn => _standIn != null && VirtualPeers.All.Contains(_standIn) ? _standIn : null;

    /// <summary>The lab's own test of this path, in the local world with the server mod loaded beside it (its [Dev] RunOnHost).</summary>
    internal static void RegisterHooks() => TestHooks.Register("testlab.serverLoop", a =>
    {
        var on = !(a.TryGetValue("on", out var v) && v is false);
        if (!on)
        {
            VirtualPeers.LeaveAll();
            RemotePeers.LoopTest = false;
            return "off";
        }

        if (ZNet.instance == null || !ZNet.instance.IsServer())
            throw new StepFailed("testlab.serverLoop is for the local test world");
        RemotePeers.LoopTest = true;
        if (!ReferenceEquals(_loopRegistered, ZRoutedRpc.instance))
        {
            RemotePeers.Register();
            _loopRegistered = ZRoutedRpc.instance;
        }

        RemotePeers.Hello(RemotePeers.Player1);
        return "on";
    }, "DrakesTestLab");

    private static ZRoutedRpc? _loopRegistered;

    public static void Register(ZRoutedRpc rpc) => rpc.Register<string, ZPackage>("DTL_VpGot", OnGot);

    private static void OnGot(long sender, string name, ZPackage pkg)
    {
        if (RemotePeers.FromServer(sender) && VirtualPeers.All.Find(p => p.Hosted && p.Name == name) is { } vp)
            vp.OnRoutedRpc(null, pkg);
    }

    /// <summary>A routed RPC from her client: the server puts it on her connection.</summary>
    public static void Send(VirtualPeer vp, ZPackage data)
    {
        // while a handler runs as her, outgoing RPCs are caught and sent as hers: this one carries such an RPC, so it is ours
        var acting = VirtualPeers.ActingAs;
        VirtualPeers.ActingAs = null;
        try { ZRoutedRpc.instance?.InvokeRoutedRPC("DTL_VpSend", vp.Name, data); }
        finally { VirtualPeers.ActingAs = acting; }
    }

    /// <summary>A control command about her that needs no answer (move, leave).</summary>
    public static void Tell(string cmd, VirtualPeer vp, Vector3 pos, bool remove = true)
    {
        var args = new Dictionary<string, object?> { ["name"] = vp.Name, ["x"] = pos.x, ["y"] = pos.y, ["z"] = pos.z, ["remove"] = remove };
        ZRoutedRpc.instance?.InvokeRoutedRPC("DTL_Ctl", "-", cmd, JsonWriter.Write(args));
    }

    /// <summary>peerJoin on a dedicated server: she connects there, then this waits for her character to arrive here.</summary>
    public static IEnumerator Join(Dictionary<string, object?> step, string name, Vector3 pos, RunContext ctx, Action<VirtualPeer> joined)
    {
        if (VirtualPeers.Find(name) is { } existing)
        {
            VirtualPeers.Leave(existing);
            yield return new WaitForSecondsRealtime(0.5f);
        }

        if (!step.Bool("puppet", true))
            throw new StepFailed("on a dedicated server a virtual player always has a character (\"puppet\": false is for the local world)");
        if (ZoneSystem.instance != null)
            pos.y = ZoneSystem.instance.GetGroundHeight(pos); // the server has no terrain loaded to ask
        var who = WardTools.Parse(name);
        var latency = step.Num("latency", 0f);
        var ask = RemotePeers.RunServer(new Dictionary<string, object?>
        {
            ["cmd"] = "virtual.join",
            ["args"] = new Dictionary<string, object?>
            {
                ["name"] = who.Name, ["playerId"] = who.Id.ToString(CultureInfo.InvariantCulture), ["x"] = pos.x, ["y"] = pos.y, ["z"] = pos.z,
                ["latency"] = latency, ["drop"] = step.Num("drop", 0f), ["streamWorld"] = step.Bool("streamWorld")
            }
        }, ctx);
        while (true)
        {
            bool more;
            try { more = ask.MoveNext(); }
            catch (StepFailed ex) when (ex.Message.Contains("unknown server command"))
            {
                throw new StepFailed("the server's DrakesTestLabServer is too old for virtual players: update it (0.1.1 and older need a real Player 2)");
            }
            if (!more)
                break;
            yield return ask.Current;
        }

        // "user:number": the id of her character
        var parts = (Convert.ToString(ctx.LastResult, CultureInfo.InvariantCulture) ?? "").Split(':');
        ctx.LastResult = null;
        if (parts.Length != 2 || !long.TryParse(parts[0], out var user) || !uint.TryParse(parts[1], out var number))
            throw new StepFailed("the server's answer to virtual.join was not understood");
        var id = new ZDOID(user, number);
        var vp = new VirtualPeer { Name = who.Name, PlayerId = who.Id, Uid = user, Hosted = true, Latency = latency, Proxy = step.Bool("proxy", true) };
        VirtualPeers.All.Add(vp);
        VirtualPeers.EnsurePump();
        var until = Time.realtimeSinceStartup + 10f;
        while ((vp.PuppetZdo = ZDOMan.instance?.GetZDO(id)) == null)
        {
            if (Time.realtimeSinceStartup > until || ctx.TimedOut)
            {
                VirtualPeers.Leave(vp);
                throw new StepFailed($"{who.Name} joined the server, but her character did not reach this game within 10 s");
            }
            yield return null;
        }

        VirtualPeers.Dress(vp.PuppetZdo, who);
        joined(vp);
    }

    // ------------------------------------------------------------------ standing in for a missing Player 2

    /// <summary>What a step for the real Player 2 is when a virtual player does it; null when it needs a second game. Empty = nothing to do.</summary>
    private static Dictionary<string, object?>? Translate(Dictionary<string, object?> step)
    {
        var action = step.First("do", "action", "step");
        if (action.ToLowerInvariant() is "ping" or "reset")
            return new Dictionary<string, object?>();
        var mine = new Dictionary<string, object?>(step, StringComparer.OrdinalIgnoreCase);
        mine.Remove("on");
        mine.Remove("action");
        mine.Remove("step");
        mine["do"] = action;
        if (action.Equals("wait", StringComparison.OrdinalIgnoreCase))
            return mine;
        if (!FromVirtualStep.TryGetValue(action, out var peerStep))
            return null;
        mine["do"] = peerStep;
        mine["peer"] = RemotePeers.Player2;
        if (peerStep == "peerMove" && !mine.ContainsKey("distance"))
            mine["distance"] = 1.6;
        // "player1" over there is me here; a swing with no target named is at me as well
        foreach (var key in new[] { "target", "to" })
            if (mine.TryGetValue(key, out var v) && v is string s && s.Equals(RemotePeers.Player1, StringComparison.OrdinalIgnoreCase))
                mine[key] = "me";
        return mine;
    }

    /// <summary>The first step of the test that only a real Player 2 can do ("" = a virtual player can stand in for the whole test).</summary>
    public static string NeedsReal(SuiteDef suite, TestDef test)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string Look(object? node)
        {
            switch (node)
            {
                case Dictionary<string, object?> d:
                    if (RemotePeers.IsRemote(d) && Translate(d) == null)
                        return d.First("do", "action", "step") is { Length: > 0 } a ? a : "check";
                    if (d.Str("party").Trim().Equals("player2", StringComparison.OrdinalIgnoreCase))
                        return "agree, reading player2";
                    if (d.First("do", "action", "step").Equals("serverConfig", StringComparison.OrdinalIgnoreCase) && d.Has("player2") && d.Bool("player2"))
                        return "serverConfig with \"player2\": true";
                    return d.Values.Select(Look).FirstOrDefault(x => x.Length > 0) ?? "";
                case List<object?> list:
                    return list.Select(Look).FirstOrDefault(x => x.Length > 0) ?? "";
                case string s:
                    return suite.Blocks.TryGetValue(s, out var block) && seen.Add(s) ? block.Steps.Select(Look).FirstOrDefault(x => x.Length > 0) ?? "" : "";
                default:
                    return "";
            }
        }

        return test.Steps.Select(Look).Concat(test.Asserts.Select(Look)).FirstOrDefault(x => x.Length > 0) ?? "";
    }

    /// <summary>Brings [Automation] Player2 (Bjornita) in as this test's Player 2.</summary>
    public static IEnumerator BringStandIn(RunContext ctx)
    {
        var me = Player.m_localPlayer ?? throw new StepFailed("no player");
        var name = TestLabConfig.Instance.Player2.Value;
        var join = Join(new Dictionary<string, object?>(), name, me.transform.position + me.transform.right * 3f, ctx, vp => _standIn = vp);
        while (join.MoveNext())
            yield return join.Current;
        ctx.Log($"  {name} (virtual) stands in for Player 2");
    }

    /// <summary>Runs a step meant for Player 2 with the stand-in.</summary>
    public static IEnumerator? RunAsStandIn(Dictionary<string, object?> step, RunContext ctx)
    {
        var mine = Translate(step) ?? throw new StepFailed($"'{step.First("do", "action", "step")}' runs in Player 2's own game: it needs a real Player 2 (a virtual one is standing in)");
        return mine.Count == 0 ? null : Steps.Execute(mine, ctx);
    }
}
