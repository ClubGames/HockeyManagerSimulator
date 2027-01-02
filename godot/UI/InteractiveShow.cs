using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The played 3D match as a TV broadcast between the plays (LiveScene3D with liveShow.ts, the setting «Празднования и
/// повторы в 3D-матче»): after a goal the scorer in close-up while the match plays on, then the goal's replay; at a
/// stoppage now and then the replay of the big moment just before the whistle (a save, a shot off the post, a hit that
/// put a man down). The replays are the rink's own frames read again (kept here for the last 15 s), slow motion around
/// the key moment, the TV angles of LiveShow; the match waits meanwhile. «Пропустить ▸», Space, Enter or the pad's A.
/// </summary>
internal partial class InteractivePeriod
{
    private static readonly Dictionary<string, string> ReplayTitle = new()
    {
        ["goal"] = "Повтор гола", ["save"] = "Опасный момент", ["post"] = "Штанга!", ["hit"] = "Силовой приём", ["miss"] = "Опасный момент",
        ["penalty"] = "Нарушение", ["shootout"] = "Повтор буллита", ["pshot"] = "Штрафной бросок", // (RE_LABEL in full)
    };
    private const double ShowKeep = 15;
    private static readonly double ShowStep = OS.HasFeature("mobile") ? 1 / 20.0 : 1 / 30.0;
    private readonly List<(double Tau, JsonObject Frame)> showFrames = new();
    private readonly List<LiveShow.Play> showPlays = new();
    private readonly HashSet<double> showGoalsSeen = new();
    private bool showEnabled;
    private sealed class Tv
    {
        internal string Kind = "goal", Phase = "celebrate";
        internal double Real, GoalTau = double.NaN, PrevTau = double.NaN;
        internal LiveShow.Spec Spec = null!;
        internal int Side; internal string? Scorer;
        internal double Fx, Fz; internal bool FocusInit;
        internal LiveCameras.Pose Pose;
        /// <summary>The ruling from the penalty (the referee's decision: name, reason and length).</summary>
        internal (string Name, string Reason)? PenaltyCaption;
        /// <summary>The deciding referee of the penalty (a broadcast camera tracks him).</summary>
        internal (float X, float Z, float Heading)? Ref;
        /// <summary>A penalty shot (the caption and the ruling card treat it differently).</summary>
        internal bool PenaltyShot;
        /// <summary>The crew index of the deciding referee (the broadcast cameras and announces him).</summary>
        internal int RefIndex = -1;
        /// <summary>The infraction's signal (the referee's gesture during the call).</summary>
        internal string Gesture = "fist";
        /// <summary>The point the referee points at (centre ice for a penalty shot, else the penalty box).</summary>
        internal float BoxX; internal float BoxZ = 15.6f;
        /// <summary>The moment the penalised man first sat down in the box (s into the box phase).</summary>
        internal double? SeatedAt;
    }
    private Tv? tv;
    private double lastMomentClock = double.NegativeInfinity, stopSeen = double.NaN; private bool stopChecked;
    private readonly HashSet<double> shownPenalty = new();
    private Control? showOverlay; private Label? showChip, showName, showSub; private PanelContainer? showCard; private StyleBoxFlat? showCardStyle; private Godot.Button? showSkip;
    internal bool ShowRunning => tv != null;
    internal string? ShowPhase => tv?.Phase;
    private double LiveTau => state["tau"]?.GetValue<double>() ?? 0;

    /// <summary>Wanted: the setting on, the 3D picture, the play itself (not the shootout, not an online match).</summary>
    private double trailClock = -1;
    /// <summary>The session trail (a native crash cannot be caught: the next start shows these lines): the match on the
    /// ice every 10 s with the frame rate and the memory, so a phone that closes the game says when and how full.</summary>
    private void TrailTick(double delta)
    {
        if (trailClock < 0) { trailClock = 0; SessionTrail.Mark($"матч: игра пошла ({(view3d ? "3D" : "2D")}{(showEnabled && view3d ? ", повторы вкл." : "")})"); }
        trailClock += Math.Max(0, delta);
        if (trailClock < 10) return;
        trailClock -= 10;
        double mb(double b) => b / 1048576.0;
        SessionTrail.Mark(FormattableString.Invariant($"матч: {LiveTau:0} с льда, {Godot.Engine.GetFramesPerSecond():0} к/с, память {mb(OS.GetStaticMemoryUsage()):0} МБ + .NET {mb(GC.GetTotalMemory(false)):0} МБ, видео {mb(Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed)):0} МБ; {PerfMeter.Line}"));
    }
    private bool ShowWanted() => !showBroken && showEnabled && view3d && !Online && !failed && !Ended;
    private int _soAttemptsSeen = -1;
    private void ShowShootoutAttempt(int side, string? shooter, bool goal, int round)
    {
        if (showBroken || !showEnabled || !view3d || Online || failed || Ended) return;
        double tau = LiveTau;
        double fromTau = Math.Max(showFrames.Count > 0 ? showFrames[0].Tau : tau - 4.0, tau - 4.2);
        if (showFrames.Count < 8 || tau - fromTau < 0.8) return;
        if (tv != null) EndShow();
        double netX = (side == 0 ? 1 : -1) * LiveShow.NetX;
        string lbl = goal ? $"БУЛЛИТ · Р{round} · ГОЛ!" : $"БУЛЛИТ · Р{round} · СЕЙВ / ПРОМАХ";
        var spec = LiveShow.GoalReplay(tau, netX, lbl, shooter);
        tv = new Tv { Kind = "shootout", Phase = "replay", GoalTau = tau, Side = side, Scorer = shooter, Spec = spec };
        rink3d.CelebrateCamera = false; rink3d.Driven = true; rink3d.ResetMotion();
        var show = tv; rink3d.PoseOverride = _ => show.Pose;
        BuildShowOverlay(); UpdateShowOverlay();
    }

    /// <summary>After each tick: the frame (every 1/30 s of rink time, for the last 15 s) and the plays worth a replay.</summary>
    /// <summary>A failure of the broadcast never stops the match: the replays switch off for the rest of it.</summary>
    private bool showBroken;
    private void ShowFailed(Exception e)
    {
        showBroken = true; GD.PushError("Live replays off: " + e); SessionTrail.Mark("повторы выключены из-за ошибки: " + e.Message);
        try { EndShow(); } catch (Exception again) { GD.PushError("Live replays: " + again.Message); tv = null; }
    }
    private void ShowRecord() { if (showBroken) return; try { ShowRecordCore(); } catch (Exception e) { ShowFailed(e); } }
    private void ShowGoal(int side) { if (showBroken) return; try { ShowGoalCore(side); } catch (Exception e) { ShowFailed(e); } }
    private bool ShowProcess(double delta) { if (showBroken) return false; try { return ShowProcessCore(delta); } catch (Exception e) { ShowFailed(e); return false; } }
    private void ShowRecordCore()
    {
        if (!showEnabled || !view3d || Online) { if (showFrames.Count > 0) { showFrames.Clear(); showPlays.Clear(); } return; }
        double tau = LiveTau;
        if (showFrames.Count > 0 && tau < showFrames[^1].Tau - 1e-9) { showFrames.Clear(); showPlays.Clear(); showGoalsSeen.Clear(); }
        if (state["frame"] is JsonObject frame && (showFrames.Count == 0 || tau - showFrames[^1].Tau >= ShowStep - 1e-9))
        {
            // Each tick produces a fresh immutable JsonObject from Jint; avoid DeepClone() 30×/s (huge mobile GC win).
            showFrames.Add((tau, frame));
            int drop = 0; while (drop < showFrames.Count - 2 && tau - showFrames[drop].Tau > ShowKeep) drop++;
            if (drop > 0) showFrames.RemoveRange(0, drop);
        }
        if (state["plays"] is JsonArray plays)
            for (int pi = 0; pi < plays.Count; pi++)
            {
                var q = plays[pi];
                if (q?["tau"] is not JsonValue tv || !tv.TryGetValue<double>(out double pt)) continue;
                string kind = Str(q["kind"]), text = Str(q["text"]); string? player = Str(q["player"]) is { Length: > 0 } s ? s : null;
                if (showPlays.Count > 0 && pt < showPlays[^1].Tau - 1e-9) continue;
                bool dup = false;
                for (int j = showPlays.Count - 1; j >= 0; j--)
                {
                    var o = showPlays[j];
                    if (o.Tau < pt - 1e-9) break;
                    if (Math.Abs(o.Tau - pt) < 1e-9 && o.Kind == kind && o.Text == text) { dup = true; break; }
                }
                if (dup) continue;
                int? side = q["side"] is JsonValue sv && sv.TryGetValue<int>(out int si) && si is 0 or 1 ? si : null;
                showPlays.Add(new LiveShow.Play(pt, kind, text, player, side));
            }
        while (showPlays.Count > 0 && tau - showPlays[0].Tau > ShowKeep + 10) showPlays.RemoveAt(0);
    }

    private JsonObject? ShowFrameAt(double tau)
    {
        int n = showFrames.Count; if (n == 0) return null;
        if (tau <= showFrames[0].Tau) return showFrames[0].Frame;
        if (tau >= showFrames[n - 1].Tau) return showFrames[n - 1].Frame;
        int lo = 0, hi = n - 1;
        while (hi - lo > 1) { int m = (lo + hi) >> 1; if (showFrames[m].Tau <= tau) lo = m; else hi = m; }
        var (ta, a) = showFrames[lo]; var (tb, b) = showFrames[hi];
        double u = tb > ta ? (tau - ta) / (tb - ta) : 0;
        if (u < .02) return a; if (u > .98) return b;
        var o = (JsonObject)a.DeepClone();
        static double D(JsonNode? n) => n is JsonValue v && v.TryGetValue<double>(out var d) ? d : double.NaN;
        static void Mix(JsonNode? into, JsonNode? to, double k, params string[] keys)
        {
            if (into is not JsonObject x || to is not JsonObject y) return;
            foreach (var key in keys) { double p = D(x[key]), q = D(y[key]); if (double.IsFinite(p) && double.IsFinite(q) && Math.Abs(q - p) < 25) x[key] = p + (q - p) * k; }
        }
        Mix(o["puck"], b["puck"], u, "x", "y", "h");
        if (o["skaters"] is JsonArray sa && b["skaters"] is JsonArray sb)
        {
            var next = new Dictionary<string, JsonNode?>();
            foreach (var s in sb) if (Str(s?["id"]) is { Length: > 0 } id) next[id] = s;
            foreach (var s in sa) if (Str(s?["id"]) is { Length: > 0 } id && next.TryGetValue(id, out var t))
            {
                Mix(s?["pos"], t?["pos"], u, "x", "y");
                // Interpolate heading by shortest angle instead of linearly (avoids collapsing through (0,0) on sharp turns).
                if (s?["dir"] is JsonObject da && t?["dir"] is JsonObject db)
                {
                    double ax = D(da["x"]), ay = D(da["y"]), bx = D(db["x"]), by = D(db["y"]);
                    if (double.IsFinite(ax) && double.IsFinite(ay) && double.IsFinite(bx) && double.IsFinite(by)
                        && (ax * ax + ay * ay > 1e-4) && (bx * bx + by * by > 1e-4))
                    {
                        float ang = Mathf.LerpAngle(Mathf.Atan2((float)ay, (float)ax), Mathf.Atan2((float)by, (float)bx), (float)u);
                        da["x"] = Math.Cos(ang); da["y"] = Math.Sin(ang);
                    }
                    else Mix(da, db, u, "x", "y");
                }
            }
        }
        return o;
    }
    private static (double X, double Z) WorldOf(JsonNode? p) =>
        p is JsonObject o && o["x"] is JsonValue x && o["y"] is JsonValue y ? ((x.GetValue<double>() - 50) * .6, (y.GetValue<double>() - 50) * .3) : (0, 0);

    /// <summary>A goal on the scoreboard: the scorer in close-up (the match plays on), then its replay.</summary>
    private void ShowGoalCore(int side)
    {
        if (!ShowWanted() || !CleanByDefaultOrSmoke || tv != null && tv.Phase == "replay") return;
        double tau = LiveTau;
        var play = showPlays.LastOrDefault(p => p.Kind == "goal" && tau - p.Tau < 1.5);
        double goalTau = play?.Tau ?? tau;
        if (!showGoalsSeen.Add(Math.Round(goalTau, 3))) return;
        var at = WorldOf(ShowFrameAt(goalTau)?["puck"]);
        double netX = (at.X >= 0 ? 1 : -1) * LiveShow.NetX;
        if (tv != null) EndShow();
        tv = new Tv { Kind = "goal", Phase = "celebrate", GoalTau = goalTau, Side = side, Scorer = play?.Player, Spec = LiveShow.GoalReplay(goalTau, netX, play?.Text ?? "ГОЛ!", play?.Player) };
        rink3d.SetScorer(play?.Player); rink3d.CelebrateCamera = true; SessionTrail.Mark("повтор: празднование гола");
        BuildShowOverlay(); UpdateShowOverlay();
    }
    private bool CleanByDefaultOrSmoke => CleanByDefault || showSmoke;
    private bool showSmoke;

    private void StartReplay()
    {
        if (tv == null) return;
        SessionTrail.Mark(tv.Kind == "goal" ? "повтор: повтор гола" : "повтор: момент " + tv.Spec.Kind);
        tv.Phase = "replay"; tv.Real = 0; tv.PrevTau = double.NaN; tv.FocusInit = false;
        rink3d.CelebrateCamera = false; rink3d.Driven = true; rink3d.ResetMotion();
        var show = tv; rink3d.PoseOverride = _ => show.Pose;
        UpdateShowOverlay();
    }
    private void EndShow()
    {
        if (tv == null) return;
        bool wasShootout = tv.Kind == "shootout";
        tv = null; SessionTrail.Mark("повтор: конец");
        rink3d.CelebrateCamera = false; rink3d.PoseOverride = null; rink3d.Driven = false; rink3d.ClockUsec = null; rink3d.ResetMotion(); rink3d.ReplayGoal(-1, -1, null); rink3d.RequestFaceoff();
        if (showOverlay != null) showOverlay.Visible = false;
        accumulator = 0; ClearInput();
        if (wasShootout && !Ended && !failed && state != null && Str(state["kind"]) == "so")
            FastForwardShootoutPrep();
        if (state != null) { rink.SetFrame(state["frame"] as JsonObject, state["aim"] as JsonObject); if (view3d) PushFrame3D(); }
    }
    /// <summary>Advance past the empty skate-off/drop prep after a shootout replay so the puck is already centered
    /// and the next shooter is ready the instant the replay finishes.</summary>
    private const string NeutralPad = "{\"mx\":0,\"my\":0,\"sprint\":false,\"shoot\":false,\"deke\":false,\"pass\":false,\"swap\":false,\"faceoff\":false}";
    private void FastForwardShootoutPrep()
    {
        int prevAttempts = (state["attempts"] as JsonArray)?.Count ?? 0;
        for (int i = 0; i < 60 * 14 && !Ended && !failed; i++)
        {
            var so = state["shootout"];
            if (so?["live"] != null) break;
            if (so?["next"] == null) break;
            if (((state["attempts"] as JsonArray)?.Count ?? 0) != prevAttempts) break;
            state = game.Tick(Online ? IdlePad : NeutralPad);
        }
        _soAttemptsSeen = (state["attempts"] as JsonArray)?.Count ?? _soAttemptsSeen;
    }
    private void SkipShow() { if (tv != null) EndShow(); }

    /// <summary>Space, Enter or the pad's A skips the celebration or the replay (Esc still pauses).</summary>
    private bool ShowInput(InputEvent e)
    {
        if (tv == null || paused) return false;
        bool skip = (e is InputEventKey k && k.Pressed && !k.Echo && (k.Keycode is Key.Space or Key.Enter or Key.KpEnter || k.PhysicalKeycode is Key.Space or Key.Enter))
            || (e is InputEventJoypadButton j && j.Pressed && j.ButtonIndex == JoyButton.A);
        if (!skip) return false;
        SkipShow(); GetViewport().SetInputAsHandled(); return true;
    }

    /// <summary>Each frame (not paused): the celebration's end, a stoppage's moment, the replay's clock. True while a
    /// replay holds the match.</summary>
    private bool ShowProcessCore(double delta)
    {
        if (tv != null && !ShowWanted()) EndShow();
        double dt = Math.Clamp(delta, 0, .1), liveTau = LiveTau;
        if (tv == null && ShowWanted() && CleanByDefaultOrSmoke && Str(state["kind"]) != "so") MaybePenalty(liveTau);
        if (tv == null && ShowWanted() && CleanByDefaultOrSmoke && Str(state["kind"]) != "so") MaybeMoment(liveTau);
        if (tv == null) return false;
        tv.Real += dt;
        if (tv.Phase == "celebrate")
        {
            if (liveTau >= tv.GoalTau + LiveShow.GoalCelebrate || tv.Real > 7) StartReplay();
            else return false;
        }
        if (tv.Phase == "call")
        {
            // the referee's ruling on camera (the clock held): the arm up, the signal of the infraction, the point
            // at the box — then the infraction's replay.
            var cur = rink3d.RefNearWorld(new Vector3((float)tv.Fx, 0, (float)tv.Fz));
            var r = (cur ?? tv.Ref) ?? ((float)tv.Fx, (float)tv.Fz, 0f);
            tv.Pose = LiveShow.PenaltyCallPose(r.X, r.Z, r.Heading, tv.Real);
            rink3d.PoseOverride = _ => tv.Pose;
            rink3d.AnnouncePenalty(tv.RefIndex, tv.Real, tv.Gesture, tv.BoxX, tv.BoxZ);
            UpdateShowOverlay();
            if (tv.Real >= LiveShow.PenaltyAnnounceLength) StartReplay();
            return true; // (the match is held during the call)
        }
        if (tv.Phase == "box")
        {
            // the man skates to the box (the clock runs): the camera follows him
            var p = tv.Scorer is string pid && rink3d.PlayerPos(pid) is Vector3 pos ? pos : new Vector3(tv.BoxX, 0, tv.BoxZ);
            double k = 1 - Math.Exp(-dt * 3.5);
            if (!tv.FocusInit) { tv.Fx = p.X; tv.Fz = p.Z; tv.FocusInit = true; }
            else { tv.Fx += (p.X - tv.Fx) * k; tv.Fz += (p.Z - tv.Fz) * k; }
            tv.Pose = LiveShow.BoxCameraPose(tv.Fx, tv.Fz);
            rink3d.PoseOverride = _ => tv.Pose;
            UpdateShowOverlay();
            if (tv.Scorer is string sp && rink3d.PlayerSeated(sp)) tv.SeatedAt ??= tv.Real;
            if (tv.SeatedAt is double sat && tv.Real - sat > 0.7 || tv.Real >= 8.0) { EndShow(); return false; }
            return false; // (the match runs in the box phase)
        }
        double len = LiveShow.Length(tv.Spec);
        if (tv.Real >= len || showFrames.Count == 0)
        {
            if (tv.Kind == "penalty" && !tv.PenaltyShot)
            {
                // The replay held the match and owned the 3D clock.  The box phase is live again: restore the
                // current live frame before following the penalised man, rather than leaving the view driven by
                // the last historical replay frame (which would freeze its camera and rig animation).
                tv.Phase = "box"; tv.Real = 0; tv.FocusInit = false; tv.SeatedAt = null; tv.PrevTau = double.NaN;
                rink3d.Driven = false; rink3d.ClockUsec = null; rink3d.ResetMotion(); rink3d.ReplayGoal(-1, -1, null);
                if (state != null) { rink.SetFrame(state["frame"] as JsonObject, state["aim"] as JsonObject); if (view3d) PushFrame3D(); }
                rink3d.PoseOverride = _ => tv.Pose;
                UpdateShowOverlay();
                return false;
            }
            EndShow(); return false;
        }
        double tau = LiveShow.Tau(tv.Spec, tv.Real);
        var frame = ShowFrameAt(tau);
        if (frame == null) { EndShow(); return false; }
        var pw = WorldOf(frame["puck"]);
        if (!tv.FocusInit) { tv.Fx = pw.X; tv.Fz = pw.Z; tv.FocusInit = true; }
        else { double k = 1 - Math.Exp(-dt * 4.5); tv.Fx += (pw.X - tv.Fx) * k; tv.Fz += (pw.Z - tv.Fz) * k; }
        tv.Pose = LiveShow.Camera(tv.Spec, tau, tv.Fx, tv.Fz);
        double step = double.IsNaN(tv.PrevTau) ? 0 : Math.Max(0, tau - tv.PrevTau); tv.PrevTau = tau;
        rink3d.ClockUsec = 1_000_000UL + (ulong)Math.Round(Math.Max(0, tau) * 1e6);
        if (tv.Kind == "goal") rink3d.ReplayGoal(tv.Side, tau - tv.GoalTau, tv.Scorer); else rink3d.ReplayGoal(-1, -1, null);
        rink3d.SetFrame(frame, null); rink3d.Drive(step);
        rink.SetFrame(frame, null);
        UpdateShowOverlay();
        return true;
    }

    /// <summary>The referee's ruling broadcast: on a penalty, the deciding referee on camera (the match runs on, the
    /// officials signal live), a ruling card above the picture, then the infraction's replay. One penalty per call.</summary>
    private void MaybePenalty(double liveTau)
    {
        for (int i = showPlays.Count - 1; i >= 0; i--)
        {
            var p = showPlays[i];
            if (liveTau - p.Tau > 1.5) return;
            if (p.Kind != "penalty" || p.Text.StartsWith("Отложенный", StringComparison.Ordinal) || p.Tau > liveTau) continue;
            if (shownPenalty.Contains(Math.Round(p.Tau, 3))) continue;
            double? inf = null;
            for (int j = i - 1; j >= 0 && showPlays[j].Tau > p.Tau - 40; j--)
            { var q = showPlays[j]; if (q.Kind == "penalty" && q.Text.StartsWith("Отложенный", StringComparison.Ordinal) && q.Player == p.Player) { inf = q.Tau; break; } }
            bool ps = p.Text.StartsWith("Штрафной бросок", StringComparison.Ordinal);
            shownPenalty.Add(Math.Round(p.Tau, 3));
            Vector3 anchor = Vector3.Zero;
            var frame = ShowFrameAt(p.Tau);
            if (frame is JsonObject fr)
            {
                JsonNode? at = null;
                if (p.Player is string pid && fr["skaters"] is JsonArray sk)
                    foreach (var s in sk) { if (Str(s?["id"]) == pid) { at = s?["pos"]; break; } }
                at ??= fr["puck"];
                var w = WorldOf(at); anchor = new Vector3((float)w.X, 0, (float)w.Z);
            }
            int refIndex = rink3d.RefIndexNearWorld(anchor);
            tv = new Tv
            {
                Kind = "penalty", Phase = "call", GoalTau = p.Tau, Side = p.Side ?? 0, Scorer = p.Player,
                Fx = anchor.X, Fz = anchor.Z,
                Spec = LiveShow.PenaltyReplay(p.Tau, inf, p.Text, p.Player),
                PenaltyCaption = ps ? LiveShow.PenaltyShotCaption(p.Text) : LiveShow.PenaltyCaption(p.Text),
                Ref = rink3d.RefNearWorld(anchor), RefIndex = refIndex,
                Gesture = OfficialCrew.PenaltyGesture(p.Text),
                BoxX = ps ? 0f : (p.Side == 1 ? 2.6f : -2.6f), BoxZ = ps ? 0f : 15.6f, PenaltyShot = ps,
            };
            BuildShowOverlay(); UpdateShowOverlay();
            return;
        }
    }

    /// <summary>A stoppage (the frames' `stopped`) after a moment worth it, at most every 150 s of the game clock.</summary>
    private void MaybeMoment(double liveTau)
    {
        bool stopped = state["frame"]?["stopped"]?.GetValue<bool>() == true;
        if (!stopped) { stopSeen = double.NaN; return; }
        if (double.IsNaN(stopSeen)) { stopSeen = liveTau; stopChecked = false; return; }
        if (stopChecked || liveTau - stopSeen <= .9) return;
        stopChecked = true;
        double clock = state["clock"]?.GetValue<double>() ?? double.NaN;
        bool due = double.IsNaN(clock) || clock - lastMomentClock >= LiveShow.MomentGap || clock < lastMomentClock;
        if (!due) return;
        var m = LiveShow.Pick(showPlays, stopSeen - 9, stopSeen + .3);
        if (m == null)
        {
            // Also offer slow-motion TV replays of penalties when no bigger chance occurred right before the whistle.
            // (One already shown as the referee's call in the same stretch is not re-shown as a moment.)
            var pen = showPlays.LastOrDefault(p => p.Tau > stopSeen - 9 && p.Tau <= stopSeen + .3 && p.Kind == "penalty"
                && !shownPenalty.Contains(Math.Round(p.Tau, 3)));
            if (pen != null) m = new LiveShow.Moment(pen, "penalty", 2.0);
        }
        if (m == null || ShowFrameAt(m.Play.Tau - 3.8) == null || showFrames[0].Tau > m.Play.Tau - 2) return;
        var pk = WorldOf(ShowFrameAt(m.Play.Tau)?["puck"]);
        tv = new Tv { Kind = "moment", Spec = LiveShow.MomentReplay(m, (pk.X >= 0 ? 1 : -1) * LiveShow.NetX, stopSeen + .8) };
        if (!double.IsNaN(clock)) lastMomentClock = clock;
        BuildShowOverlay(); StartReplay();
    }

    private void BuildShowOverlay()
    {
        if (showOverlay != null) { showOverlay.Visible = true; return; }
        showOverlay = new Control { Name = "ShowOverlay", MouseFilter = MouseFilterEnum.Ignore };
        showOverlay.SetAnchorsPreset(LayoutPreset.FullRect);
        rinkArea.AddChild(showOverlay);
        var top = new MarginContainer { Name = "ShowTop", MouseFilter = MouseFilterEnum.Ignore };
        top.SetAnchorsPreset(LayoutPreset.TopRight); top.GrowHorizontal = GrowDirection.Begin;
        foreach (var side in new[] { "left", "right", "top" }) top.AddThemeConstantOverride("margin_" + side, 12);
        showOverlay.AddChild(top);
        showSkip = Button("Пропустить ▸"); showSkip.Name = "ShowSkip"; showSkip.FocusMode = FocusModeEnum.None; showSkip.Pressed += SkipShow;
        top.AddChild(showSkip);
        // Place the replay pill cleanly at bottom-left right above the lower-third card so it NEVER overlaps the scorebug!
        var bottom = new MarginContainer { Name = "ShowBottom", MouseFilter = MouseFilterEnum.Ignore };
        bottom.SetAnchorsPreset(LayoutPreset.BottomLeft); bottom.GrowVertical = GrowDirection.Begin;
        foreach (var side in new[] { "left", "bottom" }) bottom.AddThemeConstantOverride("margin_" + side, 14);
        showOverlay.AddChild(bottom);
        var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; stack.AddThemeConstantOverride("separation", 6);
        bottom.AddChild(stack);
        var chip = new PanelContainer { Name = "ShowChipPanel", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        var chipStyle = new StyleBoxFlat { BgColor = new Color(0.76f, 0.12f, 0.16f, 0.94f), BorderColor = new Color(1, 1, 1, 0.25f), ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 3, ContentMarginBottom = 3 };
        chipStyle.SetCornerRadiusAll(999); chipStyle.SetBorderWidthAll(1);
        chip.AddThemeStyleboxOverride("panel", chipStyle);
        showChip = Label("", 11, Colors.White, true); showChip.Name = "ShowChip"; showChip.AutowrapMode = TextServer.AutowrapMode.Off; showChip.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        chip.AddChild(showChip); stack.AddChild(chip);
        showCard = new PanelContainer { Name = "ShowCard", MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(220, 0) };
        showCardStyle = new StyleBoxFlat { BgColor = new Color(0.03f, 0.06f, 0.11f, 0.92f), BorderColor = new Color(1, 1, 1, 0.12f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 8, ContentMarginBottom = 8, ShadowColor = new Color(0, 0, 0, 0.5f), ShadowSize = 14 };
        showCardStyle.SetCornerRadiusAll(10); showCardStyle.SetBorderWidthAll(1); showCardStyle.BorderWidthLeft = 4;
        showCard.AddThemeStyleboxOverride("panel", showCardStyle);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 2); showCard.AddChild(col);
        showName = Label("", 17, Text, true); showName.Name = "ShowName"; showName.AutowrapMode = TextServer.AutowrapMode.Off;
        showSub = Label("", 11, Muted); showSub.Name = "ShowSub"; showSub.AutowrapMode = TextServer.AutowrapMode.Off;
        col.AddChild(showName); col.AddChild(showSub);
        stack.AddChild(showCard);
    }
    private void UpdateShowOverlay()
    {
        if (tv == null || showOverlay == null || showChip == null || showCard == null) return;
        showOverlay.Visible = true;
        var who = tv.Spec.Player is string id ? metadata["players"]?[id] : null;
        string number = who?["number"] is JsonValue nv ? nv.ToJsonString().Trim('"') : "";
        string? named = who == null ? null : (number.Length > 0 && number != "null" ? "#" + number + " " : "") + Str(who["name"], "Игрок");
        var team = metadata[tv.Side == 1 ? "away" : "home"];
        if (tv.Kind == "penalty")
        {
            // the referee's ruling card: whose call, the ruling (length / ДдКМ / матч-штраф)
            showChip!.Text = tv.Phase == "box" ? "ШТРАФНАЯ СКАМЬЯ" : tv.PenaltyShot ? "ШТРАФНОЙ БРОСОК" : "УДАЛЕНИЕ";
            showName!.Text = tv.PenaltyCaption?.Name ?? named ?? "";
            showSub!.Text = tv.PenaltyCaption?.Reason ?? "";
            showCard!.Visible = true;
            showCardStyle!.BorderColor = new Color(.72f, .11f, .11f);
            return;
        }
        if (tv.Phase == "celebrate")
        {
            showChip.Text = "ГОЛ!";
            showName!.Text = named ?? System.Text.RegularExpressions.Regex.Replace(tv.Spec.Text, @"^ГОЛ!\s*", "");
            showSub!.Text = Str(team?["name"], tv.Side == 1 ? "Гости" : "Хозяева");
            showCardStyle!.BorderColor = RinkPainter.KitsFrom(metadata)[tv.Side == 1 ? 1 : 0].Jersey; showCard.Visible = true;
        }
        else
        {
            bool slow = LiveShow.Slow(tv.Spec, double.IsNaN(tv.PrevTau) ? tv.Spec.From : tv.PrevTau);
            showChip.Text = tv.Kind == "shootout"
                ? "● " + tv.Spec.Text + (slow ? " · ПОВТОР" : "")
                : "● " + ReplayTitle.GetValueOrDefault(tv.Spec.Kind, "Повтор").ToUpperInvariant() + (slow ? " · ЗАМЕДЛЕНИЕ" : "");
            string? line = tv.Kind is "goal" or "shootout" ? named : tv.Spec.Text;
            showCard.Visible = !string.IsNullOrEmpty(line);
            showName!.Text = line ?? ""; showSub!.Text = tv.Kind is "goal" or "shootout" ? Str(team?["name"], "") : "";
            showCardStyle!.BorderColor = tv.Kind is "goal" or "shootout" ? RinkPainter.KitsFrom(metadata)[tv.Side == 1 ? 1 : 0].Jersey : new Color(.72f, .11f, .11f);
        }
    }

    /// <summary>Review picture (CI): 0 the scorer's celebration, 1 the goal's replay along the build-up, 2 its slow
    /// close-up at the net, 3 a save's replay at a stoppage; −1 back to the match as it was.</summary>
    internal bool ShowForCapture(int step)
    {
        if (step < 0) { EndShow(); showSmoke = false; ApplyViewSettings(PreviewSettingsStore.Open()); return true; }
        showSmoke = true; showEnabled = true; SetView3D(true);
        if (step == 0)
        {
            EndShow(); showFrames.Clear(); showPlays.Clear(); showGoalsSeen.Clear();
            for (int i = 0; i < 9 * 60 && !Ended && !failed && !Break; i++) { state = game.Tick(input.NextPad()); ShowRecord(); }
            UpdateState(); if (showFrames.Count < 100) return false;
            string? scorer = (state["frame"]?["skaters"] as JsonArray)?.OfType<JsonObject>()
                .Where(o => o["side"]?.GetValue<int>() == 0 && o["goalie"]?.GetValue<bool>() != true && o["box"]?.GetValue<bool>() != true)
                .Select(o => Str(o["id"])).FirstOrDefault(id => id.Length > 0);
            showPlays.Add(new LiveShow.Play(LiveTau - .1, "goal", "ГОЛ!", scorer));
            ShowGoal(0); if (tv?.Phase != "celebrate") return false;
            rink3d.SetScorer(scorer); PushFrame3D(); return true;
        }
        if (step is 1 or 2)
        {
            if (tv == null) return false;
            if (tv.Phase != "replay") StartReplay();
            double real = step == 1 ? 1.2 : (tv.Spec.Key - 1 - tv.Spec.From) + .35;
            tv.Real = real - 1 / 60.0; tv.FocusInit = false; return ShowProcess(1 / 60.0);
        }
        EndShow(); showPlays.RemoveAll(p => p.Kind == "goal"); // (the celebration's goal may still be in the window)
        showPlays.Add(new LiveShow.Play(LiveTau - 1.4, "save", "Сейв! Вратарь выручает", null));
        stopSeen = LiveTau - 1.5; stopChecked = false; lastMomentClock = double.NegativeInfinity;
        var frame = state["frame"] as JsonObject; bool was = frame?["stopped"]?.GetValue<bool>() == true;
        if (frame != null) frame["stopped"] = true;
        MaybeMoment(LiveTau);
        if (frame != null && !was) frame.Remove("stopped");
        if (tv?.Kind != "moment") return false;
        tv.Real = (tv.Spec.Key - 1 - tv.Spec.From) + .3; tv.FocusInit = false; return ShowProcess(1 / 60.0);
    }

    /// <summary>The emulator run: `frames` engine frames of the match as a phone runs them (the broadcast's own replays
    /// included, as on a phone), drawn as one; a line of where it is.</summary>
    internal string DevicePlayForSmoke(int frames)
    {
        for (int i = 0; i < frames && !Ended && !failed; i++)
        {
            if (Break || paused) break;
            _Process(1 / 60.0 + 1e-9);
        }
        var sc = state["score"] as JsonArray;
        return FormattableString.Invariant($"tau {LiveTau:0.0}, clock {state["clock"]?.GetValue<double>() ?? 0:0}, score {sc?[0]}:{sc?[1]}, {(tv == null ? "live" : tv.Kind + " " + tv.Phase)}, frames kept {showFrames.Count}, plays {showPlays.Count}{(Break ? ", break" : "")}{(paused ? ", paused" : "")}{(failed ? ", FAILED " + status.Text : "")}{(showBroken ? ", replays broken" : "")}");
    }

    /// <summary>Smoke: frames recorded, a goal's celebration then its replay (the match held, the camera the TV one, the
    /// frames read back in slow motion), the skip; a stoppage's moment replay.</summary>
    private string ShowSmokeRun()
    {
        bool was = view3d, enabled = showEnabled; showSmoke = true; showEnabled = true; SetView3D(true);
        try
        {
            showFrames.Clear(); showPlays.Clear(); showGoalsSeen.Clear();
            // a recorded stretch: 12 s of the real frames
            for (int i = 0; i < 12 * 60 + 5 && !Ended && !failed && !Break; i++) { state = game.Tick(input.NextPad()); ShowRecord(); }
            UpdateState();
            if (showFrames.Count < 200) throw new Exception("Show: frames not recorded: " + showFrames.Count);
            double tau = LiveTau, span = tau - showFrames[0].Tau;
            if (span > ShowKeep + .1 || span < 10) throw new Exception("Show: wrong kept span " + span);
            // a goal: the celebration (the match plays on), then the replay holds it
            showPlays.Add(new LiveShow.Play(tau - .2, "goal", "ГОЛ! Тест", null));
            ShowGoal(0);
            if (tv?.Phase != "celebrate" || !rink3d.CelebrateCamera || showOverlay?.Visible != true || showChip?.Text != "ГОЛ!") throw new Exception("Show: celebration did not start");
            if (ShowProcess(1 / 60.0)) throw new Exception("Show: celebration held the match");
            tv.Real = 7.1; ShowProcess(1 / 60.0);
            if (tv?.Phase != "replay" || !rink3d.Driven || rink3d.PoseOverride == null) throw new Exception("Show: replay did not start");
            double before = LiveTau;
            int frames = 0; double slowSeen = 0;
            while (tv != null && frames < 2000) { if (!ShowProcess(1 / 60.0) && tv != null) throw new Exception("Show: replay did not hold"); frames++; if (tv != null && showChip!.Text.Contains("ЗАМЕДЛЕНИЕ")) slowSeen++; }
            if (tv != null) throw new Exception("Show: replay did not end");
            if (LiveTau != before) throw new Exception("Show: the match moved during the replay");
            double expect = LiveShow.Length(LiveShow.GoalReplay(tau - .2, LiveShow.NetX, "", null)) * 60;
            if (Math.Abs(frames - expect) > 3) throw new Exception($"Show: replay ran {frames} frames, expected {expect:0}");
            if (slowSeen < 60) throw new Exception("Show: no slow motion");
            if (rink3d.Driven || rink3d.PoseOverride != null || showOverlay.Visible) throw new Exception("Show: replay did not hand back");
            // skip
            showPlays.Add(new LiveShow.Play(LiveTau - .1, "goal", "ГОЛ! Второй", null));
            ShowGoal(1); if (tv == null) throw new Exception("Show: second goal not shown");
            showSkip!.EmitSignal(Godot.Button.SignalName.Pressed); if (tv != null || rink3d.CelebrateCamera) throw new Exception("Show: skip failed");
            // a moment at a stoppage
            showPlays.Add(new LiveShow.Play(LiveTau - 1, "wide", "Штанга! Бросок", null));
            stopSeen = LiveTau - 1.2; stopChecked = false; lastMomentClock = double.NegativeInfinity;
            var frame = state["frame"] as JsonObject; bool wasStopped = frame?["stopped"]?.GetValue<bool>() == true;
            if (frame != null) frame["stopped"] = true;
            MaybeMoment(LiveTau);
            if (frame != null && !wasStopped) frame.Remove("stopped");
            if (tv?.Kind != "moment" || tv.Spec.Kind != "post" || showChip!.Text.Contains("ШТАНГА") != true) throw new Exception("Show: the post's replay did not start");
            SkipShow();
            // a penalty: the referee's call (the match held, the referee announces), then the infraction's replay,
            // then the man's skate to the box (the clock runs).
            showPlays.Add(new LiveShow.Play(LiveTau - .2, "penalty", "Удаление: Тест — толчок локтем, 2 мин", null, null));
            MaybePenalty(LiveTau);
            if (tv?.Kind != "penalty" || tv.Phase != "call" || tv.Gesture != "elbow" || showChip?.Text != "УДАЛЕНИЕ") throw new Exception("Show: the penalty call did not start");
            if (!ShowProcess(1 / 60.0)) throw new Exception("Show: the call did not hold the match");
            int ca = 0;
            while (tv != null && tv.Phase == "call" && ca < 400) { if (!ShowProcess(1 / 60.0)) throw new Exception("Show: the call did not hold"); ca++; }
            if (tv?.Phase != "replay") throw new Exception("Show: the call did not hand to the replay");
            int pr = 0;
            while (tv != null && tv.Phase != "box" && pr < 1200) { ShowProcess(1 / 60.0); pr++; }
            if (tv?.Phase != "box") throw new Exception("Show: the replay did not hand to the box");
            if (rink3d.Driven || rink3d.ClockUsec != null) throw new Exception("Show: the penalty box retained the replay clock");
            if (ShowProcess(1 / 60.0) || tv?.Phase != "box" || showBroken) throw new Exception("Show: the penalty box did not return to live play");
            if (rink3d.PoseOverride == null) throw new Exception("Show: the penalty box camera missing");
            SkipShow();
            if (tv != null) throw new Exception("Show: the box phase was not skipped");
            return $"{showFrames.Count} frames kept over {span:0.0} s, goal replay {frames} frames ({slowSeen} slow), penalty call+box";
        }
        finally { EndShow(); showSmoke = false; showEnabled = enabled; SetView3D(was); }
    }
}
