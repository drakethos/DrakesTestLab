using DrakesTestLab.Util;

namespace DrakesTestLab.Bootstrap;

internal static class TestControlsApplier
{
    private static bool _devEnabled;
    private static bool _debugEnabled;

    public static void ForgetApplied()
    {
        _devEnabled = false;
        _debugEnabled = false;
    }

    public static void Apply()
    {
        if (!IsLocalHost())
            return;

        var cfg = TestLabConfig.Instance;

        if (cfg.AutoEnableDevCommands.Value != _devEnabled)
        {
            if (cfg.AutoEnableDevCommands.Value)
                GameRefs.EnableCheats();
            _devEnabled = cfg.AutoEnableDevCommands.Value;
        }

        if (cfg.AutoEnableDebugMode.Value != _debugEnabled)
        {
            GameRefs.SetDebugMode(cfg.AutoEnableDebugMode.Value);
            _debugEnabled = cfg.AutoEnableDebugMode.Value;
        }
    }

    public static void ToggleDevCommands()
    {
        var cfg = TestLabConfig.Instance;
        cfg.AutoEnableDevCommands.Value = !cfg.AutoEnableDevCommands.Value;
        if (cfg.PanelWritesConfig.Value)
            cfg.AutoEnableDevCommands.ConfigFile.Save();
        _devEnabled = false;
        Apply();
    }

    public static void ToggleHostile()
    {
        var cfg = TestLabConfig.Instance;
        cfg.CreaturesHostile.Value = !cfg.CreaturesHostile.Value;
        if (cfg.PanelWritesConfig.Value)
            cfg.CreaturesHostile.ConfigFile.Save();
    }

    private static bool IsLocalHost()
    {
        return ZNet.instance == null || ZNet.instance.IsServer();
    }
}

/// <summary>
/// Are creatures kept calm right now? Read straight from [TestControls] CreaturesHostile, so the setting works however it is
/// changed (the lab window, testlab.hostile, a suite's config override, a setConfig step, the .cfg file).
/// </summary>
internal static class CreatureHostilityState
{
    /// <summary>A Combat Lab fight is on: creatures fight whatever the setting says.</summary>
    public static bool CombatRun;

    public static bool Enabled => !CombatRun && TestLabConfig.Instance != null && !TestLabConfig.Instance.CreaturesHostile.Value;
}
