using System;
using System.Globalization;
using System.Linq;
using DrakesTestLab.Automation;
using UnityEngine;

namespace DrakesTestLab.Photo;

/// <summary>
/// Photo mode in words, for scripts: the console command "testlab.photo ..." and the test hook "photo"
/// ({"do": "hook", "name": "photo", "args": {"command": "..."}}). A command that cannot do its job throws, so a test step fails.
/// </summary>
internal static class PhotoCommand
{
    public const string Usage = "on | off | backdrop <name or number> | light <name or 0..1> | sun <strength 0..1, 1 = the game's own> | bring <creature or NPC> | spawn <prefab> | clear | "
                                + "me <x> <z> / me away / me mark / me face / me hair <item or none> / me beard <item or none> / me clipboard read or show | camera <yaw> <distance> [height] [pitch] / camera off | "
                                + "ui hide / ui show / ui only <window> | shot <file> [size 1-4] | cutout <file> [pixels] | state";

    public static string Run(string[] words)
    {
        var what = words.Length > 0 ? words[0].ToLowerInvariant() : "";
        var rest = string.Join(" ", words.Skip(1));
        if (what == "on")
            return PhotoMode.Begin(TestRunner.Running) is { } why ? throw new InvalidOperationException(why) : "on";
        if (what is not ("off" or "state" or "backdrop" or "light" or "sun" or "bring" or "spawn" or "clear" or "me" or "camera" or "ui" or "shot" or "cutout"))
            return Usage;
        if (what == "off")
        {
            PhotoMode.End();
            return "off";
        }

        if (what == "state")
            return !PhotoMode.On ? "off" : PhotoMode.Busy ? "taking a photo" : $"on, {PhotoStage.Backdrops[PhotoMode.Backdrop].Name}, {PhotoMode.LightName()}, UI {(PhotoMode.UiHidden ? "hidden" : "shown")}";
        if (!PhotoMode.On)
            throw new InvalidOperationException("photo mode is off: 'on' first");

        switch (what)
        {
            case "backdrop":
            {
                var i = int.TryParse(rest, out var n) ? n - 1 : PhotoStage.Backdrops.FindIndex(b => Like(b.Name, rest));
                if (i < 0 || i >= PhotoStage.Backdrops.Count)
                    throw new InvalidOperationException($"no backdrop '{rest}' ({string.Join(", ", PhotoStage.Backdrops.Select(b => b.Name))})");
                PhotoMode.SetBackdrop(i);
                return PhotoStage.Backdrops[i].Name;
            }
            case "light":
            {
                if (!TryNumber(rest, out var time))
                {
                    // an exact name first: "Morning" is also part of "Late morning"
                    var i = Array.FindIndex(PhotoMode.Lights, l => l.Name.Equals(rest, StringComparison.OrdinalIgnoreCase));
                    if (i < 0)
                        throw new InvalidOperationException($"no light '{rest}' ({string.Join(", ", PhotoMode.Lights.Select(l => l.Name))}, or 0..1)");
                    time = PhotoMode.Lights[i].Time;
                }

                PhotoMode.SetTime(time);
                return PhotoMode.LightName();
            }
            case "sun":
                PhotoLight.Strength = Mathf.Clamp01(Number(words, 1, null));
                return $"sun {PhotoLight.Strength:0.##}";
            case "bring":
            {
                var c = rest.Length > 0 ? PhotoMode.FindLoaded(rest) : PhotoMode.Nearby().FirstOrDefault();
                if (c == null || !PhotoMode.Bring(c))
                    throw new InvalidOperationException($"nobody like '{rest}' is loaded near the place you left");
                return c.name.Replace("(Clone)", "");
            }
            case "spawn":
                return PhotoMode.Make(rest) ? rest : throw new InvalidOperationException($"no prefab '{rest}'");
            case "clear":
                PhotoMode.SendBack();
                return "cleared";
            case "me":
                if (rest == "away") PhotoMode.MoveMe(-12f, -10f);
                else if (rest == "mark") PhotoMode.ToMark();
                else if (rest == "face") PhotoMode.FaceCamera();
                else if (words.Length > 1 && words[1] is ("hair" or "beard"))
                {
                    if (words.Length != 3 || !PhotoMode.SetLook(words[1] == "beard", words[2]))
                        throw new InvalidOperationException($"no {words[1]} '{(words.Length > 2 ? words[2] : "")}'");
                }
                else if (words.Length == 3 && words[1] == "clipboard" && words[2] is "read" or "show")
                {
                    // for the picture it also stays up through an emote
                    Gear.ClipboardHold.ShowPage = words[2] == "show";
                    Gear.ClipboardHold.Always = true;
                }
                else PhotoMode.MoveMe(Number(words, 1, null), Number(words, 2, null));
                return rest;
            case "camera":
                if (rest == "off")
                    Util.OrbitCamera.Off();
                else if (!PhotoMode.Camera(Number(words, 1, null), Number(words, 2, null), Number(words, 3, 1.1f), Number(words, 4, 4f)))
                    throw new InvalidOperationException("no camera");
                return rest;
            case "ui":
                if (rest == "hide") PhotoMode.HideUi();
                else if (rest == "show") PhotoMode.ShowUi();
                else if (words.Length > 2 && words[1] == "only")
                {
                    var window = string.Join(" ", words.Skip(2));
                    PhotoMode.ShowUi();
                    if (!PhotoMode.HasWindow(window))
                        throw new InvalidOperationException($"no open window '{window}'");
                    PhotoMode.HideUi(window);
                }
                else throw new InvalidOperationException("ui hide | ui show | ui only <window>");
                return rest;
            case "cutout":
            {
                var pixels = words.Length > 2 && int.TryParse(words[words.Length - 1], out var px) ? px : 0;
                var file = pixels > 0 ? string.Join(" ", words.Skip(1).Take(words.Length - 2)) : rest;
                return file.Length > 0 ? PhotoMode.Cutout(file, pixels > 0 ? pixels : 1024) : throw new InvalidOperationException("cutout <file> [pixels]");
            }
            default: // shot
            {
                if (PhotoMode.Busy)
                    throw new InvalidOperationException("still taking the last photo: wait a moment");
                var size = 1;
                var last = words.Length > 2 ? words[words.Length - 1] : "";
                if (last.Length == 1 && int.TryParse(last, out size))
                    rest = string.Join(" ", words.Skip(1).Take(words.Length - 2));
                else
                    size = 1;
                return PhotoMode.TakePhoto(rest, size);
            }
        }
    }

    private static bool Like(string name, string text) => text.Length > 0 && name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;

    private static bool TryNumber(string text, out float value) => float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private static float Number(string[] words, int index, float? fallback) =>
        words.Length > index
            ? TryNumber(words[index], out var v) ? v : throw new InvalidOperationException($"'{words[index]}' is not a number")
            : fallback ?? throw new InvalidOperationException("a number is missing: " + Usage);
}
