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
    // Active palette: dynamically switched by Apply(tree, settings) between Dark, Light, NewYearDark, and NewYearLight.
    internal static Color Bg { get; private set; } = Color.FromHtml("#060e18");
    internal static Color Surface { get; private set; } = Color.FromHtml("#0d1a2c");
    internal static Color Surface2 { get; private set; } = Color.FromHtml("#132338");
    internal static Color Raised { get; private set; } = Color.FromHtml("#1b314e");
    internal static Color Line { get; private set; } = Color.FromHtml("#263f5f");
    internal static Color Text { get; private set; } = Color.FromHtml("#f4f7fc");
    internal static Color Muted { get; private set; } = Color.FromHtml("#8da3be");
    internal static Color Primary { get; private set; } = Color.FromHtml("#38c8ff");
    internal static Color OnPrimary { get; private set; } = Color.FromHtml("#041422");
    internal static Color Accent { get; private set; } = Color.FromHtml("#ef233c");
    internal static Color Gold { get; private set; } = Color.FromHtml("#f5c142");
    internal static Color Good { get; private set; } = Color.FromHtml("#26cf8d");
    internal static Color Soft { get; private set; } = Color.FromHtml("#9eb2cc");
    internal static bool IsLight { get; private set; }
    internal static bool IsNewYear { get; private set; }
    internal const int Radius = 7, RadiusSmall = 5;

    private static void LoadPalette(PreviewSettingsStore? settings)
    {
        var look = SeasonalTheme.Resolve(settings);
        IsLight = look.Light;
        IsNewYear = look.NewYear;
        if (look.NewYear && look.Light)
        {
            // Default during Dec 25–Jan 10: светлая новогодняя тема (snow-white, frosty navy, spruce & cranberry)
            Bg = Color.FromHtml("#edf4fa"); Surface = Color.FromHtml("#ffffff"); Surface2 = Color.FromHtml("#e3eef7");
            Raised = Color.FromHtml("#d4e4f2"); Line = Color.FromHtml("#b7cce0"); Text = Color.FromHtml("#0d2238");
            Muted = Color.FromHtml("#4b647d"); Primary = Color.FromHtml("#106ab0"); OnPrimary = Colors.White;
            Accent = Color.FromHtml("#c81e32"); Gold = Color.FromHtml("#b98410"); Good = Color.FromHtml("#0e7a4f");
            Soft = Color.FromHtml("#355574");
        }
        else if (look.NewYear && !look.Light)
        {
            // Тёмная новогодняя тема (midnight pine-navy, warm gold & cranberry)
            Bg = Color.FromHtml("#06131c"); Surface = Color.FromHtml("#0c202c"); Surface2 = Color.FromHtml("#132d3d");
            Raised = Color.FromHtml("#1c3f52"); Line = Color.FromHtml("#29536a"); Text = Color.FromHtml("#f3f8fc");
            Muted = Color.FromHtml("#92b0c4"); Primary = Color.FromHtml("#f2c44d"); OnPrimary = Color.FromHtml("#071824");
            Accent = Color.FromHtml("#e63547"); Gold = Color.FromHtml("#f5cb5c"); Good = Color.FromHtml("#28c882");
            Soft = Color.FromHtml("#a9c6d8");
        }
        else if (look.Light)
        {
            // Светлая обычная тема (crisp daylight broadcast)
            Bg = Color.FromHtml("#eef2f7"); Surface = Color.FromHtml("#ffffff"); Surface2 = Color.FromHtml("#e3e9f2");
            Raised = Color.FromHtml("#d5dfec"); Line = Color.FromHtml("#bac8da"); Text = Color.FromHtml("#0f1c2e");
            Muted = Color.FromHtml("#4e627a"); Primary = Color.FromHtml("#0073c4"); OnPrimary = Colors.White;
            Accent = Color.FromHtml("#d62038"); Gold = Color.FromHtml("#b47d10"); Good = Color.FromHtml("#118554");
            Soft = Color.FromHtml("#3f5975");
        }
        else
        {
            // Тёмная (нынешняя тема NHL 27)
            Bg = Color.FromHtml("#060e18"); Surface = Color.FromHtml("#0d1a2c"); Surface2 = Color.FromHtml("#132338");
            Raised = Color.FromHtml("#1b314e"); Line = Color.FromHtml("#263f5f"); Text = Color.FromHtml("#f4f7fc");
            Muted = Color.FromHtml("#8da3be"); Primary = Color.FromHtml("#38c8ff"); OnPrimary = Color.FromHtml("#041422");
            Accent = Color.FromHtml("#ef233c"); Gold = Color.FromHtml("#f5c142"); Good = Color.FromHtml("#26cf8d");
            Soft = Color.FromHtml("#9eb2cc");
        }
    }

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
    internal static Theme Build(PreviewSettingsStore? settings = null, bool rebuild = false)
    {
        if (_theme != null && !rebuild) return _theme;
        LoadPalette(settings);
        var edge = IsLight ? new Color(0, 0.08f, 0.16f, .14f) : new Color(1, 1, 1, .085f);
        var edgeSoft = IsLight ? new Color(0, 0.08f, 0.16f, .09f) : new Color(1, 1, 1, .05f);
        var hoverText = IsLight ? Text : Colors.White;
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
            var norm = Flat(Surface2, Radius, 12, 7, edge, 1);
            t.SetStylebox("normal", type, norm);
            var hov = Flat(Raised, Radius, 12, 7, new Color(Primary, .65f), 1);
            t.SetStylebox("hover", type, hov);
            t.SetStylebox("pressed", type, Flat(new Color(Primary, IsLight ? .18f : .22f), Radius, 12, 7, Primary, 1));
            t.SetStylebox("hover_pressed", type, Flat(new Color(Primary, IsLight ? .24f : .28f), Radius, 12, 7, Primary, 1));
            t.SetStylebox("disabled", type, Flat(new Color(Surface, .65f), Radius, 12, 7, edgeSoft, 1));
            var focus = Flat(new Color(0, 0, 0, 0), Radius + 1, 12, 7, Primary, 2); focus.SetExpandMarginAll(1); t.SetStylebox("focus", type, focus);
            t.SetColor("font_color", type, Text); t.SetColor("font_hover_color", type, hoverText); t.SetColor("font_pressed_color", type, Primary);
            t.SetColor("font_hover_pressed_color", type, Primary); t.SetColor("font_focus_color", type, Text); t.SetColor("font_disabled_color", type, new Color(Muted, .52f));
            if (Semibold != null) t.SetFont("font", type, Semibold);
            t.SetFontSize("font_size", type, 13);
        }
        t.SetConstant("h_separation", "Button", 8);
        t.SetConstant("icon_max_width", "Button", 20);

        // text fields: crisp inset with sharp focus border
        foreach (string type in new[] { "LineEdit", "TextEdit", "SpinBox" })
        {
            t.SetStylebox("normal", type, Flat(IsLight ? Surface : Bg, RadiusSmall, 10, 7, Line, 1));
            t.SetStylebox("focus", type, Flat(IsLight ? Surface : Bg, RadiusSmall, 10, 7, Primary, 1));
            t.SetStylebox("read_only", type, Flat(Surface2, RadiusSmall, 10, 7, Line, 1));
            t.SetColor("font_color", type, Text); t.SetColor("font_placeholder_color", type, new Color(Muted, .7f)); t.SetColor("caret_color", type, Primary);
            t.SetColor("selection_color", type, new Color(Primary, .30f));
        }

        // panels, popups, dialogs, tooltips: flat architectural slate/snow with crisp 1 px edge
        var panel = Flat(Surface, Radius, 14, 12, edge, 1);
        t.SetStylebox("panel", "PanelContainer", panel);
        t.SetStylebox("panel", "Panel", Flat(Surface, Radius, 0, 0));
        var popup = Flat(IsLight ? Surface : Surface2, Radius, 4, 4, edge, 1); popup.ShadowColor = new Color(0, 0, 0, IsLight ? .2f : .6f); popup.ShadowSize = 12; popup.ShadowOffset = new Vector2(0, 4);
        t.SetStylebox("panel", "PopupMenu", popup);
        t.SetStylebox("hover", "PopupMenu", Flat(new Color(Primary, IsLight ? .14f : .22f), RadiusSmall, 10, 6));
        t.SetColor("font_color", "PopupMenu", Text); t.SetColor("font_hover_color", "PopupMenu", hoverText); t.SetColor("font_disabled_color", "PopupMenu", new Color(Muted, .5f));
        t.SetConstant("v_separation", "PopupMenu", 8); t.SetFontSize("font_size", "PopupMenu", 14);
        t.SetStylebox("panel", "PopupPanel", popup);
        var tip = Flat(Raised, RadiusSmall, 10, 6, edge, 1); t.SetStylebox("panel", "TooltipPanel", tip); t.SetColor("font_color", "TooltipLabel", Text);
        // embedded dialogs: sharp broadcast card with colored top accent strip
        var win = Flat(Surface, Radius, 16, 14, Line, 1); win.ShadowColor = new Color(0, 0, 0, IsLight ? .22f : .62f); win.ShadowSize = 18; win.ExpandMarginTop = 32; win.BorderWidthTop = 32; win.BorderColor = Surface2;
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
            var track = new StyleBoxFlat { BgColor = IsLight ? new Color(0, 0.08f, 0.16f, .06f) : new Color(1, 1, 1, .025f) }; track.SetCornerRadiusAll(2);
            if (v) { track.ContentMarginLeft = track.ContentMarginRight = 3; } else { track.ContentMarginTop = track.ContentMarginBottom = 3; }
            t.SetStylebox("scroll", type, track); t.SetStylebox("scroll_focus", type, track);
            StyleBoxFlat Grab(Color c) { var g = new StyleBoxFlat { BgColor = c }; g.SetCornerRadiusAll(2); if (v) g.ContentMarginLeft = g.ContentMarginRight = 3; else g.ContentMarginTop = g.ContentMarginBottom = 3; return g; }
            t.SetStylebox("grabber", type, Grab(new Color(Muted, .38f))); t.SetStylebox("grabber_highlight", type, Grab(new Color(Muted, .65f))); t.SetStylebox("grabber_pressed", type, Grab(Primary));
        }
        t.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());

        // underline tabs: sharp 3 px bottom accent bar on active tab
        var tabOn = Flat(new Color(Primary, IsLight ? .12f : .10f), 0, 14, 8, Primary, 0); tabOn.BorderWidthBottom = 3;
        t.SetStylebox("tab_selected", "TabBar", tabOn);
        t.SetStylebox("tab_unselected", "TabBar", Flat(new Color(0, 0, 0, 0), 0, 14, 8));
        t.SetStylebox("tab_hovered", "TabBar", Flat(IsLight ? new Color(0, 0.08f, 0.16f, .05f) : new Color(1, 1, 1, .04f), 0, 14, 8));
        t.SetColor("font_selected_color", "TabBar", hoverText); t.SetColor("font_unselected_color", "TabBar", Muted); t.SetColor("font_hovered_color", "TabBar", Text);
        foreach (string k in new[] { "tab_selected", "tab_unselected", "tab_hovered" }) t.SetStylebox(k, "TabContainer", t.GetStylebox(k, "TabBar"));
        t.SetStylebox("panel", "TabContainer", Flat(Surface, Radius, 12, 12, edgeSoft, 1));
        t.SetColor("font_selected_color", "TabContainer", hoverText); t.SetColor("font_unselected_color", "TabContainer", Muted);

        // sliders, progress, separators, lists: sharp athletic bars
        var slider = Flat(Surface2, 2, 0, 3); t.SetStylebox("slider", "HSlider", slider);
        t.SetStylebox("grabber_area", "HSlider", Flat(Primary, 2, 0, 3)); t.SetStylebox("grabber_area_highlight", "HSlider", Flat(Primary.Lightened(.12f), 2, 0, 3));
        t.SetStylebox("background", "ProgressBar", Flat(Surface2, 2, 0, 0)); t.SetStylebox("fill", "ProgressBar", Flat(Primary, 2, 0, 0));
        t.SetColor("font_color", "ProgressBar", Text);
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = edgeSoft, Thickness = 1 });
        t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = edgeSoft, Thickness = 1, Vertical = true });
        t.SetStylebox("panel", "ItemList", Flat(Surface, Radius, 4, 4, edgeSoft, 1));
        t.SetStylebox("selected", "ItemList", Flat(new Color(Primary, .2f), RadiusSmall, 6, 4)); t.SetStylebox("selected_focus", "ItemList", Flat(new Color(Primary, .28f), RadiusSmall, 6, 4));
        t.SetStylebox("hovered", "ItemList", Flat(Surface2, RadiusSmall, 6, 4));
        t.SetColor("font_color", "ItemList", Text); t.SetColor("font_selected_color", "ItemList", hoverText);
        t.SetConstant("v_separation", "ItemList", 6);
        return _theme = t;
    }
}
