using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DrakesTestLab.Automation;

/// <summary>Which input a fake press reaches: Unity's legacy Input (Input.GetKey / GetKeyDown, what many mods read), the
/// game's own ZInput (built on the new Input System: ZInput.GetKey / GetKeyDown / GetButton...), or both.</summary>
[System.Flags]
internal enum InputLayer
{
    Unity = 1,
    Game = 2,
    Both = Unity | Game
}

/// <summary>
/// Fake key / button presses for tests. By default a press reads as pressed on its first frame (GetKeyDown /
/// GetButtonDown) and as held for a few frames (GetKey / GetButton), in both Unity's Input and the game's ZInput.
/// A held-only press (down = false) reads as held for the whole press without the key-down flag on any frame: a key
/// already down when the check starts (pressed while a menu had focus, or before a scene change). Code that only acts on
/// key-down, or wrongly assumes held implies down, is caught by it. Choose the layer to test one input path at a time.
/// </summary>
internal static class InputInjector
{
    private sealed class Press
    {
        public int DownFrame;
        public int UntilFrame;
        public bool Down = true;
        public InputLayer Layers = InputLayer.Both;
    }

    private static readonly Dictionary<string, Press> Buttons = new(System.StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<KeyCode, Press> Keys = new();

    /// <summary>A game button (ZInput: "Use", "Jump", "Attack"...). Buttons exist only in the game's input.</summary>
    public static void PressButton(string name, int holdFrames = 0, bool down = true) =>
        Buttons[name] = new Press { DownFrame = Time.frameCount + 1, UntilFrame = Time.frameCount + 1 + holdFrames, Down = down, Layers = InputLayer.Game };

    public static void PressKey(KeyCode key, int holdFrames = 0, bool down = true, InputLayer layers = InputLayer.Both) =>
        Keys[key] = new Press { DownFrame = Time.frameCount + 1, UntilFrame = Time.frameCount + 1 + holdFrames, Down = down, Layers = layers };

    private static bool IsDown(Press p, InputLayer layer) => p.Down && (p.Layers & layer) != 0 && Time.frameCount == p.DownFrame;
    private static bool IsHeld(Press p, InputLayer layer) => (p.Layers & layer) != 0 && Time.frameCount >= p.DownFrame && Time.frameCount <= p.UntilFrame;

    public static bool ButtonDown(string name) => Buttons.TryGetValue(name, out var p) && IsDown(p, InputLayer.Game);
    public static bool ButtonHeld(string name) => Buttons.TryGetValue(name, out var p) && IsHeld(p, InputLayer.Game);
    public static bool KeyDown(KeyCode key, InputLayer layer) => Keys.TryGetValue(key, out var p) && IsDown(p, layer);
    public static bool KeyHeld(KeyCode key, InputLayer layer) => Keys.TryGetValue(key, out var p) && IsHeld(p, layer);

    /// <summary>"down", "up" or "held", from the name of the lambda ZInput's public wrapper passed in.</summary>
    public static string Kind(System.Delegate? check)
    {
        var name = check?.Method?.Name ?? "";
        if (name.Contains("Down>")) return "down";
        if (name.Contains("Up>")) return "up";
        return "held";
    }

    public static bool Busy
    {
        get
        {
            foreach (var p in Buttons.Values)
                if (Time.frameCount <= p.UntilFrame) return true;
            foreach (var p in Keys.Values)
                if (Time.frameCount <= p.UntilFrame) return true;
            return false;
        }
    }
}

// ZInput.GetButtonDown / GetKeyDown are one-line static wrappers that the runtime inlines into the game's code, so a
// patch on them never runs. Every one of them funnels into these two instance methods, which are patched instead.
// The lambda each wrapper passes is named after it (<GetButtonDown>b__..., <GetKeyUp>b__...), which tells down / held / up apart.

[HarmonyPatch]
internal static class ZInput_TryGetButtonState_Patch
{
    private static MethodBase? TargetMethod() => AccessTools.Method(typeof(ZInput), "TryGetButtonState");
    private static bool Prepare() => TargetMethod() != null;

    // __args avoids declaring the game's nested types; [0] = button name, [1] = the state lambda
    private static void Postfix(object[] __args, ref bool __result)
    {
        if (__result || __args.Length < 2 || __args[0] is not string name)
            return;
        var kind = InputInjector.Kind(__args[1] as System.Delegate);
        if (kind == "down" && InputInjector.ButtonDown(name)) __result = true;
        else if (kind == "held" && InputInjector.ButtonHeld(name)) __result = true;
    }
}

[HarmonyPatch]
internal static class ZInput_TryGetKeyState_Patch
{
    private static MethodBase? TargetMethod() => AccessTools.Method(typeof(ZInput), "TryGetKeyStateLowLevel");
    private static bool Prepare() => TargetMethod() != null;

    // [0] = KeyCode, [1] = the state lambda
    private static void Postfix(object[] __args, ref bool __result)
    {
        if (__result || __args.Length < 2 || __args[0] is not KeyCode key)
            return;
        var kind = InputInjector.Kind(__args[1] as System.Delegate);
        if (kind == "down" && InputInjector.KeyDown(key, InputLayer.Game)) __result = true;
        else if (kind == "held" && InputInjector.KeyHeld(key, InputLayer.Game)) __result = true;
    }
}

/// <summary>
/// Watches one key or game button through the real public readers each frame, to show what each input layer reported
/// during a press: Unity's Input.GetKey / GetKeyDown and the game's ZInput.GetKey / GetKeyDown (or ZInput.GetButton /
/// GetButtonDown). Hooks testlab.keyProbe.start ({"key"} or {"button"}) and testlab.keyProbe.read.
/// </summary>
internal sealed class InputProbe : MonoBehaviour
{
    private static InputProbe? _instance;
    private KeyCode _key;
    private string _button = "";
    private int _unityHeld, _unityDown, _gameHeld, _gameDown;

    public static void Start(KeyCode key, string button)
    {
        if (_instance == null)
        {
            var go = new GameObject("DrakesTestLab_InputProbe");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<InputProbe>();
        }
        _instance._key = key;
        _instance._button = button;
        _instance._unityHeld = _instance._unityDown = _instance._gameHeld = _instance._gameDown = 0;
        _instance.enabled = true;
    }

    /// <summary>"unityHeld=N unityDown=N gameHeld=N gameDown=N": frames each reader said yes. Stops watching.</summary>
    public static string Read()
    {
        if (_instance == null)
            return "not started";
        _instance.enabled = false;
        return $"unityHeld={_instance._unityHeld} unityDown={_instance._unityDown} gameHeld={_instance._gameHeld} gameDown={_instance._gameDown}";
    }

    private void Update()
    {
        if (_button.Length > 0)
        {
            if (ZInput.GetButton(_button)) _gameHeld++;
            if (ZInput.GetButtonDown(_button)) _gameDown++;
            return;
        }
        if (Input.GetKey(_key)) _unityHeld++;
        if (Input.GetKeyDown(_key)) _unityDown++;
        if (ZInput.GetKey(_key, false)) _gameHeld++;
        if (ZInput.GetKeyDown(_key, false)) _gameDown++;
    }
}
