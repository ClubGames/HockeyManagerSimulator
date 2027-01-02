using System;
using System.Collections.Generic;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The four on-ice officials (port of officialCrew.ts, IIHF four-official system): two referees and two linesmen,
/// read from the frames the 3D picture shows.
///  - Positioning: each referee covers one end — with the puck in a zone the referee of that end stands deep on the goal
///    line by the boards, the other trails near the blue line, diagonally across. The linesmen stay on the boards on
///    their blue lines; with the puck deep in one zone the linesman of the other end moves up to the red line. Nobody
///    stands in the way: an official steps away from skaters and the puck.
///  - Faceoffs: a linesman drops the puck (a referee at centre ice): to the dot, bent over holding the puck out, the drop.
///  - Fights: the linesmen wait a few metres off while the punches fly, then go in as it ends — each takes one man from
///    behind, his arms round him.
///  - Calls: a delayed penalty — the arm up until the whistle; a penalty — the infraction's signal, then a point to the
///    box while he skates over to the timekeepers; a goal — a point at the net; icing — the arms folded; an offside —
///    the arm up, then a point to the faceoff.
/// World metres (origin at centre ice, x along ±30, z across ±15); headings: 0 = facing +x, angle = atan2(−dz, dx).
/// </summary>
internal sealed class OfficialCrew
{
    internal enum Role { Ref, Line }
    internal sealed class Official
    {
        public Role Role; public float X, Z, Vx, Vz, Heading, Phase;
        public string Gesture = "none"; public float Gt; public (float X, float Z)? Aim;
        /// <summary>True only while this official is the one holding/dropping the draw puck.</summary>
        public bool Dropper;
        internal readonly Queue<(string G, float Dur, (float X, float Z)? Aim)> Queue = new();
        internal float Until, Since, HoldAt; internal bool Hold;
        internal (float X, float Z, float Until)? Go;
    }
    internal readonly record struct Skater(string Id, float X, float Z, string? Move, float MoveT);
    /// <summary>What a frame tells the crew (world metres).</summary>
    internal sealed class Frame
    {
        public float PuckX, PuckZ, PuckH; public List<Skater> Skaters = new();
        public bool Stopped, Faceoff; public (float X, float Z)? Dot; public string? PsStage;
    }
    /// <summary>A call since the last update: "goal" (at the net side), "icing", "offside", "penalty", "delayed" (with its text).</summary>
    internal readonly record struct Call(string Kind, string Text, float X, float Z);

    private const float HL = (float)(RinkGeometry.Length / 2), HW = (float)(RinkGeometry.Width / 2);
    internal const float Blue = (float)(RinkGeometry.Length / 2 - RinkGeometry.BlueLine), GoalX = (float)(RinkGeometry.Length / 2 - RinkGeometry.GoalLine);
    private static readonly float[] BoxX = { -2.6f, 2.6f }; private const float BoxZ = HW + .6f;
    private static readonly (float X, float Z) Timekeeper = (0, HW - 1.6f);

    /// <summary>Referee of the +x end, referee of the −x end, linesman of the +x blue line, linesman of the −x blue line.</summary>
    internal readonly Official[] Crew;
    /// <summary>The selected faceoff official, or −1 when no official is selected; Official.Dropper marks the active hand target.</summary>
    internal int DropperIndex => _dropper;
    private float _lastTau = float.NaN, _peak, _stoppedAt = float.NaN;
    private int _dropper = -1; private bool _wasStop, _dropped; private string? _psWas;
    private (string A, string B, float Until, bool Split)? _fight;

    internal OfficialCrew()
    {
        Official Mk(Role r, float x, float z) => new() { Role = r, X = x, Z = z, Heading = z > 0 ? MathF.PI / 2 : -MathF.PI / 2 };
        Crew = new[] { Mk(Role.Ref, 12, -(HW - 2.6f)), Mk(Role.Ref, -12, HW - 2.6f), Mk(Role.Line, Blue + .6f, HW - 1.3f), Mk(Role.Line, -(Blue + .6f), -(HW - 1.3f)) };
    }

    /// <summary>The signal of an infraction, from the penalty's wording (Russian, as the rink writes it).</summary>
    internal static string PenaltyGesture(string text)
    {
        string t = text.ToLowerInvariant();
        bool H(string s) => t.Contains(s, StringComparison.Ordinal);
        if (H("задержка игры") || H("выброс")) return "delay";
        if (H("локт")) return "elbow";
        if (H("в голову")) return "head";
        if (H("сзади")) return "behind";
        if (H("колен") || H("ногой")) return "knee";
        if (H("подножк") || H("отсечен")) return "trip";
        if (H("задержка клюшкой") || H("крюк")) return "hook";
        if (H("задержка руками") || H("задержка соперника") || H("захват")) return "hold";
        if (H("удар клюшкой") || H("рубящ") || H("толчок клюшкой") || H("колющ") || H("концом клюшки")) return "slash";
        if (H("без шайбы") || H("не владеющего") || H("помеха")) return "interference";
        if (H("на борт")) return "boarding";
        if (H("разгон") || H("атака")) return "charging";
        if (H("высок") || H("высота")) return "highstick";
        if (H("задержка")) return "hook";
        return "fist";
    }
    /// <summary>The kind of call a caption of the match announces (null: none the officials signal).</summary>
    internal static string? CallOf(string caption)
    {
        if (caption.StartsWith("Отложенный", StringComparison.Ordinal)) return "delayed";
        if (caption.StartsWith("Удаление", StringComparison.Ordinal) || caption.StartsWith("Штрафной бросок", StringComparison.Ordinal)) return "penalty";
        if (caption.StartsWith("Проброс", StringComparison.Ordinal)) return "icing";
        if (caption.StartsWith("Офсайд", StringComparison.Ordinal)) return "offside";
        return null;
    }

    /// <summary>Keeps a point on the ice, m metres off the boards (rounded corners included).</summary>
    internal static (float X, float Z) InsideRink(float x, float z, float m)
    {
        float r = (float)RinkGeometry.Corner;
        x = Math.Clamp(x, -HL + m, HL - m); z = Math.Clamp(z, -HW + m, HW - m);
        float cx = HL - r, cz = HW - r;
        if (Math.Abs(x) > cx && Math.Abs(z) > cz)
        {
            float ox = Math.Sign(x) * cx, oz = Math.Sign(z) * cz, dx = x - ox, dz = z - oz, d = MathF.Sqrt(dx * dx + dz * dz), lim = r - m;
            if (d > lim) { x = ox + dx / d * lim; z = oz + dz / d * lim; }
        }
        return (x, z);
    }

    private static void Begin(Official o, (string G, float Dur, (float X, float Z)? Aim) s, float tau) { o.Gesture = s.G; o.Since = tau; o.Gt = 0; o.Until = tau + s.Dur; o.Aim = s.Aim; }
    private static void Signal(Official o, float tau, params (string G, float Dur, (float X, float Z)? Aim)[] steps)
    {
        o.Hold = false; o.Queue.Clear(); for (int i = 1; i < steps.Length; i++) o.Queue.Enqueue(steps[i]); Begin(o, steps[0], tau);
    }
    private Official Nearest(Role role, float x, float z)
    {
        Official? best = null; float bd = float.MaxValue;
        foreach (var o in Crew) { if (o.Role != role) continue; float d = MathF.Sqrt((o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z)); if (d < bd) { bd = d; best = o; } }
        return best!;
    }

    /// <summary>Moves the crew to time `tau` (s); a jump back or far ahead snaps them in place.</summary>
    internal void Update(Frame f, IReadOnlyList<Call> calls, float tau)
    {
        if (tau <= _lastTau && _lastTau - tau < 1) return;
        bool fresh = float.IsNaN(_lastTau) || tau < _lastTau || tau - _lastTau > 3;
        float dt = fresh ? 0 : tau - _lastTau; _lastTau = tau;
        float px = f.PuckX, pz = f.PuckZ;

        if (!fresh)
            foreach (var c in calls)
            {
                if (c.Kind == "delayed") { var o = Nearest(Role.Ref, c.X, c.Z); o.Hold = true; o.HoldAt = tau; o.Queue.Clear(); Begin(o, ("armUp", 1e9f, null), tau); }
                else if (c.Kind == "penalty")
                {
                    Official? held = null; foreach (var q in Crew) if (q.Hold && q.Gesture == "armUp") { held = q; break; }
                    var o = held ?? Nearest(Role.Ref, c.X, c.Z);
                    bool ps = c.Text.StartsWith("Штрафной бросок", StringComparison.Ordinal);
                    (float, float) box = (o.X > 0 ? BoxX[1] : BoxX[0], BoxZ);
                    var steps = new List<(string, float, (float, float)?)>();
                    if (held == null) steps.Add(("armUp", .9f, null));
                    steps.Add((PenaltyGesture(c.Text), 2.4f, null)); steps.Add(("point", 1.6f, ps ? (0f, 0f) : box));
                    Signal(o, tau, steps.ToArray());
                    if (!ps) o.Go = (Timekeeper.X + (o.X > 0 ? 2.4f : -2.4f), Timekeeper.Z, tau + 6.5f);
                }
                else if (c.Kind == "goal") { float nx = Math.Sign(c.X == 0 ? 1 : c.X) * GoalX; Signal(Nearest(Role.Ref, nx, 0), tau, ("goal", 2.6f, (nx, 0f))); }
                else if (c.Kind == "icing") Signal(Nearest(Role.Line, px, pz), tau, ("armUp", .8f, null), ("icing", 2.2f, null));
                else if (c.Kind == "offside")
                {
                    float sx = Math.Sign(c.X == 0 ? 1 : c.X), sz = Math.Sign(c.Z == 0 ? 1 : c.Z);
                    Signal(Nearest(Role.Line, c.X, c.Z), tau, ("armUp", 1.1f, null), ("point", 1.3f, (sx * (HL - (float)RinkGeometry.NeutralDot), sz * (float)RinkGeometry.DotOffset)));
                }
            }

        // the next faceoff: known from the whistle on, the man who drops the puck skates there at once
        (float X, float Z)? dot = null;
        if (f.Stopped && f.Dot is { } d0) dot = d0; else if (f.Faceoff) dot = (px, pz - .75f);
        if (dot is { } dd && (!_wasStop || _dropper < 0) && !_dropped)
        {
            bool centre = Math.Abs(dd.X) < 3 && Math.Abs(dd.Z) < 3.5f;
            _dropper = Array.IndexOf(Crew, Nearest(centre ? Role.Ref : Role.Line, dd.X, dd.Z));
        }
        // the drop: the windup lifts the puck, the throw starts as it comes down out of his hand
        if (f.Faceoff) _peak = Math.Max(_peak, f.PuckH); else _peak = 0;
        if (f.Faceoff && _dropper >= 0 && !_dropped && _peak > 1.24f && f.PuckH < _peak - .015f) { Signal(Crew[_dropper], tau, ("drop", .55f, null)); _dropped = true; }
        if (!f.Stopped && _wasStop)
        {
            if (_dropper >= 0 && Crew[_dropper].Gesture == "ready") Signal(Crew[_dropper], tau, ("drop", .4f, null));
            _dropper = -1; _dropped = false; _peak = 0;
        }
        if (f.PsStage == "set" && _psWas != "set" && !fresh && _dropper >= 0) Signal(Crew[_dropper], tau, ("armUp", 1.1f, null));
        _psWas = f.PsStage; _wasStop = f.Stopped;
        if (f.Stopped && float.IsNaN(_stoppedAt)) _stoppedAt = tau;
        if (!f.Stopped) _stoppedAt = float.NaN;

        // a fight: who, and whether it is ending (the linesmen go in for the last of it)
        var fighters = f.Skaters.FindAll(s => s.Move == "fight");
        if (fighters.Count == 2)
        {
            bool same = _fight is { } fg && (fg.A == fighters[0].Id || fg.B == fighters[0].Id) && (fg.A == fighters[1].Id || fg.B == fighters[1].Id);
            _fight = (same ? _fight!.Value.A : fighters[0].Id, same ? _fight!.Value.B : fighters[1].Id, tau + 2.2f, Math.Max(fighters[0].MoveT, fighters[1].MoveT) > .74f);
        }
        else if (_fight is { } f1 && fighters.Count == 1) _fight = (f1.A, f1.B, tau + 2.2f, true);
        if (_fight is { } f2 && (tau > f2.Until || !f.Stopped || fresh)) _fight = null;
        Skater? PosOf(string id) { foreach (var s in f.Skaters) if (s.Id == id) return s; return null; }
        Skater? fa = _fight is { } f3 ? PosOf(f3.A) : null, fb = _fight is { } f4 ? PosOf(f4.B) : null;
        (float X, float Z, float MX, float MZ)? FightSpot(int i)
        {
            if (_fight is not { } fn || fa is not { } a || fb is not { } b || (i != 2 && i != 3)) return null;
            float cx = (a.X + b.X) / 2, cz = (a.Z + b.Z) / 2, ax = b.X - a.X, az = b.Z - a.Z, al = MathF.Sqrt(ax * ax + az * az); if (al < 1e-4f) al = 1; ax /= al; az /= al;
            bool k = i == 3; var man = k ? b : a; float sgn = k ? 1 : -1;
            if (!fn.Split) return (cx - az * 3.2f * sgn, cz + ax * 3.2f * sgn, man.X, man.Z);
            // behind his man (on the side away from the other one), a little off his shoulder
            return (man.X + ax * sgn * .55f - az * .2f * sgn, man.Z + az * sgn * .55f + ax * .2f * sgn, man.X, man.Z);
        }

        int zone = Math.Abs(px) > Blue ? Math.Sign(px) : 0;
        for (int i = 0; i < Crew.Length; i++)
        {
            var o = Crew[i]; var fs = FightSpot(i);
            float tx, tz;
            if (fs is { } s0) { tx = s0.X; tz = s0.Z; }
            else if (o.Go is { } go && tau < go.Until) { tx = go.X; tz = go.Z; }
            else
            {
                o.Go = null;
                if (i == _dropper && dot is { } dp) { tx = dp.X; tz = dp.Z; }
                else
                {
                    var p = dot ?? (px, pz);
                    float pzz = Math.Sign(p.X) * Math.Min(Math.Abs(p.X), HL);
                    if (i == 0) { tx = Math.Clamp(pzz + 12.5f, -9, GoalX - .6f); tz = -(HW - 2.4f); }
                    else if (i == 1) { tx = Math.Clamp(pzz - 12.5f, -(GoalX - .6f), 9); tz = HW - 2.4f; }
                    else
                    {
                        int end = i == 2 ? 1 : -1;
                        bool deepOther = (dot != null ? (Math.Abs(p.X) > Blue ? Math.Sign(p.X) : 0) : zone) == -end;
                        tx = deepOther ? end * 1.2f : end * (Blue + .7f); tz = (i == 2 ? 1 : -1) * (HW - 1.3f);
                    }
                }
            }
            bool breaking = fs != null && _fight?.Split == true;
            bool dropping = i == _dropper && dot != null && fs == null;
            // Keep the same public per-official identity as officialCrew.ts. The selected faceoff index
            // alone is not enough: a fight or an interrupted stoppage must clear the hand target.
            o.Dropper = dropping;
            // step out of the way: skaters and the puck (not around the dot, not the man he pulls off)
            if (!dropping && !breaking)
            {
                foreach (var s in f.Skaters)
                {
                    float dx = tx - s.X, dz = tz - s.Z, dl = MathF.Sqrt(dx * dx + dz * dz);
                    if (dl < 2.2f) { float k = (2.2f - dl) / (dl > 0 ? dl : 1); tx += dx * k; tz += dz * k; }
                }
                float ux = tx - px, uz = tz - pz, ul = MathF.Sqrt(ux * ux + uz * uz);
                if (ul < 3) { float k = (3 - ul) / (ul > 0 ? ul : 1); tx += ux * k; tz += uz * k; }
            }
            // never in the crease or behind the net
            if (Math.Abs(tx) > GoalX - 3.5f && Math.Abs(tz) < 3.2f) tz = Math.Sign(tz != 0 ? tz : o.Z != 0 ? o.Z : 1) * 3.2f;
            (tx, tz) = InsideRink(tx, tz, o.Role == Role.Line ? .9f : 1.1f);
            if (fresh) { o.X = tx; o.Z = tz; o.Vx = o.Vz = 0; }
            else if (dt > 0)
            {
                float dx = tx - o.X, dz = tz - o.Z, dl = MathF.Sqrt(dx * dx + dz * dz);
                bool quick = dropping || breaking;
                float top = quick ? (dl > 6 ? 10.5f : 8) : 7.5f, want = dl > .05f ? Math.Min(top, dl * (quick ? 2.4f : 1.4f)) : 0;
                float k = 1 - MathF.Exp(-dt * (quick ? 5 : 3.2f));
                o.Vx += ((dl > 0 ? dx / dl : 0) * want - o.Vx) * k; o.Vz += ((dl > 0 ? dz / dl : 0) * want - o.Vz) * k;
                o.X += o.Vx * dt; o.Z += o.Vz * dt;
                (o.X, o.Z) = InsideRink(o.X, o.Z, .7f);
                o.Phase += MathF.Sqrt(o.Vx * o.Vx + o.Vz * o.Vz) * dt / 3.1f * MathF.PI * 2;
            }
            // facing: the play (the puck), his man in a fight; along the way when skating fast far off
            (float X, float Z) look = fs is { } s1 ? (s1.MX, s1.MZ) : o.Go is { } g2 ? (g2.X, g2.Z) : (px, pz);
            float head = MathF.Atan2(-(look.Z - o.Z), look.X - o.X), v = MathF.Sqrt(o.Vx * o.Vx + o.Vz * o.Vz);
            if (v > 5.5f && !dropping && fs == null) head = MathF.Atan2(-o.Vz, o.Vx);
            if (o.Gesture == "point" && o.Aim is { } am) head = MathF.Atan2(-(am.Z - o.Z), am.X - o.X) + .9f;
            float turn = fresh ? 1 : 1 - MathF.Exp(-dt * 6), dh = head - o.Heading;
            while (dh > MathF.PI) dh -= MathF.PI * 2; while (dh < -MathF.PI) dh += MathF.PI * 2;
            o.Heading += dh * turn;
            // gestures run out (a held arm comes down a while after the whistle when no call follows)
            if (o.Hold && f.Stopped && !float.IsNaN(_stoppedAt) && tau - _stoppedAt > 6) { o.Hold = false; o.Until = tau; }
            if (!o.Hold && tau >= o.Until && o.Gesture != "none")
            {
                if (o.Queue.Count > 0) Begin(o, o.Queue.Dequeue(), tau); else { o.Gesture = "none"; o.Aim = null; }
            }
            // in behind his man: the arms round him
            bool atMan = breaking && MathF.Sqrt((o.X - tx) * (o.X - tx) + (o.Z - tz) * (o.Z - tz)) < .9f;
            if (atMan && o.Gesture != "separate") Begin(o, ("separate", 1e9f, null), tau);
            if (!atMan && o.Gesture == "separate") { o.Gesture = "none"; o.Aim = null; }
            // at the dot: upright until the players are set, then bent over with the puck held out
            bool placing = f.PsStage == "place";
            if (dropping && (f.Faceoff || placing) && !_dropped && o.Gesture == "none" && MathF.Sqrt((o.X - tx) * (o.X - tx) + (o.Z - tz) * (o.Z - tz)) < 1.2f) Begin(o, ("ready", 1e9f, null), tau);
            if ((!dropping || !(f.Faceoff || placing)) && o.Gesture == "ready") o.Gesture = "none";
            o.Gt = tau - o.Since;
        }
    }

    /// <summary>Smoke: positions on the ice, a faceoff dropper, a goal signal, a fight broken up, the penalty wording.</summary>
    internal static string SelfTest()
    {
        var crew = new OfficialCrew(); var none = Array.Empty<Call>();
        var play = new Frame { PuckX = 20, PuckZ = 3 };
        play.Skaters.Add(new Skater("a", 18, 2, null, 0));
        for (int i = 0; i <= 300; i++) crew.Update(play, none, i / 60f);
        foreach (var o in crew.Crew)
            if (!float.IsFinite(o.X + o.Z + o.Heading) || Math.Abs(o.X) > HL || Math.Abs(o.Z) > HW) throw new Exception($"officials: off the ice ({o.X:0.0}, {o.Z:0.0})");
        // the puck deep at +x: the +x referee deep by the goal line, the −x linesman up at the red line
        if (crew.Crew[0].X < 15 || Math.Abs(crew.Crew[3].X) > 3) throw new Exception($"officials: positions (ref {crew.Crew[0].X:0.0}, linesman {crew.Crew[3].X:0.0})");
        crew.Update(play, new[] { new Call("goal", "", 20, 3) }, 5.1f);
        if (crew.Crew[0].Gesture != "goal") throw new Exception("officials: no goal signal");
        // a faceoff at the −x end dot: a linesman goes and sets there
        var fo = new Frame { PuckX = -20, PuckZ = 7, Stopped = true, Faceoff = true, Dot = (-20, 6.25f) };
        for (int i = 0; i <= 300; i++) crew.Update(fo, none, 6 + i / 60f);
        if (crew.DropperIndex < 0 || crew.DropperIndex >= crew.Crew.Length) throw new Exception("officials: no faceoff dropper");
        var dropper = crew.Crew[crew.DropperIndex];
        if (dropper.Role != Role.Line || Math.Abs(dropper.X + 20) > .6f || dropper.Gesture != "ready") throw new Exception($"officials: faceoff ({dropper.Role}, {dropper.X:0.0}, {dropper.Gesture})");
        int droppingCount = 0; foreach (var o in crew.Crew) if (o.Dropper) droppingCount++;
        if (droppingCount != 1 || !dropper.Dropper) throw new Exception("officials: hand target must belong to exactly one dropper");
        // a fight at the end: the linesmen in behind their men, the arms round them
        var fight = new Frame { PuckX = 0, PuckZ = 0, Stopped = true };
        fight.Skaters.Add(new Skater("x", 5, 0, "fight", .9f)); fight.Skaters.Add(new Skater("y", 6, 0, "fight", .9f));
        for (int i = 0; i <= 240; i++) crew.Update(fight, none, 12 + i / 60f);
        if (crew.Crew[2].Gesture != "separate" || crew.Crew[3].Gesture != "separate") throw new Exception($"officials: fight not broken up ({crew.Crew[2].Gesture}, {crew.Crew[3].Gesture})");
        if (PenaltyGesture("Удаление: Иванов — подножка, 2 мин") != "trip" || CallOf("Проброс: ЦСКА") != "icing" || CallOf("Офсайд: Петров") != "offside") throw new Exception("officials: calls");
        return "officials ok";
    }
}
