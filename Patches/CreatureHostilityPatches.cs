using DrakesTestLab.Bootstrap;
using HarmonyLib;

namespace DrakesTestLab.Patches;

/// <summary>
/// CreaturesHostile = false keeps monsters calm in test worlds. A creature another mod has to fight anyway (an arena foe,
/// a sparring dummy) opts out with the ZDO bool <c>DrakeMods_AlwaysHostile</c> = true; no reference to TestLab is needed.
/// </summary>
internal static class CreatureHostility
{
    private static readonly int AlwaysHostile = "DrakeMods_AlwaysHostile".GetStableHashCode();

    public static bool Suppress(BaseAI ai)
    {
        if (!CreatureHostilityState.Enabled) return false;
        // GetComponent, not BaseAI.m_nview: that field is protected in the live game (publicized refs only hide it)
        var nview = ai != null ? ai.GetComponent<ZNetView>() : null;
        var zdo = nview != null && nview.IsValid() ? nview.GetZDO() : null;
        return zdo == null || !zdo.GetBool(AlwaysHostile);
    }
}

[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.SetAggravated), typeof(bool), typeof(BaseAI.AggravatedReason))]
internal static class BaseAI_SetAggravated_Patch
{
    private static bool Prefix(BaseAI __instance, bool aggro) => !(aggro && CreatureHostility.Suppress(__instance));
}

[HarmonyPatch(typeof(BaseAI), nameof(BaseAI.SetAlerted), typeof(bool))]
internal static class BaseAI_SetAlerted_Patch
{
    private static bool Prefix(BaseAI __instance, bool alert) => !(alert && CreatureHostility.Suppress(__instance));
}

/// <summary>
/// No creature attacks a player who stands in a "no monsters" area, and it runs from one nearby. The start temple is such an
/// area and the lab's arena lies beside it, so with CreaturesHostile on creatures picked a target and then walked off. In the
/// local test world the setting therefore lifts these areas too.
/// </summary>
[HarmonyPatch]
internal static class EffectArea_NoMonsters_Patch
{
    private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        foreach (var name in new[] { "IsPointInsideNoMonsterArea", "IsPointCloseToNoMonsterArea" })
            if (AccessTools.Method(typeof(EffectArea), name) is { } m)
                yield return m;
    }

    private static void Postfix(ref EffectArea? __result)
    {
        if (__result != null && !CreatureHostilityState.CombatRun && !CreatureHostilityState.Enabled && ZNet.instance != null && ZNet.instance.IsServer())
            __result = null;
    }
}
