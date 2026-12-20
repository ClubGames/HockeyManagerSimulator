using Godot;

namespace HockeyManagerSimulator.UI;

internal static class PreviewUi
{
    // The palette of UiTheme under the names every screen already uses.
    internal static readonly Color Bg = UiTheme.Bg, Panel = UiTheme.Surface, Panel2 = UiTheme.Surface2,
        Line = UiTheme.Line, Text = UiTheme.Text, Muted = UiTheme.Muted,
        Ice = Color.FromHtml("#64cdf5"), Accent = UiTheme.Accent, Gold = UiTheme.Gold, Good = UiTheme.Good, Soft = Color.FromHtml("#a9bdd3");
    /// <summary>Minimum height of a tappable control (logical px; the content scale makes it ~44 dp on a phone).</summary>
    internal const int TouchHeight = 38;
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
    /// <summary>Small rounded tag (a status, a count): coloured text on a tint of the same colour.</summary>
    internal static Label Chip(string text, Color tone, int size = 11)
    {
        var chip = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        chip.AddThemeFontSizeOverride("font_size", size); chip.AddThemeColorOverride("font_color", tone);
        if (UiTheme.Semibold != null) chip.AddThemeFontOverride("font", UiTheme.Semibold);
        chip.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(tone, .16f), 99, 9, 3));
        return chip;
    }
    private static StyleBoxFlat ButtonBox(Color fill, Color border, int width = 1)
    {
        var box = UiTheme.Flat(fill, UiTheme.Radius, 14, 7, border, width);
        return box;
    }
    internal static Button Button(string text, bool selected = false)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All, CustomMinimumSize = new Vector2(0, TouchHeight) };
        b.AddThemeFontSizeOverride("font_size", 14); b.AddThemeColorOverride("font_color", selected ? Colors.White : Text);
        if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
        b.AddThemeColorOverride("font_hover_color", Colors.White); b.AddThemeColorOverride("font_pressed_color", Colors.White); b.AddThemeColorOverride("font_focus_color", selected ? Colors.White : Text);
        b.AddThemeColorOverride("font_hover_pressed_color", Colors.White);
        b.AddThemeColorOverride("font_disabled_color", new Color(Muted, .45f));
        // Same 1 px borders and padding in every state, so no state changes the layout.
        b.AddThemeStyleboxOverride("normal", ButtonBox(selected ? new Color(Ice, .22f) : Panel2, selected ? new Color(Ice, .9f) : new Color(1, 1, 1, .06f)));
        b.AddThemeStyleboxOverride("hover", ButtonBox(selected ? new Color(Ice, .3f) : UiTheme.Raised, selected ? Ice : new Color(Ice, .4f)));
        b.AddThemeStyleboxOverride("pressed", ButtonBox(new Color(Ice, .34f), Ice));
        b.AddThemeStyleboxOverride("hover_pressed", ButtonBox(new Color(Ice, .38f), Ice));
        b.AddThemeStyleboxOverride("disabled", ButtonBox(new Color(Panel, .6f), new Color(1, 1, 1, .03f)));
        var focus = ButtonBox(new Color(0, 0, 0, 0), Ice, 2); focus.ExpandMarginLeft = focus.ExpandMarginRight = focus.ExpandMarginTop = focus.ExpandMarginBottom = 2;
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
        b.AddThemeConstantOverride("icon_max_width", 20); b.AddThemeConstantOverride("h_separation", 7);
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
    /// <summary>Quiet button for toolbars (match HUD): a faint glass fill, no border; lights up under the finger.</summary>
    internal static void MakeGhost(Button b)
    {
        b.AddThemeStyleboxOverride("normal", ButtonBox(new Color(1, 1, 1, .055f), new Color(0, 0, 0, 0), 0));
        b.AddThemeStyleboxOverride("hover", ButtonBox(new Color(1, 1, 1, .11f), new Color(0, 0, 0, 0), 0));
        b.AddThemeStyleboxOverride("pressed", ButtonBox(new Color(Ice, .26f), new Color(0, 0, 0, 0), 0));
        b.AddThemeStyleboxOverride("hover_pressed", ButtonBox(new Color(Ice, .3f), new Color(0, 0, 0, 0), 0));
        b.AddThemeStyleboxOverride("disabled", ButtonBox(new Color(1, 1, 1, .025f), new Color(0, 0, 0, 0), 0));
    }
    /// <summary>A low-key note (prototype warnings and the like): muted text on a faint rounded card instead of coloured paragraphs.</summary>
    internal static PanelContainer Notice(string text, int size = 12)
    {
        var card = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(1, 1, 1, .035f), UiTheme.Radius, 12, 8));
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8); card.AddChild(row);
        var dot = new Panel { CustomMinimumSize = new Vector2(6, 6), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        dot.AddThemeStyleboxOverride("panel", UiTheme.Flat(Gold, 3, 0, 0)); row.AddChild(dot);
        row.AddChild(Label(text, size, Muted));
        return card;
    }
    /// <summary>The main call to action of a screen: filled with the given colour (ice by default), dark bold text.</summary>
    internal static Button PrimaryButton(string text, Color? tone = null)
    {
        var c = tone ?? Ice; bool dark = c.Luminance > .5f;
        var b = Button(text);
        var fg = dark ? UiTheme.OnPrimary : Colors.White;
        foreach (string k in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(k, fg);
        if (UiTheme.Bold != null) b.AddThemeFontOverride("font", UiTheme.Bold);
        b.AddThemeStyleboxOverride("normal", ButtonBox(c, c.Lightened(.15f)));
        b.AddThemeStyleboxOverride("hover", ButtonBox(c.Lightened(.12f), c.Lightened(.3f)));
        b.AddThemeStyleboxOverride("pressed", ButtonBox(c.Darkened(.15f), c));
        b.AddThemeStyleboxOverride("hover_pressed", ButtonBox(c.Darkened(.1f), c));
        return b;
    }
    /// <summary>Restyles an existing PreviewUi button as the screen's main action (keeps its name, text and handlers).</summary>
    internal static void MakePrimary(Button b, Color? tone = null)
    {
        var c = tone ?? Ice; var fg = c.Luminance > .5f ? UiTheme.OnPrimary : Colors.White;
        foreach (string k in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(k, fg);
        if (UiTheme.Bold != null) b.AddThemeFontOverride("font", UiTheme.Bold);
        b.AddThemeStyleboxOverride("normal", ButtonBox(c, c.Lightened(.15f)));
        b.AddThemeStyleboxOverride("hover", ButtonBox(c.Lightened(.12f), c.Lightened(.3f)));
        b.AddThemeStyleboxOverride("pressed", ButtonBox(c.Darkened(.15f), c));
        b.AddThemeStyleboxOverride("hover_pressed", ButtonBox(c.Darkened(.1f), c));
    }
    /// <summary>A card: elevated rounded glass surface with soft shadow and subtle top-edge sheen.</summary>
    internal static StyleBoxFlat Card(Color? fill = null, int pad = 14)
    {
        var style = UiTheme.Flat(fill ?? new Color(Panel, .95f), UiTheme.Radius + 3, pad + 2, pad);
        style.BorderColor = new Color(1, 1, 1, .075f); style.SetBorderWidthAll(1); style.BorderWidthTop = 1;
        style.ShadowColor = new Color(0, 0, 0, .32f); style.ShadowSize = 12; style.ShadowOffset = new Vector2(0, 4);
        return style;
    }
    private const string CardMeta = "hms_card";
    /// <summary>A card inside another card: a flat tinted block (no shadow, no second frame), so lists of tasks or
    /// sub-sections read as rows of one card instead of boxes in boxes.</summary>
    internal static StyleBoxFlat InnerCard(int pad = 12)
    {
        var style = UiTheme.Flat(new Color(1, 1, 1, .035f), UiTheme.Radius - 2, pad, pad - 2);
        style.BorderColor = new Color(1, 1, 1, .04f); style.SetBorderWidthAll(1);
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
        Panel? pill = null; Label? heading = null;
        if (title.Length > 0)
        {
            // Title with a rounded red accent pill.
            var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 10); body.AddChild(head);
            pill = new Panel { CustomMinimumSize = new Vector2(4, 18), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
            pill.AddThemeStyleboxOverride("panel", UiTheme.Flat(Accent, 2, 0, 0)); head.AddChild(pill);
            heading = Label(title.ToUpperInvariant(), 17, Text, true); head.AddChild(heading);
        }
        // Nested (a task inside «Задачи карьеры», a block inside a sheet): the quieter inner look, a smaller title.
        void Nest()
        {
            if (!InsideCard(panel)) return;
            panel.AddThemeStyleboxOverride("panel", InnerCard()); body.AddThemeConstantOverride("separation", 8);
            if (pill != null) pill.CustomMinimumSize = new Vector2(3, 14);
            heading?.AddThemeFontSizeOverride("font_size", 15);
        }
        panel.TreeEntered += Nest; if (panel.IsInsideTree()) Nest();
        return body;
    }
    internal static TextureRect Logo(LeagueCatalog.Team team, int size)
    {
        // The built-in league's emblems are imported resources; a mod's are read from its folder in user://mods.
        var texture = LeagueCatalog.LogoTexture(team);
        var image = new TextureRect { Texture = texture, CustomMinimumSize = new Vector2(size, size),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (texture == null)
        {
            // No emblem in the mod (or a format Godot cannot read): the club's short name on its colour.
            var color = Color.FromString(team.PrimaryColor, Panel2);
            var badge = new Label { Text = team.Short.Length > 3 ? team.Short[..3] : team.Short, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
            badge.AddThemeFontSizeOverride("font_size", System.Math.Max(9, size / 3)); badge.AddThemeColorOverride("font_color", color.Luminance > .6f ? Colors.Black : Colors.White);
            var back = new StyleBoxFlat { BgColor = color }; back.SetCornerRadiusAll(size / 2); badge.AddThemeStyleboxOverride("normal", back);
            image.AddChild(badge); badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        return image;
    }
    internal static ColorRect Background()
    {
        var c = new ColorRect { Color = Bg, MouseFilter = Control.MouseFilterEnum.Ignore };
        c.Material = new ShaderMaterial { Shader = new Shader { Code = @"shader_type canvas_item;
void fragment() {
 vec3 base = mix(vec3(0.028, 0.050, 0.095), vec3(0.016, 0.028, 0.055), UV.y);
 float spot = max(0.0, 1.0 - distance(UV * vec2(1.0, 1.35), vec2(0.5, -0.10)) / 0.85);
 float red = max(0.0, 1.0 - distance(UV, vec2(1.02, 1.02)) / 0.72);
 float rim = max(0.0, 1.0 - distance(UV, vec2(-0.05, 0.65)) / 0.58);
 float vig = 1.0 - 0.18 * smoothstep(0.45, 0.95, distance(UV, vec2(0.5, 0.45)));
 vec3 col = base + vec3(0.18, 0.68, 0.96) * spot * spot * 0.17 + vec3(0.92, 0.20, 0.28) * red * red * 0.09 + vec3(0.18, 0.42, 0.75) * rim * rim * 0.07;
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
