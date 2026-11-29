using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using BepInEx;
using BepInEx.Logging;
using DrakesTestLab.Bootstrap;

namespace DrakesTestLab.Util;

internal sealed class LogEntry
{
    public DateTime Time;
    public LogLevel Level;
    public string Source = "";
    public string Message = "";
}

/// <summary>Collects every BepInEx log line (including the forwarded Unity log) so mod errors show up in game.</summary>
internal sealed class LogCapture : ILogListener
{
    /// <summary>The old fixed cap; still the default of [Logging] MaxLines and the size used before the config is bound.</summary>
    public const int DefaultMaxEntries = 1500;

    public static readonly LogCapture Instance = new();

    private readonly ConcurrentQueue<LogEntry> _incoming = new();
    private readonly HashSet<string> _sources = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The retained lines, oldest first. A ring buffer sized by [Logging] MaxLines: the newest lines win.</summary>
    public RingBuffer<LogEntry> Entries { get; } = new(DefaultMaxEntries);
    public List<string> Sources { get; } = new();
    public int ErrorCount { get; private set; }
    public int WarningCount { get; private set; }

    public static void Start()
    {
        if (!BepInEx.Logging.Logger.Listeners.Contains(Instance))
            BepInEx.Logging.Logger.Listeners.Add(Instance);
    }

    public void LogEvent(object sender, LogEventArgs eventArgs)
    {
        _incoming.Enqueue(new LogEntry
        {
            Time = DateTime.Now,
            Level = eventArgs.Level,
            Source = eventArgs.Source?.SourceName ?? "?",
            Message = eventArgs.Data?.ToString() ?? ""
        });
    }

    /// <summary>Moves queued lines onto the main-thread list. Call once per frame while the UI is visible.</summary>
    public void Drain()
    {
        ApplyConfiguredCapacity();
        while (_incoming.TryDequeue(out var entry))
        {
            Entries.Add(entry);
            if (_sources.Add(entry.Source))
            {
                Sources.Add(entry.Source);
                Sources.Sort(StringComparer.OrdinalIgnoreCase);
            }

            if ((entry.Level & (LogLevel.Error | LogLevel.Fatal)) != 0) ErrorCount++;
            else if ((entry.Level & LogLevel.Warning) != 0) WarningCount++;
        }
    }

    /// <summary>Follows [Logging] MaxLines (also when it is changed live from the config file or F1 manager).</summary>
    private void ApplyConfiguredCapacity()
    {
        var cfg = TestLabConfig.Instance;
        if (cfg?.LogMaxLines == null)
            return;
        var want = Math.Max(1, cfg.LogMaxLines.Value);
        if (want != Entries.Capacity)
            Entries.Resize(want);
    }

    /// <summary>
    /// Writes every retained line (not just what the Log tab shows or its filters match) to a text file and returns its path.
    /// A line is "[time] [Level:Source] message", oldest first.
    /// </summary>
    public string Export()
    {
        Drain();
        var folder = Path.Combine(Paths.ConfigPath, "DrakesTestLab", "logs");
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "log-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".txt");
        using var w = new StreamWriter(file, false, new System.Text.UTF8Encoding(false));
        WriteTo(w, Entries);
        return file;
    }

    internal static void WriteTo(TextWriter w, IEnumerable<LogEntry> entries)
    {
        foreach (var e in entries)
            w.WriteLine($"[{e.Time:yyyy-MM-dd HH:mm:ss.fff}] [{e.Level}:{e.Source}] {e.Message}");
    }

    public void Clear()
    {
        Drain();
        Entries.Clear();
        ErrorCount = 0;
        WarningCount = 0;
    }

    public void Dispose()
    {
    }
}
