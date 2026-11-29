using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DrakesTestLab.Automation;

/// <summary>
/// Bookkeeping for "run this test / test set N times in one game": the clamped count, which iteration is current, the
/// per-test pass/fail tally and the aggregate summary line. Plain C# with no game types so it is unit-tested; the
/// runner only feeds it results. The iteration loop is bounded by <see cref="Total"/>, so a relog or reset test
/// cannot make the run go on forever.
/// </summary>
internal sealed class RepeatTracker
{
    public const int MaxRepeat = 1000;

    public sealed class Tally
    {
        public string Suite = "";
        public string Test = "";
        public int Passed;
        public int Failed;
        public int Skipped;
        public int Runs => Passed + Failed + Skipped;

        /// <summary>Passed in some iterations and failed in others: the interesting result of a repeat run.</summary>
        public bool Flaky => Passed > 0 && Failed > 0;
    }

    private readonly Dictionary<string, Tally> _tallies = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _order = new();

    public RepeatTracker(int total, bool stopOnFailure)
    {
        Total = Clamp(total);
        // a plain single run always goes on after a failure, as before
        StopOnFailure = stopOnFailure && Total > 1;
    }

    public int Total { get; }
    public bool StopOnFailure { get; }

    /// <summary>1-based number of the iteration in progress; 0 before the first starts.</summary>
    public int Current { get; private set; }

    public bool Halted { get; private set; }
    public string HaltReason { get; private set; } = "";
    public bool Repeating => Total > 1;

    /// <summary>Iterations that were started (the last may be cut short).</summary>
    public int Started => Current;

    public IEnumerable<Tally> Tallies
    {
        get
        {
            foreach (var k in _order)
                yield return _tallies[k];
        }
    }

    public static int Clamp(int n) => n < 1 ? 1 : n > MaxRepeat ? MaxRepeat : n;

    /// <summary>Parses a command-line / UI value ("5"); null for anything that is not a whole number of at least 1.</summary>
    public static int? Parse(string? text)
    {
        if (text == null || !int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) || n < 1)
            return null;
        return Clamp(n);
    }

    /// <summary>Starts the next iteration. False when all are done or the run was halted.</summary>
    public bool BeginIteration()
    {
        if (Halted || Current >= Total)
            return false;
        Current++;
        return true;
    }

    /// <summary>Stops the repeat run (a failure with stop-on-failure, a stop request, a world that did not come back).</summary>
    public void Halt(string reason)
    {
        if (Halted)
            return;
        Halted = true;
        HaltReason = reason;
    }

    /// <summary>Records one test result. With stop-on-failure a failure halts the run; returns true when it did.</summary>
    public bool Record(string suite, string test, TestStatus status)
    {
        var key = suite + "/" + test;
        if (!_tallies.TryGetValue(key, out var t))
        {
            t = new Tally { Suite = suite, Test = test };
            _tallies[key] = t;
            _order.Add(key);
        }

        switch (status)
        {
            case TestStatus.Passed: t.Passed++; break;
            case TestStatus.Failed: t.Failed++; break;
            case TestStatus.Skipped: t.Skipped++; break;
        }

        if (status == TestStatus.Failed && StopOnFailure && !Halted)
        {
            Halt($"stopped on the first failure ({suite} / {test}, iteration {Current}/{Total})");
            return true;
        }

        return false;
    }

    /// <summary>"iteration 3/10", or "" for a normal single run.</summary>
    public string Label(int iteration) => Repeating ? $"iteration {iteration}/{Total}" : "";

    public string CurrentLabel => Label(Current);

    public int TotalPassed { get { var n = 0; foreach (var t in _tallies.Values) n += t.Passed; return n; } }
    public int TotalFailed { get { var n = 0; foreach (var t in _tallies.Values) n += t.Failed; return n; } }
    public int TotalSkipped { get { var n = 0; foreach (var t in _tallies.Values) n += t.Skipped; return n; } }

    public int FlakyCount { get { var n = 0; foreach (var t in _tallies.Values) if (t.Flaky) n++; return n; } }

    /// <summary>One-line aggregate: "5/10 iterations run (stopped early): 18 passed, 2 failed, 0 skipped; 1 test flaky."</summary>
    public string Summary()
    {
        var sb = new StringBuilder();
        sb.Append(Current).Append('/').Append(Total).Append(" iterations run");
        if (Halted)
            sb.Append(" (").Append(HaltReason.Length > 0 ? HaltReason : "stopped early").Append(')');
        sb.Append(": ").Append(TotalPassed).Append(" passed, ").Append(TotalFailed).Append(" failed, ").Append(TotalSkipped).Append(" skipped");
        var flaky = FlakyCount;
        if (flaky > 0)
            sb.Append("; ").Append(flaky).Append(flaky == 1 ? " test is" : " tests are").Append(" flaky (passed and failed)");
        sb.Append('.');
        return sb.ToString();
    }
}
