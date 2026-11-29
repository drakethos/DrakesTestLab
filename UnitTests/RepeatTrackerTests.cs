using DrakesTestLab.Automation;
using Xunit;

namespace DrakesTestLab.UnitTests;

public class RepeatTrackerTests
{
    [Theory]
    [InlineData(-5, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(7, 7)]
    [InlineData(1000, 1000)]
    [InlineData(100000, 1000)]
    public void CountIsClamped(int asked, int expected) => Assert.Equal(expected, RepeatTracker.Clamp(asked));

    [Theory]
    [InlineData("5", 5)]
    [InlineData(" 12 ", 12)]
    [InlineData("99999", 1000)]
    [InlineData("0", null)]
    [InlineData("-3", null)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    [InlineData("2.5", null)]
    [InlineData(null, null)]
    public void ParseAcceptsWholeNumbersOnly(string? text, int? expected) => Assert.Equal(expected, RepeatTracker.Parse(text));

    [Fact]
    public void DefaultIsOneNormalRunWithNoLabel()
    {
        var t = new RepeatTracker(1, stopOnFailure: true);
        Assert.False(t.Repeating);
        Assert.True(t.BeginIteration());
        Assert.Equal("", t.CurrentLabel);
        Assert.False(t.BeginIteration());
        // stop-on-failure only applies to a repeat run: a plain run goes on after a failure, as before
        Assert.False(t.Record("S", "A", TestStatus.Failed));
        Assert.False(t.Halted);
    }

    [Fact]
    public void RunsExactlyNIterationsAndLabelsThem()
    {
        var t = new RepeatTracker(3, false);
        var labels = new System.Collections.Generic.List<string>();
        while (t.BeginIteration())
            labels.Add(t.CurrentLabel);
        Assert.Equal(new[] { "iteration 1/3", "iteration 2/3", "iteration 3/3" }, labels);
        Assert.False(t.BeginIteration()); // never loops on
        Assert.Equal(3, t.Started);
    }

    [Fact]
    public void KeepsGoingAfterAFailureByDefault()
    {
        var t = new RepeatTracker(3, false);
        while (t.BeginIteration())
        {
            t.Record("S", "A", t.Current == 2 ? TestStatus.Failed : TestStatus.Passed);
            Assert.False(t.Halted);
        }

        Assert.Equal(3, t.Started);
        Assert.Equal(2, t.TotalPassed);
        Assert.Equal(1, t.TotalFailed);
    }

    [Fact]
    public void StopOnFailureHaltsAtTheFirstFailure()
    {
        var t = new RepeatTracker(5, true);
        var ran = 0;
        while (t.BeginIteration())
        {
            ran++;
            t.Record("S", "A", TestStatus.Passed);
            if (t.Record("S", "B", t.Current == 2 ? TestStatus.Failed : TestStatus.Passed))
                Assert.True(t.Halted);
            if (t.Halted) break;
        }

        Assert.Equal(2, ran);
        Assert.True(t.Halted);
        Assert.Contains("S / B", t.HaltReason);
        Assert.Contains("2/5", t.HaltReason);
        Assert.False(t.BeginIteration());
    }

    [Fact]
    public void HaltStopsFurtherIterationsAndKeepsTheFirstReason()
    {
        var t = new RepeatTracker(10, false);
        t.BeginIteration();
        t.Halt("world did not come back");
        t.Halt("second reason");
        Assert.False(t.BeginIteration());
        Assert.Equal("world did not come back", t.HaltReason);
    }

    [Fact]
    public void TalliesPerTestAndFlagsFlakyOnes()
    {
        var t = new RepeatTracker(4, false);
        var pattern = new[] { TestStatus.Passed, TestStatus.Failed, TestStatus.Passed, TestStatus.Passed };
        while (t.BeginIteration())
        {
            t.Record("S", "Flaky", pattern[t.Current - 1]);
            t.Record("S", "Solid", TestStatus.Passed);
            t.Record("S", "Broken", TestStatus.Failed);
        }

        var by = System.Linq.Enumerable.ToDictionary(t.Tallies, x => x.Test);
        Assert.Equal(3, by["Flaky"].Passed);
        Assert.Equal(1, by["Flaky"].Failed);
        Assert.True(by["Flaky"].Flaky);
        Assert.False(by["Solid"].Flaky);
        Assert.False(by["Broken"].Flaky); // always fails: broken, not flaky
        Assert.Equal(1, t.FlakyCount);
        Assert.Equal(new[] { "Flaky", "Solid", "Broken" }, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(t.Tallies, x => x.Test)));
    }

    [Fact]
    public void SummaryMentionsIterationsTotalsAndFlaky()
    {
        var t = new RepeatTracker(4, true);
        t.BeginIteration();
        t.Record("S", "A", TestStatus.Passed);
        t.BeginIteration();
        t.Record("S", "A", TestStatus.Failed);
        var s = t.Summary();
        Assert.StartsWith("2/4 iterations run", s);
        Assert.Contains("1 passed, 1 failed, 0 skipped", s);
        Assert.Contains("stopped on the first failure", s);
        Assert.Contains("1 test is flaky", s);
    }

    /// <summary>
    /// What the runner does for a relog / session-reset test: each iteration takes as long as it takes, but the loop count
    /// is fixed up front, so even a test that "resets" every time ends after exactly N passes.
    /// </summary>
    [Fact]
    public void ARelogOrResetTestCannotLoopForever()
    {
        var t = new RepeatTracker(6, false);
        var guard = 0;
        while (t.BeginIteration())
        {
            // simulate the iteration re-entering the start state (relog/reset) without ever touching the tracker
            t.Record("Relog", "persists", TestStatus.Passed);
            Assert.True(++guard < 100, "loop did not end");
        }

        Assert.Equal(6, guard);
    }

    [Fact]
    public void WorldNotReadyHaltsWithAFailureRecordedByTheRunner()
    {
        var t = new RepeatTracker(5, false);
        t.BeginIteration();
        t.BeginIteration();
        t.Record("Repeat", t.CurrentLabel, TestStatus.Failed);
        t.Halt("world not ready");
        Assert.False(t.BeginIteration());
        Assert.Equal(2, t.Started);
        Assert.Equal(1, t.TotalFailed);
    }
}
