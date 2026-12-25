using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The «matchFps» setting: the frame cap while a played match is open (Engine.MaxFps). The rink steps 60 times a second,
/// so on a phone with a 90/120 Hz screen frames over 60 show the same positions again — uneven motion and heat that makes
/// the phone throttle; «Авто» caps a phone at 60, a computer not at all. The old cap comes back when the match closes.
/// </summary>
internal static class MatchFrameRate
{
    private static int _open, _before;
    internal static int CapFor(string value, bool mobile) => value switch { "30" => 30, "60" => 60, "90" => 90, "120" => 120, "0" => 0, _ => mobile ? 60 : 0 };
    internal static void Enter()
    {
        if (_open++ == 0) { _before = Engine.MaxFps; PreviewSettingsStore.SettingsChanged += Apply; }
        Apply();
    }
    internal static void Exit()
    {
        if (_open == 0 || --_open > 0) return;
        PreviewSettingsStore.SettingsChanged -= Apply; Engine.MaxFps = _before;
    }
    private static void Apply() { if (_open > 0) Engine.MaxFps = CapFor(PreviewSettingsStore.Open().Get("matchFps"), OS.HasFeature("mobile")); }
}
