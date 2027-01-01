using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// What the TV graphics of a replay show (replayBroadcast.ts): the teams, the score before and after the goal, the
/// period and the game clock at the goal (seconds left), the strength, the scorer and the assists. Every part optional.
/// </summary>
internal sealed record ReplayBroadcast(string Home, string Away, Color HomeColor, Color AwayColor)
{
    public (int H, int A)? Before { get; init; }
    public (int H, int A)? After { get; init; }
    /// <summary>«1», «2», «3», «ОТ»; empty: unknown.</summary>
    public string Period { get; init; } = "";
    /// <summary>Seconds left in the period when the puck went in.</summary>
    public double? GoalClock { get; init; }
    /// <summary>Per team: «БОЛ», «МЕН», «ПУСТ», «4×4» or null.</summary>
    public string?[] Strength { get; init; } = { null, null };
    public string? Scorer { get; init; }
    public string? Number { get; init; }
    public string? Assists { get; init; }
    public int? ScoringSide { get; init; }

    internal static double ParseClock(string? s)
    {
        var parts = (s ?? "").Trim().Split(':');
        return parts.Length == 2 && int.TryParse(parts[0], out int m) && int.TryParse(parts[1], out int sec) && parts[1].Length is 1 or 2 ? m * 60 + sec : 0;
    }
    internal static string FormatClock(double sec)
    {
        int s = (int)Math.Max(0, Math.Ceiling(sec - 1e-6));
        return $"{s / 60}:{s % 60:00}";
    }
    /// <summary>broadcastFor: a game event of the play-by-play (time, period, team, score, strength, player, players).</summary>
    internal static ReplayBroadcast FromEvent(JsonElement ev, string homeId, string home, string away, Color homeColor, Color awayColor, Func<string, string?>? name = null, Func<string, string?>? number = null)
    {
        string? S(string k) => ev.ValueKind == JsonValueKind.Object && ev.TryGetProperty(k, out var v) ? v.ValueKind == JsonValueKind.String ? v.GetString() : v.ValueKind == JsonValueKind.Number ? v.ToString() : null : null;
        int side = S("team") == homeId ? 0 : 1, other = 1 - side;
        (int, int)? after = null, before = null;
        if (ev.ValueKind == JsonValueKind.Object && ev.TryGetProperty("score", out var sc) && sc.ValueKind == JsonValueKind.Array && sc.GetArrayLength() == 2 && sc[0].TryGetInt32(out int h) && sc[1].TryGetInt32(out int a))
        { after = (h, a); before = (Math.Max(0, h - (side == 0 ? 1 : 0)), Math.Max(0, a - (side == 1 ? 1 : 0))); }
        var strength = new string?[2];
        switch (S("strength"))
        {
            case "PP": strength[side] = "БОЛ"; strength[other] = "МЕН"; break;
            case "SH": strength[side] = "МЕН"; strength[other] = "БОЛ"; break;
            case "EN": strength[other] = "ПУСТ"; break;
            case "4v4": strength[0] = strength[1] = "4×4"; break;
        }
        int period = int.TryParse(S("period"), out int p) ? p : 0;
        string? player = S("player"); string? scorer = player == null ? null : name?.Invoke(player);
        string? assists = null;
        if (ev.ValueKind == JsonValueKind.Object && ev.TryGetProperty("players", out var ps) && ps.ValueKind == JsonValueKind.Array)
        {
            var names = new List<string>();
            foreach (var x in ps.EnumerateArray()) if (x.ValueKind == JsonValueKind.String && x.GetString() is string id && id != player && name?.Invoke(id) is string n) names.Add(n);
            assists = names.Count > 0 ? "Передачи: " + string.Join(", ", names) : player != null ? "Без передач" : null;
        }
        return new ReplayBroadcast(home, away, homeColor, awayColor)
        {
            Before = before, After = after, Period = period <= 0 ? "" : period <= 3 ? period.ToString(CultureInfo.InvariantCulture) : "ОТ",
            GoalClock = S("time") is string t && t.Contains(':') ? ParseClock(t) : null, Strength = strength,
            Scorer = scorer, Number = player == null ? null : number?.Invoke(player), Assists = assists, ScoringSide = S("team") == null ? null : side,
        };
    }
    /// <summary>A goal of the play-by-play with the save's (or quick match's) teams and players: short names, kits, the
    /// scorer's name and number, the assistants.</summary>
    internal static ReplayBroadcast? ForGoal(JsonElement ev, string homeId, JsonElement home, JsonElement away, JsonElement players, RinkPainter.Kit[] kits)
    {
        if (ev.ValueKind != JsonValueKind.Object || kits.Length != 2) return null;
        static string? Str(JsonElement o, string k) => o.ValueKind == JsonValueKind.Object && o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : null;
        static string Short(JsonElement t, string fallback) => Str(t, "short") ?? (Str(t, "name") is string n ? n[..Math.Min(3, n.Length)].ToUpperInvariant() : fallback);
        JsonElement P(string id) => players.ValueKind == JsonValueKind.Object && players.TryGetProperty(id, out var p) ? p : default;
        string? Number(string id) => P(id) is { ValueKind: JsonValueKind.Object } p && p.TryGetProperty("number", out var n) ? n.ValueKind == JsonValueKind.Number ? n.GetRawText() : n.ValueKind == JsonValueKind.String ? n.GetString() : null : null;
        return FromEvent(ev, homeId, Short(home, "ХОЗ"), Short(away, "ГОС"), kits[0].Jersey, kits[1].Jersey, id => Str(P(id), "name"), Number);
    }
    /// <summary>A recorded goal of a match played on the ice (goal-replay-archive: period, side, clockRemaining, scorer)
    /// with the match's metadata.</summary>
    internal static ReplayBroadcast? FromRecorded(JsonObject? metadata, JsonNode? goal)
    {
        if (metadata == null || goal is not JsonObject g) return null;
        static double? Num(JsonNode? n) => n is JsonValue v && double.TryParse(v.ToJsonString().Trim('"'), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d) ? d : null;
        static string? Str(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0 ? s : null;
        string? id = Str(g["scorer"]); var player = id == null ? null : metadata["players"]?[id];
        string? number = player?["number"] is JsonValue nv ? nv.ToJsonString().Trim('"') : null;
        return FromMetadata(metadata, Num(g["period"]) is double p ? (int)p : null, Num(g["side"]) is double s ? (int)s : null, Num(g["clockRemaining"]), Str(player?["name"]), number);
    }
    /// <summary>From the played match's metadata (home/away short names, kits) and a recorded goal (period, side, clock).</summary>
    internal static ReplayBroadcast? FromMetadata(JsonObject? metadata, int? period, int? side, double? clockRemaining, string? scorer, string? number)
    {
        if (metadata == null) return null;
        static string Str(JsonNode? n, string fallback) => n is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0 ? s : fallback;
        var kits = RinkPainter.KitsFrom(metadata);
        return new ReplayBroadcast(Str(metadata["home"]?["short"], "ХОЗ"), Str(metadata["away"]?["short"], "ГОС"), kits[0].Jersey, kits[1].Jersey)
        {
            Period = period is int p ? p <= 3 ? p.ToString(CultureInfo.InvariantCulture) : "ОТ" : "", GoalClock = clockRemaining, ScoringSide = side, Scorer = scorer, Number = number,
        };
    }
}

/// <summary>
/// The TV graphics over a replay, drawn inside the 3D picture so a saved video carries them (GoalReplay.tsx
/// BroadcastGraphics): the score bug with the running game clock, the «ПОВТОР» tag, the goal's lower third.
/// </summary>
internal partial class BroadcastOverlay : Control
{
    private readonly ReplayClip _clip; private readonly ReplayBroadcast? _b;
    private double _time;
    internal bool ShowGraphics { get; set; } = true;
    /// <summary>A saved video: the slow-motion part's speed on the tag («● ПОВТОР · ×0,35»), the watermark.</summary>
    internal double? SlowSpeed { get => _slow; set { if (_slow != value) { _slow = value; QueueRedraw(); } } }
    internal bool Watermark { get => _mark; set { if (_mark != value) { _mark = value; QueueRedraw(); } } }
    private double? _slow; private bool _mark;
    internal BroadcastOverlay(ReplayClip clip, ReplayBroadcast? broadcast) { _clip = clip; _b = broadcast; Name = "ReplayBroadcast"; MouseFilter = MouseFilterEnum.Ignore; }
    internal void SetTime(double t) { if (t != _time) { _time = t; QueueRedraw(); } }
    internal static readonly Color Red = Color.FromHtml("#d8314b"), Navy = new(Color.FromHtml("#0a1a33"), .95f), Dark = Color.FromHtml("#06101f"), Amber = Color.FromHtml("#f5b942"), Ink = Color.FromHtml("#0a1424");
    private Font F(bool bold) => (bold ? UiTheme.Bold : UiTheme.Semibold) ?? ThemeDB.FallbackFont;
    private float Text(string s, float x, float y, float h, int size, Color c, bool bold = false)
    {
        var f = F(bold); float asc = f.GetAscent(size), desc = f.GetDescent(size);
        DrawString(f, new Vector2(x, y + (h + asc - desc) / 2), s, HorizontalAlignment.Left, -1, size, c);
        return f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    }
    private float Width(string s, int size, bool bold = false) => F(bold).GetStringSize(s, HorizontalAlignment.Left, -1, size).X;
    public override void _Draw()
    {
        if (!ShowGraphics) return;
        var size = Size; if (size.X < 40 || size.Y < 40) return;
        float s = Math.Clamp(size.Y / 360f, .75f, 3.2f), pad = 8 * s;
        bool goal = _time >= _clip.Goal;
        // the replay tag (top right): ● ПОВТОР and the kind of the goal
        {
            float h = 18 * s; int fs = (int)(10 * s);
            string label = _clip.Label.ToUpperInvariant(); float lw = label.Length > 0 && size.X > 480 * s ? Width(label, fs) + 12 * s : 0;
            string tag = _slow is double sp ? "ПОВТОР · ×" + sp.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') : "ПОВТОР";
            float tw = Width(tag, fs, true) + 24 * s, x = size.X - pad - tw - lw;
            DrawRect(new Rect2(x, pad, tw, h), Red);
            DrawCircle(new Vector2(x + 8 * s, pad + h / 2), 2.6f * s, Colors.White);
            Text(tag, x + 14 * s, pad, h, fs, Colors.White, true);
            if (lw > 0) { DrawRect(new Rect2(x + tw, pad, lw, h), Navy); Text(label, x + tw + 6 * s, pad, h, fs, Colors.White); }
        }
        if (_b is ReplayBroadcast b)
        {
            // the score bug (top left)
            float h = 22 * s, x = pad, y = pad; int fs = (int)(12 * s), small = (int)(9 * s);
            var score = goal ? b.After : b.Before;
            void Team(string name, Color color, int ti, int? value)
            {
                DrawRect(new Rect2(x, y, 4 * s, h), color); x += 4 * s;
                float w = Width(name, fs, true) + 10 * s; DrawRect(new Rect2(x, y, w, h), Navy); Text(name, x + 5 * s, y, h, fs, Colors.White, true); x += w;
                if (b.Strength.Length > ti && b.Strength[ti] is string st) { float sw = Width(st, small, true) + 8 * s; DrawRect(new Rect2(x, y, sw, h), Amber); Text(st, x + 4 * s, y, h, small, Ink, true); x += sw; }
                if (value is int v)
                {
                    string t = v.ToString(CultureInfo.InvariantCulture); float vw = Math.Max(h * .9f, Width(t, fs, true) + 10 * s);
                    bool tick = goal && b.After is { } af && b.Before is { } bf && (ti == 0 ? af.H != bf.H : af.A != bf.A);
                    DrawRect(new Rect2(x, y, vw, h), Colors.White); Text(t, x + (vw - Width(t, fs, true)) / 2, y, h, fs, tick ? Red : Ink, true); x += vw;
                }
            }
            Team(b.Home, b.HomeColor, 0, score?.H);
            DrawRect(new Rect2(x, y, 1, h), new Color(1, 1, 1, .15f)); x += 1;
            Team(b.Away, b.AwayColor, 1, score?.A);
            string per = b.Period == "" ? "" : b.Period == "ОТ" ? "ОТ" : b.Period + "-й";
            string clock = b.GoalClock is double gc ? ReplayBroadcast.FormatClock(gc + Math.Max(0, _clip.Goal - _time) * _clip.Duration) : "";
            if (per.Length + clock.Length > 0)
            {
                float w = (per.Length > 0 ? Width(per, small) + 6 * s : 0) + (clock.Length > 0 ? Width("00:00", fs, true) : 0) + 12 * s;
                DrawRect(new Rect2(x, y, w, h), Dark);
                float cx = x + 6 * s; if (per.Length > 0) cx += Text(per, cx, y, h, small, new Color(1, 1, 1, .7f)) + 6 * s;
                if (clock.Length > 0) Text(clock, cx, y, h, fs, Colors.White, true);
            }
        }
        if (_mark)
        {
            const string mark = "Хоккейный менеджер · 3D-повтор"; int ms = (int)(7 * s);
            Text(mark, size.X - pad - Width(mark, ms), size.Y - pad - 12 * s, 12 * s, ms, new Color(1, 1, 1, .55f));
        }
        if (goal)
        {
            // the lower third once the puck is in
            float h = 34 * s, y = size.Y - pad - h, x = pad; int big = (int)(20 * s), name = (int)(14 * s), small = (int)(9.5f * s);
            float gw = Width("ГОЛ!", big, true) + 22 * s;
            DrawRect(new Rect2(x, y, gw, h), Red); Text("ГОЛ!", x + 11 * s, y, h, big, Colors.White, true); x += gw;
            string? who = _b?.Scorer; string? num = _b?.Number;
            if (who != null || num != null)
            {
                string line = (num != null && num.Length > 0 ? "#" + num + " " : "") + (who ?? "");
                string? sub = _b?.Assists;
                float w = Math.Min(size.X - x - pad, Math.Max(Width(line, name, true), sub == null ? 0 : Width(sub, small)) + 20 * s);
                Color edge = _b is { } bb ? (bb.ScoringSide == 1 ? bb.AwayColor : bb.HomeColor) : Colors.White;
                DrawRect(new Rect2(x, y, w, h), Navy); DrawRect(new Rect2(x, y, 4 * s, h), edge);
                if (sub == null) Text(line, x + 12 * s, y, h, name, Colors.White, true);
                else { Text(line, x + 12 * s, y + 2 * s, h * .58f, name, Colors.White, true); Text(sub, x + 12 * s, y + h * .55f, h * .4f, small, Color.FromHtml("#9fb6c4")); }
            }
        }
    }
}

/// <summary>
/// The 3D goal replay (ReplayScene.tsx): the clip's tracks and puck in the match arena, the replay cameras
/// (ReplayCameras — the auto director with its slow motion, fixed and moving angles, zoom), the celebrations
/// (replayCelebration.ts) and the TV graphics. Driven by its owner's clock (CareerGoalReplay): <see cref="Show"/>.
/// </summary>
internal partial class ReplayStage3D : Control
{
    internal readonly ReplayClip Clip;
    private readonly RecordedReplayAnnotations? _info;
    private readonly ReplayBroadcast? _broadcast;
    private readonly JsonObject? _metadata; private readonly RinkPainter.Kit[]? _kits; private readonly Func<string, string?>? _number;
    internal Rink3DView View { get; private set; } = null!;
    internal BroadcastOverlay Overlay { get; private set; } = null!;
    internal ReplayBroadcast? Broadcast => _broadcast;
    /// <summary>The camera (ReplayCameras.Cameras id) and zoom (ZoomMin…ZoomMax, 1 = the original framing).</summary>
    internal string Camera { get; set; } = "auto";
    internal double Zoom { get; set; } = 1;
    /// <summary>The clip time shown (0…1).</summary>
    internal double Time { get; private set; } = -1;
    private readonly Dictionary<string, Vector2> _heading = new();
    internal ReplayStage3D(ReplayClip clip, RecordedReplayAnnotations? info, ReplayBroadcast? broadcast, JsonObject? metadata, RinkPainter.Kit[]? kits, Func<string, string?>? number)
    {
        Clip = clip; _info = info; _broadcast = broadcast; _metadata = metadata; _kits = kits; _number = number;
        Name = "ReplayStage3D"; ClipContents = true; MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }
    public override void _Ready()
    {
        View = new Rink3DView { Driven = true, Visible = true, ReplayBoost = _info?.HasTouches != true }; AddChild(View); View.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (_metadata != null) View.SetMetadata(_metadata);
        else if (_kits != null) View.SetKits(_kits, _number, _broadcast?.Home, _broadcast?.Away, _broadcast?.HomeColor, _broadcast?.AwayColor);
        else View.SetKits(new[] { RinkPainter.DefaultHome, RinkPainter.DefaultAway }, _number, _broadcast?.Home, _broadcast?.Away, _broadcast?.HomeColor, _broadcast?.AwayColor);
        View.PoseOverride = aspect =>
        {
            double now = Math.Max(0, Time);
            string view = ReplayCameras.ViewFor(Camera, Clip, now);
            var pose = ReplayCameras.Pose(Clip, now, view, Zoom, aspect);
            if (view == "celebrate")
            {
                // Slightly elevate the celebration camera so standing officials don't block the scoring players.
                pose = new LiveCameras.Pose(new(pose.Pos.X, Math.Max(pose.Pos.Y, 2.55), pose.Pos.Z), pose.Look, pose.Fov);
            }
            return pose;
        };
        View.CelebrationOf = (id, side) =>
        {
            var c = ReplayCameras.Celebration(Clip, id, side, Math.Max(0, Time));
            float pump = (float)c.Pump, kneel = (float)c.Kneel, cheer = (float)c.Cheer;
            if (c.Move != null)
            {
                // a recorded gesture: the fist and the knee of its name, in and out with it
                double mu = c.MoveT, bell = Sm(mu / .25) * (1 - Sm((mu - .7) / .3));
                if (c.Move.Contains("Pump")) pump = (float)bell;
                if (c.Move.Contains("Knee")) kneel = (float)bell;
            }
            else if (side == Clip.Attacking && id != Clip.Scorer && cheer > 0.01f)
            {
                // Break up identical vertical-stick clones: give teammates varied celebration styles.
                int h = 0; foreach (char ch in id) h = unchecked(h * 31 + ch);
                int style = Math.Abs(h) % 3;
                if (style == 0) { pump = cheer; cheer = 0.15f; }      // fist pump while gliding in
                else if (style == 1) { cheer = 0.25f; }               // skate in calmly to congratulate
                // style == 2 keeps stick raised high
            }
            return new Rink3DView.Celebrate(cheer, pump, kneel, c.Move, (float)c.MoveT);
        };
        Overlay = new BroadcastOverlay(Clip, _broadcast);
        if (View.Picture is SubViewport vp) { vp.AddChild(Overlay); Overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
        if (_broadcast?.Before is { } before) View.SetScoreboard(before.H, before.A, "ПОВТОР");
    }
    private static double Sm(double v) { double x = Math.Clamp(v, 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>The exact facing recorded at clip time `t` (the player as the match had him, not a motion estimate).</summary>
    private static Vector2? RecordedHeading(IReadOnlyList<ReplayPaths.Key> keys, double t)
    {
        int n = keys.Count;
        if (n == 0) return null;
        Vector2? N((double X, double Y)? d)
        {
            if (d is not { } x) return null;
            var v = new Vector2((float)x.X, (float)x.Y);
            double m = v.Length();
            return m > 1e-4 ? v / (float)m : null;
        }
        if (t <= keys[0].T) return N(keys[0].Dir);
        if (t >= keys[n - 1].T) return N(keys[n - 1].Dir);
        int i = 1;
        while (i < n - 1 && t > keys[i].T) i++;
        var p1 = keys[i - 1]; var p2 = keys[i];
        var d1 = N(p1.Dir); var d2 = N(p2.Dir);
        if (d1 != null && d2 != null)
        {
            double u = Math.Clamp((t - p1.T) / Math.Max(1e-9, p2.T - p1.T), 0, 1);
            var v = d1.Value * (float)(1 - u) + d2.Value * (float)u;
            double m = v.Length();
            return m > 1e-4 ? v / (float)m : (d1 ?? d2);
        }
        return d1 ?? d2;
    }

    /// <summary>Picture quality (ReplayScene QUALITY): «standard» — the light setup for phones; «high» — 4× MSAA;
    /// «ultra» — 8× MSAA and supersampled.</summary>
    internal void SetQuality(string quality)
    {
        if (View.Picture is not SubViewport vp) return;
        string q = quality == "auto" ? (OS.HasFeature("mobile") ? "standard" : "high") : quality;
        vp.Msaa3D = q == "ultra" ? Viewport.Msaa.Msaa8X : q == "high" ? Viewport.Msaa.Msaa4X : OS.HasFeature("mobile") ? Viewport.Msaa.Disabled : Viewport.Msaa.Msaa2X;
        vp.Scaling3DScale = q == "ultra" ? 1.5f : 1f;
    }

    /// <summary>The frame of the clip at `t` as the live 3D view reads it (positions, headings, carrier, puck).</summary>
    internal JsonObject FrameAt(double t)
    {
        var skaters = new JsonArray();
        double dur = Math.Max(.5, Clip.Duration);
        bool synthetic = _info?.HasTouches != true;
        double look = Math.Min((synthetic ? .22 : .15) / dur, .07);
        string? carrier = !synthetic ? _info!.CarrierAt(t) : null;
        var puck = ReplayPaths.Sample(Clip.Puck, t);
        double best = synthetic ? 2.4 : 1.3;
        double releaseWindow = 0.35 / dur;
        double goalTime = Clip.Goal;
        ReplayClip.Track? scorerTrack = null;
        if (synthetic && t > goalTime && Clip.Scorer != null)
            foreach (var st in Clip.Tracks) if (st.Id == Clip.Scorer) { scorerTrack = st; break; }
        ReplayPaths.Point? scorerPos = scorerTrack != null ? ReplayCameras.SampleSmooth(scorerTrack.Keys, t) : null;
        foreach (var tr in Clip.Tracks)
        {
            var p = ReplayCameras.SampleSmooth(tr.Keys, t);
            var a = ReplayCameras.SampleSmooth(tr.Keys, Math.Max(0, t - look)); var b = ReplayCameras.SampleSmooth(tr.Keys, Math.Min(1, t + look));
            // During the static celebration tail of legacy clips, let attacking players glide gently toward the scorer
            // on fanned-out arcs so they stay animated and naturally face each other instead of freezing as mannequins.
            if (synthetic && !tr.Goalie && t > goalTime)
            {
                double dtGoal = (t - goalTime) * dur;
                double k = Math.Clamp(dtGoal / 2.2, 0, 1); k = k * k * (3 - 2 * k);
                int idHash = 0; foreach (char ch in tr.Id) idHash = unchecked(idHash * 31 + ch);
                double ang = (Math.Abs(idHash) % 360) * Math.PI / 180.0;
                if (tr.Side == Clip.Attacking && tr.Id == Clip.Scorer)
                {
                    double drift = Math.Min(dtGoal, 2.5) * 0.9;
                    p = new ReplayPaths.Point(
                        Math.Clamp(p.X + Clip.AttackDir * drift * 0.45, 6, 94),
                        Math.Clamp(p.Y + Math.Sin(ang) * drift * 0.85, 8, 92),
                        p.H);
                }
                else if (tr.Side == Clip.Attacking && scorerPos is ReplayPaths.Point sp)
                {
                    double tx = Math.Clamp(sp.X + Math.Cos(ang) * 4.2, 6, 94);
                    double ty = Math.Clamp(sp.Y + Math.Sin(ang) * 7.5, 8, 92);
                    p = new ReplayPaths.Point(p.X + (tx - p.X) * k * 0.58, p.Y + (ty - p.Y) * k * 0.58, p.H);
                }
            }
            var o = new JsonObject { ["id"] = tr.Id, ["side"] = tr.Side, ["pos"] = new JsonObject { ["x"] = p.X, ["y"] = p.Y } };
            if (tr.Goalie) o["goalie"] = true;
            // A clip that recorded each player's facing shows exactly that facing: the player turns exactly
            // as the match had him (slipped-into reset, dive, celebration), not a motion estimate.
            Vector2? recorded = RecordedHeading(tr.Keys, t);
            if (recorded != null)
            {
                _heading[tr.Id] = recorded.Value;
            }
            else
            {
                double dx = (b.X - a.X) * .6, dy = (b.Y - a.Y) * .3;
                // Goalies in simulated reconstructions always track the puck instead of staring sideways when stationary.
                if (tr.Goalie)
                {
                    double pdx = (puck.X - p.X) * .6, pdy = (puck.Y - p.Y) * .3;
                    if (pdx * pdx + pdy * pdy > .01) { dx = pdx; dy = pdy; }
                }
                else if (synthetic && t > goalTime && scorerPos is ReplayPaths.Point sp2 && tr.Id != Clip.Scorer)
                {
                    double sdx = (sp2.X - p.X) * .6, sdy = (sp2.Y - p.Y) * .3;
                    if (sdx * sdx + sdy * sdy > .01) { dx = sdx; dy = sdy; }
                }
                // Always store a unit-length heading so Rink3DView never rejects slow-moving skaters' headings.
                if (dx * dx + dy * dy > .0002)
                    _heading[tr.Id] = new Vector2((float)dx, (float)dy).Normalized();
                else
                {
                    // Fall back to facing the puck so stationary skaters stay visually engaged instead of frozen sideways.
                    double pdx = (puck.X - p.X) * .6, pdy = (puck.Y - p.Y) * .3;
                    if (pdx * pdx + pdy * pdy > .0004)
                        _heading[tr.Id] = new Vector2((float)pdx, (float)pdy).Normalized();
                    else if (!_heading.ContainsKey(tr.Id))
                    {
                        for (double step = look; step <= 1.0; step += Math.Max(look, .04))
                        {
                            var fA = ReplayCameras.SampleSmooth(tr.Keys, Math.Clamp(t - step, 0, 1));
                            var fB = ReplayCameras.SampleSmooth(tr.Keys, Math.Clamp(t + step, 0, 1));
                            double sdx = (fB.X - fA.X) * .6, sdy = (fB.Y - fA.Y) * .3;
                            if (sdx * sdx + sdy * sdy > .0004) { _heading[tr.Id] = new Vector2((float)sdx, (float)sdy).Normalized(); break; }
                        }
                    }
                }
                // A stationary player with no usable motion anywhere and no visible puck must still face the
                // clip's attack direction: a frame without dir would leave the player at the rink's identity
                // (facing sideways) and could freeze him at an arbitrary stale angle.
                if (!_heading.TryGetValue(tr.Id, out var hF))
                {
                    hF = new Vector2((float)Clip.AttackDir, 0);
                    _heading[tr.Id] = hF;
                }
            }
            if (!_heading.TryGetValue(tr.Id, out var h))
            {
                h = new Vector2((float)Clip.AttackDir, 0);
                _heading[tr.Id] = h;
            }
            o["dir"] = new JsonObject { ["x"] = h.X, ["y"] = h.Y };
            if (synthetic)
            {
                if (tr.Goalie && tr.Side != Clip.Attacking && t >= Clip.Release && t <= goalTime + .45 / dur)
                {
                    // Defending goalie drops into butterfly/save as the shot arrives instead of standing upright.
                    double span = Math.Max(.05, goalTime - Clip.Release);
                    o["move"] = "butterfly";
                    o["moveT"] = Math.Clamp((t - Clip.Release) / span, 0, 1);
                }
                else if (Clip.Scorer != null && tr.Id == Clip.Scorer && t < Clip.Release + .15 / dur)
                {
                    // Scorer drives hard with stickhandling before releasing the shot.
                    double relDx = (puck.X - p.X) * .6, relDy = (puck.Y - p.Y) * .3;
                    if (relDx * relDx + relDy * relDy > .0025 && t >= Clip.Release - releaseWindow)
                    {
                        var rv = new Vector2((float)relDx, (float)relDy).Normalized();
                        o["dir"] = new JsonObject { ["x"] = rv.X, ["y"] = rv.Y };
                    }
                    o["stance"] = "hustle";
                    o["stanceT"] = Math.Clamp(t / Math.Max(.05, Clip.Release), 0, 1);
                    if (t < Clip.Release) o["handle"] = 0.65;
                }
            }
            skaters.Add(o);
            // an old reconstruction without recorded possession: the closest skater (preferring the scorer) holds the puck before release
            if (synthetic && !tr.Goalie && t < Clip.Release && puck.H < .45)
            {
                double d = Math.Sqrt(Math.Pow((p.X - puck.X) * .6, 2) + Math.Pow((p.Y - puck.Y) * .3, 2));
                if (Clip.Scorer != null && tr.Id == Clip.Scorer && d < 3.6) { best = -1; carrier = tr.Id; }
                else if (d < best) { best = d; carrier = tr.Id; }
            }
        }
        var frame = new JsonObject { ["skaters"] = skaters, ["puck"] = new JsonObject { ["x"] = puck.X, ["y"] = puck.Y, ["h"] = Math.Max(0, puck.H) } };
        if (carrier != null) frame["carrier"] = carrier;
        return frame;
    }

    private void Place(double t)
    {
        View.ClockUsec = 1_000_000UL + (ulong)Math.Round(Math.Max(0, t) * Clip.Duration * 1e6);
        View.ReplayGoal(Clip.Attacking, (t - Clip.Goal) * Clip.Duration, Clip.Scorer);
        View.SetFrame(FrameAt(t), null);
    }

    /// <summary>Show clip time `t`: forward by a little — one step of the bodies' motion; a jump (a seek, a restart,
    /// backwards) — the last 0.6 s replayed at 60 steps a second so the strides, the stick and the shot are where they
    /// would be (replayPlayback.ts replayPoseSteps), never a different moment's springs.</summary>
    internal void Show(double t)
    {
        if (View == null) return;
        t = Math.Clamp(t, 0, 1);
        double dur = Math.Max(.5, Clip.Duration);
        if (Time < 0 || t < Time - 1e-9 || (t - Time) * dur > .25)
        {
            View.ResetMotion(); _heading.Clear();
            double start = Math.Max(0, t - .6 / dur); int count = Math.Max(1, (int)Math.Ceiling((t - start) * dur * 60 - 1e-8));
            for (int i = 0; i <= count; i++) { double at = start + (t - start) * i / count; Time = at; Place(at); View.Drive(i == 0 ? 0 : (t - start) * dur / count); }
        }
        else
        {
            double from = Time; int count = Math.Max(1, (int)Math.Ceiling((t - from) * dur * 60 - 1e-8));
            if (t - from < 1e-12) { Time = t; Place(t); View.Drive(0); }
            else for (int i = 1; i <= count; i++) { double at = from + (t - from) * i / count; Time = at; Place(at); View.Drive((t - from) * dur / count); }
        }
        Time = t; Overlay.SetTime(t);
    }
    /// <summary>The camera moved or the zoom changed while paused: the same moment, the new angle.</summary>
    internal void Redraw() { if (View != null && Time >= 0) View.Drive(0); }

    /// <summary>What the auto director is doing now (shown over the picture, not in a saved video).</summary>
    internal string ViewCaption(double speed)
    {
        double t = Math.Max(0, Time);
        string view = ReplayCameras.ViewFor(Camera, Clip, t);
        string text = (Camera == "auto" ? "Авто · " : "") + (ReplayCameras.ViewLabel.TryGetValue(view, out var l) ? l : view);
        if (speed == 1 && ReplayCameras.AutoSlow(Clip, t, Camera)) text += " · замедление ×0,45";
        return text;
    }
}
