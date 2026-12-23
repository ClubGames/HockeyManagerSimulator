using System;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The «Показывать FPS» setting: a compact pill showing the engine's frame rate without covering the scorebug or
/// player card. When «Подробный профилировщик» (showPerf) is also turned on, a compact translucent telemetry card
/// shows the per-frame PerfMeter breakdown below the top-left HUD.
/// </summary>
internal partial class FpsOverlay : CanvasLayer
{
    private Label _label = null!;
    private Label _perf = null!;
    private double _elapsed; private long _frames0;
    private bool _showPerf;
    internal bool Shown => _label.Visible;
    internal string Text => _label.Text;

    public override void _Ready()
    {
        Layer = 120; Name = "FpsOverlay"; ProcessMode = ProcessModeEnum.Always;
        var mono = new SystemFont { FontNames = new[] { "monospace", "Consolas", "DejaVu Sans Mono" } };

        _label = new Label { Name = "FpsText", Text = "— FPS", MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(8, 8) };
        var pill = UiTheme.Flat(new Color(.02f, .05f, .10f, .80f), 99, 10, 3, new Color(1, 1, 1, .14f), 1);
        pill.ShadowColor = new Color(0, 0, 0, .35f); pill.ShadowSize = 6;
        _label.AddThemeStyleboxOverride("normal", pill);
        _label.AddThemeColorOverride("font_color", Color.FromHtml("#6ef5a9"));
        _label.AddThemeFontSizeOverride("font_size", 11);
        if (UiTheme.Bold != null) _label.AddThemeFontOverride("font", UiTheme.Bold);
        AddChild(_label);

        _perf = new Label { Name = "PerfDetails", Text = "", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, Position = new Vector2(8, 92) };
        var card = UiTheme.Flat(new Color(.02f, .05f, .10f, .78f), 8, 8, 5, new Color(1, 1, 1, .10f), 1);
        _perf.AddThemeStyleboxOverride("normal", card);
        _perf.AddThemeColorOverride("font_color", Color.FromHtml("#c7e9da"));
        _perf.AddThemeFontSizeOverride("font_size", 9);
        _perf.AddThemeFontOverride("font", mono);
        AddChild(_perf);

        PreviewSettingsStore.SettingsChanged += Apply; Apply();
    }
    public override void _ExitTree() => PreviewSettingsStore.SettingsChanged -= Apply;
    private void Apply()
    {
        var s = PreviewSettingsStore.Open();
        _showPerf = s.Get("showPerf") == "true";
        SetShown(s.Get("showFps") == "true");
    }
    internal void SetShown(bool on)
    {
        _label.Visible = on; _perf.Visible = on && _showPerf; SetProcess(on);
        _elapsed = 0; _frames0 = Engine.GetFramesDrawn(); _label.Text = "— FPS"; _perf.Text = "";
    }
    public override void _Process(double delta)
    {
        _elapsed += delta; if (_elapsed < .5) return;
        long frames = Engine.GetFramesDrawn();
        bool match = GetTree().Root.FindChild("PeriodRink", true, false) != null || GetTree().Root.FindChild("InteractiveRink", true, false) != null;
        bool view3d = GetTree().Root.FindChild("Rink3DViewport", true, false) is Node v && v.GetParent() is CanvasItem c && c.IsVisibleInTree();
        double fps = Math.Round((frames - _frames0) / _elapsed);
        _label.Text = $"{fps:0} FPS · {(match ? (view3d ? "3D" : "2D") : "интерфейс")}";
        // colour-code frame rate subtly: green ≥55, gold ≥40, coral <40
        _label.AddThemeColorOverride("font_color", fps >= 55 ? Color.FromHtml("#6ef5a9") : fps >= 40 ? UiTheme.Gold : UiTheme.Accent);
        // Keep the compact FPS badge clear of the scorebug & player card in a match (bottom-center).
        var vp = GetViewport()?.GetVisibleRect().Size ?? Vector2.Zero;
        if (match && vp.X > 200 && vp.Y > 120)
        {
            var sz = _label.GetCombinedMinimumSize();
            _label.Position = new Vector2(Mathf.Round((vp.X - sz.X) * .5f), vp.Y - sz.Y - 8);
        }
        else _label.Position = new Vector2(8, 8);

        if (match && _showPerf && PerfMeter.Fresh)
        {
            _perf.Visible = true;
            _perf.Position = new Vector2(8, 114);
            _perf.Text = FormatPerf(PerfMeter.Line);
        }
        else _perf.Visible = false;
        _elapsed = 0; _frames0 = frames;
    }

    private static string FormatPerf(string line)
    {
        // Compact two-column packing so telemetry uses half the vertical height of a single long stack.
        var parts = line.Split(" · ", StringSplitOptions.RemoveEmptyEntries);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < parts.Length; i++)
        {
            sb.Append(parts[i]);
            if (i + 1 < parts.Length) sb.Append(i % 2 == 0 ? "  │  " : "\n");
        }
        return sb.ToString();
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
