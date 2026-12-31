using System;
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

    /// <summary>
    /// True while the user points (mouse, touch); false after a key or gamepad press. Screens grab focus for the
    /// gamepad on open, and a ring around a button nobody navigated to looks like a stray highlight: while pointing,
    /// the focused control's focus box is replaced with an empty one (restored on the first key or pad press).
    /// </summary>
    internal static bool PointerMode { get; private set; } = true;
    internal static event System.Action? PointerModeChanged;
    private static readonly StyleBoxEmpty NoFocus = new();
    private Control? _ringless; private StyleBox? _savedFocus; private bool _hadFocusOverride;

    private void FocusChanged(Control control)
    {
        RestoreRing();
        if (PointerMode) HideRing(control);
    }
    private void HideRing(Control control)
    {
        if (!IsInstanceValid(control)) return;
        _ringless = control; _hadFocusOverride = control.HasThemeStyleboxOverride("focus");
        _savedFocus = _hadFocusOverride ? control.GetThemeStylebox("focus") : null;
        control.AddThemeStyleboxOverride("focus", NoFocus);
    }
    private void RestoreRing()
    {
        if (_ringless != null && IsInstanceValid(_ringless))
        {
            if (_hadFocusOverride && _savedFocus != null) _ringless.AddThemeStyleboxOverride("focus", _savedFocus);
            else _ringless.RemoveThemeStyleboxOverride("focus");
        }
        _ringless = null; _savedFocus = null;
    }
    private void TrackPointer(InputEvent e, Viewport viewport)
    {
        bool? pointer = e switch
        {
            InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true } => true,
            InputEventKey { Pressed: true, Echo: false } k when k.Keycode is not (Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or Key.F11) => false,
            InputEventJoypadButton { Pressed: true } => false,
            InputEventJoypadMotion m when Mathf.Abs(m.AxisValue) > .6f => false,
            _ => null,
        };
        if (pointer is not bool p || p == PointerMode) return;
        PointerMode = p;
        RestoreRing();
        if (p && viewport.GuiGetFocusOwner() is Control owner) HideRing(owner);
        PointerModeChanged?.Invoke();
    }
    public override void _Input(InputEvent e) => TrackPointer(e, GetViewport());

    public override void _EnterTree()
    {
        GetTree().Root.GuiFocusChanged += FocusChanged;
        GetTree().NodeAdded += Hook;
        foreach (Node node in GetTree().Root.FindChildren("*", nameof(Window), true, false)) Hook(node);
    }

    public override void _ExitTree() { GetTree().NodeAdded -= Hook; GetTree().Root.GuiFocusChanged -= FocusChanged; RestoreRing(); }

    // Embedded dialogs and popups receive input before the root viewport, which then marks
    // it handled, so they need their own hook instead of the root _UnhandledInput.
    private void Hook(Node node)
    {
        if (node is not Window window || window == GetTree().Root || window.HasMeta(HookedMeta)) return;
        window.SetMeta(HookedMeta, true);
        window.WindowInput += e => { TrackPointer(e, window); if (window.Visible && !window.HasMeta(ExplicitMeta)) Translate(e); };
        window.GuiFocusChanged += FocusChanged;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Translate(e)) { GetViewport().SetInputAsHandled(); return; }
        // Godot ignores D-pad/stick navigation while nothing has focus (for example after the
        // focused control was hidden), which strands a gamepad-only player. The first
        // navigation press then focuses the first available control of the topmost screen.
        // Controlled matches manage focus themselves (live play keeps no focused button).
        if (IsGamepadNavigation(e) && GetViewport().GuiGetFocusOwner() == null && FirstFocusable() is Control first && !InControlledMode(first))
        {
            first.GrabFocus(); GetViewport().SetInputAsHandled();
        }
    }

    private static readonly string[] NavigationActions = { "ui_up", "ui_down", "ui_left", "ui_right", "ui_focus_next", "ui_focus_prev" };
    private static bool IsGamepadNavigation(InputEvent e) =>
        (e is InputEventJoypadButton or InputEventJoypadMotion) && Array.Exists(NavigationActions, a => e.IsActionPressed(a));
    private static bool InControlledMode(Node node)
    {
        for (Node? n = node; n != null; n = n.GetParent()) if (n is InteractivePeriod or InteractiveShootout) return true;
        return false;
    }

    /// <summary>First focusable, enabled, visible control in tree order that no later
    /// opaque sibling of it or its ancestors covers (full-screen overlays are added last).
    /// Embedded windows keep their own focus and are skipped.</summary>
    internal Control? FirstFocusable()
    {
        Control? found = null;
        Visit(GetTree().Root);
        return found;
        void Visit(Node node)
        {
            foreach (Node child in node.GetChildren())
            {
                if (found != null) return;
                if (child is Window || child is CanvasItem { Visible: false }) continue;
                if (child is Control c && c.FocusMode == Control.FocusModeEnum.All && c.IsVisibleInTree() && c is not BaseButton { Disabled: true } && !Covered(c)) { found = c; return; }
                Visit(child);
            }
        }
    }

    private static bool Covered(Control control)
    {
        var rect = control.GetGlobalRect();
        for (Node node = control; node.GetParent() is Node parent; node = parent)
            for (int i = node.GetIndex() + 1; i < parent.GetChildCount(); i++)
                if (parent.GetChild(i) is Control { Visible: true } sibling && sibling.MouseFilter != Control.MouseFilterEnum.Ignore && sibling.GetGlobalRect().Encloses(rect)) return true;
        return false;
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
