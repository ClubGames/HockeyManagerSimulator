using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
    private static ulong _t0, _last; private static long _frames0;
    /// <summary>The last second's line (empty before the first).</summary>
    internal static string Line { get; private set; } = "";
    /// <summary>Time.GetTicksMsec of the last line.</summary>
    internal static ulong At { get; private set; }
    internal static bool Fresh => Line.Length > 0 && Time.GetTicksMsec() - At < 2500;

    /* ---- the main thread's own sections (ms per drawn frame, the heaviest first) ---- */
    private static readonly Dictionary<string, double> Sections = new();
    private static int _gc0, _gc1, _gc2;
    internal readonly struct Section : IDisposable
    {
        private readonly string _name; private readonly long _t0;
        internal Section(string name) { _name = name; _t0 = Stopwatch.GetTimestamp(); }
        public void Dispose()
        {
            if (_name == null) return;
            double ms = Stopwatch.GetElapsedTime(_t0).TotalMilliseconds;
            Sections[_name] = Sections.GetValueOrDefault(_name) + ms;
        }
    }
    /// <summary>`using var _ = PerfMeter.Scope("name")`: the time to the end of the block counts to that section.</summary>
    internal static Section Scope(string name) => System.Threading.Thread.CurrentThread.ManagedThreadId == _mainThread ? new Section(name) : default;
    private static int _mainThread = -1;
    /// <summary>Called once on Godot's main thread (the sections count only there).</summary>
    internal static void OnMainThread() => _mainThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
    /// <summary>The last second's sections: "name ms" by weight.</summary>
    internal static string SectionsLine { get; private set; } = "";

    /// <summary>Called by the match screen every frame.</summary>
    internal static void Frame(Node screen)
    {
        ulong now = Time.GetTicksMsec();
        if (_t0 == 0 || now - _last > 5000) { Start(screen, now); return; }
        _last = now;
        double secs = (now - _t0) / 1000.0; if (secs < 1) return;
        long frames = Engine.GetFramesDrawn(); double drawn = Math.Max(1, frames - _frames0);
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
        SectionsLine = string.Join(" · ", Sections.OrderByDescending(e => e.Value).Take(8).Select(e => FormattableString.Invariant($"{e.Key} {e.Value / drawn:0.0}")));
        Sections.Clear();
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        Line += FormattableString.Invariant($" · сборки {g0 - _gc0}/{g1 - _gc1}/{g2 - _gc2} · мс/кадр: {SectionsLine}");
        _gc0 = g0; _gc1 = g1; _gc2 = g2;
        At = now; _t0 = now; _frames0 = frames;
    }
    private static void Start(Node screen, ulong now)
    {
        _t0 = _last = now; _frames0 = Engine.GetFramesDrawn(); InteractiveShootoutKernel.Stats.Take();
        Sections.Clear(); _gc0 = GC.CollectionCount(0); _gc1 = GC.CollectionCount(1); _gc2 = GC.CollectionCount(2);
        RenderingServer.ViewportSetMeasureRenderTime(screen.GetViewport().GetViewportRid(), true);
    }
}
