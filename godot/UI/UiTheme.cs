using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The app-wide look: one Theme set on the root menu, inherited by every screen, dialog and popup under it.
/// Sharp athletic NHL 27 broadcast aesthetic: deep matte obsidian-carbon surfaces, crisp 1 px hairline dividers,
/// low radii (3-4 px) with strong cyan/crimson accent edges, Inter for body copy (Oswald for display headings),
/// thin scrollbars, and zero bloated drop-shadow clouds.
/// </summary>
internal static class UiTheme
{
    // NHL 27 frosted broadcast palette: deep slate-ice navy + electric sky-cyan + championship crimson
    internal static readonly Color Bg = Color.FromHtml("#060e18"), Surface = Color.FromHtml("#0d1a2c"), Surface2 = Color.FromHtml("#132338"),
        Raised = Color.FromHtml("#1b314e"), Line = Color.FromHtml("#263f5f"), Text = Color.FromHtml("#f4f7fc"), Muted = Color.FromHtml("#8da3be"),
        Primary = Color.FromHtml("#38c8ff"), OnPrimary = Color.FromHtml("#041422"), Accent = Color.FromHtml("#ef233c"), Gold = Color.FromHtml("#f5c142"),
        Good = Color.FromHtml("#26cf8d");
    internal const int Radius = 7, RadiusSmall = 5;

    private static Font? _regular, _semibold, _bold;
    /// <summary>Inter 4.1 (full character set: latin, cyrillic, arrows, shapes) at 400 / 600 / 800.</summary>
    internal static Font? Regular => _regular ??= Load("Regular");
    internal static Font? Semibold => _semibold ??= Load("SemiBold");
    internal static Font? Bold => _bold ??= Load("ExtraBold");
    private static Font? Load(string weight) => GD.Load<Font>($"res://assets/ui/fonts/Inter-{weight}.woff2");

    internal static StyleBoxFlat Flat(Color fill, int radius = Radius, int padX = 12, int padY = 8, Color? border = null, int borderWidth = 0)
    {
        var s = new StyleBoxFlat { BgColor = fill, ContentMarginLeft = padX, ContentMarginRight = padX, ContentMarginTop = padY, ContentMarginBottom = padY, AntiAliasing = true };
        s.SetCornerRadiusAll(radius);
        if (border is Color b) { s.BorderColor = b; s.SetBorderWidthAll(borderWidth); }
        return s;
    }

    private static Theme? _theme;
    internal static Theme Build()
    {
        if (_theme != null) return _theme;
        var t = new Theme();
        if (Regular != null) t.DefaultFont = Regular;
        t.DefaultFontSize = 14;

        // labels
        t.SetColor("font_color", "Label", Text);
        t.SetColor("font_shadow_color", "Label", new Color(0, 0, 0, 0));
        t.SetConstant("line_spacing", "Label", 2);
        t.SetColor("default_color", "RichTextLabel", Text);
        if (Bold != null) t.SetFont("bold_font", "RichTextLabel", Bold);

        // buttons: sharp athletic geometry, crisp 1 px edge, consistent margins across states (no layout shift)
        foreach (string type in new[] { "Button", "OptionButton", "MenuButton", "CheckBox", "CheckButton" })
        {
            var norm = Flat(Surface2, Radius, 12, 7, new Color(1, 1, 1, .085f), 1);
            t.SetStylebox("normal", type, norm);
            var hov = Flat(Raised, Radius, 12, 7, new Color(Primary, .65f), 1);
            t.SetStylebox("hover", type, hov);
            t.SetStylebox("pressed", type, Flat(new Color(Primary, .22f), Radius, 12, 7, Primary, 1));
            t.SetStylebox("hover_pressed", type, Flat(new Color(Primary, .28f), Radius, 12, 7, Primary, 1));
            t.SetStylebox("disabled", type, Flat(new Color(Surface, .65f), Radius, 12, 7, new Color(1, 1, 1, .04f), 1));
            var focus = Flat(new Color(0, 0, 0, 0), Radius + 1, 12, 7, Primary, 2); focus.SetExpandMarginAll(1); t.SetStylebox("focus", type, focus);
            t.SetColor("font_color", type, Text); t.SetColor("font_hover_color", type, Colors.White); t.SetColor("font_pressed_color", type, Primary);
            t.SetColor("font_hover_pressed_color", type, Primary); t.SetColor("font_focus_color", type, Text); t.SetColor("font_disabled_color", type, new Color(Muted, .45f));
            if (Semibold != null) t.SetFont("font", type, Semibold);
            t.SetFontSize("font_size", type, 13);
        }
        t.SetConstant("h_separation", "Button", 8);
        t.SetConstant("icon_max_width", "Button", 20);

        // text fields: crisp dark inset with sharp cyan focus border
        foreach (string type in new[] { "LineEdit", "TextEdit", "SpinBox" })
        {
            t.SetStylebox("normal", type, Flat(Bg, RadiusSmall, 10, 7, Line, 1));
            t.SetStylebox("focus", type, Flat(Bg, RadiusSmall, 10, 7, Primary, 1));
            t.SetStylebox("read_only", type, Flat(Surface, RadiusSmall, 10, 7, Line, 1));
            t.SetColor("font_color", type, Text); t.SetColor("font_placeholder_color", type, new Color(Muted, .65f)); t.SetColor("caret_color", type, Primary);
            t.SetColor("selection_color", type, new Color(Primary, .35f));
        }

        // panels, popups, dialogs, tooltips: flat architectural slate with crisp 1 px edge
        var panel = Flat(Surface, Radius, 14, 12, new Color(1, 1, 1, .08f), 1);
        t.SetStylebox("panel", "PanelContainer", panel);
        t.SetStylebox("panel", "Panel", Flat(Surface, Radius, 0, 0));
        var popup = Flat(Surface2, Radius, 4, 4, new Color(1, 1, 1, .14f), 1); popup.ShadowColor = new Color(0, 0, 0, .6f); popup.ShadowSize = 12; popup.ShadowOffset = new Vector2(0, 4);
        t.SetStylebox("panel", "PopupMenu", popup);
        t.SetStylebox("hover", "PopupMenu", Flat(new Color(Primary, .22f), RadiusSmall, 10, 6));
        t.SetColor("font_color", "PopupMenu", Text); t.SetColor("font_hover_color", "PopupMenu", Colors.White); t.SetColor("font_disabled_color", "PopupMenu", new Color(Muted, .5f));
        t.SetConstant("v_separation", "PopupMenu", 8); t.SetFontSize("font_size", "PopupMenu", 14);
        t.SetStylebox("panel", "PopupPanel", popup);
        var tip = Flat(Raised, RadiusSmall, 10, 6, new Color(1, 1, 1, .12f), 1); t.SetStylebox("panel", "TooltipPanel", tip); t.SetColor("font_color", "TooltipLabel", Text);
        // embedded dialogs: sharp broadcast card with colored top accent strip
        var win = Flat(Surface, Radius, 16, 14, Line, 1); win.ShadowColor = new Color(0, 0, 0, .62f); win.ShadowSize = 18; win.ExpandMarginTop = 32; win.BorderWidthTop = 32; win.BorderColor = Surface2;
        t.SetStylebox("embedded_border", "Window", win);
        var winFocus = (StyleBoxFlat)win.Duplicate(); t.SetStylebox("embedded_unfocused_border", "Window", winFocus);
        t.SetColor("title_color", "Window", Text); if (Semibold != null) t.SetFont("title_font", "Window", Semibold); t.SetFontSize("title_font_size", "Window", 14);
        t.SetConstant("title_height", "Window", 32);
        t.SetStylebox("panel", "AcceptDialog", Flat(Surface, Radius, 12, 10));
        t.SetConstant("buttons_separation", "AcceptDialog", 8);

        // scrolling: razor-thin sharp bars
        foreach (string type in new[] { "VScrollBar", "HScrollBar" })
        {
            bool v = type == "VScrollBar";
            var track = new StyleBoxFlat { BgColor = new Color(1, 1, 1, .025f) }; track.SetCornerRadiusAll(2);
            if (v) { track.ContentMarginLeft = track.ContentMarginRight = 3; } else { track.ContentMarginTop = track.ContentMarginBottom = 3; }
            t.SetStylebox("scroll", type, track); t.SetStylebox("scroll_focus", type, track);
            StyleBoxFlat Grab(Color c) { var g = new StyleBoxFlat { BgColor = c }; g.SetCornerRadiusAll(2); if (v) g.ContentMarginLeft = g.ContentMarginRight = 3; else g.ContentMarginTop = g.ContentMarginBottom = 3; return g; }
            t.SetStylebox("grabber", type, Grab(new Color(Muted, .38f))); t.SetStylebox("grabber_highlight", type, Grab(new Color(Muted, .65f))); t.SetStylebox("grabber_pressed", type, Grab(Primary));
        }
        t.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());

        // NHL underline tabs: sharp 3 px bottom cyan bar on active tab, zero pill bloat
        var tabOn = Flat(new Color(Primary, .10f), 0, 14, 8, Primary, 0); tabOn.BorderWidthBottom = 3;
        t.SetStylebox("tab_selected", "TabBar", tabOn);
        t.SetStylebox("tab_unselected", "TabBar", Flat(new Color(0, 0, 0, 0), 0, 14, 8));
        t.SetStylebox("tab_hovered", "TabBar", Flat(new Color(1, 1, 1, .04f), 0, 14, 8));
        t.SetColor("font_selected_color", "TabBar", Colors.White); t.SetColor("font_unselected_color", "TabBar", Muted); t.SetColor("font_hovered_color", "TabBar", Text);
        foreach (string k in new[] { "tab_selected", "tab_unselected", "tab_hovered" }) t.SetStylebox(k, "TabContainer", t.GetStylebox(k, "TabBar"));
        t.SetStylebox("panel", "TabContainer", Flat(Surface, Radius, 12, 12, new Color(1, 1, 1, .07f), 1));
        t.SetColor("font_selected_color", "TabContainer", Colors.White); t.SetColor("font_unselected_color", "TabContainer", Muted);

        // sliders, progress, separators, lists: sharp athletic bars
        var slider = Flat(Surface2, 2, 0, 3); t.SetStylebox("slider", "HSlider", slider);
        t.SetStylebox("grabber_area", "HSlider", Flat(Primary, 2, 0, 3)); t.SetStylebox("grabber_area_highlight", "HSlider", Flat(Primary.Lightened(.12f), 2, 0, 3));
        t.SetStylebox("background", "ProgressBar", Flat(Surface2, 2, 0, 0)); t.SetStylebox("fill", "ProgressBar", Flat(Primary, 2, 0, 0));
        t.SetColor("font_color", "ProgressBar", Text);
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(1, 1, 1, .07f), Thickness = 1 });
        t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = new Color(1, 1, 1, .07f), Thickness = 1, Vertical = true });
        t.SetStylebox("panel", "ItemList", Flat(Surface, Radius, 4, 4, new Color(1, 1, 1, .07f), 1));
        t.SetStylebox("selected", "ItemList", Flat(new Color(Primary, .2f), RadiusSmall, 6, 4)); t.SetStylebox("selected_focus", "ItemList", Flat(new Color(Primary, .28f), RadiusSmall, 6, 4));
        t.SetStylebox("hovered", "ItemList", Flat(Surface2, RadiusSmall, 6, 4));
        t.SetColor("font_color", "ItemList", Text); t.SetColor("font_selected_color", "ItemList", Colors.White);
        t.SetConstant("v_separation", "ItemList", 6);
        return _theme = t;
    }
}
