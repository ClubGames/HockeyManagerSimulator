using System;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Enables natural finger drag-scrolling (with momentum coasting) on every <see cref="ScrollContainer"/>
/// in the app, even when the finger starts on a button, card, or label inside the list.
/// Leaves taps, sliders, and the interactive match touch pad completely untouched.
/// </summary>
public partial class TouchScrollHelper : Node
{
    private const float DragDeadzonePx = 10f;
    private const float FlickMinSpeed = 110f;
    private const float Friction = 4.6f;

    private int _finger = -1;
    private Vector2 _startPos, _lastPos;
    private ulong _lastMs;
    private bool _dragging;
    private bool _horizontal;
    private ScrollContainer? _target;
    private float _velY, _velX;
    private ScrollContainer? _coast;
    private float _remX, _remY;

    public override void _Input(InputEvent e)
    {
        if (e is InputEventScreenTouch t)
        {
            if (t.Pressed)
            {
                if (_finger != -1) return;
                // Stop any ongoing momentum glide when the user touches the screen again.
                _velX = _velY = 0; _coast = null;
                var candidate = FindScrollAt(t.Position);
                if (candidate == null) return;
                _finger = t.Index;
                _startPos = _lastPos = t.Position;
                _lastMs = Time.GetTicksMsec();
                _target = candidate;
                _dragging = false;
                _remX = _remY = 0;
            }
            else if (t.Index == _finger)
            {
                if (_dragging && _target != null && IsInstanceValid(_target))
                {
                    // Start inertial coast only if the last move was recent and fast enough.
                    ulong age = Time.GetTicksMsec() - _lastMs;
                    if (age < 120)
                    {
                        if (_horizontal && Math.Abs(_velX) > FlickMinSpeed) _coast = _target;
                        else if (!_horizontal && Math.Abs(_velY) > FlickMinSpeed) _coast = _target;
                        else _velX = _velY = 0;
                    }
                    else _velX = _velY = 0;
                    GetViewport().SetInputAsHandled();
                }
                _finger = -1;
                _target = null;
                _dragging = false;
            }
        }
        else if (e is InputEventScreenDrag d && d.Index == _finger && _target != null)
        {
            if (!IsInstanceValid(_target) || !_target.IsVisibleInTree())
            {
                _finger = -1; _target = null; _dragging = false;
                return;
            }

            Vector2 total = d.Position - _startPos;
            bool canV = CanScrollY(_target);
            bool canH = CanScrollX(_target);

            if (!_dragging)
            {
                if (total.Length() < DragDeadzonePx) return;
                // Choose axis based on actual scrollable directions and dominant swipe vector.
                if (canV && canH) _horizontal = Math.Abs(total.X) > Math.Abs(total.Y);
                else if (canV && Math.Abs(total.Y) >= Math.Abs(total.X) * 0.7f) _horizontal = false;
                else if (canH && Math.Abs(total.X) >= Math.Abs(total.Y) * 0.7f) _horizontal = true;
                else
                {
                    // Gesture is perpendicular to this scroll container; walk up to a scrollable parent if any.
                    var parentScroll = FindScrollParent(_target, Math.Abs(total.X) > Math.Abs(total.Y));
                    if (parentScroll == null) { _finger = -1; _target = null; return; }
                    _target = parentScroll;
                    _horizontal = Math.Abs(total.X) > Math.Abs(total.Y);
                }
                _dragging = true;
                _lastPos = d.Position;
                _lastMs = Time.GetTicksMsec();
                // Cancel any pressed child button/focus hover so the swipe doesn't trigger a click on lift.
                var vp = GetViewport();
                vp.GuiReleaseFocus();
                var cancel = new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left,
                    Pressed = false,
                    Position = new Vector2(-10000, -10000),
                    GlobalPosition = new Vector2(-10000, -10000),
                };
                vp.PushInput(cancel);
                // Apply initial delta so the list follows the finger immediately.
                ApplyDelta(_target, _horizontal ? total.X : 0, _horizontal ? 0 : total.Y);
                vp.SetInputAsHandled();
                return;
            }

            ulong now = Time.GetTicksMsec();
            float dt = Math.Max(0.004f, (now - _lastMs) / 1000f);
            Vector2 delta = d.Position - _lastPos;
            _lastPos = d.Position;
            _lastMs = now;

            if (_horizontal)
            {
                float inst = -delta.X / dt;
                _velX = Mathf.Lerp(_velX, inst, 0.45f);
                _velY = 0;
                ApplyDelta(_target, delta.X, 0);
            }
            else
            {
                float inst = -delta.Y / dt;
                _velY = Mathf.Lerp(_velY, inst, 0.45f);
                _velX = 0;
                ApplyDelta(_target, 0, delta.Y);
            }
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (_coast == null || !IsInstanceValid(_coast) || !_coast.IsVisibleInTree())
        {
            _coast = null; _velX = _velY = 0;
            return;
        }
        float dt = (float)Math.Clamp(delta, 0, 0.05);
        float decay = MathF.Exp(-Friction * dt);
        if (_horizontal)
        {
            float step = _velX * dt;
            _velX *= decay;
            if (!StepScrollX(_coast, step) || Math.Abs(_velX) < 12f) { _coast = null; _velX = 0; }
        }
        else
        {
            float step = _velY * dt;
            _velY *= decay;
            if (!StepScrollY(_coast, step) || Math.Abs(_velY) < 12f) { _coast = null; _velY = 0; }
        }
    }

    private void ApplyDelta(ScrollContainer sc, float dx, float dy)
    {
        if (_horizontal) StepScrollX(sc, -dx);
        else StepScrollY(sc, -dy);
    }

    private bool StepScrollY(ScrollContainer sc, float px)
    {
        var bar = sc.GetVScrollBar();
        if (bar == null) return false;
        int max = (int)Math.Max(0, bar.MaxValue - bar.Page);
        if (max <= 0) return false;
        _remY += px;
        int whole = (int)_remY;
        if (whole == 0) return true;
        _remY -= whole;
        int prev = sc.ScrollVertical;
        int next = Math.Clamp(prev + whole, 0, max);
        sc.ScrollVertical = next;
        return next != prev;
    }

    private bool StepScrollX(ScrollContainer sc, float px)
    {
        var bar = sc.GetHScrollBar();
        if (bar == null) return false;
        int max = (int)Math.Max(0, bar.MaxValue - bar.Page);
        if (max <= 0) return false;
        _remX += px;
        int whole = (int)_remX;
        if (whole == 0) return true;
        _remX -= whole;
        int prev = sc.ScrollHorizontal;
        int next = Math.Clamp(prev + whole, 0, max);
        sc.ScrollHorizontal = next;
        return next != prev;
    }

    private static bool CanScrollY(ScrollContainer sc)
    {
        if (sc.VerticalScrollMode == ScrollContainer.ScrollMode.Disabled) return false;
        var bar = sc.GetVScrollBar();
        return bar != null && bar.MaxValue - bar.Page > 1;
    }

    private static bool CanScrollX(ScrollContainer sc)
    {
        if (sc.HorizontalScrollMode == ScrollContainer.ScrollMode.Disabled) return false;
        var bar = sc.GetHScrollBar();
        return bar != null && bar.MaxValue - bar.Page > 1;
    }

    private static ScrollContainer? FindScrollParent(Node from, bool wantX)
    {
        for (var n = from.GetParent(); n != null; n = n.GetParent())
            if (n is ScrollContainer sc && sc.IsVisibleInTree() && (wantX ? CanScrollX(sc) : CanScrollY(sc)))
                return sc;
        return null;
    }

    private ScrollContainer? FindScrollAt(Vector2 screenPos)
    {
        var vp = GetViewport();
        if (vp == null) return null;
        var hit = vp.GuiGetHoveredControl();
        // Skip drag-sensitive controls (sliders, touch button editor, match touch pad).
        if (hit is Slider or TouchPreview or ShootoutTouch or HScrollBar or VScrollBar) return null;
        // Walk up from hovered control if available (respects modal layers and z-order).
        if (hit != null && hit.IsVisibleInTree())
        {
            for (Node? n = hit; n != null; n = n.GetParent())
                if (n is ScrollContainer sc && sc.IsVisibleInTree() && (CanScrollY(sc) || CanScrollX(sc)))
                    return sc;
            return null;
        }
        // Fallback when GuiGetHoveredControl is null on raw touch down: check tree in reverse draw order.
        return SearchReverse(GetTree().Root, screenPos);
    }

    private static ScrollContainer? SearchReverse(Node node, Vector2 screenPos)
    {
        if (node is CanvasItem ci && !ci.Visible) return null;
        for (int i = node.GetChildCount() - 1; i >= 0; i--)
        {
            var found = SearchReverse(node.GetChild(i), screenPos);
            if (found != null) return found;
        }
        if (node is ScrollContainer sc && sc.IsVisibleInTree() && (CanScrollY(sc) || CanScrollX(sc)))
        {
            var local = sc.GetGlobalTransformWithCanvas().AffineInverse() * screenPos;
            if (new Rect2(Vector2.Zero, sc.Size).HasPoint(local)) return sc;
        }
        return null;
    }
}
