using System;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The «Показывать FPS» setting (FpsOverlay.tsx): a small counter in the top-left corner over everything,
/// updated twice a second; nothing runs while it is off. In Godot the whole screen is one renderer, so the
/// count is the engine's frame rate, labelled «2D» inside a played match and «интерфейс» elsewhere.
/// </summary>
internal partial class FpsOverlay : CanvasLayer
{
    private Label _label = null!;
    private double _elapsed; private long _frames0;
    internal bool Shown => _label.Visible;
    internal string Text => _label.Text;

    public override void _Ready()
    {
        Layer = 120; Name = "FpsOverlay"; ProcessMode = ProcessModeEnum.Always;
        _label = new Label { Name = "FpsText", Text = "— FPS", MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(8, 8) };
        var style = new StyleBoxFlat { BgColor = Color.FromHtml("#081521dc"), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 4, ContentMarginBottom = 4 };
        style.SetCornerRadiusAll(4);
        _label.AddThemeStyleboxOverride("normal", style);
        _label.AddThemeColorOverride("font_color", Color.FromHtml("#baf4cc"));
        _label.AddThemeFontSizeOverride("font_size", 12);
        var mono = new SystemFont { FontNames = new[] { "monospace", "Consolas", "DejaVu Sans Mono" } };
        _label.AddThemeFontOverride("font", mono);
        AddChild(_label);
        PreviewSettingsStore.SettingsChanged += Apply; Apply();
    }
    public override void _ExitTree() => PreviewSettingsStore.SettingsChanged -= Apply;
    private void Apply() => SetShown(PreviewSettingsStore.Open().Get("showFps") == "true");
    internal void SetShown(bool on)
    {
        _label.Visible = on; SetProcess(on);
        _elapsed = 0; _frames0 = Engine.GetFramesDrawn(); _label.Text = "— FPS";
    }
    public override void _Process(double delta)
    {
        _elapsed += delta; if (_elapsed < .5) return;
        long frames = Engine.GetFramesDrawn();
        bool match = GetTree().Root.FindChild("PeriodRink", true, false) != null || GetTree().Root.FindChild("InteractiveRink", true, false) != null;
        bool view3d = GetTree().Root.FindChild("Rink3DViewport", true, false) is Node v && v.GetParent() is CanvasItem c && c.IsVisibleInTree();
        _label.Text = $"{Math.Round((frames - _frames0) / _elapsed)} FPS · {(match ? (view3d ? "3D" : "2D") : "интерфейс")}";
        // in a played match: where the frame goes (PerfMeter), one item per line
        if (match && PerfMeter.Fresh) _label.Text += "\n" + PerfMeter.Line.Replace(" · ", "\n");
        _elapsed = 0; _frames0 = frames;
    }

    internal static void Smoke(FpsOverlay overlay)
    {
        bool was = overlay.Shown;
        overlay.SetShown(true); if (!overlay.Shown || !overlay.IsProcessing()) throw new Exception("FPS overlay did not show");
        overlay._elapsed = .6; overlay._frames0 = Engine.GetFramesDrawn() > 30 ? Engine.GetFramesDrawn() - 30 : 0; overlay._Process(0);
        if (!overlay.Text.Contains("FPS ·", StringComparison.Ordinal)) throw new Exception("FPS overlay text: " + overlay.Text);
        overlay.SetShown(false); if (overlay.Shown || overlay.IsProcessing()) throw new Exception("FPS overlay did not hide");
        overlay.SetShown(was);
        GD.Print("FPS overlay smoke passed");
    }
}
