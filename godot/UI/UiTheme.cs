using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The app-wide look: one Theme set on the root menu, inherited by every screen, dialog and popup under it.
/// A dark "night arena" palette (deep navy surfaces, ice-blue primary, the brand red as accent), Inter for text
/// (Oswald stays for headings), rounded touch-sized controls, thin rounded scrollbars, soft shadows instead of
/// borders. Screens that style a control themselves (PreviewUi helpers) use the same palette and metrics.
/// </summary>
internal static class UiTheme
{
    // palette — refined "Obsidian Ice" broadcast palette
    internal static readonly Color Bg = Color.FromHtml("#060b14"), Surface = Color.FromHtml("#0d1626"), Surface2 = Color.FromHtml("#142138"),
        Raised = Color.FromHtml("#1c2d4a"), Line = Color.FromHtml("#25395c"), Text = Color.FromHtml("#eef3f9"), Muted = Color.FromHtml("#8fa2bd"),
        Primary = Color.FromHtml("#4ec8f4"), OnPrimary = Color.FromHtml("#031320"), Accent = Color.FromHtml("#ee3d4d"), Gold = Color.FromHtml("#f8c64d"),
        Good = Color.FromHtml("#2dd494");
    internal const int Radius = 13, RadiusSmall = 9;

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

        // buttons: filled, rounded, crisp hairline rim, the same margins in every state (no state changes the layout)
        foreach (string type in new[] { "Button", "OptionButton", "MenuButton", "CheckBox", "CheckButton" })
        {
            var norm = Flat(Surface2, Radius, 12, 7, new Color(1, 1, 1, .08f), 1); norm.ShadowColor = new Color(0, 0, 0, .18f); norm.ShadowSize = 4; norm.ShadowOffset = new Vector2(0, 1);
            t.SetStylebox("normal", type, norm);
            var hov = Flat(Raised, Radius, 12, 7, new Color(Primary, .45f), 1); hov.ShadowColor = new Color(Primary, .12f); hov.ShadowSize = 6;
            t.SetStylebox("hover", type, hov);
            t.SetStylebox("pressed", type, Flat(new Color(Primary, .26f), Radius, 12, 7, Primary, 1));
            t.SetStylebox("hover_pressed", type, Flat(new Color(Primary, .32f), Radius, 12, 7, Primary, 1));
            t.SetStylebox("disabled", type, Flat(new Color(Surface, .65f), Radius, 12, 7, new Color(1, 1, 1, .035f), 1));
            var focus = Flat(new Color(0, 0, 0, 0), Radius + 2, 12, 7, Primary, 2); focus.SetExpandMarginAll(2); t.SetStylebox("focus", type, focus);
            t.SetColor("font_color", type, Text); t.SetColor("font_hover_color", type, Colors.White); t.SetColor("font_pressed_color", type, Primary);
            t.SetColor("font_hover_pressed_color", type, Primary); t.SetColor("font_focus_color", type, Text); t.SetColor("font_disabled_color", type, new Color(Muted, .45f));
            if (Semibold != null) t.SetFont("font", type, Semibold);
            t.SetFontSize("font_size", type, 14);
        }
        t.SetConstant("h_separation", "Button", 8);
        t.SetConstant("icon_max_width", "Button", 22);

        // text fields
        foreach (string type in new[] { "LineEdit", "TextEdit", "SpinBox" })
        {
            t.SetStylebox("normal", type, Flat(Bg, RadiusSmall, 12, 8, Line, 1));
            t.SetStylebox("focus", type, Flat(Bg, RadiusSmall, 12, 8, Primary, 2));
            t.SetStylebox("read_only", type, Flat(Surface, RadiusSmall, 12, 8, Line, 1));
            t.SetColor("font_color", type, Text); t.SetColor("font_placeholder_color", type, new Color(Muted, .7f)); t.SetColor("caret_color", type, Primary);
            t.SetColor("selection_color", type, new Color(Primary, .35f));
        }

        // panels, popups, dialogs, tooltips
        var panel = Flat(Surface, Radius + 3, 14, 12, new Color(1, 1, 1, .065f), 1); panel.ShadowColor = new Color(0, 0, 0, .42f); panel.ShadowSize = 14; panel.ShadowOffset = new Vector2(0, 4);
        t.SetStylebox("panel", "PanelContainer", panel);
        t.SetStylebox("panel", "Panel", Flat(Surface, Radius + 2, 0, 0));
        var popup = Flat(Surface2, Radius, 6, 6, new Color(1, 1, 1, .1f), 1); popup.ShadowColor = new Color(0, 0, 0, .55f); popup.ShadowSize = 18; popup.ShadowOffset = new Vector2(0, 6);
        t.SetStylebox("panel", "PopupMenu", popup);
        t.SetStylebox("hover", "PopupMenu", Flat(new Color(Primary, .22f), RadiusSmall, 10, 6));
        t.SetColor("font_color", "PopupMenu", Text); t.SetColor("font_hover_color", "PopupMenu", Colors.White); t.SetColor("font_disabled_color", "PopupMenu", new Color(Muted, .5f));
        t.SetConstant("v_separation", "PopupMenu", 10); t.SetFontSize("font_size", "PopupMenu", 15);
        t.SetStylebox("panel", "PopupPanel", popup);
        var tip = Flat(Raised, RadiusSmall, 10, 6); t.SetStylebox("panel", "TooltipPanel", tip); t.SetColor("font_color", "TooltipLabel", Text);
        // embedded dialogs (AcceptDialog / ConfirmationDialog are windows): a rounded card with a title bar
        var win = Flat(Surface, Radius + 4, 18, 14, Line, 1); win.ShadowColor = new Color(0, 0, 0, .55f); win.ShadowSize = 24; win.ExpandMarginTop = 30; win.BorderWidthTop = 30; win.BorderColor = Surface2;
        t.SetStylebox("embedded_border", "Window", win);
        var winFocus = (StyleBoxFlat)win.Duplicate(); t.SetStylebox("embedded_unfocused_border", "Window", winFocus);
        t.SetColor("title_color", "Window", Text); if (Semibold != null) t.SetFont("title_font", "Window", Semibold); t.SetFontSize("title_font_size", "Window", 15);
        t.SetConstant("title_height", "Window", 30);
        t.SetStylebox("panel", "AcceptDialog", Flat(Surface, Radius, 12, 10));
        t.SetConstant("buttons_separation", "AcceptDialog", 10);

        // scrolling: thin rounded bars that grow a little under the finger/mouse
        foreach (string type in new[] { "VScrollBar", "HScrollBar" })
        {
            bool v = type == "VScrollBar";
            var track = new StyleBoxFlat { BgColor = new Color(1, 1, 1, .03f) }; track.SetCornerRadiusAll(4);
            if (v) { track.ContentMarginLeft = track.ContentMarginRight = 3; } else { track.ContentMarginTop = track.ContentMarginBottom = 3; }
            t.SetStylebox("scroll", type, track); t.SetStylebox("scroll_focus", type, track);
            StyleBoxFlat Grab(Color c) { var g = new StyleBoxFlat { BgColor = c }; g.SetCornerRadiusAll(4); if (v) g.ContentMarginLeft = g.ContentMarginRight = 3; else g.ContentMarginTop = g.ContentMarginBottom = 3; return g; }
            t.SetStylebox("grabber", type, Grab(new Color(Muted, .35f))); t.SetStylebox("grabber_highlight", type, Grab(new Color(Muted, .6f))); t.SetStylebox("grabber_pressed", type, Grab(Primary));
        }
        t.SetStylebox("panel", "ScrollContainer", new StyleBoxEmpty());

        // tabs
        t.SetStylebox("tab_selected", "TabBar", Flat(new Color(Primary, .18f), RadiusSmall, 14, 8, Primary, 0));
        t.SetStylebox("tab_unselected", "TabBar", Flat(new Color(0, 0, 0, 0), RadiusSmall, 14, 8));
        t.SetStylebox("tab_hovered", "TabBar", Flat(Surface2, RadiusSmall, 14, 8));
        t.SetColor("font_selected_color", "TabBar", Primary); t.SetColor("font_unselected_color", "TabBar", Muted); t.SetColor("font_hovered_color", "TabBar", Text);
        foreach (string k in new[] { "tab_selected", "tab_unselected", "tab_hovered" }) t.SetStylebox(k, "TabContainer", t.GetStylebox(k, "TabBar"));
        t.SetStylebox("panel", "TabContainer", Flat(Surface, Radius, 12, 12));
        t.SetColor("font_selected_color", "TabContainer", Primary); t.SetColor("font_unselected_color", "TabContainer", Muted);

        // sliders, progress, separators, lists
        var slider = Flat(Surface2, 4, 0, 3); t.SetStylebox("slider", "HSlider", slider);
        t.SetStylebox("grabber_area", "HSlider", Flat(Primary, 4, 0, 3)); t.SetStylebox("grabber_area_highlight", "HSlider", Flat(Primary, 4, 0, 3));
        t.SetStylebox("background", "ProgressBar", Flat(Surface2, 6, 0, 0)); t.SetStylebox("fill", "ProgressBar", Flat(Primary, 6, 0, 0));
        t.SetColor("font_color", "ProgressBar", Text);
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(Line, .7f), Thickness = 1 });
        t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = new Color(Line, .7f), Thickness = 1, Vertical = true });
        t.SetStylebox("panel", "ItemList", Flat(Surface, Radius, 6, 6));
        t.SetStylebox("selected", "ItemList", Flat(new Color(Primary, .22f), RadiusSmall, 6, 4)); t.SetStylebox("selected_focus", "ItemList", Flat(new Color(Primary, .3f), RadiusSmall, 6, 4));
        t.SetStylebox("hovered", "ItemList", Flat(Surface2, RadiusSmall, 6, 4));
        t.SetColor("font_color", "ItemList", Text); t.SetColor("font_selected_color", "ItemList", Colors.White);
        t.SetConstant("v_separation", "ItemList", 6);
        return _theme = t;
    }
}
