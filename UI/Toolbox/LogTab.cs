using System;
using System.Collections.Generic;
using BepInEx.Logging;
using DrakesTestLab.Bootstrap;
using DrakesTestLab.Util;
using UnityEngine;

namespace DrakesTestLab.UI.Toolbox;

/// <summary>Live BepInEx + Unity log with per-source filtering, so a mod's own errors are one click away.</summary>
internal sealed class LogTab : ToolboxTab
{
    private bool _errors = true;
    private bool _warnings = true;
    private bool _info;
    private string _search = "";
    private string _source = "";

    public override string Title => "Log";

    public override string Badge
    {
        get
        {
            var c = LogCapture.Instance;
            return c.ErrorCount > 0 ? $" ({c.ErrorCount})" : "";
        }
    }

    public override void Draw()
    {
        var capture = LogCapture.Instance;

        GUILayout.BeginHorizontal();
        _errors = GUILayout.Toggle(_errors, $"Errors ({capture.ErrorCount})", GUILayout.Width(110));
        _warnings = GUILayout.Toggle(_warnings, $"Warnings ({capture.WarningCount})", GUILayout.Width(130));
        _info = GUILayout.Toggle(_info, "Info", GUILayout.Width(60));
        if (GUILayout.Button("Clear"))
            capture.Clear();
        if (GUILayout.Button("Export log", GUILayout.Width(90)))
            _exported = Export(capture);
        GUILayout.EndHorizontal();
        Ui.Hint($"Kept {capture.Entries.Count} of up to {capture.Entries.Capacity} lines ({capture.Entries.Dropped} older ones dropped); the window draws the newest {UiLines}. Change [Logging] MaxLines / UiLines in the config.");
        if (_exported.Length > 0)
            Ui.Hint(_exported);

        _search = Ui.Field("Search", _search, 60);

        var sources = new List<string> { "All" };
        sources.AddRange(capture.Sources);
        var selected = _source.Length == 0 ? "All" : _source;
        GUILayout.Label("Source (click to filter):");
        Ui.Grid(sources, 4, n => _source = n == "All" ? "" : n, selected);

        GUILayout.Space(6);
        var shown = 0;
        var entries = capture.Entries;
        var picked = Picked(entries, UiLines);

        foreach (var e in picked)
        {
            shown++;
            var color = (e.Level & (LogLevel.Error | LogLevel.Fatal)) != 0 ? "#ff7070"
                : (e.Level & LogLevel.Warning) != 0 ? "#ffd070" : "#cccccc";
            var text = e.Message.Length > 400 ? e.Message.Substring(0, 400) + "..." : e.Message;
            if (GUILayout.Button($"<color={color}>[{e.Time:HH:mm:ss}] {e.Source}: {text}</color>", RowStyle))
                Ui.Copy($"[{e.Level}:{e.Source}] {e.Message}");
        }

        GUILayout.Label(shown == 0 ? "No matching log lines." : "Click a line to copy it.");
    }

    private string _exported = "";

    // IMGUI draws twice per frame (layout, repaint) and the buffer can hold 200k lines: filter once per change, not per event
    private readonly List<LogEntry> _picked = new();
    private (int Count, long Dropped, bool E, bool W, bool I, string Search, string Source, int Cap) _pickedKey = (-1, 0, false, false, false, "", "", 0);

    /// <summary>
    /// The lines to draw, oldest first. With no search or source filter only the newest <paramref name="cap"/> kept lines are looked at (as
    /// before); with one, the whole buffer is searched so an old line can be found, and the newest <paramref name="cap"/> matches are drawn.
    /// </summary>
    private List<LogEntry> Picked(RingBuffer<LogEntry> entries, int cap)
    {
        var key = (entries.Count, entries.Dropped, _errors, _warnings, _info, _search, _source, cap);
        if (key == _pickedKey)
            return _picked;

        _pickedKey = key;
        _picked.Clear();
        var deep = _search.Length > 0 || _source.Length > 0;
        var floor = deep ? 0 : Math.Max(0, entries.Count - cap);
        for (var i = entries.Count - 1; i >= floor && _picked.Count < cap; i--)
        {
            if (Matches(entries[i]))
                _picked.Add(entries[i]);
        }

        _picked.Reverse();
        return _picked;
    }

    private static int UiLines => Math.Max(1, TestLabConfig.Instance.LogUiLines.Value);

    private static string Export(LogCapture capture)
    {
        try
        {
            return "Exported " + capture.Entries.Count + " lines to " + capture.Export();
        }
        catch (Exception ex)
        {
            return "Export failed: " + ex.Message;
        }
    }

    private bool Matches(LogEntry e)
    {
        var isError = (e.Level & (LogLevel.Error | LogLevel.Fatal)) != 0;
        var isWarn = (e.Level & LogLevel.Warning) != 0;
        if (isError ? !_errors : isWarn ? !_warnings : !_info)
            return false;

        if (_source.Length > 0 && !string.Equals(e.Source, _source, StringComparison.OrdinalIgnoreCase))
            return false;

        return _search.Length == 0 || e.Message.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static GUIStyle? _rowStyle;

    private static GUIStyle RowStyle => _rowStyle ??= new GUIStyle(GUI.skin.label)
    {
        richText = true,
        wordWrap = true,
        alignment = TextAnchor.UpperLeft
    };
}
