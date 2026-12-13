using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>A small animated switch matching SettingsPanel.tsx's 44×24 control.</summary>
public partial class SettingsSwitch : Button
{
    private static readonly Color Bg = PreviewUi.Panel2, Line = PreviewUi.Line, Muted = PreviewUi.Muted, Ice = PreviewUi.Ice;
    private readonly bool _value;
    internal bool Value => _value;
    private readonly bool _previous;
    private float _position;

    public SettingsSwitch(bool value, bool previous)
    {
        _value = value; _previous = previous; _position = previous ? 1 : 0;
        CustomMinimumSize = new Vector2(44, 24); SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        TooltipText = value ? "Вкл" : "Выкл"; FocusMode = FocusModeEnum.All;
        var clear = new StyleBoxEmpty();
        AddThemeStyleboxOverride("normal", clear); AddThemeStyleboxOverride("hover", clear);
        AddThemeStyleboxOverride("pressed", clear); AddThemeStyleboxOverride("disabled", clear);
        var focus = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = Ice };
        focus.SetBorderWidthAll(1); focus.SetCornerRadiusAll(12); AddThemeStyleboxOverride("focus", focus);
    }
    public override void _Ready()
    {
        if (_previous == _value) return;
        CreateTween().TweenMethod(Callable.From<float>(p => { _position = p; QueueRedraw(); }), _position, _value ? 1.0 : 0.0, .15)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    public override void _Draw()
    {
        var track = new StyleBoxFlat { BgColor = Bg.Lerp(Ice, _position), BorderColor = Line.Lerp(Ice, _position) };
        track.SetCornerRadiusAll(12); track.SetBorderWidthAll(1);
        DrawStyleBox(track, new Rect2(Vector2.Zero, Size));
        var knob = new Vector2(Mathf.Lerp(12, Size.X - 12, _position), Size.Y / 2);
        DrawCircle(knob + new Vector2(0, 1), 9.5f, new Color(0, 0, 0, .25f));
        DrawCircle(knob, 9, Muted.Lerp(Colors.White, _position));
    }
}
