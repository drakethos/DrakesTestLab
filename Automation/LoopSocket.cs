using System.Collections.Generic;
using UnityEngine;

namespace DrakesTestLab.Automation;

// Also compiled into the server mod (server/DrakesTestLabServer.csproj): keep it free of other lab types.

/// <summary>
/// One end of an in-memory connection. Packages sent here arrive at the other end (after an optional delay, or dropped
/// at random), the way a network socket would deliver them. The game's own ZRpc reads and writes it.
/// </summary>
internal sealed class LoopSocket : ISocket
{
    private readonly Queue<(float At, byte[] Data)> _inbox = new();
    private readonly string _name;
    private LoopSocket? _other;
    private bool _closed;

    /// <summary>Delay (seconds) and loss (0..1) for packages this end sends.</summary>
    public float Latency;
    public float DropRate;

    /// <summary>What GetSendQueueSize reports. A large value stops the server streaming world data (ZDOs) to this end.</summary>
    public int ReportedQueueSize;

    /// <summary>
    /// What GetHostName reports: for a real connection, the platform user id the server lists the player under
    /// (ZNet.UpdatePlayerList). Without a valid one, the game refuses to send that player chat ("Failed to send chat message").
    /// </summary>
    public string HostName = "";

    private LoopSocket(string name) => _name = name;

    public static (LoopSocket Server, LoopSocket Client) Pair(string name)
    {
        var server = new LoopSocket("virtual:" + name);
        var client = new LoopSocket("virtual-server");
        server._other = client;
        client._other = server;
        return (server, client);
    }

    public bool IsConnected() => !_closed;

    public void Send(ZPackage pkg)
    {
        if (_closed || _other == null || _other._closed)
            return;
        if (DropRate > 0f && UnityEngine.Random.value < DropRate)
            return;
        // ZRpc reuses its package buffer, so copy the bytes now
        _other._inbox.Enqueue((Time.realtimeSinceStartup + Latency, pkg.GetArray()));
    }

    public ZPackage? Recv()
    {
        if (_inbox.Count == 0 || _inbox.Peek().At > Time.realtimeSinceStartup)
            return null;
        return new ZPackage(_inbox.Dequeue().Data);
    }

    public bool GotNewData() => _inbox.Count > 0 && _inbox.Peek().At <= Time.realtimeSinceStartup;
    public int GetSendQueueSize() => ReportedQueueSize;
    public int GetCurrentSendRate() => 0;
    public bool IsHost() => false;
    public void Dispose() => Close();

    public void Close()
    {
        _closed = true;
        if (_other != null)
            _other._closed = true;
    }

    public string GetEndPointString() => _name;
    public void GetAndResetStats(out int totalSent, out int totalRecv) { totalSent = 0; totalRecv = 0; }

    public void GetConnectionQuality(out float localQuality, out float remoteQuality, out int ping, out float outByteSec, out float inByteSec)
    {
        localQuality = remoteQuality = 1f;
        ping = (int)(Latency * 1000f);
        outByteSec = inByteSec = 0f;
    }

    public ISocket? Accept() => null;
    public int GetHostPort() => 0;
    public bool Flush() => true;
    public string GetHostName() => HostName.Length > 0 ? HostName : _name;
    public void VersionMatch() { }
}
