using DrakesTestLab.Bootstrap;
using DrakesTestLab.Photo;
using DrakesTestLab.Util;
using UnityEngine;

namespace DrakesTestLab.UI.Toolbox;

/// <summary>Photo mode: on / off, backdrop, light, who stands in the picture, camera.</summary>
internal sealed class PhotoTab : ToolboxTab
{
    private string _error = "";

    public override string Title => "Photo";
    public override string Group => "Play";
    public override string Badge => PhotoMode.On ? "  (on)" : "";

    public override void Tick() => PhotoMode.Tick();

    public override void Draw()
    {
        var cfg = TestLabConfig.Instance;
        Ui.Header("Photo mode");
        if (!PhotoMode.On)
        {
            Ui.Hint("Takes you to a wooden stage high in the empty sky: clear weather, a fixed time of day, backdrops to choose from and no HUD. "
                    + "Leaving puts you, the time, the weather and the UI back, and nothing of the stage stays in the world.");
            if (Ui.PrimaryButton("Start photo mode"))
                _error = PhotoMode.Begin() ?? "";
            if (_error.Length > 0)
                GUILayout.Label($"<color={Ui.Html(Ui.Danger)}>{_error}</color>");
        }
        else
        {
            Ui.Row(
                ($"Hide the UI ({cfg.PhotoHideKey.Value})", () => PhotoMode.HideUi()),
                ($"Take a photo ({cfg.PhotoShotKey.Value})", PhotoMode.TakePhoto));
            Ui.Hint($"{cfg.PhotoHideKey.Value} or Esc brings the UI back. Photos never show the UI and are saved to {PhotoMode.PhotoFolder}");
            if (PhotoMode.LastMessage.Length > 0)
                Ui.State(PhotoMode.LastMessage, true);
            if (Ui.DangerButton("Leave photo mode"))
            {
                PhotoMode.End();
                return;
            }
        }

        Ui.Header("Backdrop");
        var names = PhotoStage.Backdrops.ConvertAll(b => b.Name);
        Ui.Grid(names, 3, n => PhotoMode.SetBackdrop(names.IndexOf(n)), names[PhotoMode.Backdrop]);

        Ui.Header("Light");
        var lights = System.Array.ConvertAll(PhotoMode.Lights, l => l.Name);
        Ui.Grid(lights, 5, n => PhotoMode.SetTime(PhotoMode.Lights[System.Array.IndexOf(lights, n)].Time), PhotoMode.LightName());
        var time = Ui.Slider("Time " + WorldTab.Clock(PhotoMode.TimeOfDay), PhotoMode.TimeOfDay, 0f, 1f, "0.000");
        if (!Mathf.Approximately(time, PhotoMode.TimeOfDay))
            PhotoMode.SetTime(time);

        if (!PhotoMode.On)
            return;

        Ui.Header("Camera and you");
        Ui.Row(
            (GameCamera.InFreeFly() ? "Back to the normal camera" : "Free camera", () => GameRefs.RunConsoleCommand("freefly")),
            ("Turn me to the camera", PhotoMode.FaceCamera),
            ("Back to the mark", PhotoMode.ToMark));
        Ui.Hint("Free camera: move with the walking keys, jump / crouch for up and down, mouse wheel for speed. Your character stays where it stands.");

        Ui.Header("In the picture");
        Ui.Hint("Bring a creature or NPC up from where you were: it stands still in front of the backdrop and goes back when you leave. "
                + "Anything you spawn or build on the stage (Spawn tab, armour stands) is removed when you leave.");
        if (PhotoMode.SubjectCount > 0 && GUILayout.Button($"Send back everyone brought up ({PhotoMode.SubjectCount})"))
            PhotoMode.SendBack();
        var nearby = PhotoMode.Nearby();
        if (nearby.Count == 0)
            GUILayout.Label("Nobody within 60 m of where you were.");
        for (var i = 0; i < nearby.Count && i < 12; i++)
        {
            var c = nearby[i];
            var name = c.GetHoverName();
            if (string.IsNullOrEmpty(name))
                name = Localization.instance.Localize(c.m_name);
            if (GUILayout.Button($"Bring {name}  ({c.name.Replace("(Clone)", "")})"))
            {
                PhotoMode.Bring(c);
                break;
            }
        }
    }
}
