using UnityEngine;

namespace DrakesTestLab.Automation;

/// <summary>
/// The label over the game that says plainly when a test starts and when it stops, and with what result. The running test
/// and the one that ended last each keep their own line, so a result can be read while the next test is already going;
/// after the run the last lines stay a few seconds. The log gets the same START / END lines.
/// </summary>
internal static class TestBanner
{
    private const float KeepAfterRun = 10f;

    private static string _running = "";
    private static float _startedAt;
    private static string _ended = "";
    private static string _finished = "";
    private static float _finishedAt = -999f;

    public static bool Visible => TestRunner.Running || Time.realtimeSinceStartup - _finishedAt < KeepAfterRun;

    public static void Started(string suite, string test, int number, int total)
    {
        if (number <= 1)
            _ended = "";
        _finished = "";
        _finishedAt = -999f;
        _startedAt = Time.realtimeSinceStartup;
        _running = $"{suite} / {test}  ({number} of {Mathf.Max(number, total)})";
        TestLabPlugin.Log?.LogInfo($"===== TEST START  {_running}");
    }

    public static void Ended(TestResult r)
    {
        var (word, color) = r.Status switch
        {
            TestStatus.Passed => ("PASSED", "#7bc47f"),
            TestStatus.Failed => ("FAILED", "#e2604a"),
            _ => (r.Status.ToString().ToUpperInvariant(), "#cccccc")
        };
        _running = "";
        var reason = r.Reason.Length > 200 ? r.Reason.Substring(0, 200) + "..." : r.Reason;
        _ended = $"<color={color}><b>■ TEST ENDED: {word}</b></color>  {r.Suite} / {r.Test}" + (reason.Length > 0 ? $"  <color=#cccccc>{reason}</color>" : "");
        TestLabPlugin.Log?.LogInfo($"===== TEST END    {r.Suite} / {r.Test}: {word}");
    }

    public static void RunEnded(bool stopped, string summary)
    {
        _running = "";
        _finished = $"<color=#f0b45a><b>■ {(stopped ? "TESTS STOPPED" : "ALL TESTS FINISHED")}</b></color>  {summary}";
        _finishedAt = Time.realtimeSinceStartup;
    }

    public static string Lines()
    {
        var lines = "";
        if (!TestRunner.Running)
        {
            lines = _finished;
        }
        else
        {
            var cfg = Bootstrap.TestLabConfig.Instance;
            var keys = $"{cfg.StopTestsKey.Value} stop" + (TestRunner.StepMode ? $" / {cfg.NextStepKey.Value} next step" : "");
            lines = _running.Length > 0
                ? $"<color=#7bc47f><b>▶ TEST RUNNING</b></color>  {_running}  <color=#cccccc>{Time.realtimeSinceStartup - _startedAt:0} s</color>\n{Step()}"
                : $"<color=#f0b45a><b>Testing</b></color>  {TestRunner.Status}";
            lines += $"  <color=#cccccc>({keys})</color>";
        }
        return _ended.Length > 0 ? lines + "\n" + _ended : lines;
    }

    // the status repeats the suite and test name, which the line above already says
    private static string Step()
    {
        var status = TestRunner.Status;
        var name = _running.Substring(0, Mathf.Max(0, _running.LastIndexOf("  (", System.StringComparison.Ordinal)));
        var at = name.Length > 0 ? status.IndexOf(name, System.StringComparison.Ordinal) : -1;
        return at < 0 ? status : status.Remove(at, name.Length).TrimStart(':', ' ');
    }
}
