using System;
using UnityEngine;

namespace DrakesTestLab.Bootstrap;

/// <summary>
/// Puts the test session back to a neutral state so a test case starts from a known baseline instead of stacking on the last one:
/// rules, modes, inventory, skills, discovery, boss keys, test wards, identity, time and weather.
/// The arena and house stay where they are.
/// </summary>
internal static class StateReset
{
    private static readonly System.Reflection.MethodInfo? StopEmoteMethod = HarmonyLib.AccessTools.Method(typeof(Player), "StopEmote");
    private static readonly System.Reflection.MethodInfo? SetCrouchMethod = HarmonyLib.AccessTools.Method(typeof(Player), "SetCrouch");

    private static readonly System.Reflection.FieldInfo? AutoRunField = HarmonyLib.AccessTools.Field(typeof(Player), "m_autoRun");

    /// <summary>Stands the player up and still: ends auto-run, an emote (Player.StopEmote, protected) and a crouch.</summary>
    private static void StopPose(Player player)
    {
        try
        {
            AutoRunField?.SetValue(player, false);
            StopEmoteMethod?.Invoke(player, null);
            SetCrouchMethod?.Invoke(player, new object[] { false });
        }
        catch (Exception ex)
        {
            TestLabPlugin.Log?.LogDebug($"Could not stand the player up: {ex.InnerException?.Message ?? ex.Message}");
        }
    }

    public static void Run()
    {
        var player = Player.m_localPlayer;
        if (player == null)
            return;

        // the photo stage is not part of any test's world
        Photo.PhotoMode.End();

        // while recording a test this is one "reset" step, not the dozens of commands it runs
        if (Automation.Recorder.Active)
            Automation.Recorder.Add(new System.Collections.Generic.Dictionary<string, object?> { ["do"] = "reset" });
        using var quiet = Automation.Recorder.Quiet();

        // rules and switches kept in memory
        TestRules.ResetRules();
        FireTools.InfiniteFuel = false;
        UI.Toolbox.PlayerTab.InfiniteStamina = false;
        UI.Toolbox.WorldTab.TimeScale = 1f;
        Time.timeScale = 1f;

        // who you are
        WardTools.RestoreOriginal();

        // pieces a case built (a saved build)
        Cases.CaseRunner.RemovePlacedPieces();

        // player modes (these are toggles in game)
        Off(player.InGodMode(), "god");
        Off(player.InGhostMode(), "ghost");
        Off(player.InDebugFlyMode(), "fly");
        Off(player.NoCostCheat(), "nocost");
        if (TestLabConfig.Instance.CreaturesHostile.Value)
            TestControlsApplier.ToggleHostile();

        // a pose, a held emote (sit) or PvP left on by the last test would block the next one's moves and attacks
        StopPose(player);
        player.SetPVP(false);
        Automation.ChatSteps.Log.Clear();

        // body and belongings
        player.UnequipAllItems();
        player.GetInventory().RemoveAll();
        StatSetter.FillAll();

        // knowledge
        player.ResetCharacter();
        player.SetGuardianPower("");

        // world keys that unlock everything (set from the toolbox or a case) would keep all recipes and pieces visible
        foreach (var key in new System.Collections.Generic.List<string>(Util.GameRefs.KeysWeSet))
            Util.GameRefs.RunConsoleCommand("removekey " + key);
        Util.GameRefs.RunConsoleCommand("removekey AllPiecesUnlocked");
        Util.GameRefs.RunConsoleCommand("removekey AllRecipesUnlocked");
        Discovery.Refresh();

        // world state we set
        BossTools.ClearAll();
        foreach (var ward in UnityEngine.Object.FindObjectsOfType<PrivateArea>())
        {
            if (ZNetScene.instance != null)
                ZNetScene.instance.Destroy(ward.gameObject);
        }

        // an event (raid) a test started would otherwise carry over into the next test
        try
        {
            RandEventSystem.instance?.ResetRandomEvent();
        }
        catch (Exception ex)
        {
            TestLabPlugin.Log?.LogDebug($"Could not end the random event: {ex.Message}");
        }

        var env = EnvMan.instance;
        if (env != null)
        {
            env.m_debugTimeOfDay = false;
            env.m_debugEnv = "";
        }

        TestLabPlugin.Log?.LogInfo("Test state reset.");
    }

    private static void Off(bool isOn, string command)
    {
        if (isOn)
            Util.GameRefs.RunConsoleCommand(command);
    }
}
