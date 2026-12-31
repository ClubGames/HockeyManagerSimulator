using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Every device's control of the player on the ice, shared by the played match and the shootout, as in the original
/// (playInput.ts, PlayMatch.tsx): the keyboard by the player's layout (KeyBindings), the gamepad by the NHL scheme
/// (PadBindings; the triggers read as buttons), the mouse (the cursor aims for 3 s after it moved, the left button
/// shoots — held harder — or, dragged, is the skill stick, the right passes, the middle or «back» side button dekes,
/// the «forward» one switches) and the touch layer (ShootoutTouch: a tap holds for TAP_MS so the rink sees it, the deke
/// button with the puck takes a swipe, the bench's calls). Time runs on <see cref="Tick"/> so the smoke can drive it.
/// The bench's calls go to <see cref="Command"/>; the screens run them.
/// </summary>
internal sealed class PlayControls
{
    internal const double TapMs = 110, RepressMs = 34, SwipeWaitMs = 260, MouseWaitMs = 90, ClickMs = 260, AimMs = 3000, CallFlashMs = 160;
    internal const float SwipePx = 18, DragPx = 16, MouseRadius = 80, ClickPx = 24;
    /// <summary>InputEvent.DEVICE_ID_EMULATION: a mouse event Godot made from a touch.</summary>
    internal const int DeviceIdEmulation = -1;
    private readonly InteractiveInput input; private readonly ShootoutTouch touch;
    internal readonly HashSet<Key> Keys = new();
    internal readonly Dictionary<int, int> Fingers = new();
    internal int Device { get; private set; } = -1;
    private float lx, ly, rx, ry; private bool lt, rt;
    private double now;
    /// <summary>A shootout: only skating, the burst, the shot and the deke (no passes, no extras, no calls).</summary>
    internal bool ShootoutOnly { get; init; }
    /// <summary>The rink under a screen point as rink percent (2D as drawn or the 3D camera's ray), null off the ice.</summary>
    internal Func<Vector2, Vector2?>? Pick { get; set; }
    /// <summary>Whether a screen point is over the rink (the mouse plays only there).</summary>
    internal Func<Vector2, bool>? OverRink { get; set; }
    internal event Action<string>? Command;
    internal PlayControls(InteractiveInput input, ShootoutTouch touch) { this.input = input; this.touch = touch; }
    internal bool Allowed(int action) => !ShootoutOnly || action is InteractiveInput.Sprint or InteractiveInput.Shoot or InteractiveInput.Deke;
    internal double Now => now;

    // ---- the clock: tap releases, the swipe's wait, the mouse's click/hold, the aim's timeout ----
    internal void Tick(double delta)
    {
        now += Math.Clamp(delta, 0, .5) * 1000;
        foreach (var (action, at) in releaseAt.ToArray())
            if (now >= at) { releaseAt.Remove(action); touchHeld[action] = false; input.SetAction(action, false, true); if (!Fingers.ContainsValue(ShootoutTouch.ButtonBase + action)) touch.SetActive(ShootoutTouch.ButtonBase + action, false); }
        foreach (var (action, at) in repressAt.ToArray())
            if (now >= at) { repressAt.Remove(action); PressTouch(action); }
        foreach (var (region, at) in callFlash.ToArray()) if (now >= at) { callFlash.Remove(region); touch.SetActive(region, false); }
        if (swipe is { Done: false } s && now - s.At >= SwipeWaitMs) FireDeke(null);
        UpdateMouse();
    }

    // ---- keyboard ----
    /// <summary>A key that skates or acts here (the shootout takes only its own).</summary>
    internal bool IsGameplay(Key k) => KeyBindings.Moves.Any(id => KeyBindings.Is(id, k)) || KeyBindings.HeldActions.Any(h => Allowed(h.Action) && KeyBindings.Is(h.Id, k));
    /// <summary>A gameplay key: held while live; a key held over a menu or a pause is not a press (only its release counts).</summary>
    internal bool KeyInput(Key k, bool pressed, bool live)
    {
        if (!IsGameplay(k)) return false;
        if (pressed) { if (!live) return true; Keys.Add(k); } else if (!Keys.Remove(k)) return true;
        UpdateKeyboard(); return true;
    }
    private void UpdateKeyboard()
    {
        bool H(string id) => KeyBindings.Held(id, Keys);
        input.SetKeyboardDirection((H("right") ? 1 : 0) - (H("left") ? 1 : 0), (H("down") ? 1 : 0) - (H("up") ? 1 : 0));
        foreach (var (id, action) in KeyBindings.HeldActions) if (Allowed(action)) input.SetAction(action, H(id));
    }

    // ---- gamepad ----
    /// <summary>The trigger crossing half travel as a button edge (LT / RT), or null.</summary>
    internal InputEventJoypadButton? TriggerEdge(InputEventJoypadMotion m)
    {
        if (m.Axis is not (JoyAxis.TriggerLeft or JoyAxis.TriggerRight)) return null;
        bool left = m.Axis == JoyAxis.TriggerLeft, was = left ? lt : rt;
        bool on = was ? m.AxisValue > .3f : m.AxisValue > .5f;
        if (on == was) return null;
        if (left) lt = on; else rt = on;
        return new InputEventJoypadButton { Device = m.Device, ButtonIndex = left ? PadBindings.LT : PadBindings.RT, Pressed = on };
    }
    internal bool FromDevice(int device) => Device < 0 || Device == device;
    /// <summary>A pad button's held actions (a button may hold several: RB pokes and wins the draw).</summary>
    internal bool PadButton(JoyButton b, int device, bool pressed, bool live)
    {
        var actions = PadBindings.ActionsOf(b).Where(Allowed).ToArray();
        if (actions.Length == 0 || (pressed && !live)) return false;
        if (Device < 0 && pressed) Device = device;
        if (Device != device) return false;
        input.SetGamepadActions(actions, pressed);
        return true;
    }
    /// <summary>The sticks: the left skates and aims, the right is the skill stick (and wins the draw).</summary>
    internal bool Stick(JoyAxis axis, float value, int device)
    {
        if (axis is not (JoyAxis.LeftX or JoyAxis.LeftY or JoyAxis.RightX or JoyAxis.RightY)) return false;
        if (Device < 0 && Math.Abs(value) >= .18f) Device = device;
        if (Device != device) return false;
        if (axis == JoyAxis.LeftX) lx = value; else if (axis == JoyAxis.LeftY) ly = value; else if (axis == JoyAxis.RightX) rx = value; else ry = value;
        if (axis is JoyAxis.LeftX or JoyAxis.LeftY) input.SetGamepadDirection(lx, ly); else input.SetGamepadSkill(rx, ry);
        return true;
    }
    internal void Disconnect() { input.ClearGamepad(); Device = -1; lx = ly = rx = ry = 0; lt = rt = false; }

    // ---- touch ----
    private readonly bool[] touchHeld = new bool[InteractiveInput.Count];
    private readonly Dictionary<int, double> downAt = new(), releaseAt = new(), repressAt = new(), callFlash = new();
    private Vector2 skillOrigin;
    private sealed record Swipe(int Finger, Vector2 Start, double At) { internal bool Done; }
    private Swipe? swipe;
    internal bool TouchPress(int index, Vector2 position)
    {
        int region = touch.Region(position);
        if (region < 0 || Fingers.ContainsKey(index)) return false;
        if ((region == ShootoutTouch.Move || region == ShootoutTouch.Skill) && Fingers.ContainsValue(region)) return false;
        GameAudio.Buzz();
        if (region == ShootoutTouch.PauseRegion) { Command?.Invoke("pause"); return true; }
        if (region >= ShootoutTouch.CallBase)
        {
            touch.SetActive(region, true); callFlash[region] = now + CallFlashMs;
            Command?.Invoke(ShootoutTouch.Calls[region - ShootoutTouch.CallBase]); return true;
        }
        Fingers[index] = region;
        if (region == ShootoutTouch.Move) touch.BeginStick(position);
        if (region == ShootoutTouch.Skill) skillOrigin = touch.LocalPoint(position);
        if (touch.IsDekeSwipe(region)) { swipe = new Swipe(index, touch.LocalPoint(position), now); touch.SetActive(region, true); return true; }
        if (region >= ShootoutTouch.ButtonBase) { int action = region - ShootoutTouch.ButtonBase; if (Allowed(action)) TapDown(action); touch.SetActive(region, true); return true; }
        TouchMove(index, position); return true;
    }
    internal void TouchMove(int index, Vector2 position)
    {
        if (!Fingers.TryGetValue(index, out int region)) return;
        if (region == ShootoutTouch.Move) { var v = touch.Direction(position); input.SetTouchDirection(v.X, v.Y, true); touch.SetStick(v); }
        else if (region == ShootoutTouch.Skill) { var v = touch.SkillDirection(position, skillOrigin); input.SetTouchSkill(v.X, v.Y, true); touch.SetSkill(skillOrigin, v); }
        else if (swipe is { Done: false } s && s.Finger == index && SwipeDir(touch.LocalPoint(position) - s.Start) is string dir) FireDeke(dir);
    }
    internal void TouchRelease(int index, Vector2 position)
    {
        if (!Fingers.TryGetValue(index, out int region)) return;
        Fingers.Remove(index);
        if (region == ShootoutTouch.Move) { input.SetTouchDirection(0, 0, false); touch.SetActive(region, false); return; }
        if (region == ShootoutTouch.Skill) { input.SetTouchSkill(0, 0, false); touch.SetActive(region, false); return; }
        if (swipe is { } s && s.Finger == index) { if (!s.Done) FireDeke(SwipeDir(touch.LocalPoint(position) - s.Start)); swipe = null; }
        else if (region >= ShootoutTouch.ButtonBase && !Fingers.ContainsValue(region)) { int action = region - ShootoutTouch.ButtonBase; if (Allowed(action)) TapUp(action); }
        if (!Fingers.ContainsValue(region) && !releaseAt.ContainsKey(region - ShootoutTouch.ButtonBase)) touch.SetActive(region, false);
    }
    /// <summary>playInput.ts swipeDir: the main way of a thumb's move past SWIPE_PX.</summary>
    internal static string? SwipeDir(Vector2 d) => d.Length() < SwipePx ? null : Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X > 0 ? "right" : "left") : (d.Y > 0 ? "down" : "up");
    /// <summary>A press; a second tap right after the first lets go first so the rink sees a new press.</summary>
    private void TapDown(int action)
    {
        releaseAt.Remove(action);
        if (touchHeld[action]) { if (Fingers.Count(f => f.Value == ShootoutTouch.ButtonBase + action) > 1) return; input.SetAction(action, false, true); touchHeld[action] = false; repressAt[action] = now + RepressMs; return; }
        PressTouch(action);
    }
    private void PressTouch(int action) { touchHeld[action] = true; downAt[action] = now; input.SetAction(action, true, true); }
    /// <summary>A quick tap is held for TAP_MS: a press and a release inside one frame would never reach the rink.</summary>
    private void TapUp(int action)
    {
        if (repressAt.Remove(action)) { PressTouch(action); }
        double at = downAt.GetValueOrDefault(action) + TapMs;
        if (at > now) releaseAt[action] = at; else { touchHeld[action] = false; input.SetAction(action, false, true); }
    }
    /// <summary>The deke the swipe asks for (swipeDeke): up a spin-o-rama, down between the legs, sideways a toe drag.</summary>
    private void FireDeke(string? dir)
    {
        if (swipe is not { Done: false } s) return;
        s.Done = true;
        var (kind, side) = dir switch { "up" => ("spin", 0), "down" => ("between", 0), "left" => ("toe", -1), "right" => ("toe", 1), _ => ((string?)null, 0) };
        int deke = InteractiveInput.Deke;
        if (touchHeld[deke]) input.SetAction(deke, false, true);
        repressAt.Remove(deke);
        input.SetTouchDeke(kind, side); input.SetAction(deke, true, true);
        touchHeld[deke] = true; downAt[deke] = now; releaseAt[deke] = now + TapMs;
        touch.FlashSwipe(dir switch { "up" => "вертушка", "down" => "между ног", "left" => "← протяжка", "right" => "протяжка →", _ => "финт" });
    }
    /// <summary>The rink's situation; buttons that went away with it are let go, a pending swipe dies with the puck.</summary>
    internal void Situation(string? context, string? shoot, string? pass, string? deke, bool faceoff, bool calls, bool pulled, bool timeout)
    {
        if (!touch.SetSituation(context, shoot, pass, deke, faceoff, calls, pulled, timeout)) return;
        var shown = touch.Regions().ToHashSet();
        foreach (var (finger, region) in Fingers.ToArray())
            if (!shown.Contains(region)) { Fingers.Remove(finger); if (swipe?.Finger == finger) swipe = null; touch.SetActive(region, false); }
        for (int a = 0; a < InteractiveInput.Count; a++)
            if (touchHeld[a] && !shown.Contains(ShootoutTouch.ButtonBase + a) && a != InteractiveInput.Deke) { touchHeld[a] = false; releaseAt.Remove(a); repressAt.Remove(a); input.SetAction(a, false, true); }
        if (touch.Context != "carry" && swipe is { Done: false }) swipe = null;
    }

    // ---- mouse ----
    private bool lmb, rmb, mid, back, forward; private string mode = "none";
    private Vector2 mouse, origin; private double mouseAt = -1, lmbAt, tapUntil; private bool tap; private float far;
    internal Vector2 MousePosition => mouse;
    /// <summary>A mouse button over the rink in play (an emulated one from a touch screen is not a mouse).</summary>
    internal bool MouseButtonInput(InputEventMouseButton m, bool live)
    {
        if (m.Device == DeviceIdEmulation) return false;
        if (m.ButtonIndex is not (Godot.MouseButton.Left or Godot.MouseButton.Right or Godot.MouseButton.Middle or Godot.MouseButton.Xbutton1 or Godot.MouseButton.Xbutton2)) return false;
        if (m.Pressed)
        {
            if (!live || OverRink?.Invoke(m.Position) != true) return false;
            mouse = m.Position; mouseAt = now;
            switch (m.ButtonIndex)
            {
                case Godot.MouseButton.Left: lmb = true; mode = "pending"; origin = m.Position; lmbAt = now; far = 0; input.SetMouseSkill(0, 0, false); break;
                case Godot.MouseButton.Right: rmb = true; break;
                case Godot.MouseButton.Middle: mid = true; break;
                case Godot.MouseButton.Xbutton1: back = true; break;
                default: forward = true; break;
            }
        }
        else
        {
            bool held = m.ButtonIndex switch { Godot.MouseButton.Left => lmb, Godot.MouseButton.Right => rmb, Godot.MouseButton.Middle => mid, Godot.MouseButton.Xbutton1 => back, _ => forward };
            if (!held) return false;
            switch (m.ButtonIndex)
            {
                case Godot.MouseButton.Left:
                    // a quick click: still a shot (held a couple of frames so the rink sees the press and the release)
                    if (live && (mode == "pending" || (mode == "stick" && now - lmbAt < ClickMs && far < ClickPx))) { tapUntil = now + 50; tap = true; }
                    lmb = false; mode = "none"; input.SetMouseSkill(0, 0, false); break;
                case Godot.MouseButton.Right: rmb = false; break;
                case Godot.MouseButton.Middle: mid = false; break;
                case Godot.MouseButton.Xbutton1: back = false; break;
                default: forward = false; break;
            }
        }
        UpdateMouse(); return true;
    }
    internal bool MouseMotion(InputEventMouseMotion m)
    {
        if (m.Device == DeviceIdEmulation) return false;
        if (!lmb && OverRink?.Invoke(m.Position) != true) { return false; }
        mouse = m.Position; mouseAt = now;
        if (!lmb) return false;
        var d = m.Position - origin; far = Math.Max(far, d.Length());
        if (mode == "pending" && d.Length() > DragPx) mode = "stick";
        if (mode == "stick") { var v = ShootoutTouch.StickVector(d, MouseRadius); input.SetMouseSkill(v.X, v.Y, true); }
        UpdateMouse(); return true;
    }
    private void UpdateMouse()
    {
        if (lmb && mode == "pending" && now - lmbAt > MouseWaitMs) mode = "shot";
        bool shoot = (lmb && mode == "shot") || now < tapUntil || tap; tap = false;
        input.SetMouseAction(InteractiveInput.Shoot, shoot);
        input.SetMouseAction(InteractiveInput.Deke, mid || back);
        if (!ShootoutOnly) { input.SetMouseAction(InteractiveInput.Pass, rmb); input.SetMouseAction(InteractiveInput.Swap, forward); }
        Vector2? aim = mouseAt >= 0 && (now - mouseAt < AimMs || lmb || rmb) ? Pick?.Invoke(mouse) : null;
        input.SetAim(aim?.X, aim?.Y);
    }

    /// <summary>Lets everything go (a pause, a menu, the touch layer toggled, focus lost).</summary>
    internal void Clear()
    {
        Keys.Clear(); Fingers.Clear(); input.Clear(); Device = -1; lx = ly = rx = ry = 0; lt = rt = false;
        Array.Clear(touchHeld); downAt.Clear(); releaseAt.Clear(); repressAt.Clear(); callFlash.Clear(); swipe = null;
        lmb = rmb = mid = back = forward = false; mode = "none"; tap = false; tapUntil = 0; mouseAt = -1;
        touch.SetState(Vector2.Zero, false, false, false);
    }
}
