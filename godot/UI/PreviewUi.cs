using Godot;

namespace HockeyManagerSimulator.UI;

internal static class PreviewUi
{
    internal static readonly Color Bg = Color.FromHtml("#0b1420"), Panel = Color.FromHtml("#121d2e"), Panel2 = Color.FromHtml("#182639"),
        Line = Color.FromHtml("#24354f"), Text = Color.FromHtml("#e8eef5"), Muted = Color.FromHtml("#93a4bc"),
        Ice = Color.FromHtml("#8fd8f0"), Accent = Color.FromHtml("#e5323e");
    internal static StyleBoxFlat Box(Color fill, Color border, int pad = 8)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border, ContentMarginLeft = pad, ContentMarginRight = pad, ContentMarginTop = pad, ContentMarginBottom = pad };
        box.SetBorderWidthAll(1); box.SetCornerRadiusAll(6); box.AntiAliasing = true; return box;
    }
    internal static Label Label(string text, int size = 14, Color? color = null, bool heading = false)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", size); label.AddThemeColorOverride("font_color", color ?? Text);
        if (heading) { var font = GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2"); if (font != null) label.AddThemeFontOverride("font", font); }
        return label;
    }
    internal static Button Button(string text, bool selected = false)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.All };
        b.AddThemeFontSizeOverride("font_size", 13); b.AddThemeColorOverride("font_color", selected ? Color.FromHtml("#dff6ff") : Text);
        b.AddThemeColorOverride("font_hover_color", Colors.White); b.AddThemeColorOverride("font_pressed_color", Ice); b.AddThemeColorOverride("font_focus_color", selected ? Color.FromHtml("#dff6ff") : Text);
        b.AddThemeColorOverride("font_disabled_color", new Color(Muted, .55f));
        // Same 1 px borders and padding in every state, so no state changes the layout.
        b.AddThemeStyleboxOverride("normal", Box(selected ? new Color(Ice.R, Ice.G, Ice.B, .16f) : Panel2, selected ? Ice : Line));
        b.AddThemeStyleboxOverride("hover", Box(selected ? new Color(Ice.R, Ice.G, Ice.B, .26f) : Color.FromHtml("#20324a"), Ice));
        b.AddThemeStyleboxOverride("pressed", Box(new Color(Ice.R, Ice.G, Ice.B, .32f), Ice));
        b.AddThemeStyleboxOverride("disabled", Box(new Color(Panel.R, Panel.G, Panel.B, .7f), new Color(Line, .6f)));
        var focus = Box(new Color(0, 0, 0, 0), Ice); focus.SetBorderWidthAll(2); focus.ExpandMarginLeft = focus.ExpandMarginRight = focus.ExpandMarginTop = focus.ExpandMarginBottom = 1;
        b.AddThemeStyleboxOverride("focus", focus);
        return b;
    }
    internal static VBoxContainer PanelBox(Control parent, string title)
    {
        var style = Box(Panel, Line, 12); style.ShadowColor = new Color(0, 0, 0, .28f); style.ShadowSize = 6; style.ShadowOffset = new Vector2(0, 2);
        var panel = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; panel.AddThemeStyleboxOverride("panel", style); parent.AddChild(panel);
        var body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 8); panel.AddChild(body);
        if (title.Length > 0)
        {
            // Title with the red-line accent of the web panels.
            var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 8); body.AddChild(head);
            head.AddChild(new ColorRect { Color = Accent, CustomMinimumSize = new Vector2(3, 18), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore });
            head.AddChild(Label(title.ToUpperInvariant(), 17, Text, true));
            var line = new HSeparator(); line.AddThemeStyleboxOverride("separator", new StyleBoxLine { Color = Line, Thickness = 1 }); body.AddChild(line);
        }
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
 vec3 base = vec3(0.043, 0.078, 0.125);
 float glow = max(0.0, 1.0 - distance(UV, vec2(0.5, -0.1)) / 0.65) * 0.13;
 float line = step(abs(UV.x - 0.25), 0.001) + step(abs(UV.x - 0.75), 0.001);
 float red = step(abs(UV.x - 0.5), 0.001);
 COLOR = vec4(base + vec3(0.56, 0.85, 0.94) * glow + vec3(0.56, 0.85, 0.94) * line * 0.06 + vec3(0.9, 0.2, 0.24) * red * 0.08, 1.0);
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
