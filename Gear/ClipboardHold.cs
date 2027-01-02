using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace DrakesTestLab.Gear;

/// <summary>
/// How the clipboard is held: the forearm comes up and the board sits in front of the chest, where you would read it, instead
/// of hanging from the fist. Sits on the clipboard's model, so it works for anyone holding one (you, Bjornita, a real second
/// player); each frame, after the game's animation, the right arm is bent to the board (two-bone reach). It lets go while
/// the player runs, swims, attacks, emotes or sits, so those animations stay as they are.
/// </summary>
internal sealed class ClipboardHold : MonoBehaviour
{
    /// <summary>Where the board is, seen from the player (metres; x right, y up, z forward), and how it is turned.</summary>
    internal sealed class Pose
    {
        public Vector3 Board = new(0.07f, 1.22f, 0.36f);
        public Vector3 Euler = new(-35f, 180f, 0f);
        /// <summary>Where on the board the fist closes (the board's own space: -x is the reader's right edge).</summary>
        public Vector3 Grip = new(-0.100f, -0.055f, 0f);
        /// <summary>
        /// How the board is turned in the fist (the hand joint's space: fingers +x, palm toward -y, thumb side +z). Here its top
        /// points to the thumb and its page to the wrist, so the fingers are behind it and the thumb on the page.
        /// </summary>
        public Vector3 InHand = Quaternion.LookRotation(Vector3.left, Vector3.forward).eulerAngles;
        /// <summary>The middle of the closed fist, from the joint.</summary>
        public Vector3 Fist = new(0.030f, -0.018f, 0f);
    }

    public static Pose Read = new();
    /// <summary>Photo mode: the page is shown to the camera instead of read.</summary>
    public static Pose Show = new()
    {
        Board = new Vector3(0.08f, 1.24f, 0.33f), Euler = new Vector3(-6f, 0f, 0f), Grip = new Vector3(0.100f, -0.055f, 0f),
        InHand = Quaternion.LookRotation(Vector3.right, Vector3.forward).eulerAngles
    };

    /// <summary>Your own clipboard: show the page (photo mode).</summary>
    public static bool ShowPage;
    public static bool Enabled = true;
    /// <summary>Held through emotes too (photos).</summary>
    public static bool Always;

    private Player? _player;
    private Transform? _upper, _fore, _hand, _joint;
    private float _weight;
    private Vector3 _pos0;
    private Quaternion _rot0;

    private void Start()
    {
        _pos0 = transform.localPosition;
        _rot0 = transform.localRotation;
        _player = GetComponentInParent<Player>();
        if (_player == null)
            return;
        var vis = _player.GetComponent<VisEquipment>();
        _joint = vis != null ? vis.m_rightHand : null;
        // the hand joint's own ancestors: hand, forearm, upper arm, whatever the rig calls them
        for (var t = _joint; t != null && t != _player.transform; t = t.parent)
        {
            if (t.name == "RightHand") _hand = t;
            else if (t.name == "RightForeArm") _fore = t;
            else if (t.name == "RightArm") _upper = t;
        }
    }

    private bool Calm(Player p) => Always || !(p.InAttack() || p.InEmote() || p.IsSwimming() || p.IsRunning() || p.IsAttached() || p.IsStaggering() || p.InDodge() || p.IsDead());

    private void LateUpdate()
    {
        if (_player == null || _upper == null || _fore == null || _hand == null || _joint == null)
            return;
        _weight = Mathf.MoveTowards(_weight, Enabled && Calm(_player) ? 1f : 0f, Time.deltaTime * 4f);
        var w = Mathf.SmoothStep(0f, 1f, _weight);
        var pose = ShowPage && _player == Player.m_localPlayer ? Show : Read;
        var inHand = Quaternion.Euler(pose.InHand);
        // the model turns in the fist between its plain grip and the held one
        transform.localRotation = Quaternion.Slerp(_rot0, inHand, w);
        transform.localPosition = Vector3.Lerp(_pos0, pose.Fist - inHand * pose.Grip, w);
        if (w <= 0f)
            return;

        var root = _player.transform;
        var boardRot = root.rotation * Quaternion.Euler(pose.Euler);
        var jointRot = boardRot * Quaternion.Inverse(inHand);
        var jointPos = root.TransformPoint(pose.Board) + boardRot * pose.Grip - jointRot * pose.Fist;
        // the hand bone that puts the joint there
        var handRot = jointRot * Quaternion.Inverse(Quaternion.Inverse(_hand.rotation) * _joint.rotation);
        var handPos = jointPos - handRot * (Quaternion.Inverse(_hand.rotation) * (_joint.position - _hand.position));

        var upper0 = _upper.localRotation;
        var fore0 = _fore.localRotation;
        var hand0 = _hand.localRotation;
        Reach(_upper, _fore, _hand, handPos, root.TransformDirection(new Vector3(0.45f, -1f, -0.35f)));
        _hand.rotation = handRot;
        if (w < 1f)
        {
            _upper.localRotation = Quaternion.Slerp(upper0, _upper.localRotation, w);
            _fore.localRotation = Quaternion.Slerp(fore0, _fore.localRotation, w);
            _hand.localRotation = Quaternion.Slerp(hand0, _hand.localRotation, w);
        }
    }

    /// <summary>Two-bone reach: bends the elbow toward <paramref name="pole"/> and puts the end bone at the target (or as near as the arm goes).</summary>
    private static void Reach(Transform upper, Transform fore, Transform end, Vector3 target, Vector3 pole)
    {
        var a = Vector3.Distance(upper.position, fore.position);
        var b = Vector3.Distance(fore.position, end.position);
        var to = target - upper.position;
        var c = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
        var dir = to.normalized;
        var cos = Mathf.Clamp((a * a + c * c - b * b) / (2f * a * c), -1f, 1f);
        var side = Vector3.ProjectOnPlane(pole, dir).normalized;
        var elbow = upper.position + dir * (a * cos) + side * (a * Mathf.Sqrt(1f - cos * cos));
        upper.rotation = Quaternion.FromToRotation(fore.position - upper.position, elbow - upper.position) * upper.rotation;
        fore.rotation = Quaternion.FromToRotation(end.position - fore.position, upper.position + dir * c - fore.position) * fore.rotation;
    }

    /// <summary>Your own clipboard's hold as numbers, for tuning: the arm's chain and the fingers around the joint.</summary>
    public static string Describe()
    {
        var p = Player.m_localPlayer;
        var hold = p != null ? p.GetComponentInChildren<ClipboardHold>() : null;
        if (hold == null || hold._joint == null)
            return "no clipboard in your hand";
        var sb = new StringBuilder($"weight {hold._weight:F2} joint {hold._joint.name}");
        foreach (var (name, t) in new[] { ("upper", hold._upper), ("fore", hold._fore), ("hand", hold._hand) })
            sb.Append(t != null ? $" | {name} at {p!.transform.InverseTransformPoint(t.position):F3}" : $" | {name} missing");
        if (hold._hand != null)
            foreach (var t in hold._hand.GetComponentsInChildren<Transform>())
                if (t != hold._hand && (t.name.StartsWith("RightHand", StringComparison.Ordinal)))
                    sb.Append($" | {t.name} {Quaternion.Inverse(hold._joint.rotation) * (t.position - hold._joint.position):F3}");
        if (hold._fore != null && hold._hand != null)
            sb.Append($" | forearm from joint {Quaternion.Inverse(hold._joint.rotation) * (hold._fore.position - hold._joint.position):F3}");
        return sb.ToString();
    }

    /// <summary>Changes a pose by words ("read" / "show", then name=x,y,z ...): the tuning hook.</summary>
    public static string Tune(string which, IDictionary<string, object?> a)
    {
        var pose = which.Equals("show", StringComparison.OrdinalIgnoreCase) ? Show : Read;
        Vector3 V(string key, Vector3 old)
        {
            if (!a.TryGetValue(key, out var raw) || raw is not List<object?> l || l.Count < 3)
                return old;
            float F(int i) => Convert.ToSingle(l[i], System.Globalization.CultureInfo.InvariantCulture);
            return new Vector3(F(0), F(1), F(2));
        }
        pose.Board = V("board", pose.Board);
        pose.Euler = V("euler", pose.Euler);
        pose.Grip = V("grip", pose.Grip);
        pose.InHand = V("inHand", pose.InHand);
        pose.Fist = V("fist", pose.Fist);
        return $"board {pose.Board:F3} euler {pose.Euler:F0} grip {pose.Grip:F3} inHand {pose.InHand:F0}";
    }
}
