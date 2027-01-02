using HarmonyLib;
using UnityEngine;

namespace DrakesTestLab.Photo;

/// <summary>
/// The light on the photo stage. The game's sun stands high and is bright enough to burn white cloth and paper out (and the
/// bloom then glows over the whole picture). On the stage it becomes a studio light: softer, from the camera's side and
/// lower, with more even light in the shadows. The time of day still sets its colour; night is left to the torches.
/// </summary>
internal static class PhotoLight
{
    public const float DefaultStrength = 0.75f;

    /// <summary>1 = the game's own sun, untouched.</summary>
    public static float Strength = DefaultStrength;

    private static MonoBehaviour? _post;
    private static object? _bloom;
    private static System.Reflection.PropertyInfo? _bloomOn;
    private static bool _bloomWas, _bloomHeld;

    public static bool Studio => PhotoMode.On && Strength < 0.999f;

    internal static void Apply(EnvMan env)
    {
        if (!Studio)
        {
            Release();
            return;
        }

        HoldBloom();
        var sun = env.m_dirLight;
        if (sun == null || PhotoMode.TimeOfDay < 0.2f || PhotoMode.TimeOfDay > 0.8f)
            return;
        // over the camera's right shoulder (the camera looks at the backdrop), 35 degrees up
        sun.transform.rotation = Quaternion.Euler(35f, PhotoMode.StageYaw - 32f, 0f);
        sun.intensity *= Strength;
        // half way to neutral: morning keeps some warmth without turning white cloth yellow
        var grey = sun.color.maxColorComponent;
        sun.color = Color.Lerp(sun.color, new Color(grey, grey, grey, sun.color.a), 0.5f);
        var amb = RenderSettings.ambientLight;
        var level = Mathf.Max(amb.grayscale, 0.42f);
        RenderSettings.ambientLight = Color.Lerp(amb, new Color(level, level, level * 1.04f, amb.a), 0.6f);
        Shader.SetGlobalVector("_SunDir", -sun.transform.forward);
        Shader.SetGlobalColor("_SunColor", sun.color * sun.intensity);
        Shader.SetGlobalColor("_AmbientColor", RenderSettings.ambientLight);
    }

    // the game's post effects are in an assembly this project does not reference
    private static void HoldBloom()
    {
        var cam = UnityEngine.Camera.main;
        if (_bloomHeld || cam == null)
            return;
        _bloomHeld = true;
        _post = cam.GetComponent("PostProcessingBehaviour") as MonoBehaviour;
        var profile = _post != null ? AccessTools.Field(_post.GetType(), "profile")?.GetValue(_post) : null;
        _bloom = profile != null ? AccessTools.Field(profile.GetType(), "bloom")?.GetValue(profile) : null;
        _bloomOn = _bloom != null ? AccessTools.Property(_bloom.GetType(), "enabled") : null;
        if (_bloomOn == null)
            return;
        _bloomWas = _bloomOn.GetValue(_bloom) is true;
        _bloomOn.SetValue(_bloom, false);
    }

    public static void Release()
    {
        if (!_bloomHeld)
            return;
        _bloomHeld = false;
        if (_bloomOn != null && _bloom != null)
            _bloomOn.SetValue(_bloom, _bloomWas);
        _post = null;
        _bloom = null;
    }

    [HarmonyPatch(typeof(EnvMan), "SetEnv")]
    private static class EnvMan_SetEnv_Patch
    {
        private static void Postfix(EnvMan __instance) => Apply(__instance);
    }
}
