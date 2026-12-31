using Godot;

namespace HockeyManagerSimulator.UI;

internal static class PreviewUi
{
    // Dynamic aliases of UiTheme so switching Dark / Light / New Year updates every screen.
    internal static Color Bg => UiTheme.Bg;
    internal static Color Panel => UiTheme.Surface;
    internal static Color Panel2 => UiTheme.Surface2;
    internal static Color Line => UiTheme.Line;
    internal static Color Text => UiTheme.Text;
    internal static Color Muted => UiTheme.Muted;
    internal static Color Ice => UiTheme.Primary;
    internal static Color Accent => UiTheme.Accent;
    internal static Color Gold => UiTheme.Gold;
    internal static Color Good => UiTheme.Good;
    internal static Color Soft => UiTheme.Soft;

    internal static void StyleButtonSelected(Button b, bool selected)
    {
        var edge = UiTheme.IsLight ? new Color(0, 0.08f, 0.16f, .16f) : new Color(1, 1, 1, .09f);
        var selNorm = ButtonBox(new Color(Ice, UiTheme.IsLight ? .16f : .20f), Ice, 1); selNorm.BorderWidthBottom = 2;
        b.AddThemeStyleboxOverride("normal", selected ? selNorm : ButtonBox(Panel2, edge));
        b.AddThemeColorOverride("font_color", selected ? (UiTheme.IsLight ? Ice : Colors.White) : Text);
        b.AddThemeColorOverride("font_hover_color", UiTheme.IsLight ? Text : Colors.White);
    }
    /// <summary>Minimum height of a tappable control (logical px; comfortable ~44-48 dp on phones).</summary>
    internal const int TouchHeight = 42;
    internal static StyleBoxFlat Box(Color fill, Color border, int pad = 8)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, ContentMarginLeft = pad, ContentMarginRight = pad, ContentMarginTop = pad, ContentMarginBottom = pad };
        box.SetBorderWidthAll(1); box.SetCornerRadiusAll(UiTheme.RadiusSmall); box.AntiAliasing = true; return box;
    }
    private static Font? _heading;
    internal static Font? HeadingFont => _heading ??= LoadHeading();
    private static Font? LoadHeading()
    {
        // Oswald's cyrillic file has no latin letters or digits: its latin file, then Inter, as fallbacks.
        var font = GD.Load<FontFile>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2");
        var latin = GD.Load<FontFile>("res://assets/reference/fonts/oswald-latin-500-normal.woff2");
        if (font == null) return latin;
        var chain = new Godot.Collections.Array<Font>(); if (latin != null) chain.Add(latin); if (UiTheme.Regular != null) chain.Add(UiTheme.Regular);
        font.Fallbacks = chain; return font;
    }
    internal static Label Label(string text, int size = 14, Color? color = null, bool heading = false)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        // Long small paragraphs in the accent ice blue (notes, explanations) shout louder than the content they explain:
        // they get a soft grey-blue instead. Short ice labels (values, links, eyebrows) keep the accent.
        if (!heading && color is Color c && c == Ice && size <= 13 && text.Length > 60) color = Soft;
        label.AddThemeFontSizeOverride("font_size", size); label.AddThemeColorOverride("font_color", color ?? Text);
        if (heading) { if (HeadingFont != null) label.AddThemeFontOverride("font", HeadingFont); }
        else if (size <= 12 && UiTheme.Regular != null) label.AddThemeFontOverride("font", UiTheme.Regular);
        return label;
    }
    /// <summary>Sharp broadcast micro-badge (status, count, rating): crisp 3 px corner tag with tinted fill.</summary>
    internal static Label Chip(string text, Color tone, int size = 11)
    {
        var chip = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        chip.AddThemeFontSizeOverride("font_size", size); chip.AddThemeColorOverride("font_color", tone);
        if (UiTheme.Semibold != null) chip.AddThemeFontOverride("font", UiTheme.Semibold);
        chip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(tone, .14f), UiTheme.RadiusSmall, 8, 2, new Color(tone, .32f), 1));
        return chip;
    }
    private static StyleBoxFlat ButtonBox(Color fill, Color border, int width = 1)
    {
        return UiTheme.Flat(fill, UiTheme.Radius, 12, 7, border, width);
    }
    internal static Button Button(string text, bool selected = false)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All, CustomMinimumSize = new Vector2(0, TouchHeight) };
        bool light = UiTheme.IsLight;
        var hoverTxt = light ? Text : Colors.White;
        var edge = light ? new Color(0, 0.08f, 0.16f, .14f) : new Color(1, 1, 1, .085f);
        b.AddThemeFontSizeOverride("font_size", 13); b.AddThemeColorOverride("font_color", selected ? (light ? Ice : Colors.White) : Text);
        if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
        b.AddThemeColorOverride("font_hover_color", hoverTxt); b.AddThemeColorOverride("font_pressed_color", hoverTxt); b.AddThemeColorOverride("font_focus_color", selected ? (light ? Ice : Colors.White) : Text);
        b.AddThemeColorOverride("font_hover_pressed_color", hoverTxt);
        b.AddThemeColorOverride("font_disabled_color", new Color(Muted, .48f));
        // Consistent 1 px borders and padding in every state so nothing shifts on hover/press.
        var selNorm = ButtonBox(new Color(Ice, light ? .16f : .18f), Ice, 1); selNorm.BorderWidthBottom = 2;
        b.AddThemeStyleboxOverride("normal", selected ? selNorm : ButtonBox(Panel2, edge));
        b.AddThemeStyleboxOverride("hover", ButtonBox(selected ? new Color(Ice, light ? .22f : .26f) : UiTheme.Raised, selected ? Ice : new Color(Ice, .55f)));
        b.AddThemeStyleboxOverride("pressed", ButtonBox(new Color(Ice, light ? .26f : .30f), Ice));
        b.AddThemeStyleboxOverride("hover_pressed", ButtonBox(new Color(Ice, light ? .30f : .34f), Ice));
        b.AddThemeStyleboxOverride("disabled", ButtonBox(new Color(Panel, .6f), light ? new Color(0, 0.08f, 0.16f, .07f) : new Color(1, 1, 1, .04f)));
        var focus = ButtonBox(new Color(0, 0, 0, 0), Ice, 2); focus.ExpandMarginLeft = focus.ExpandMarginRight = focus.ExpandMarginTop = focus.ExpandMarginBottom = 1;
        b.AddThemeStyleboxOverride("focus", focus);
        return b;
    }
    /// <summary>Loads one of the white UI icons in assets/ui (tinted through the button's icon colours).</summary>
    internal static Texture2D? Icon(string name) => ResourceLoader.Exists($"res://assets/ui/{name}.svg") ? GD.Load<Texture2D>($"res://assets/ui/{name}.svg") : null;
    /// <summary>A square touch-sized button with an icon; optional text next to it (wide layouts).</summary>
    internal static Button IconButton(string icon, string tooltip, string text = "")
    {
        var b = Button(text);
        b.Icon = Icon(icon); b.TooltipText = tooltip; b.ExpandIcon = false; b.IconAlignment = HorizontalAlignment.Center;
        b.CustomMinimumSize = new Vector2(TouchHeight + 2, TouchHeight);
        b.AddThemeConstantOverride("icon_max_width", 19); b.AddThemeConstantOverride("h_separation", 7);
        b.AddThemeColorOverride("icon_normal_color", Text); b.AddThemeColorOverride("icon_hover_color", Colors.White);
        b.AddThemeColorOverride("icon_pressed_color", Colors.White); b.AddThemeColorOverride("icon_focus_color", Text);
        b.AddThemeColorOverride("icon_hover_pressed_color", Colors.White); b.AddThemeColorOverride("icon_disabled_color", new Color(Muted, .4f));
        return b;
    }
    /// <summary>Switches an icon button between icon-only (narrow screens) and icon + text.</summary>
    internal static void SetIconText(Button b, string icon, string text, bool showText)
    {
        b.Icon = Icon(icon); b.Text = showText ? text : ""; b.IconAlignment = showText ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        if (!showText) b.TooltipText = text;
    }
    /// <summary>Quiet flat button for toolbars: crisp transparent fill that highlights cleanly on hover.</summary>
    internal static void MakeGhost(Button b)
    {
        b.AddThemeStyleboxOverride("normal", ButtonBox(new Color(1, 1, 1, .04f), new Color(1, 1, 1, .06f), 1));
        b.AddThemeStyleboxOverride("hover", ButtonBox(new Color(1, 1, 1, .10f), new Color(Ice, .45f), 1));
        b.AddThemeStyleboxOverride("pressed", ButtonBox(new Color(Ice, .22f), Ice, 1));
        b.AddThemeStyleboxOverride("hover_pressed", ButtonBox(new Color(Ice, .26f), Ice, 1));
        b.AddThemeStyleboxOverride("disabled", ButtonBox(new Color(1, 1, 1, .02f), new Color(0, 0, 0, 0), 0));
    }
    /// <summary>A low-key broadcast notice strip with a crisp left gold accent bar.</summary>
    internal static PanelContainer Notice(string text, int size = 12)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        var box = UiTheme.Flat(new Color(1, 1, 1, .035f), UiTheme.RadiusSmall, 12, 8, Gold, 0);
        box.BorderWidthLeft = 3;
        card.AddThemeStyleboxOverride("panel", box);
        card.AddChild(Label(text, size, Muted));
        return card;
    }
    /// <summary>The main call to action of a screen: sharp athletic block with bright edge highlight.</summary>
    internal static Button PrimaryButton(string text, Color? tone = null)
    {
        var b = Button(text);
        MakePrimary(b, tone);
        return b;
    }
    /// <summary>Restyles an existing PreviewUi button as the screen's main action (keeps its name, text and handlers).</summary>
    internal static void MakePrimary(Button b, Color? tone = null)
    {
        var c = tone ?? Ice; var fg = c.Luminance > .52f ? UiTheme.OnPrimary : Colors.White;
        foreach (string k in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(k, fg);
        if (UiTheme.Bold != null) b.AddThemeFontOverride("font", UiTheme.Bold);
        var norm = ButtonBox(c, c.Lightened(.12f)); norm.BorderWidthBottom = 2; norm.BorderColor = c.Darkened(.28f);
        var hov = ButtonBox(c.Lightened(.10f), Colors.White); hov.BorderWidthBottom = 2; hov.BorderColor = c.Darkened(.15f);
        var pres = ButtonBox(c.Darkened(.16f), c);
        b.AddThemeStyleboxOverride("normal", norm);
        b.AddThemeStyleboxOverride("hover", hov);
        b.AddThemeStyleboxOverride("pressed", pres);
        b.AddThemeStyleboxOverride("hover_pressed", pres);
    }
    /// <summary>NHL 27 frosted glass broadcast card: smooth 8 px corners, translucent slate-ice surface, crisp 1 px rim.</summary>
    internal static StyleBoxFlat Card(Color? fill = null, int pad = 14)
    {
        var style = UiTheme.Flat(fill ?? new Color(Color.FromHtml("#0d1a2c"), .78f), 8, pad, System.Math.Max(10, pad - 2));
        style.BorderColor = new Color(1, 1, 1, .11f); style.SetBorderWidthAll(1);
        return style;
    }
    private const string CardMeta = "hms_card";
    /// <summary>Flat inner strip inside a card (zero nested box soup).</summary>
    internal static StyleBoxFlat InnerCard(int pad = 10)
    {
        var style = UiTheme.Flat(new Color(1, 1, 1, .032f), UiTheme.RadiusSmall, pad, pad - 2);
        style.BorderColor = new Color(1, 1, 1, .05f); style.SetBorderWidthAll(1);
        return style;
    }
    private static bool InsideCard(Node node)
    {
        for (Node? n = node.GetParent(); n != null; n = n.GetParent()) if (n.HasMeta(CardMeta)) return true;
        return false;
    }
    internal static VBoxContainer PanelBox(Control parent, string title)
    {
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; panel.AddThemeStyleboxOverride("panel", Card()); panel.SetMeta(CardMeta, true); parent.AddChild(panel);
        var body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 10); panel.AddChild(body);
        Panel? bar = null; Label? heading = null; HSeparator? rule = null;
        if (title.Length > 0)
        {
            var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 9); body.AddChild(head);
            bar = new Panel { CustomMinimumSize = new Vector2(3, 17), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
            bar.AddThemeStyleboxOverride("panel", UiTheme.Flat(Accent, 0, 0, 0)); head.AddChild(bar);
            heading = Label(title.ToUpperInvariant(), 16, Text, true); head.AddChild(heading);
            rule = new HSeparator(); body.AddChild(rule);
        }
        void Nest()
        {
            if (!InsideCard(panel)) return;
            panel.AddThemeStyleboxOverride("panel", InnerCard()); body.AddThemeConstantOverride("separation", 8);
            if (bar != null) bar.CustomMinimumSize = new Vector2(3, 13);
            heading?.AddThemeFontSizeOverride("font_size", 14);
            if (rule != null) rule.Visible = false;
        }
        panel.TreeEntered += Nest; if (panel.IsInsideTree()) Nest();
        return body;
    }
    internal static TextureRect Logo(LeagueCatalog.Team team, int size)
    {
        var texture = LeagueCatalog.LogoTexture(team);
        var image = new TextureRect { Texture = texture, CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (texture == null)
        {
            var color = Color.FromString(team.PrimaryColor, Panel2);
            var badge = new Label { Text = team.Short.Length > 3 ? team.Short[..3] : team.Short, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            badge.AddThemeFontSizeOverride("font_size", System.Math.Max(9, size / 3)); badge.AddThemeColorOverride("font_color", color.Luminance > .6f ? Colors.Black : Colors.White);
            var back = new StyleBoxFlat { BgColor = color }; back.SetCornerRadiusAll(UiTheme.RadiusSmall); badge.AddThemeStyleboxOverride("normal", back);
            image.AddChild(badge); badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        return image;
    }
    internal static ColorRect Background()
    {
        var c = new ColorRect { Color = Bg, MouseFilter = Control.MouseFilterEnum.Ignore };
        c.Material = new ShaderMaterial { Shader = new Shader { Code = @"shader_type canvas_item;
void fragment() {
 // Atmospheric NHL 27 arena navy-slate gradient + subtle frosted center-ice circle motif
 vec3 topCol = vec3(0.042, 0.088, 0.148);
 vec3 botCol = vec3(0.020, 0.036, 0.068);
 vec3 base = mix(topCol, botCol, smoothstep(0.0, 1.0, UV.y));
 float iceGlow = max(0.0, 1.0 - distance(UV * vec2(0.85, 1.25), vec2(0.28, -0.06)) / 0.90);
 float rightGlow = max(0.0, 1.0 - distance(UV * vec2(0.95, 1.15), vec2(0.92, 0.35)) / 0.85);
 float warmRim = max(0.0, 1.0 - distance(UV, vec2(1.02, 1.02)) / 0.60);
 // Subtle center-ice rink ring etched into bottom backdrop (our signature touch)
 vec2 rinkP = (UV - vec2(0.46, 0.96)) * vec2(1.75, 1.0);
 float ringD = length(rinkP);
 float circle = smoothstep(0.008, 0.002, abs(ringD - 0.34)) * 0.055;
 float innerCircle = smoothstep(0.005, 0.001, abs(ringD - 0.08)) * 0.04;
 float redLine = smoothstep(0.006, 0.001, abs(UV.x - 0.46)) * smoothstep(0.60, 0.95, UV.y) * 0.035;
 float vig = 1.0 - 0.24 * smoothstep(0.42, 1.02, distance(UV, vec2(0.5, 0.45)));
 vec3 col = base
  + vec3(0.10, 0.56, 0.92) * iceGlow * iceGlow * 0.18
  + vec3(0.06, 0.42, 0.72) * rightGlow * rightGlow * 0.10
  + vec3(0.82, 0.14, 0.22) * warmRim * warmRim * 0.07
  + vec3(0.45, 0.78, 1.0) * (circle + innerCircle)
  + vec3(0.95, 0.30, 0.35) * redLine;
 COLOR = vec4(col * vig, 1.0);
}" } };
        return c;
    }
    /// <summary>
    /// Godot 4.4.1's default ui_accept/ui_cancel actions have no gamepad buttons, and an
    /// embedded dialog receives input through <see cref="Window.WindowInput"/> before the
    /// parent's _Input. B closes the dialog; A activates its focused button (OK by default).
    /// OK/Cancel are hidden synchronously, unlike AcceptDialog's deferred cancel hide.
    /// </summary>
    /// <summary>
    /// Shows an AcceptDialog / ConfirmationDialog as a compact centered card with word wrapping
    /// so long Russian messages or rejections never stretch edge-to-edge across the screen.
    /// </summary>
    internal static void PopupSized(AcceptDialog dialog, Control? host = null, int maxWidth = 460)
    {
        try
        {
            dialog.DialogAutowrap = true;
            if (dialog.GetLabel() is Godot.Label lbl)
                lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        catch { /* headless safety */ }
        Vector2 vp = host != null && host.IsInsideTree() ? host.GetViewportRect().Size
            : dialog.IsInsideTree() && dialog.GetViewport() is Viewport dvp ? dvp.GetVisibleRect().Size : new Vector2(1280, 720);
        if (vp.X <= 0) vp = new Vector2(1280, 720);
        int w = (int)System.Math.Clamp(vp.X - 32, 280, maxWidth);
        int maxH = (int)System.Math.Clamp(vp.Y - 64, 180, 560);
        dialog.MaxSize = new Vector2I(w, maxH);
        dialog.MinSize = new Vector2I(System.Math.Min(w, 280), 0);
        dialog.PopupCentered(new Vector2I(w, 0));
    }

    internal static bool HandleDialogGamepad(AcceptDialog dialog, InputEvent e)
    {
        if(!dialog.Visible||e is not InputEventJoypadButton pad||!pad.Pressed)return false;
        if(pad.ButtonIndex==JoyButton.B){dialog.SetInputAsHandled();dialog.Hide();if(dialog is ConfirmationDialog cancelled)cancelled.EmitSignal(AcceptDialog.SignalName.Canceled);return true;}
        if(pad.ButtonIndex!=JoyButton.A)return false;
        var button=dialog.GuiGetFocusOwner() as Godot.Button??dialog.GetOkButton();
        if(button is OptionButton||button.Disabled||!button.IsVisibleInTree())return false;
        dialog.SetInputAsHandled();
        if(dialog is ConfirmationDialog confirm&&button==confirm.GetCancelButton()){confirm.Hide();confirm.EmitSignal(AcceptDialog.SignalName.Canceled);}
        else if(button==dialog.GetOkButton()){dialog.Hide();dialog.EmitSignal(AcceptDialog.SignalName.Confirmed);}
        else button.EmitSignal(Godot.Button.SignalName.Pressed);
        return true;
    }
}
