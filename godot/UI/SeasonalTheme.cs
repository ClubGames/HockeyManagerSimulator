using System;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Seasonal New Year event rules (Dec 25 through Jan 10 inclusive) and shared theme / venue selection.
/// Outside this window all seasonal features automatically turn off.
/// </summary>
internal static class SeasonalTheme
{
    internal readonly record struct ActiveLook(bool Light, bool NewYear);

    /// <summary>Returns true strictly from Dec 25 through Jan 10 inclusive (local date).</summary>
    internal static bool IsNewYearWindow(DateTime? now = null)
    {
        var d = now ?? DateTime.Now;
        return (d.Month == 12 && d.Day >= 25) || (d.Month == 1 && d.Day <= 10);
    }

    /// <summary>
    /// Resolves the active UI theme polarity and seasonal styling from settings + calendar window.
    /// During Dec 25–Jan 10, default ("auto") is the light New Year theme.
    /// </summary>
    internal static ActiveLook Resolve(PreviewSettingsStore? settings = null, DateTime? now = null)
    {
        bool window = IsNewYearWindow(now);
        string choice = (settings ?? PreviewSettingsStore.Open()).Get("uiTheme");
        if (!window)
        {
            return choice switch
            {
                "light" => new(true, false),
                "newyear_light" => new(true, false),
                _ => new(false, false),
            };
        }
        return choice switch
        {
            "dark" => new(false, false),
            "light" => new(true, false),
            "newyear_dark" => new(false, true),
            "newyear_light" => new(true, true),
            _ => new(true, true), // "auto" default during Dec 25–Jan 10: светлый новогодний стиль
        };
    }

    internal static bool IsNewYearStyle(PreviewSettingsStore? settings = null, DateTime? now = null) => Resolve(settings, now).NewYear;
    internal static bool IsLight(PreviewSettingsStore? settings = null, DateTime? now = null) => Resolve(settings, now).Light;

    /// <summary>True only when the user picked the outdoor Winter Classic rink AND today is Dec 25–Jan 10.</summary>
    internal static bool IsOutdoorSelected(PreviewSettingsStore? settings = null, DateTime? now = null)
    {
        if (!IsNewYearWindow(now)) return false;
        return (settings ?? PreviewSettingsStore.Open()).Get("arenaVenue") == "outdoor";
    }

    /// <summary>True when seasonal New Year menu music should play.</summary>
    internal static bool UseNewYearMusic(PreviewSettingsStore? settings = null, DateTime? now = null)
    {
        if (!IsNewYearWindow(now)) return false;
        var s = settings ?? PreviewSettingsStore.Open();
        return s.Get("newYearMusic") == "true";
    }

    internal static string MenuBackgroundPath(PreviewSettingsStore? settings = null, DateTime? now = null)
        => IsNewYearStyle(settings, now) && ResourceLoader.Exists("res://assets/seasonal/menu_winter_bg.jpg")
            ? "res://assets/seasonal/menu_winter_bg.jpg"
            : "res://assets/reference/arena.jpg";

    internal static string MenuIconPath(PreviewSettingsStore? settings = null, DateTime? now = null)
        => IsNewYearStyle(settings, now) && ResourceLoader.Exists("res://assets/seasonal/icon_newyear.png")
            ? "res://assets/seasonal/icon_newyear.png"
            : "res://assets/reference/icon-game.png";

    /// <summary>
    /// Adds a compact pre-game venue selector ("Закрытая арена" / "❄ Открытый лёд").
    /// Only added when inside the Dec 25–Jan 10 seasonal window; returns null outside it.
    /// </summary>
    internal static Control? AddVenuePicker(Control parent, string name = "VenuePicker")
    {
        if (!IsNewYearWindow()) return null;
        var store = PreviewSettingsStore.Open();
        var row = new HBoxContainer { Name = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 6);
        var lbl = new Label { Text = "Площадка:", VerticalAlignment = VerticalAlignment.Center };
        lbl.AddThemeFontSizeOverride("font_size", 12);
        lbl.AddThemeColorOverride("font_color", UiTheme.Muted);
        if (UiTheme.Semibold != null) lbl.AddThemeFontOverride("font", UiTheme.Semibold);
        row.AddChild(lbl);

        var indoor = PreviewUi.Button("Закрытая арена");
        var outdoor = PreviewUi.Button("Открытый лёд");
        indoor.Name = name + "_Indoor";
        outdoor.Name = name + "_Outdoor";
        indoor.CustomMinimumSize = new Vector2(0, 34);
        outdoor.CustomMinimumSize = new Vector2(0, 34);
        indoor.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        outdoor.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        void Refresh()
        {
            bool isOut = store.Get("arenaVenue") == "outdoor";
            PreviewUi.StyleButtonSelected(indoor, !isOut);
            PreviewUi.StyleButtonSelected(outdoor, isOut);
        }
        indoor.Pressed += () => { store.Set("arenaVenue", "indoor"); Refresh(); };
        outdoor.Pressed += () => { store.Set("arenaVenue", "outdoor"); Refresh(); };
        Refresh();
        row.AddChild(indoor);
        row.AddChild(outdoor);
        parent.AddChild(row);
        return row;
    }

    /// <summary>Applies the seasonal window icon on desktop when inside the New Year window.</summary>
    internal static void ApplyWindowIcon(PreviewSettingsStore? settings = null)
    {
        if (OS.HasFeature("mobile") || DisplayServer.GetName() == "headless") return;
        string path = IsNewYearStyle(settings) ? "res://assets/seasonal/icon_newyear.png" : "res://assets/app/icon.png";
        if (!ResourceLoader.Exists(path)) return;
        var tex = GD.Load<Texture2D>(path);
        var img = tex?.GetImage();
        if (img != null) DisplayServer.WindowSetIcon(img);
    }
}
