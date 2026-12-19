using System;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// Where a played match's frame goes, once a second: the frame rate, the rink's step on its thread (the JavaScript
/// interpreter and reading its state, per step, and steps per second — 60 keep the match in real time), how long the
/// screen waited for them per frame, the main thread's own work, and the 3D picture's CPU/GPU render times.
/// Shown by the FPS overlay in a match, written to the session trail, printed by the device smoke.
/// </summary>
internal static class PerfMeter
{
    private static ulong _t0, _last; private static ulong _frames0;
    /// <summary>The last second's line (empty before the first).</summary>
    internal static string Line { get; private set; } = "";
    /// <summary>Time.GetTicksMsec of the last line.</summary>
    internal static ulong At { get; private set; }
    internal static bool Fresh => Line.Length > 0 && Time.GetTicksMsec() - At < 2500;

    /// <summary>Called by the match screen every frame.</summary>
    internal static void Frame(Node screen)
    {
        ulong now = Time.GetTicksMsec();
        if (_t0 == 0 || now - _last > 2000) { Start(screen, now); return; }
        _last = now;
        double secs = (now - _t0) / 1000.0; if (secs < 1) return;
        ulong frames = Engine.GetFramesDrawn(); double drawn = Math.Max(1, frames - _frames0);
        var (ticks, js, parse, wait) = InteractiveShootoutKernel.Stats.Take();
        var root = screen.GetViewport().GetViewportRid();
        double gpu = RenderingServer.ViewportGetMeasuredRenderTimeGpu(root), cpu = RenderingServer.ViewportGetMeasuredRenderTimeCpu(root);
        string view = "";
        if (screen.FindChild("Rink3DViewport", true, false) is SubViewport sub)
        {
            var rid = sub.GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(rid, true);
            view = FormattableString.Invariant($" · 3D {sub.Size.X}×{sub.Size.Y} ЦП {RenderingServer.ViewportGetMeasuredRenderTimeCpu(rid):0.0} ГП {RenderingServer.ViewportGetMeasuredRenderTimeGpu(rid):0.0} мс");
        }
        Line = FormattableString.Invariant(
            $"{drawn / secs:0} к/с · шаг {js:0.0}+{parse:0.0} мс ×{ticks / secs:0}/с · ожидание {wait / drawn:0.0} мс/кадр · процесс {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:0.0} мс · экран ЦП {cpu:0.0} ГП {gpu:0.0} мс{view}");
        At = now; _t0 = now; _frames0 = frames;
    }
    private static void Start(Node screen, ulong now)
    {
        _t0 = _last = now; _frames0 = Engine.GetFramesDrawn(); InteractiveShootoutKernel.Stats.Take();
        RenderingServer.ViewportSetMeasureRenderTime(screen.GetViewport().GetViewportRid(), true);
    }
}
