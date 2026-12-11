using System.Threading.Tasks;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Godot 4.4.1's built-in <c>ui_accept</c>/<c>ui_cancel</c> actions contain no gamepad
/// buttons (Enter/Space and Escape only), so a gamepad could move focus with the D-pad but
/// not press a menu button or go back. This bridge turns otherwise unhandled A/B presses and
/// releases into those actions, giving menus, popups and dialogs the same behaviour as
/// Enter/Esc. Gameplay screens consume A/B in <c>_Input</c> first (shot, pass, etc.), and
/// dialogs marked with <see cref="ExplicitMeta"/> keep their own synchronous handling.
/// </summary>
internal partial class GamepadUiBridge : Node
{
    internal const string ExplicitMeta = "hms_gamepad_explicit";
    private const string HookedMeta = "hms_gamepad_hooked";

    /// <summary>Number of translated A/B events (press and release), for smoke tests.</summary>
    internal int Translated { get; private set; }

    internal static void MarkExplicit(Window window) => window.SetMeta(ExplicitMeta, true);

    public override void _EnterTree()
    {
        GetTree().NodeAdded += Hook;
        foreach (Node node in GetTree().Root.FindChildren("*", nameof(Window), true, false)) Hook(node);
    }

    public override void _ExitTree() => GetTree().NodeAdded -= Hook;

    // Embedded dialogs and popups receive input before the root viewport, which then marks
    // it handled, so they need their own hook instead of the root _UnhandledInput.
    private void Hook(Node node)
    {
        if (node is not Window window || window == GetTree().Root || window.HasMeta(HookedMeta)) return;
        window.SetMeta(HookedMeta, true);
        window.WindowInput += e => { if (window.Visible && !window.HasMeta(ExplicitMeta)) Translate(e); };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Translate(e)) GetViewport().SetInputAsHandled();
    }

    /// <summary>
    /// Smoke helper: a real press and release through <see cref="Input"/> (not a direct
    /// _Input call), so routing to embedded dialogs, GUI focus and this bridge is exercised
    /// as with a physical gamepad. The queue is flushed synchronously, then two frames pass
    /// for deferred work such as AcceptDialog's cancel hide.
    /// </summary>
    internal static async Task SendForSmoke(Node context, JoyButton button)
    {
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = true });
        Input.ParseInputEvent(new InputEventJoypadButton { Device = 0, ButtonIndex = button, Pressed = false });
        Input.FlushBufferedEvents();
        var tree = context.GetTree();
        for (int i = 0; i < 2; i++) await context.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    internal static string? ActionFor(InputEvent e) => e is InputEventJoypadButton pad
        ? pad.ButtonIndex switch { JoyButton.A => "ui_accept", JoyButton.B => "ui_cancel", _ => null }
        : null;

    // Input.ParseInputEvent queues the action for the normal dispatch (and updates
    // Input.IsActionPressed); it is never re-entered while the raw event is processed.
    private bool Translate(InputEvent e)
    {
        if (e is not InputEventJoypadButton pad || ActionFor(e) is not string action) return false;
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pad.Pressed, Strength = pad.Pressed ? 1f : 0f, Device = pad.Device });
        Translated++;
        return true;
    }
}
