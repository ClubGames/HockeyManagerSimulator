using System;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Full screen on the desktop: F11 anywhere, the menu and career buttons; the first start is full screen and the choice
/// is remembered in user://window.cfg. Phones are always full screen; the CI smokes (any user arguments) size the window themselves.
/// </summary>
internal static class AppWindow
{
    private const string Config = "user://window.cfg";
    internal static event Action<bool>? Changed;
    internal static bool Desktop => !OS.HasFeature("mobile") && DisplayServer.GetName() != "headless";
    internal static bool IsFullscreen => DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
    internal static void Toggle() => Set(!IsFullscreen, true);
    internal static void Set(bool on, bool remember)
    {
        if (Desktop)
        {
            DisplayServer.WindowSetMode(on ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
            // leaving full screen: back to a sensible centred window, not a borderless monitor-sized one
            var screen = DisplayServer.ScreenGetUsableRect();
            if (!on && DisplayServer.WindowGetSize() is var size && (size.X >= screen.Size.X || size.Y >= screen.Size.Y))
            {
                var target = new Vector2I(Math.Min(1366, screen.Size.X * 4 / 5), Math.Min(768, screen.Size.Y * 4 / 5));
                DisplayServer.WindowSetSize(target); DisplayServer.WindowSetPosition(screen.Position + (screen.Size - target) / 2);
            }
        }
        if (remember) { var cfg = new ConfigFile(); cfg.Load(Config); cfg.SetValue("window", "fullscreen", on); cfg.Save(Config); }
        Changed?.Invoke(on);
    }
    internal static void ApplyStart()
    {
        if (!Desktop || OS.GetCmdlineUserArgs().Length > 0) return;
        var cfg = new ConfigFile(); bool on = cfg.Load(Config) != Error.Ok || cfg.GetValue("window", "fullscreen", true).AsBool();
        Set(on, false);
    }
    /// <summary>F11 (layout-independent), no repeats; true when handled.</summary>
    internal static bool IsToggleKey(InputEvent e) => e is InputEventKey { Pressed: true, Echo: false } key && (key.Keycode == Key.F11 || key.PhysicalKeycode == Key.F11);
}
