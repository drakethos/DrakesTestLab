using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using DrakesTestLab.Automation;
using DrakesTestLab.Bootstrap;
using DrakesTestLab.UI.Toolbox;
using DrakesTestLab.Util;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace DrakesTestLab.Photo;

/// <summary>
/// Photo mode (F9 &gt; Photo): puts you on a wooden stage in the empty sky straight above where you were, with a choice of
/// backdrops, a held time of day and clear weather, and no UI. Not a test: it runs until you leave it.
///
/// Leaving is one immediate step (<see cref="End"/>), so anything that must not run on the stage (a test run, a state reset, a
/// logout, a save on quit) can call it first and find the world as it was. The stage itself is local scenery, never saved
/// (see <see cref="PhotoStage"/>), and it shares the x/z of the place you left, so that ground stays loaded.
/// </summary>
internal static class PhotoMode
{
    /// <summary>Metres above the ground: out of sight of trees and bases, and below most of the great branch in the sky.</summary>
    private const float Altitude = 120f;

    /// <summary>The backdrop faces the late-morning sun from a little to one side, so subjects are lit from the camera's side.</summary>
    internal const float StageYaw = 300f;

    public const string Weather = "Clear";

    public static readonly (string Name, float Time)[] Lights =
    {
        ("Morning", 0.33f),
        ("Late morning", 0.4f),
        ("Midday", 0.5f),
        ("Evening", 0.7f),
        ("Night", 0f)
    };

    private sealed class Subject
    {
        public GameObject Go = null!;
        public Character? Who;
        public bool Made; // spawned for the picture: removed instead of sent back
        public Vector3 Pos;
        public Quaternion Rot;
        public BaseAI? Ai;
        public bool AiWasOn;
    }

    private static readonly Action<Character, Vector3, float>? SetLookDir = Bind<Action<Character, Vector3, float>>(typeof(Character), "SetLookDir");
    private static readonly Action<Character>? ResetCloth = Bind<Action<Character>>(typeof(Character), "ResetCloth");
    private static readonly Action<ZDOMan>? SendDestroyed = Bind<Action<ZDOMan>>(typeof(ZDOMan), "SendDestroyed");
    private static readonly Action<EnvMan>? SwitchSkyNow = Bind<Action<EnvMan>>(typeof(EnvMan), "ForceInstantEnvironmentSwitch");
    private static readonly AccessTools.FieldRef<Character, float>? MaxAirAltitude = AccessTools.FieldRefAccess<Character, float>("m_maxAirAltitude");

    private static readonly List<Subject> Subjects = new();
    private static readonly List<Canvas> HiddenCanvases = new();
    private static readonly List<VisualElement> HiddenPanels = new();

    private static Player? _player;
    private static Vector3 _homePos, _stagePos;
    private static Quaternion _homeRot;
    private static bool _hadDebugTime, _hadHudHidden, _startedByTest;
    private static float _debugTime, _nextSweep;
    private static string _debugEnv = "";
    private static int _uiBackFrame = -10, _shotFrame = -1;
    private static bool _uiBackAfterShot;

    public static bool On { get; private set; }

    /// <summary>Everything on screen is hidden (HUD, menus, messages, lab windows, the photo bar).</summary>
    public static bool UiHidden { get; private set; }

    public static int Backdrop { get; private set; }
    public static float TimeOfDay { get; private set; } = Lights[1].Time;
    public static string LastMessage { get; private set; } = "";
    /// <summary>Where the player goes back to on leaving.</summary>
    public static Vector3 Home => _homePos;
    public static int SubjectCount => Subjects.Count;

    public static string PhotoFolder => Path.Combine(Paths.ConfigPath, "DrakesTestLab", "photos");

    private static T? Bind<T>(Type type, string method) where T : Delegate
    {
        var m = AccessTools.Method(type, method);
        return m != null ? (T)Delegate.CreateDelegate(typeof(T), m, false) : null;
    }

    // ---- on and off ----

    /// <summary>Starts photo mode. Returns why not, or null when it is on.</summary>
    public static string? Begin(bool fromTest = false)
    {
        var p = Player.m_localPlayer;
        if (On)
            return null;
        if (p == null || EnvMan.instance == null || ZoneSystem.instance == null || ZNetScene.instance == null)
            return "No world loaded yet.";
        if (p.IsDead() || p.IsTeleporting() || p.InIntro())
            return "Not while you are dead or travelling.";
        if (!fromTest && TestRunner.Running)
            return "A test is running: stop it first.";
        if (Combat.CombatRunner.Running)
            return "A combat run is on: stop it first.";
        if (ArenaBuilder.Busy)
            return "The test house is still being built: try again in a moment.";

        if (p.IsAttached())
            p.AttachStop();
        _player = p;
        _startedByTest = fromTest;
        _homePos = p.transform.position;
        _homeRot = p.transform.rotation;
        var env = EnvMan.instance;
        _hadDebugTime = env.m_debugTimeOfDay;
        _debugTime = env.m_debugTime;
        _debugEnv = env.m_debugEnv ?? "";
        _hadHudHidden = Hud.instance != null && Hud.instance.m_userHidden;

        _stagePos = new Vector3(_homePos.x, Mathf.Max(ZoneSystem.instance.GetGroundHeight(_homePos), 30f) + Altitude, _homePos.z);
        PhotoStage.Build(_stagePos, StageYaw, Backdrop);
        On = true;
        LastMessage = "";
        HoldSky();
        SwitchSkyNow?.Invoke(env);
        if (Hud.instance != null)
            Hud.instance.m_userHidden = true;
        ToMark(p);
        ToolboxHost.Set(false);
        TestLabPlugin.Log?.LogInfo($"Photo mode on: stage at {_stagePos}, home {_homePos}.");
        return null;
    }

    /// <summary>Leaves at once and puts everything back. Safe to call at any time, also when the player is gone.</summary>
    public static void End()
    {
        if (!On)
            return;
        On = false;
        ShowUi();
        if (Hud.instance != null)
            Hud.instance.m_userHidden = _hadHudHidden;
        if (GameCamera.InFreeFly() && GameCamera.instance != null)
            GameCamera.instance.ToggleFreeFly();
        OrbitCamera.Off();

        var env = EnvMan.instance;
        if (env != null)
        {
            env.m_debugTimeOfDay = _hadDebugTime;
            env.m_debugTime = _debugTime;
            env.m_debugEnv = _debugEnv;
            SwitchSkyNow?.Invoke(env);
        }

        foreach (var s in Subjects)
            Release(s);
        Subjects.Clear();
        ClearLoose();
        // removed objects leave the world on the next network tick; a save on logout comes sooner than that
        if (ZDOMan.instance != null)
            SendDestroyed?.Invoke(ZDOMan.instance);
        if (_player != null)
            RestoreLook(_player);
        OwnLook.Clear();
        // a player who died on the stage respawns by the game's own rules: only the living one is walked home
        if (_player != null && _player == Player.m_localPlayer && !_player.IsDead())
            Place(_player, _homePos, _homeRot);
        _player = null;
        PhotoStage.Remove();
        PhotoLight.Release();
        PhotoLight.Strength = PhotoLight.DefaultStrength;
        Gear.ClipboardHold.ShowPage = false;
        Gear.ClipboardHold.Always = false;
        TestLabPlugin.Log?.LogInfo("Photo mode off: everything put back.");
    }

    // ---- the set ----

    public static void SetBackdrop(int index)
    {
        var n = PhotoStage.Backdrops.Count;
        Backdrop = (index % n + n) % n;
        if (On)
            PhotoStage.ShowBackdrop(Backdrop);
    }

    public static void SetTime(float time)
    {
        TimeOfDay = Mathf.Clamp01(time);
        if (On)
            HoldSky();
    }

    public static string LightName()
    {
        foreach (var l in Lights)
            if (Mathf.Abs(l.Time - TimeOfDay) < 0.001f)
                return l.Name;
        return WorldTab.Clock(TimeOfDay);
    }

    private static void StepLight(int by)
    {
        var nearest = 0;
        for (var i = 1; i < Lights.Length; i++)
            if (Mathf.Abs(Lights[i].Time - TimeOfDay) < Mathf.Abs(Lights[nearest].Time - TimeOfDay))
                nearest = i;
        SetTime(Lights[(nearest + by + Lights.Length) % Lights.Length].Time);
    }

    private static void HoldSky()
    {
        var env = EnvMan.instance;
        if (env == null)
            return;
        env.m_debugTimeOfDay = true;
        env.m_debugTime = TimeOfDay;
        env.m_debugEnv = Weather;
    }

    /// <summary>Back to the mark in the middle of the floor, facing the backdrop (so the camera behind you sees it).</summary>
    public static void ToMark() { if (On && _player != null) ToMark(_player); }

    private static void ToMark(Player p) => Place(p, PhotoStage.Point(new Vector3(0f, 0.05f, 0f)), Quaternion.Euler(0f, StageYaw, 0f));

    private static readonly System.Reflection.FieldInfo? LookPitch = HarmonyLib.AccessTools.Field(typeof(Player), "m_lookPitch");

    /// <summary>Turns your character (not the camera) to look into the camera.</summary>
    public static void FaceCamera()
    {
        var cam = GameCamera.instance;
        if (!On || _player == null || cam == null)
            return;
        var dir = cam.transform.position - _player.transform.position;
        dir.y = 0f;
        LookPitch?.SetValue(_player, 0f); // eyes level: he keeps looking at the floor if you did
        if (dir.sqrMagnitude > 0.01f)
            Place(_player, _player.transform.position, Quaternion.LookRotation(dir)); // with the look direction, or the game turns you back
    }

    // ---- who is in the picture ----

    /// <summary>Creatures and NPCs near the place you left, nearest first, that can be brought up.</summary>
    public static List<Character> Nearby()
    {
        var found = new List<Character>();
        foreach (var c in Character.GetAllCharacters())
            if (c != null && !(c is Player) && !c.IsDead() && !IsSubject(c)
                && Vector3.Distance(c.transform.position, _homePos) < 60f)
                found.Add(c);
        found.Sort((a, b) => Vector3.Distance(a.transform.position, _homePos).CompareTo(Vector3.Distance(b.transform.position, _homePos)));
        return found;
    }

    private static bool IsSubject(Character c) => Subjects.Exists(s => s.Who == c);

    /// <summary>The newest one put in front of the backdrop: what the scripted camera looks at.</summary>
    public static Transform? MainSubject => Subjects.Count > 0 && Subjects[Subjects.Count - 1].Go != null ? Subjects[Subjects.Count - 1].Go.transform : null;

    /// <summary>A loaded creature or NPC by prefab or shown name, nearest to home first.</summary>
    public static Character? FindLoaded(string name)
    {
        Character? best = null;
        foreach (var c in Character.GetAllCharacters())
        {
            if (c == null || c is Player || c.IsDead() || IsSubject(c))
                continue;
            var shown = c.GetHoverName() ?? "";
            if (c.name.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0 && shown.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            if (best == null || Vector3.Distance(c.transform.position, _homePos) < Vector3.Distance(best.transform.position, _homePos))
                best = c;
        }

        return best;
    }

    /// <summary>Stands a creature or NPC in front of the backdrop, facing the camera side, with its AI paused. Leaving sends it back.</summary>
    public static bool Bring(Character c)
    {
        var view = c != null ? c.GetComponent<ZNetView>() : null;
        if (!On || view == null || !view.IsValid())
            return false;
        view.ClaimOwnership();
        var s = new Subject { Go = c!.gameObject, Who = c, Pos = c.transform.position, Rot = c.transform.rotation };
        Stand(s);
        return true;
    }

    /// <summary>Makes a new one of any prefab (creature, piece, item) for the picture; it is removed again on leaving.</summary>
    public static bool Make(string prefabName)
    {
        var prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefabName) : null;
        if (!On || prefab == null)
            return false;
        var go = UnityEngine.Object.Instantiate(prefab, PhotoStage.Point(new Vector3(0f, 0.05f, 2.5f)), Quaternion.Euler(0f, StageYaw + 180f, 0f));
        Stand(new Subject { Go = go, Who = go.GetComponent<Character>(), Made = true });
        return true;
    }

    private static void Stand(Subject s)
    {
        s.Ai = s.Go.GetComponent<BaseAI>();
        s.AiWasOn = s.Ai != null && s.Ai.enabled;
        if (s.Ai != null)
            s.Ai.enabled = false; // the game only thinks for enabled AIs
        if (s.Who != null)
            s.Who.SetMoveDir(Vector3.zero);
        // middle, right, left, further right, ...
        var n = Subjects.Count;
        var x = (n + 1) / 2 * (n % 2 == 1 ? 2f : -2f);
        Subjects.Add(s);
        Place(s.Go, PhotoStage.Point(new Vector3(x, 0.05f, 2.5f)), Quaternion.Euler(0f, StageYaw + 180f, 0f));
    }

    public static void SendBack()
    {
        foreach (var s in Subjects)
            Release(s);
        Subjects.Clear();
    }

    private static void Release(Subject s)
    {
        if (s.Go == null)
            return;
        if (s.Made)
        {
            if (ZNetScene.instance != null)
                ZNetScene.instance.Destroy(s.Go);
            return;
        }

        Place(s.Go, s.Pos, s.Rot);
        if (s.Ai != null)
            s.Ai.enabled = s.AiWasOn;
    }

    /// <summary>Puts your character at a spot of the stage (x right, z toward the backdrop), out of the shot or into it.</summary>
    public static void MoveMe(float x, float z)
    {
        if (On && _player != null)
            Place(_player.gameObject, PhotoStage.Point(new Vector3(Mathf.Clamp(x, -13f, 13f), 0.05f, Mathf.Clamp(z, -11f, 5f))), _player.transform.rotation);
    }

    // your own hair and beard, kept from the first change until photo mode is left
    private static readonly Dictionary<string, object?> OwnLook = new();

    /// <summary>Another hair or beard for the picture ("Hair5", "Beard12"; "none" shaves it). Leaving puts yours back.</summary>
    public static bool SetLook(bool beard, string item)
    {
        if (!On || _player == null)
            return false;
        if (item.Equals("none", StringComparison.OrdinalIgnoreCase))
            item = "";
        else if (ObjectDB.instance == null || ObjectDB.instance.GetItemPrefab(item) == null)
            return false;
        // private in the live game, and 1.0 may keep a name hash where older builds keep the name: bind by name, pass what fits
        var field = AccessTools.Field(typeof(Player), beard ? "m_beardItem" : "m_hairItem");
        if (field == null)
            return false;
        if (!OwnLook.ContainsKey(field.Name))
            OwnLook[field.Name] = field.GetValue(_player);
        field.SetValue(_player, field.FieldType == typeof(string) ? item : (object)(item.Length == 0 ? 0 : item.GetStableHashCode()));
        ShowLook(_player);
        return true;
    }

    private static void ShowLook(Player p) => AccessTools.Method(typeof(Humanoid), "SetupEquipment")?.Invoke(p, null);

    private static void RestoreLook(Player p)
    {
        if (OwnLook.Count == 0)
            return;
        foreach (var pair in OwnLook)
            AccessTools.Field(typeof(Player), pair.Key)?.SetValue(p, pair.Value);
        OwnLook.Clear();
        ShowLook(p);
    }

    // ---- the scripted camera ----

    /// <summary>Holds the camera on the newest subject (or you): yaw 0 looks at the front, height is what it looks at.</summary>
    public static bool Camera(float yaw, float distance, float height, float pitch) =>
        On && _player != null && OrbitCamera.ViewOf(MainSubject ?? _player.transform, yaw, height, distance, pitch);

    private static void Place(Component c, Vector3 pos, Quaternion rot) => Place(c.gameObject, pos, rot);

    private static void Place(GameObject go, Vector3 pos, Quaternion rot)
    {
        go.transform.SetPositionAndRotation(pos, rot);
        var body = go.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.position = pos;
            body.rotation = rot;
            body.velocity = Vector3.zero;
        }

        var c = go.GetComponent<Character>();
        if (c != null)
        {
            if (MaxAirAltitude != null)
                MaxAirAltitude(c) = pos.y; // no fall damage for the distance moved
            SetLookDir?.Invoke(c, rot * Vector3.forward, 0f);
            var view = c.GetComponent<ZNetView>();
            if (view != null && view.IsValid()) // it may have been removed this very frame
                ResetCloth?.Invoke(c);
        }

        SavePlace(go);
        Physics.SyncTransforms();
    }

    /// <summary>The saved position follows the object only at the end of a frame: too late for a logout's save.</summary>
    private static void SavePlace(GameObject go)
    {
        var view = go.GetComponent<ZNetView>();
        if (view == null || !view.IsValid() || !view.IsOwner())
            return;
        view.GetZDO().SetPosition(go.transform.position);
        view.GetZDO().SetRotation(go.transform.rotation);
    }

    /// <summary>
    /// The sky above you was empty, so whatever is up here now was made for the pictures: spawned creatures, armour stands and
    /// pieces go; dropped items go home with you.
    /// </summary>
    private static void ClearLoose()
    {
        if (ZNetScene.instance == null)
            return;
        foreach (var view in UnityEngine.Object.FindObjectsOfType<ZNetView>())
        {
            if (view == null || !view.IsValid() || !OnStage(view.transform.position) || view.GetComponent<Player>() != null)
                continue;
            view.ClaimOwnership();
            if (view.GetComponent<ItemDrop>() != null)
            {
                view.transform.position = _homePos + Vector3.up * 0.5f;
                var body = view.GetComponent<Rigidbody>();
                if (body != null)
                    body.velocity = Vector3.zero;
                SavePlace(view.gameObject);
            }
            else
            {
                ZNetScene.instance.Destroy(view.gameObject);
            }
        }
    }

    private static bool OnStage(Vector3 p) =>
        p.y > _stagePos.y - 20f && p.y < _stagePos.y + 80f && Mathf.Abs(p.x - _stagePos.x) < 50f && Mathf.Abs(p.z - _stagePos.z) < 50f;

    /// <summary>Whoever stepped off the edge is put back on the floor.</summary>
    private static void CatchFallers()
    {
        foreach (var c in Character.GetAllCharacters())
        {
            if (c == null)
                continue;
            var p = c.transform.position;
            if (p.y > _stagePos.y - 4f || p.y < _stagePos.y - Altitude / 2f || Mathf.Abs(p.x - _stagePos.x) > 60f || Mathf.Abs(p.z - _stagePos.z) > 60f)
                continue;
            if (c == _player)
                ToMark(_player);
            else if (!(c is Player))
                Place(c, PhotoStage.Point(new Vector3(0f, 0.05f, 2.5f)), c.transform.rotation);
        }
    }

    // ---- the UI ----

    private static string _keep = "";
    private static readonly List<(CanvasGroup Group, float Alpha, bool Added)> Faded = new();

    /// <summary>
    /// Hides everything, or everything but one window: an object name or component of the game's UI ("InventoryGui", "Menu"), or
    /// (part of) the object name of a mod's UI Toolkit window.
    /// </summary>
    public static void HideUi(string keep = "")
    {
        if (!On)
            return;
        ShowUi(); // from a clean start, when another window was kept before
        _keep = keep;
        UiHidden = true;
        ToolboxHost.Set(false);
        HideNewUi();
    }

    public static void ShowUi()
    {
        if (!UiHidden)
            return;
        UiHidden = false;
        _uiBackFrame = Time.frameCount;
        foreach (var c in HiddenCanvases)
            if (c != null)
                c.enabled = true;
        HiddenCanvases.Clear();
        foreach (var v in HiddenPanels)
            v.visible = true;
        HiddenPanels.Clear();
        foreach (var (group, alpha, added) in Faded)
        {
            if (group == null)
                continue;
            group.alpha = alpha;
            if (added)
                UnityEngine.Object.Destroy(group);
        }

        Faded.Clear();
        _keep = "";
    }

    private static Transform? KeptIn(Canvas canvas, string keep)
    {
        if (keep.Length == 0)
            return null;
        foreach (var t in canvas.GetComponentsInChildren<Transform>(false))
            if (t.name.Equals(keep, StringComparison.OrdinalIgnoreCase) || t.GetComponent(keep) != null)
                return t;
        return null;
    }

    private static bool IsKept(UIDocument doc, string keep) => keep.Length > 0 && doc.name.IndexOf(keep, StringComparison.OrdinalIgnoreCase) >= 0;

    /// <summary>Is a window with this name up now?</summary>
    public static bool HasWindow(string name)
    {
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Canvas>())
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && KeptIn(c, name) != null)
                return true;
        foreach (var doc in UnityEngine.Object.FindObjectsOfType<UIDocument>())
            if (IsKept(doc, name))
                return true;
        return false;
    }

    /// <summary>The kept window shares its canvas with the HUD: make everything beside its branch see-through, without switching it off.</summary>
    private static void FadeAllBut(Transform kept, Transform root)
    {
        for (var t = kept; t != root && t.parent != null; t = t.parent)
            foreach (Transform sibling in t.parent)
            {
                if (sibling == t || Faded.Exists(f => f.Group != null && f.Group.transform == sibling))
                    continue;
                var group = sibling.GetComponent<CanvasGroup>();
                var added = group == null;
                if (added)
                    group = sibling.gameObject.AddComponent<CanvasGroup>();
                Faded.Add((group!, group!.alpha, added));
                group.alpha = 0f;
            }
    }

    /// <summary>Every flat UI layer, the game's and other mods', also ones that appeared since. Text in the world (signs) stays.</summary>
    private static void HideNewUi()
    {
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Canvas>())
        {
            if (!c.enabled || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace)
                continue;
            var kept = KeptIn(c, _keep);
            if (kept != null)
            {
                FadeAllBut(kept, c.transform);
                continue;
            }

            c.enabled = false;
            HiddenCanvases.Add(c);
        }

        foreach (var doc in UnityEngine.Object.FindObjectsOfType<UIDocument>())
        {
            var root = doc.rootVisualElement;
            if (root == null || !root.visible || IsKept(doc, _keep))
                continue;
            root.visible = false;
            HiddenPanels.Add(root);
        }
    }

    /// <summary>The Escape that brings the UI back must not also open the game menu.</summary>
    internal static bool SwallowMenu => On && (UiHidden || Time.frameCount - _uiBackFrame <= 1);

    /// <summary>A picture without any UI, whether or not it is showing now. Saved to config/DrakesTestLab/photos.</summary>
    public static void TakePhoto() => TakePhoto("", 1);

    /// <summary>
    /// The same to a file of your choice (a full path, or a name in the photos folder); size 2 renders twice the window's
    /// width and height. Returns the path; the file is there a few frames later (<see cref="Busy"/>).
    /// </summary>
    public static string TakePhoto(string file, int size)
    {
        if (!On || _shotFrame >= 0)
            return "";
        if (file.Length == 0)
            file = $"photo-{DateTime.Now:yyyy-MM-dd-HHmmss-fff}";
        if (!file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            file += ".png";
        _shotFile = Path.IsPathRooted(file) ? file : Path.Combine(PhotoFolder, file);
        _shotSize = Mathf.Clamp(size, 1, 4);
        _uiBackAfterShot = !UiHidden;
        if (!UiHidden)
            HideUi();
        _shotFrame = Time.frameCount + 2; // the UI is gone from the second frame on
        return _shotFile;
    }

    private static string _shotFile = "";
    private static int _shotSize = 1;

    /// <summary>
    /// The subject alone (or you) on a transparent background, square, from where the camera is now: for icons. Drawn twice
    /// in this frame, on black and on white; the difference is how much of each pixel is background.
    /// </summary>
    public static string Cutout(string file, int size)
    {
        var view = UnityEngine.Camera.main;
        var target = MainSubject ?? (_player != null ? _player.transform : null);
        if (!On || view == null || target == null)
            throw new InvalidOperationException("no camera or nobody to cut out");
        if (!file.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            file += ".png";
        file = Path.IsPathRooted(file) ? file : Path.Combine(PhotoFolder, file);
        size = Mathf.Clamp(size, 128, 4096);
        // at the end of the frame: between frames the arm that holds the clipboard is back in its plain animation pose
        TestLabPlugin.Instance.StartCoroutine(AtEndOfFrame(() => DrawCutout(view, target, file, size)));
        return file;
    }

    private static System.Collections.IEnumerator AtEndOfFrame(Action draw)
    {
        yield return new WaitForEndOfFrame();
        try { draw(); }
        catch (Exception ex) { TestLabPlugin.Log?.LogError("Cutout failed: " + ex.Message); }
    }

    private static void DrawCutout(UnityEngine.Camera view, Transform target, string file, int size)
    {
        var layers = 0;
        foreach (var r in target.GetComponentsInChildren<Renderer>())
            layers |= 1 << r.gameObject.layer;
        var go = new GameObject("DrakesTestLab_Cutout");
        var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        try
        {
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.enabled = false;
            cam.transform.SetPositionAndRotation(view.transform.position, view.transform.rotation);
            cam.fieldOfView = view.fieldOfView;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.cullingMask = layers;
            cam.targetTexture = rt;

            Color[] Draw(Color background)
            {
                cam.backgroundColor = background;
                cam.Render();
                var before = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                RenderTexture.active = before;
                return tex.GetPixels();
            }

            var dark = Draw(new Color(0f, 0f, 0f, 1f));
            var bright = Draw(new Color(1f, 1f, 1f, 1f));
            for (var i = 0; i < dark.Length; i++)
            {
                Color d = dark[i], b = bright[i];
                var a = Mathf.Clamp01(1f - (b.r - d.r + b.g - d.g + b.b - d.b) / 3f);
                dark[i] = a <= 0.004f ? Color.clear : new Color(Mathf.Clamp01(d.r / a), Mathf.Clamp01(d.g / a), Mathf.Clamp01(d.b / a), a);
            }

            tex.SetPixels(dark);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, tex.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.Destroy(go);
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(tex);
        }

        TestLabPlugin.Log?.LogInfo("Cutout saved: " + file);
    }

    /// <summary>A photo is being taken.</summary>
    public static bool Busy => _shotFrame >= 0;

    private static void TickPhoto()
    {
        if (_shotFrame < 0 || Time.frameCount < _shotFrame)
            return;
        if (Time.frameCount == _shotFrame)
        {
            try
            {
                var file = _shotFile;
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                ScreenCapture.CaptureScreenshot(file, _shotSize); // written at the end of this frame
                LastMessage = "Saved " + Path.GetFileName(file);
                TestLabPlugin.Log?.LogInfo("Photo saved: " + file);
            }
            catch (Exception ex)
            {
                LastMessage = "Could not save the photo: " + ex.Message;
            }
        }
        else if (Time.frameCount >= _shotFrame + 2)
        {
            _shotFrame = -1;
            if (_uiBackAfterShot)
                ShowUi();
        }
    }

    // ---- every frame ----

    private static bool Typing =>
        global::Console.IsVisible() || (Chat.instance != null && Chat.instance.HasFocus()) || TextInput.IsVisible() || ToolboxHost.IsOpen;

    private static bool WindowOpen =>
        Typing || ToolboxHost.BlocksInput || InventoryGui.IsVisible() || Menu.IsVisible();

    private static bool Pressed(string key) => KeyCombo.Parse(key).Pressed();

    public static void Tick()
    {
        if (!On)
            return;
        // the world or the player went away, or a run started that must find the world as it was
        if (_player == null || _player != Player.m_localPlayer || _player.IsDead() || Combat.CombatRunner.Running || (TestRunner.Running && !_startedByTest))
        {
            End();
            return;
        }

        HoldSky();
        foreach (var f in Faded)
            if (f.Group != null)
                f.Group.alpha = 0f;
        TickPhoto();
        if (Time.unscaledTime >= _nextSweep)
        {
            _nextSweep = Time.unscaledTime + 0.25f;
            CatchFallers();
            if (UiHidden)
                HideNewUi();
        }

        var cfg = TestLabConfig.Instance;
        if (UiHidden && _shotFrame < 0 && (Input.GetKeyDown(KeyCode.Escape) || (_keep.Length == 0 && WindowOpen)))
        {
            ShowUi();
            return;
        }

        if (Typing)
            return;
        if (Pressed(cfg.PhotoHideKey.Value)) { if (UiHidden) ShowUi(); else HideUi(); }
        else if (Pressed(cfg.PhotoShotKey.Value)) TakePhoto();
        else if (Input.GetKeyDown(KeyCode.RightArrow)) SetBackdrop(Backdrop + 1);
        else if (Input.GetKeyDown(KeyCode.LeftArrow)) SetBackdrop(Backdrop - 1);
        else if (Input.GetKeyDown(KeyCode.UpArrow)) StepLight(1);
        else if (Input.GetKeyDown(KeyCode.DownArrow)) StepLight(-1);
    }

    /// <summary>The strip along the bottom of the screen: where you are and every key, the one that brings the UI back first.</summary>
    public static void DrawBar(float scale)
    {
        if (!On || UiHidden || ToolboxHost.IsOpen)
            return;
        var cfg = TestLabConfig.Instance;
        string Key(string k) => $"<color={Ui.Html(Ui.Accent)}>{k}</color>";
        const float width = 900f, height = 62f;
        GUILayout.BeginArea(new Rect(Screen.width / scale / 2f - width / 2f, Screen.height / scale - height - 14f, width, height), Ui.CardStyle);
        GUILayout.Label($"<color={Ui.Html(Ui.Accent)}><b>PHOTO MODE</b></color>   {PhotoStage.Backdrops[Backdrop].Name}   |   {LightName()}"
                        + (LastMessage.Length > 0 ? $"   <color={Ui.Html(Ui.Good)}>{LastMessage}</color>" : ""));
        GUILayout.Label($"{Key(cfg.PhotoHideKey.Value)} hide / show the UI (Esc also shows it)    {Key(cfg.PhotoShotKey.Value)} take a photo    "
                        + $"{Key("Left / Right")} backdrop    {Key("Up / Down")} light    {Key(cfg.MenuKey.Value)} > Photo: people, camera, leave", Ui.HintStyle);
        GUILayout.EndArea();
    }

    // ---- test hooks ----

    internal static void RegisterHooks()
    {
        const string source = "DrakesTestLab";
        // the console command's words, as a step that fails when the command does: {"command": "backdrop timber hall"}
        TestHooks.Register("photo", a => PhotoCommand.Run((Convert.ToString(a["command"]) ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)), source);
        TestHooks.Register("photo.missing", _ => PhotoStage.Missing.Count == 0 ? "none" : string.Join(", ", PhotoStage.Missing), source);
        // for the logout test: a chest built on the stage, and how many networked things (you included) are up in the air
        TestHooks.Register("photo.leaveOnStage", _ => On && ZNetScene.instance.GetPrefab("piece_chest_wood") is { } chest
            && UnityEngine.Object.Instantiate(chest, PhotoStage.Point(new Vector3(4f, 0.1f, 0f)), Quaternion.identity) != null, source);
        TestHooks.Register("photo.aboveGround", _ => InTheSky().Count == 0 ? "none" : string.Join(", ", InTheSky()), source);
        // everything leaving must put back, as one line to compare before and after
        TestHooks.Register("photo.state", _ => State(), source);
        TestHooks.Register("photo.remember", _ => _remembered = State(), source);
        TestHooks.Register("photo.compare", _ => State() is var now && now == _remembered ? "same" : $"was: {_remembered}  now: {now}", source);
    }

    private static string _remembered = "";

    /// <summary>Networked objects far above the ground they are over (dungeons, above 3000 m, do not count).</summary>
    private static List<string> InTheSky()
    {
        var found = new List<string>();
        foreach (var v in UnityEngine.Object.FindObjectsOfType<ZNetView>())
        {
            var p = v.transform.position;
            if (p.y < 3000f && p.y > ZoneSystem.instance.GetGroundHeight(p) + Altitude / 2f)
                found.Add($"{v.name.Replace("(Clone)", "")} at {p}");
        }

        return found;
    }

    private static string State()
    {
        var p = Player.m_localPlayer;
        var env = EnvMan.instance;
        if (p == null || env == null)
            return "no world";
        var canvases = 0;
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Canvas>())
            if (c.enabled && c.isRootCanvas) canvases++;
        var t = p.transform;
        return $"x={t.position.x:0.0} y={t.position.y:0.0} z={t.position.z:0.0} yaw={t.eulerAngles.y:0} frozen={env.m_debugTimeOfDay} time={env.m_debugTime:0.000} "
               + $"env='{env.m_debugEnv}' hudHidden={Hud.instance != null && Hud.instance.m_userHidden} canvases={canvases} freefly={GameCamera.InFreeFly()} "
               + $"inTheSky={InTheSky().Count} stage={GameObject.Find(PhotoStage.RootName) != null} health={p.GetHealth():0}";
    }
}

/// <summary>Quitting or logging out from the stage: everything goes home before the game saves the character and the world.</summary>
[HarmonyPatch(typeof(Game), "Shutdown")]
internal static class PhotoMode_Shutdown_Patch
{
    private static void Prefix() => PhotoMode.End();
}

[HarmonyPatch(typeof(Menu), "Show")]
internal static class PhotoMode_MenuShow_Patch
{
    private static bool Prefix() => !PhotoMode.SwallowMenu;
}
