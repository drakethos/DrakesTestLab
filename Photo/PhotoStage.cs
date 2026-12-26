using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace DrakesTestLab.Photo;

/// <summary>
/// The photo set: a wood floor and one backdrop, made of the game's own building pieces and trees at run time.
///
/// Every part is a local copy with all game scripts taken off before it wakes up, so it has no network object, takes no
/// damage, needs no support and is never saved: removing the one root object removes everything. Only what is seen (meshes,
/// lights, flames, cloth) and what is stood on (colliders) is left.
///
/// Stage coordinates: the mark is (0, 0, 0) at floor height, +z goes to the backdrop, +x is right when facing it.
/// </summary>
internal static class PhotoStage
{
    public const string RootName = "DrakesTestLab_PhotoStage";

    /// <summary>Front face of the backdrop.</summary>
    private const float Back = 6f;

    private static GameObject? _root, _backdrop;

    /// <summary>Prefabs a backdrop asked for that this game version does not have.</summary>
    public static readonly HashSet<string> Missing = new();

    public sealed class BackdropDef
    {
        public string Name = "";
        public Action<Transform> Build = null!;
    }

    public static readonly List<BackdropDef> Backdrops = new()
    {
        new() { Name = "Open sky", Build = _ => { } },
        new() { Name = "Timber hall", Build = TimberHall },
        new() { Name = "Log cabin", Build = LogCabin },
        new() { Name = "Stave church", Build = StaveChurch },
        new() { Name = "Darkwood", Build = Darkwood },
        new() { Name = "Stone keep", Build = StoneKeep },
        new() { Name = "Black marble", Build = BlackMarble },
        new() { Name = "Grausten", Build = Grausten },
        new() { Name = "Pine wood", Build = PineWood },
        new() { Name = "Red cloth", Build = g => Cloth(g, "jute_carpet") }
    };

    // ---- the backdrops: 28 m wide, 8 m high ----

    /// <summary>Rows and columns of one piece, centred left to right; y is the first row.</summary>
    private static void Fill(Transform g, string prefab, float width, float height, float y, float z, int columns, int rows, float yaw = 0f)
    {
        for (var row = 0; row < rows; row++)
            for (var col = 0; col < columns; col++)
                Put(g, prefab, (col - (columns - 1) / 2f) * width, y + row * height, z, yaw);
    }

    private static void TimberHall(Transform g)
    {
        Fill(g, "woodwall", 2f, 2f, 1f, Back + 0.15f, 14, 4);
        Fill(g, "wood_pole_log_4", 4f, 4f, 2f, Back - 0.15f, 7, 2);
        Fill(g, "wood_wall_log_4x0.5", 4f, 7.75f, 0.25f, Back - 0.1f, 7, 2);
        foreach (var x in new[] { -6f, -2f, 2f, 6f })
            Put(g, "piece_banner01", x, 6.5f, Back - 0.4f, 90f);
    }

    private static void LogCabin(Transform g)
    {
        Fill(g, "wood_wall_log_4x0.5", 4f, 0.5f, 0.25f, Back + 0.25f, 7, 16);
        Fill(g, "wood_pole_log_4", 8f, 4f, 2f, Back - 0.1f, 4, 2);
    }

    private static void StaveChurch(Transform g)
    {
        Fill(g, "stave_wall_2x2", 2f, 2f, 1f, Back + 0.35f, 14, 4);
        Fill(g, "stave_pole_4m", 4f, 4f, 1f, Back, 7, 2);
        Fill(g, "stave_beam_4m", 4f, 4f, 4f, Back, 7, 2);
    }

    private static void Darkwood(Transform g)
    {
        Fill(g, "woodwall", 2f, 2f, 1f, Back + 0.5f, 14, 4); // the carved panels have openings
        Fill(g, "darkwood_decowall", 1f, 2f, 0f, Back + 0.1f, 28, 4);
        Fill(g, "darkwood_pole4", 4f, 4f, 2f, Back - 0.1f, 7, 2);
        Fill(g, "darkwood_beam4x4", 4f, 3.75f, 0f, Back - 0.1f, 7, 3);
    }

    private static void StoneKeep(Transform g)
    {
        Fill(g, "stone_wall_4x2", 4f, 2f, 1f, Back + 0.5f, 7, 4);
        foreach (var x in new[] { -9f, -3f, 3f, 9f })
            Put(g, "piece_walltorch", x, 3f, Back, 180f);
    }

    private static void BlackMarble(Transform g)
    {
        Fill(g, "blackmarble_tile_wall_2x4", 2f, 4f, 0f, Back, 14, 2);
        Fill(g, "blackmarble_1x1", 6f, 1f, 0.5f, Back - 0.5f, 4, 8);
        foreach (var x in new[] { -6f, 0f, 6f })
            Put(g, "piece_dvergr_lantern_pole", x, 2f, Back - 0.8f);
    }

    private static void Grausten(Transform g)
    {
        Fill(g, "Piece_grausten_wall_4x2", 4f, 2f, 0f, Back + 0.2f, 7, 4);
        for (var row = 0; row < 8; row++)
            foreach (var x in new[] { -9f, -3f, 3f, 9f })
                Put(g, "Piece_grausten_pillarbeam_medium", x, row + 0.5f, Back - 0.3f, 0f, 1f, 0f, 90f);
    }

    private static void PineWood(Transform g)
    {
        // rows of trees standing just below the edge of the floor, so nothing shows that there is no ground
        for (var row = 0; row < 4; row++)
            for (var i = 0; i < 9; i++)
            {
                var wobble = Mathf.Sin(i * 7.3f + row * 3.1f);
                Put(g, (i + row) % 3 == 0 ? "Pinetree_01" : "FirTree", (i - 4) * 4.2f + row % 2 * 2f + wobble, -0.6f, Back + 5f + row * 3.5f + wobble, i * 67f + row * 40f, 1f + wobble * 0.15f);
            }

        for (var i = 0; i < 14; i++)
            Put(g, i % 3 == 0 ? "Rock_3" : "Bush01", (i - 6.5f) * 2f, 0f, Back + 3.6f + Mathf.Sin(i * 5f) * 0.4f, i * 83f);
        Fill(g, "wood_fence", 2f, 1f, 0f, Back + 2f, 14, 1);
    }

    private static void Cloth(Transform g, string carpet)
    {
        Fill(g, "woodwall", 2f, 2f, 1f, Back + 0.3f, 14, 4);
        // carpets have ragged edges: overlapped a little, every other one slightly in front
        for (var row = 0; row < 3; row++)
            for (var col = 0; col < 9; col++)
                Put(g, carpet, (col - 4) * 3.5f, 1.4f + row * 2.7f, Back - (col + row) % 2 * 0.02f, 0f, 1f, -90f);
    }

    public static Vector3 Point(Vector3 local) => _root != null ? _root.transform.TransformPoint(local) : local;

    public static void Build(Vector3 at, float yaw, int backdrop)
    {
        Remove();
        _root = new GameObject(RootName);
        _root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        var floor = Group("Floor");
        for (var x = -13f; x <= 13f; x += 2f)
            for (var z = -11f; z <= 9f; z += 2f)
                Put(floor, "wood_floor", x, 0f, z);
        floor.gameObject.SetActive(true);
        ShowBackdrop(backdrop);
        Physics.SyncTransforms(); // the floor must hold whoever is put on it this very frame
    }

    public static void ShowBackdrop(int index)
    {
        if (_root == null)
            return;
        if (_backdrop != null)
        {
            _backdrop.SetActive(false);
            UnityEngine.Object.Destroy(_backdrop);
        }

        var group = Group("Backdrop");
        _backdrop = group.gameObject;
        Backdrops[index].Build(group);
        _backdrop.SetActive(true);
    }

    public static void Remove()
    {
        if (_root != null)
        {
            _root.SetActive(false);
            UnityEngine.Object.Destroy(_root);
        }

        _root = _backdrop = null;
    }

    /// <summary>An inactive holder: parts put in it do not wake up until they are stripped and it is switched on.</summary>
    private static Transform Group(string name)
    {
        var go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(_root!.transform, false);
        return go.transform;
    }

    private static GameObject? Put(Transform group, string prefabName, float x, float y, float z, float yaw = 0f, float scale = 1f, float pitch = 0f, float roll = 0f)
    {
        var prefab = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefabName) : null;
        if (prefab == null)
        {
            if (Missing.Add(prefabName))
                TestLabPlugin.Log?.LogWarning($"Photo stage: this game has no '{prefabName}'; left out.");
            return null;
        }

        var go = UnityEngine.Object.Instantiate(prefab, group, false);
        go.name = prefabName;
        Strip(go);
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        go.transform.localScale = prefab.transform.localScale * scale;
        return go;
    }

    // ---- taking the game out of a copy ----

    private static void Strip(GameObject go)
    {
        // a torch burns: its flames are an object its own script would switch on
        var fire = go.GetComponent<Fireplace>();
        if (fire != null && fire.m_enabledObject != null)
            fire.m_enabledObject.SetActive(true);

        // a script another one requires can only go after it: a few passes settle the order
        for (var pass = 0; pass < 6; pass++)
        {
            var left = 0;
            foreach (var script in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (script == null || Keep(script))
                    continue;
                if (RequiredByOther(script))
                    left++;
                else
                    UnityEngine.Object.DestroyImmediate(script);
            }

            if (left == 0)
                break;
        }

        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            TakeSnowOff(r);
        foreach (var sound in go.GetComponentsInChildren<AudioSource>(true))
            sound.enabled = false;
        foreach (var body in go.GetComponentsInChildren<Rigidbody>(true))
            body.isKinematic = true;
    }

    private static readonly Dictionary<Material, Material> Snowless = new();

    /// <summary>The game whitens everything this high up: pieces carry a snow mesh, and the shaders add snow by height.</summary>
    private static void TakeSnowOff(Renderer r)
    {
        var materials = r.sharedMaterials;
        for (var i = 0; i < materials.Length; i++)
        {
            var m = materials[i];
            if (m == null)
                continue;
            if (m.shader.name == "Valheim/Snow Mesh")
            {
                r.gameObject.SetActive(false);
                return;
            }

            if (!m.HasProperty("_AddSnow"))
                continue;
            if (!Snowless.TryGetValue(m, out var bare) || bare == null)
            {
                bare = new Material(m);
                bare.SetFloat("_AddSnow", 0f);
                bare.SetInteger("_AddSnow", 0); // an integer in the piece shader, a float in the plant one
                Snowless[m] = bare;
            }

            materials[i] = bare;
        }

        r.sharedMaterials = materials;
    }

    private static bool Keep(MonoBehaviour script) => script.GetType().Name is "LightFlicker";

    private static bool RequiredByOther(MonoBehaviour script)
    {
        foreach (var other in script.GetComponents<MonoBehaviour>())
        {
            if (other == null || other == script)
                continue;
            foreach (var need in other.GetType().GetCustomAttributes<RequireComponent>(true))
                if (Is(need.m_Type0) || Is(need.m_Type1) || Is(need.m_Type2))
                    return true;
        }

        return false;

        bool Is(Type? t) => t != null && t.IsInstanceOfType(script);
    }
}
