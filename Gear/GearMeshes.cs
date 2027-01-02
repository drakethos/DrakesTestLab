using UnityEngine;

namespace DrakesTestLab.Gear;

/// <summary>
/// The lab gear models: a clipboard and the lab glasses, embedded as JSON meshes (no asset bundle). They are modelled by
/// Gear/Art/build_clipboard.py and build_glasses.py, and their UVs point into gear_atlas.png (painted by make_art.py).
/// </summary>
internal static class GearMeshes
{
    /// <summary>The clipboard (Gear/Art/clipboard.json) in its own space: x right, y up (clip at the top), z = the paper side.</summary>
    public static Mesh Clipboard() => JsonUtility.FromJson<PartJson>(GearArt.ReadText("clipboard.json")).Build("Drake_Clipboard");

    [System.Serializable]
    private sealed class PartJson
    {
        public float[] positions = System.Array.Empty<float>();
        public float[] normals = System.Array.Empty<float>();
        public float[] uvs = System.Array.Empty<float>();
        public int[] triangles = System.Array.Empty<int>();

        public Mesh Build(string name)
        {
            var n = positions.Length / 3;
            var v = new Vector3[n];
            var nn = new Vector3[n];
            var uv = new Vector2[n];
            var white = new Color[n]; // the game's shaders multiply by vertex colour
            for (var i = 0; i < n; i++)
            {
                v[i] = new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
                nn[i] = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
                uv[i] = new Vector2(uvs[i * 2], uvs[i * 2 + 1]);
                white[i] = Color.white;
            }
            var mesh = new Mesh { name = name, vertices = v, normals = nn, uv = uv, colors = white, triangles = triangles };
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }

    /// <summary>
    /// The lab glasses (Gear/Art/glasses.json, modelled by Gear/Art/build_glasses.py): frame with temples, hinges and nose pads,
    /// and the lenses with side shields as a second mesh for their own material. Origin between the eyes, x right, y up, z forward.
    /// </summary>
    public static (Mesh frame, Mesh lens) Glasses()
    {
        // Unity's JsonUtility leaves a nested object of a mod's own type empty without a word (the glasses had no model at all
        // until 2027-01-01), so each part is read on its own.
        var text = GearArt.ReadText("glasses.json");
        return (Part(text, "frame").Build("Drake_LabGlasses_Frame"), Part(text, "lens").Build("Drake_LabGlasses_Lens"));
    }

    private static PartJson Part(string text, string name)
    {
        var at = text.IndexOf("\"" + name + "\"", System.StringComparison.Ordinal);
        var from = at < 0 ? -1 : text.IndexOf('{', at);
        var to = from < 0 ? -1 : text.IndexOf('}', from); // a part holds only number lists
        var part = to < 0 ? null : JsonUtility.FromJson<PartJson>(text.Substring(from, to - from + 1));
        if (part == null || part.positions.Length == 0)
            throw new System.InvalidOperationException($"glasses.json has no usable part '{name}'");
        return part;
    }
}
