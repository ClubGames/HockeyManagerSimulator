using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Offline port of the original's Web Audio synthesis (src/components/sound: engine.ts tone/noise,
/// sfx.ts, organ.ts, uiClicks.ts, menuMusic.ts). Each sound is rendered once into a mono buffer;
/// Godot plays the buffers on its own buses. Oscillators, envelopes and biquad filters follow the
/// Web Audio graph of the original, but the result is a rendering, not a sample-exact copy: the
/// browser's limiter, stereo panning and the arena reverb are not reproduced. Engine-free.
/// </summary>
public sealed class SoundSynth
{
    public enum Wave { Sine, Triangle, Square, Sawtooth }
    public enum Filter { None, Lowpass, Highpass, Bandpass }
    /// <summary>engine.ts Env: linear attack from silence, hold, exponential (or linear) decay.</summary>
    public readonly record struct Env(double D, double A = .002, double Hold = 0, double Peak = 1, bool Linear = false)
    {
        public double Total => A + Hold + D;
    }

    public int Rate { get; }
    public float[] Buffer { get; }
    private readonly float[] _white, _pink;
    private uint _seed;

    public SoundSynth(int rate, double seconds, uint seed = 0x51f15e)
    {
        if (rate < 8000 || rate > 96000) throw new ArgumentOutOfRangeException(nameof(rate));
        Rate = rate; Buffer = new float[Math.Max(1, (int)Math.Ceiling(Math.Max(0, seconds) * rate))]; _seed = seed == 0 ? 1u : seed;
        _white = MakeNoise(rate * 2, false); _pink = MakeNoise(rate * 4, true);
    }

    /// <summary>xorshift32 in [0, 1): the jitter of the original's Math.random, but repeatable.</summary>
    public double Random() { _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5; return _seed / 4294967296.0; }
    public double Jitter(double v, double k = .06) => v * (1 + (Random() * 2 - 1) * k);

    private static float[] MakeNoise(int n, bool pink)
    {
        var d = new float[n]; uint s = 0x2545f491;
        double b0 = 0, b1 = 0, b2 = 0;
        for (int i = 0; i < n; i++)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            double w = s / 4294967296.0 * 2 - 1;
            if (!pink) { d[i] = (float)(w * .9); continue; }
            // Paul Kellet's economy pink filter, as makeNoise in engine.ts.
            b0 = .99765 * b0 + w * .099046; b1 = .963 * b1 + w * .2965164; b2 = .57 * b2 + w * 1.0526913;
            d[i] = (float)((b0 + b1 + b2 + w * .1848) * .18);
        }
        return d;
    }

    public static double EnvAt(in Env e, double peak, double x)
    {
        if (x < 0) return 0;
        double a = Math.Max(1e-6, e.A);
        if (x < a) return 1e-4 + (peak - 1e-4) * x / a;
        x -= a;
        if (x < e.Hold) return peak;
        x -= e.Hold;
        if (x >= e.D) return 0;
        double p = x / Math.Max(1e-6, e.D);
        return e.Linear ? peak + (1e-4 - peak) * p : peak * Math.Pow(1e-4 / peak, p);
    }

    /// <summary>The same envelope sample by sample (no Math.Pow per sample).</summary>
    private struct EnvRun
    {
        private readonly int _a, _hold, _d; private readonly double _peak, _ratio, _step; private readonly bool _linear; private int _i; private double _v;
        public EnvRun(in Env e, double peak, int rate)
        {
            _a = Math.Max(1, (int)Math.Round(e.A * rate)); _hold = (int)Math.Round(e.Hold * rate); _d = Math.Max(1, (int)Math.Round(e.D * rate));
            _peak = peak; _linear = e.Linear; _ratio = Math.Pow(1e-4 / peak, 1.0 / _d); _step = (1e-4 - peak) / _d; _i = 0; _v = peak;
        }
        public double Next()
        {
            int i = _i++;
            if (i < _a) return 1e-4 + (_peak - 1e-4) * i / _a;
            i -= _a; if (i < _hold) return _peak;
            i -= _hold; if (i >= _d) return 0;
            if (_linear) return _peak + _step * i;
            if (i == 0) _v = _peak; else _v *= _ratio; return _v;
        }
    }

    /// <summary>RBJ biquad (Web Audio's lowpass/highpass/bandpass; Q taken as linear).</summary>
    public sealed class Biquad
    {
        private double _b0, _b1, _b2, _a1, _a2, _x1, _x2, _y1, _y2;
        public Biquad(Filter type, double f, double q, int rate) => Set(type, f, q, rate);
        public void Set(Filter type, double f, double q, int rate)
        {
            f = Math.Clamp(f, 10, rate * .45);
            double w = 2 * Math.PI * f / rate, cs = Math.Cos(w), sn = Math.Sin(w), alpha = sn / (2 * Math.Max(.05, q));
            double b0, b1, b2;
            switch (type)
            {
                case Filter.Lowpass: b0 = (1 - cs) / 2; b1 = 1 - cs; b2 = (1 - cs) / 2; break;
                case Filter.Highpass: b0 = (1 + cs) / 2; b1 = -(1 + cs); b2 = (1 + cs) / 2; break;
                case Filter.Bandpass: b0 = alpha; b1 = 0; b2 = -alpha; break;
                default: b0 = 1; b1 = 0; b2 = 0; alpha = 0; cs = 0; break;
            }
            double a0 = 1 + alpha;
            _b0 = b0 / a0; _b1 = b1 / a0; _b2 = b2 / a0; _a1 = type == Filter.None ? 0 : -2 * cs / a0; _a2 = type == Filter.None ? 0 : (1 - alpha) / a0;
        }
        public double Run(double x)
        {
            double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
            if (!double.IsFinite(y)) y = 0;
            _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y; return y;
        }
    }

    private static double PolyBlep(double t, double dt)
    {
        if (dt <= 0) return 0;
        if (t < dt) { t /= dt; return t + t - t * t - 1; }
        if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
        return 0;
    }
    private static double Osc(Wave w, ref double phase, double inc)
    {
        double v = w switch
        {
            Wave.Sawtooth => 2 * phase - 1 - PolyBlep(phase, inc),
            Wave.Square => (phase < .5 ? 1 : -1) + PolyBlep(phase, inc) - PolyBlep((phase + .5) % 1, inc),
            Wave.Triangle => phase < .5 ? 4 * phase - 1 : 3 - 4 * phase,
            _ => Math.Sin(2 * Math.PI * phase),
        };
        phase += inc; if (phase >= 1) phase -= Math.Floor(phase);
        return v;
    }

    /// <summary>engine.ts tone(): an oscillator (gliding to fTo, with vibrato), an optional filter, the envelope.</summary>
    public void Tone(double t, double f, Env env, double gain = 1, Wave wave = Wave.Sine, double? fTo = null, double? glide = null,
        (double Rate, double Depth)? vib = null, Filter filter = Filter.None, double filterF = 1000, double filterQ = .7, double detuneCents = 0, float[]? into = null, float[]? also = null)
    {
        var dst = into ?? Buffer; var env2 = new EnvRun(env, Math.Max(1e-4, env.Peak * gain), Rate);
        int start = (int)Math.Round(t * Rate), n = (int)Math.Ceiling(env.Total * Rate) + 1;
        double phase = 0, lfo = 0, peak = Math.Max(1e-4, env.Peak * gain), det = Math.Pow(2, detuneCents / 1200), gl = Math.Max(1e-4, glide ?? env.D);
        var bq = filter == Filter.None ? null : new Biquad(filter, filterF, filterQ, Rate);
        for (int i = 0; i < n; i++)
        {
            int k = start + i; if (k >= dst.Length) break;
            double x = (double)i / Rate, freq = f;
            if (fTo is double to && to > 0 && f > 0) freq = f * Math.Pow(to / f, Math.Min(1, x / gl));
            if (vib.HasValue) { freq += vib.Value.Depth * Math.Sin(2 * Math.PI * lfo); lfo += vib.Value.Rate / Rate; }
            double v = Osc(wave, ref phase, Math.Clamp(freq * det, 0, Rate * .5) / Rate);
            if (bq != null) v = bq.Run(v);
            float y = (float)(v * env2.Next());
            if (k >= 0) { dst[k] += y; if (also != null && k < also.Length) also[k] += y; }
        }
    }

    /// <summary>engine.ts noise(): looped white or pink noise through a (gliding) filter and the envelope.</summary>
    public void Noise(double t, Env env, double gain = 1, Filter filter = Filter.None, double f = 1000, double? fTo = null, double q = .7, bool pink = false,
        Filter second = Filter.None, double secondF = 1000, double secondQ = .7, float[]? into = null)
    {
        var dst = into ?? Buffer; var src = pink ? _pink : _white;
        int start = (int)Math.Round(t * Rate), n = (int)Math.Ceiling(env.Total * Rate) + 1, pos = (int)(Random() * Math.Min(src.Length - 1, Rate * 1.5));
        double peak = Math.Max(1e-4, env.Peak * gain), total = Math.Max(1e-4, env.Total); var env2 = new EnvRun(env, peak, Rate);
        var bq = filter == Filter.None ? null : new Biquad(filter, f, q, Rate);
        var b2 = second == Filter.None ? null : new Biquad(second, secondF, secondQ, Rate);
        for (int i = 0; i < n; i++)
        {
            int k = start + i; if (k >= dst.Length) break;
            double x = (double)i / Rate;
            if (bq != null && fTo is double to && to > 0 && f > 0 && i % 16 == 0) bq.Set(filter, f * Math.Pow(to / f, Math.Min(1, x / total)), q, Rate);
            double v = src[(pos + i) % src.Length];
            if (bq != null) v = bq.Run(v);
            if (b2 != null) v = b2.Run(v);
            double e = env2.Next();
            if (k >= 0) dst[k] += (float)(v * e);
        }
    }

    /// <summary>Gain and a soft limit (tanh) — the original's master gain and limiter, roughly.</summary>
    public float[] Finish(double gain = 1)
    {
        var d = Buffer;
        for (int i = 0; i < d.Length; i++) { double v = d[i] * gain; d[i] = (float)(Math.Abs(v) < .5 ? v : Math.Tanh(v)); }
        return d;
    }

    /// <summary>16-bit little-endian PCM (Godot AudioStreamWAV data).</summary>
    public static byte[] Pcm16(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float v = float.IsFinite(samples[i]) ? Math.Clamp(samples[i], -1f, 1f) : 0f;
            short s = (short)Math.Round(v * 32767); bytes[2 * i] = (byte)(s & 0xff); bytes[2 * i + 1] = (byte)((s >> 8) & 0xff);
        }
        return bytes;
    }
    public static double Rms(float[] samples)
    {
        double sum = 0; foreach (var v in samples) sum += v * v; return samples.Length == 0 ? 0 : Math.Sqrt(sum / samples.Length);
    }
    public static double Peak(float[] samples)
    {
        double p = 0; foreach (var v in samples) p = Math.Max(p, Math.Abs(v)); return p;
    }
    public static double Hz(double midi) => 440 * Math.Pow(2, (midi - 69) / 12);
}

/// <summary>The game's synthesized sounds as rendered buffers (names used by the Godot audio hub).</summary>
public static class SoundBank
{
    public const int Rate = 32000;
    private static double Clamp01(double v) => Math.Clamp(v, 0, 1);

    /// <summary>Every effect of sfx.ts, the organ riffs and the interface clicks, rendered once.</summary>
    public static IEnumerable<string> Names => new[]
    {
        "stick.pass", "stick.shot", "stick.slap", "stick.receive", "boards", "glass", "post", "check", "check.wall", "save.pad", "save.glove", "block",
        "whistle", "whistle.long", "whistle.double", "faceoff", "net", "horn", "siren", "claps", "crowd.bed", "crowd.roar", "crowd.groan",
        "organ.goal", "organ.climb", "organ.call", "organ.stomp", "organ.fanfare", "ui.click", "ui.on", "ui.off", "ui.tab",
    };

    public static float[] Render(string name, uint seed = 0x51f15e)
    {
        switch (name)
        {
            case "stick.pass": return Stick(.35, "pass", seed);
            case "stick.shot": return Stick(.8, "shot", seed);
            case "stick.slap": return Stick(1, "slap", seed);
            case "stick.receive": return Stick(.4, "receive", seed);
            case "boards": { var s = new SoundSynth(Rate, .45, seed); Boards(s, 0, .7); return s.Finish(.5); }
            case "glass": { var s = new SoundSynth(Rate, .6, seed); Glass(s, 0, .8); return s.Finish(.5); }
            case "post": return Post(seed);
            case "check": return Check(.8, false, seed);
            case "check.wall": return Check(.9, true, seed);
            case "save.pad": return Save(true, seed);
            case "save.glove": return Save(false, seed);
            case "block": return Block(seed);
            case "whistle": return Whistle(false, 1, seed);
            case "whistle.long": return Whistle(true, 1, seed);
            case "whistle.double": return Whistle(false, 2, seed);
            case "faceoff": return Faceoff(seed);
            case "net": return Net(seed);
            case "horn": return Horn(3.2, seed);
            case "siren": return Siren(seed);
            case "claps": return Claps(new[] { 0, .32, .72, .98, 1.24 }, seed);
            case "crowd.bed": return CrowdBed(seed);
            case "crowd.roar": return CrowdSwell(3.6, 1, seed);
            case "crowd.groan": return CrowdSwell(1.6, .45, seed);
            case "ui.click": case "ui.on": case "ui.off": case "ui.tab": return UiClick(name[3..], seed);
            default:
                if (name.StartsWith("organ.", StringComparison.Ordinal)) return Organ(name[6..], seed);
                throw new ArgumentException("Unknown sound " + name, nameof(name));
        }
    }

    /// <summary>sfx.ts stickHit.</summary>
    public static float[] Stick(double power, string kind, uint seed = 1)
    {
        var s = new SoundSynth(Rate, .35, seed); double t = .005, p = Clamp01(power);
        if (kind == "receive")
        {
            s.Noise(t, new(.035), .4, SoundSynth.Filter.Bandpass, s.Jitter(1300), q: 2.5);
            s.Tone(t, s.Jitter(330), new(.05), .12, fTo: 260);
            return s.Finish(.6);
        }
        if (kind == "slap") s.Noise(t, new(.07), .35 + .25 * p, SoundSynth.Filter.Lowpass, 2600);
        double at = kind == "slap" ? t + .028 : t;
        s.Noise(at, new(.012), .45 + .55 * p, SoundSynth.Filter.Highpass, 2400);
        s.Noise(at, new(.05 + .04 * p), .5 + .4 * p, SoundSynth.Filter.Bandpass, s.Jitter(780 + 520 * p), q: 4);
        s.Tone(at, s.Jitter(kind == "pass" ? 440 : 520), new(.06), .14 + .1 * p, fTo: kind == "pass" ? 300 : 340);
        if (kind != "pass") s.Noise(at, new(.14), .3 * p, SoundSynth.Filter.Lowpass, 900);
        return s.Finish(.6);
    }
    private static void Boards(SoundSynth s, double t, double p)
    {
        s.Tone(t + .005, s.Jitter(105), new(.2 + .1 * p), .35 + .45 * p, fTo: 58);
        s.Noise(t + .005, new(.14), .5 + .4 * p, SoundSynth.Filter.Lowpass, 520);
        s.Noise(t + .005, new(.07), .18 + .2 * p, SoundSynth.Filter.Bandpass, s.Jitter(1900), q: 2);
    }
    private static void Glass(SoundSynth s, double t, double p)
    {
        t += .005;
        s.Tone(t, s.Jitter(80), new(.25), .4 * p + .2, fTo: 50);
        s.Noise(t, new(.4), .22 + .25 * p, SoundSynth.Filter.Bandpass, s.Jitter(2600), q: 1.2);
        foreach (var (f, d) in new[] { (1830.0, .35), (2770.0, .28), (4120.0, .2) }) s.Tone(t, s.Jitter(f, .03), new(d), .025 + .03 * p);
        for (int i = 1; i < 4; i++) s.Noise(t + i * s.Jitter(.045, .3), new(.03), (.12 + .1 * p) / i, SoundSynth.Filter.Bandpass, 3200, q: 3);
    }
    private static float[] Post(uint seed)
    {
        var s = new SoundSynth(Rate, 1.4, seed); double t = .005;
        s.Noise(t, new(.015), .6, SoundSynth.Filter.Highpass, 3000);
        foreach (var (f, d, g) in new[] { (1180.0, 1.3, .2), (2840.0, .9, .12), (4610.0, .55, .07), (6020.0, .35, .05) }) s.Tone(t, s.Jitter(f, .02), new(d), g);
        return s.Finish(.7);
    }
    private static float[] Check(double power, bool wall, uint seed)
    {
        var s = new SoundSynth(Rate, .7, seed); double t = .005, p = Clamp01(power);
        s.Noise(t, new(.16), .7 + .3 * p, SoundSynth.Filter.Lowpass, 380);
        s.Noise(t, new(.07), .35, SoundSynth.Filter.Bandpass, 600, q: 1);
        s.Tone(t, 72, new(.22), .4 + .3 * p, fTo: 44);
        if (wall) { Boards(s, 0, .8 + .2 * p); Glass(s, 0, .6 + .4 * p); }
        return s.Finish(.45);
    }
    private static float[] Save(bool pad, uint seed)
    {
        var s = new SoundSynth(Rate, .2, seed); double t = .005;
        if (pad)
        {
            s.Noise(t, new(.1), 2, SoundSynth.Filter.Lowpass, 700);
            s.Noise(t, new(.05), 1.3, SoundSynth.Filter.Bandpass, 260, q: 1.5);
            s.Tone(t, 150, new(.09), .25, fTo: 95);
        }
        else
        {
            s.Noise(t, new(.045), 1.4, SoundSynth.Filter.Bandpass, 1250, q: 1.6);
            s.Noise(t, new(.08), 1.2, SoundSynth.Filter.Lowpass, 420);
        }
        return s.Finish(.4);
    }
    private static float[] Block(uint seed)
    {
        var s = new SoundSynth(Rate, .15, seed); double t = .005;
        s.Noise(t, new(.09), 1.4, SoundSynth.Filter.Lowpass, 480);
        s.Tone(t, 140, new(.08), .35, fTo: 90);
        return s.Finish(.4);
    }
    /// <summary>sfx.ts whistle: a warbling pea whistle with breath noise.</summary>
    public static float[] Whistle(bool longBlast, int blasts, uint seed = 1)
    {
        double hold = longBlast ? .55 : .26;
        var s = new SoundSynth(Rate, .05 + blasts * (hold + .16) + .2, seed); double t = .01;
        for (int i = 0; i < blasts; i++)
        {
            double f = s.Jitter(2850, .02), vr = s.Jitter(34, .1);
            s.Tone(t, f, new(.07, .015, hold), .2, vib: (vr, 170));
            s.Tone(t, f * 2, new(.06, .015, hold), .03, vib: (34, 340));
            s.Noise(t, new(.08, .02, hold), .07, SoundSynth.Filter.Bandpass, f, q: 3);
            t += hold + .16;
        }
        return s.Finish(1.6);
    }
    private static float[] Faceoff(uint seed)
    {
        var s = new SoundSynth(Rate, .4, seed); double t = .005;
        s.Noise(t, new(.03), .6, SoundSynth.Filter.Bandpass, 1500, q: 2);
        double at = t + .05;
        for (int i = 0; i < 3; i++)
        {
            s.Noise(at, new(.035), .7 - i * .14, SoundSynth.Filter.Bandpass, s.Jitter(1000, .2), q: 3);
            s.Tone(at, s.Jitter(480, .15), new(.04), .14, fTo: 330);
            at += s.Jitter(.06, .4);
        }
        return s.Finish(.6);
    }
    private static float[] Net(uint seed)
    {
        var s = new SoundSynth(Rate, .6, seed); double t = .005;
        s.Noise(t, new(.35, .01), 1.1, SoundSynth.Filter.Bandpass, 700, fTo: 400, q: .8);
        s.Tone(t, 1180, new(.5), .08);
        return s.Finish(.5);
    }
    /// <summary>The synthesized horn (used when the recording cannot be loaded).</summary>
    public static float[] Horn(double seconds, uint seed = 1)
    {
        var s = new SoundSynth(Rate, seconds + 1, seed); double t = .02;
        foreach (var (f, g) in new[] { (110.0, .15), (138.6, .12), (165.0, .1), (220.0, .055) })
            foreach (var det in new[] { -.004, .004 })
                s.Tone(t, f * (1 + det), new(.6, .12, seconds), g, SoundSynth.Wave.Sawtooth, vib: (5.2, f * .004), filter: SoundSynth.Filter.Lowpass, filterF: 1300, filterQ: 1.2);
        s.Tone(t, 55, new(.5, .15, seconds), .22);
        return s.Finish(.9);
    }
    public static float[] Siren(uint seed = 1)
    {
        var s = new SoundSynth(Rate, 2.6, seed); double t = .02;
        foreach (var f in new[] { 392.0, 397.0 }) s.Tone(t, f, new(.25, .03, 2.1), .09, SoundSynth.Wave.Square, filter: SoundSynth.Filter.Lowpass, filterF: 2400, filterQ: .8);
        s.Tone(t, 196, new(.25, .03, 2.1), .08, SoundSynth.Wave.Sawtooth, filter: SoundSynth.Filter.Lowpass, filterF: 900);
        return s.Finish(1.6);
    }
    /// <summary>The crowd clapping back (crowd.ts claps, simplified): many hands in a few bursts.</summary>
    public static float[] Claps(double[] at, uint seed = 1)
    {
        double end = 0; foreach (var a in at) end = Math.Max(end, a);
        var s = new SoundSynth(Rate, end + .5, seed);
        foreach (var a in at)
            for (int h = 0; h < 14; h++)
                s.Noise(a + s.Random() * .035, new(.06 + s.Random() * .03, .002), .12, SoundSynth.Filter.Bandpass, s.Jitter(1300, .35), q: 1.4);
        return s.Finish(.8);
    }

    /// <summary>
    /// The arena's murmur (a synthesized stand-in for crowd_bed.mp3, whose licence is unknown): pink noise
    /// through a voice-band filter with a slow swell. Eight seconds, looped by the player; the ends are crossfaded.
    /// </summary>
    public static float[] CrowdBed(uint seed = 1)
    {
        double len = 8, fade = .5; var s = new SoundSynth(Rate, len + fade, seed);
        s.Noise(0, new(.01, .01, len + fade), .9, SoundSynth.Filter.Bandpass, 520, q: .6, pink: true, second: SoundSynth.Filter.Lowpass, secondF: 1500);
        s.Noise(0, new(.01, .01, len + fade), .35, SoundSynth.Filter.Bandpass, 1250, q: 1.2, pink: true);
        var b = s.Buffer; int n = (int)(len * Rate), f = (int)(fade * Rate); var o = new float[n];
        for (int i = 0; i < n; i++)
        {
            double swell = .8 + .2 * Math.Sin(2 * Math.PI * i / n) * Math.Sin(2 * Math.PI * 3 * i / n);
            o[i] = (float)(b[i] * swell);
        }
        for (int i = 0; i < f; i++) { double w = (double)i / f; o[i] = (float)(o[i] * w + b[n + i] * (1 - w)); }
        for (int i = 0; i < n; i++) { double v = o[i] * .5; o[i] = (float)(Math.Abs(v) < .5 ? v : Math.Tanh(v)); }
        return o;
    }
    /// <summary>A roar (a goal) or a groan (a post, a big save): the crowd's noise rising and falling away.</summary>
    public static float[] CrowdSwell(double seconds, double level, uint seed = 1)
    {
        var s = new SoundSynth(Rate, seconds + .3, seed);
        s.Noise(0, new(seconds * .65, seconds * .2, seconds * .15, 1, true), level, SoundSynth.Filter.Bandpass, 700, fTo: level > .8 ? 1100 : 450, q: .7, pink: true);
        s.Noise(0, new(seconds * .6, seconds * .25, seconds * .1, 1, true), level * .5, SoundSynth.Filter.Bandpass, 1800, q: 1.4, pink: true);
        return s.Finish(.9);
    }

    private static readonly Dictionary<string, (double Bpm, (int[] Notes, double At, double Len)[] Notes, double[] Claps)> Riffs = BuildRiffs();
    private static Dictionary<string, (double, (int[], double, double)[], double[])> BuildRiffs()
    {
        const int C4 = 60;
        var climb = new List<(int[], double, double)>(); for (int i = 0; i < 8; i++) climb.Add((new[] { C4 - 5 + i }, i * .5, .45)); climb.Add((new[] { C4 + 3, C4 + 7, C4 + 10 }, 4, 1.4));
        var goal = new List<(int[], double, double)>(); int[] steps = { 0, 2, 4, 5, 7, 9, 11 }; for (int i = 0; i < steps.Length; i++) goal.Add((new[] { C4 + steps[i] }, i * .5, .45)); goal.Add((new[] { C4 + 12, C4 + 16, C4 + 19, C4 + 24 }, 3.5, 2.5));
        return new()
        {
            ["climb"] = (168, climb.ToArray(), Array.Empty<double>()),
            ["call"] = (132, new (int[], double, double)[] { (new[] { C4 + 7 }, 0, .5), (new[] { C4 + 7 }, .5, .5), (new[] { C4 + 10 }, 1, 1), (new[] { C4 + 7 }, 3, .5), (new[] { C4 + 7 }, 3.5, .5), (new[] { C4 + 12 }, 4, 1) }, new[] { 6, 6.5, 7.25, 7.75, 8.25 }),
            ["stomp"] = (120, new (int[], double, double)[] { (new[] { C4 - 20 }, 0, .4), (new[] { C4 - 20 }, 1, .4), (new[] { C4 - 17 }, 1.5, .4), (new[] { C4 - 20 }, 2, .4), (new[] { C4 - 8, C4 - 5, C4 - 1 }, 2.5, .8), (new[] { C4 - 22 }, 4, .4), (new[] { C4 - 22 }, 5, .4), (new[] { C4 - 19 }, 5.5, .4), (new[] { C4 - 10, C4 - 7, C4 - 3 }, 6, 1.2) }, Array.Empty<double>()),
            ["fanfare"] = (150, new (int[], double, double)[] { (new[] { C4 + 2 }, 0, .5), (new[] { C4 + 6 }, .5, .5), (new[] { C4 + 9 }, 1, .5), (new[] { C4 + 14 }, 1.5, 1), (new[] { C4 + 9 }, 2.75, .25), (new[] { C4 + 11 }, 3, .5), (new[] { C4 + 14, C4 + 18, C4 + 21 }, 3.5, 1.6) }, Array.Empty<double>()),
            ["goal"] = (176, goal.ToArray(), Array.Empty<double>()),
        };
    }
    public static IEnumerable<string> RiffNames => Riffs.Keys;
    /// <summary>organ.ts playRiff: drawbar sines with a rotating-speaker shimmer; claps where the riff asks the crowd.</summary>
    public static float[] Organ(string riff, uint seed = 1)
    {
        if (!Riffs.TryGetValue(riff, out var r)) throw new ArgumentException("Unknown riff " + riff, nameof(riff));
        double beat = 60 / r.Bpm, end = 0;
        foreach (var (_, at, len) in r.Notes) end = Math.Max(end, (at + len) * beat);
        foreach (var c in r.Claps) end = Math.Max(end, c * beat);
        var s = new SoundSynth(Rate, end + .6, seed); double t0 = .05;
        foreach (var (notes, at, len) in r.Notes)
        {
            double dur = len * beat;
            foreach (int m in notes)
            {
                double f = SoundSynth.Hz(m);
                foreach (var (mult, g) in new[] { (1.0, .32), (.5, .2), (2.0, .2), (3.0, .1), (4.0, .08) })
                    s.Tone(t0 + at * beat, f * mult, new(.09, .008, Math.Max(.02, dur - .05)), g / Math.Sqrt(notes.Length), vib: (6.3, f * mult * .0035));
            }
        }
        foreach (var c in r.Claps)
            for (int h = 0; h < 14; h++)
                s.Noise(t0 + c * beat + s.Random() * .035, new(.06 + s.Random() * .03, .002), .1, SoundSynth.Filter.Bandpass, s.Jitter(1300, .35), q: 1.4);
        return s.Finish(.9);
    }
    /// <summary>uiClicks.ts playClick: a short falling sine, a body an octave below, a breath of noise.</summary>
    public static float[] UiClick(string kind, uint seed = 1)
    {
        var s = new SoundSynth(Rate, .14, seed); double t = .005;
        double f = kind == "on" ? 1650 : kind == "off" ? 1050 : kind == "tab" ? 1250 : 1400;
        s.Tone(t, f, new(.06 - .002, .002, 0, .32), 1, fTo: f * .62, glide: .05);
        double t2 = t + (kind is "on" or "off" ? .035 : 0);
        s.Tone(t2, kind == "on" ? f * .75 : f * .5, new(.07 - .003, .003, 0, .16), 1, SoundSynth.Wave.Triangle);
        s.Noise(t, new(.015, .0005, 0, .05), 1, SoundSynth.Filter.Highpass, 5000);
        return s.Finish(1);
    }

    /* ---- menuMusic.ts: the score and the synthesizer ---- */
    public const double MusicBpm = 92;
    public static readonly double Step = 60 / MusicBpm / 4;
    private static readonly Dictionary<string, (int[] Pad, int Bass, int[] Arp)> Chords = new()
    {
        ["Am"] = (new[] { 57, 60, 64, 71 }, 33, new[] { 69, 72, 76, 79 }),
        ["F"] = (new[] { 53, 57, 60, 64 }, 29, new[] { 65, 69, 72, 76 }),
        ["C"] = (new[] { 55, 60, 64, 74 }, 36, new[] { 67, 72, 76, 79 }),
        ["G"] = (new[] { 55, 59, 62, 69 }, 31, new[] { 67, 71, 74, 79 }),
        ["Em"] = (new[] { 52, 55, 59, 66 }, 28, new[] { 64, 67, 71, 76 }),
    };
    private static readonly string[] Verse = { "Am", "F", "C", "G" };
    private static readonly string[] Chorus = { "F", "G", "Em", "Am", "F", "G", "C", "C" };
    private static readonly (int Bar, int Step, int Midi, int Len)[] Melody =
    {
        (0, 0, 69, 4), (0, 4, 72, 4), (0, 8, 77, 6), (0, 14, 76, 2), (1, 0, 74, 6), (1, 6, 71, 2), (1, 8, 74, 4), (1, 12, 79, 4),
        (2, 0, 76, 8), (2, 8, 79, 2), (2, 10, 74, 2), (2, 12, 76, 4), (3, 0, 72, 6), (3, 6, 71, 2), (3, 8, 69, 8),
        (4, 0, 69, 2), (4, 2, 72, 2), (4, 4, 77, 4), (4, 8, 81, 4), (4, 12, 79, 4), (5, 0, 77, 4), (5, 4, 76, 2), (5, 6, 74, 2), (5, 8, 71, 4), (5, 12, 74, 4),
        (6, 0, 76, 8), (6, 8, 74, 4), (6, 12, 72, 4), (7, 0, 72, 12), (7, 12, 67, 2), (7, 14, 69, 2),
    };
    private static readonly int[] ArpOrder = { 0, 1, 2, 3, 2, 1, 2, 3 };
    public const int IntroBars = 4, LoopBars = 28;
    public static (string Section, string Chord, int InSection) BarInfo(int bar)
    {
        if (bar < IntroBars) return ("intro", Verse[bar % 4], bar);
        int b = (bar - IntroBars) % LoopBars;
        if (b < 8) return ("verse", Verse[b % 4], b);
        if (b < 16) return ("chorus", Chorus[b - 8], b - 8);
        if (b < 24) return ("verse2", Verse[(b - 16) % 4], b - 16);
        return ("break", Verse[(b - 24) % 4], b - 24);
    }
    public readonly record struct MusicEvent(string Kind, int[] Notes, int Len, double Bright = 0, bool Open = false);
    /// <summary>menuScore: what sounds on a 16th of the piece.</summary>
    public static List<MusicEvent> Score(int step)
    {
        int bar = step / 16, s = step % 16; var (section, chord, inSection) = BarInfo(bar); var c = Chords[chord];
        var o = new List<MusicEvent>();
        if (s == 0) o.Add(new("pad", c.Pad, 16));
        bool arpOn = section != "intro" || inSection >= 2;
        if (arpOn && s % 2 == 0)
        {
            int up = section == "verse2" ? 12 : 0;
            if (section != "break" || s % 4 == 0)
                o.Add(new("arp", new[] { c.Arp[ArpOrder[(s / 2) % 8]] + up }, 0, section == "intro" ? .35 : section == "break" ? .5 : section == "chorus" ? 1 : .75));
        }
        if (section is "verse" or "chorus" or "verse2")
        {
            if (s is 0 or 8) o.Add(new("bass", new[] { c.Bass }, 6));
            if (s is 6 or 14) o.Add(new("bass", new[] { c.Bass + (s == 14 && inSection % 2 == 1 ? 7 : 0) }, 2));
        }
        if (section == "break" && s == 0) o.Add(new("bass", new[] { c.Bass }, 16));
        if (section is "chorus" or "verse2")
        {
            if (s is 0 or 8 || (s == 10 && inSection % 2 == 1)) o.Add(new("kick", Array.Empty<int>(), 0));
            if (s is 4 or 12) o.Add(new("snare", Array.Empty<int>(), 0));
            if (s % 4 == 2) o.Add(new("hat", Array.Empty<int>(), 0, Open: s == 14 && inSection % 4 == 3));
        }
        if (section == "verse" && inSection >= 4 && s % 4 == 2) o.Add(new("hat", Array.Empty<int>(), 0));
        if (section == "chorus") foreach (var (mb, ms, note, len) in Melody) if (mb == inSection && ms == s) o.Add(new("bell", new[] { note }, len));
        return o;
    }

    /// <summary>
    /// The menu music as one buffer: the 4-bar intro and the 28-bar loop (sample index of the loop start
    /// returned). The tails ringing past the loop's end are folded onto its start, so the loop repeats
    /// seamlessly. The echo (a dotted 8th, feedback through a low-pass) is applied to the plucks and the bell.
    /// </summary>
    public static (float[] Samples, int LoopStart) MenuMusic(int rate = 24000)
    {
        int steps = (IntroBars + LoopBars) * 16;
        double length = steps * Step, tail = 3;
        var s = new SoundSynth(rate, length + tail, 0x9e3779b9);
        var echo = new float[s.Buffer.Length];
        for (int i = 0; i < steps; i++) foreach (var ev in Score(i)) Play(s, echo, ev, .05 + i * Step);
        // Echo: delay STEP*3, feedback .32 through a 2600 Hz low-pass, wet .38.
        int delay = (int)Math.Round(Step * 3 * rate); var tone = new SoundSynth.Biquad(SoundSynth.Filter.Lowpass, 2600, .7, rate);
        var line = new double[s.Buffer.Length];
        for (int n = 0; n < line.Length; n++)
        {
            double input = (n >= delay ? echo[n - delay] + .32 * line[n - delay] : 0);
            line[n] = tone.Run(input); s.Buffer[n] += (float)(.38 * line[n]);
        }
        int loopStart = (int)Math.Round((IntroBars * 16 * Step) * rate), loopEnd = (int)Math.Round(length * rate);
        var outBuf = new float[loopEnd];
        Array.Copy(s.Buffer, outBuf, loopEnd);
        for (int n = loopEnd; n < s.Buffer.Length; n++) { int k = loopStart + (n - loopEnd); if (k < loopEnd) outBuf[k] += s.Buffer[n]; }
        for (int i = 0; i < outBuf.Length; i++) { double v = outBuf[i] * 1.6; outBuf[i] = (float)(Math.Abs(v) < .5 ? v : Math.Tanh(v)); }
        return (outBuf, loopStart);
    }

    /// <summary>
    /// Original festive New Year menu music (Dec 25–Jan 10): cozy celesta/glockenspiel melody in F major,
    /// warm soft string pad chords, light upright-bass pulse, and gentle sleigh-bell shimmer. Seamless 16-bar loop.
    /// </summary>
    public static (float[] Samples, int LoopStart) NewYearMusic(int rate = 24000)
    {
        const double beat = 60.0 / 112.0; // lively yet cozy winter tempo
        const int bars = 16, beatsPerBar = 4;
        double length = bars * beatsPerBar * beat, tail = 2.5;
        var s = new SoundSynth(rate, length + tail, 0x20261225);
        var echo = new float[s.Buffer.Length];
        static SoundSynth.Env E(double a, double peak, double hold, double rel) => new(rel, a, Math.Max(0, hold), peak);

        // Classic bright festive progression (original melody over I - IV - V - I, vi - ii - V - I)
        int[][] chords = {
            new[] { 53, 57, 60, 65 }, new[] { 53, 58, 62, 65 }, new[] { 55, 60, 64, 67 }, new[] { 53, 57, 60, 65 },
            new[] { 50, 53, 57, 62 }, new[] { 55, 58, 62, 65 }, new[] { 55, 60, 64, 67 }, new[] { 53, 57, 60, 65 },
            new[] { 58, 62, 65, 70 }, new[] { 53, 57, 60, 65 }, new[] { 55, 58, 62, 67 }, new[] { 55, 60, 64, 67 },
            new[] { 53, 57, 60, 65 }, new[] { 50, 53, 57, 62 }, new[] { 55, 60, 64, 67 }, new[] { 53, 57, 60, 65 },
        };
        int[] bass = { 41, 46, 48, 41, 38, 43, 48, 41, 46, 41, 43, 48, 41, 38, 48, 41 };
        // Sparkling celesta/chime melody (MIDI note, beat offset within bar, duration in beats)
        (int Note, double At, double Len)[][] melody = {
            new[] { (72, 0.0, .9), (74, 1.0, .5), (72, 1.5, .5), (69, 2.0, .9), (65, 3.0, .9) },
            new[] { (70, 0.0, .9), (72, 1.0, .5), (74, 1.5, .5), (77, 2.0, 1.8) },
            new[] { (76, 0.0, .9), (74, 1.0, .5), (72, 1.5, .5), (70, 2.0, .9), (67, 3.0, .9) },
            new[] { (69, 0.0, 1.4), (72, 1.5, .5), (69, 2.0, 1.8) },
            new[] { (74, 0.0, .9), (72, 1.0, .5), (69, 1.5, .5), (65, 2.0, .9), (69, 3.0, .9) },
            new[] { (70, 0.0, .9), (74, 1.0, .9), (77, 2.0, .9), (74, 3.0, .9) },
            new[] { (72, 0.0, .9), (76, 1.0, .9), (79, 2.0, .9), (76, 3.0, .9) },
            new[] { (77, 0.0, 2.6), (72, 3.0, .9) },
            new[] { (74, 0.0, .9), (77, 1.0, .5), (74, 1.5, .5), (70, 2.0, 1.8) },
            new[] { (72, 0.0, .9), (77, 1.0, .5), (72, 1.5, .5), (69, 2.0, 1.8) },
            new[] { (70, 0.0, .9), (74, 1.0, .9), (77, 2.0, .5), (74, 2.5, .5), (70, 3.0, .9) },
            new[] { (72, 0.0, 1.4), (76, 1.5, .5), (79, 2.0, 1.8) },
            new[] { (81, 0.0, .9), (77, 1.0, .5), (72, 1.5, .5), (74, 2.0, .9), (77, 3.0, .9) },
            new[] { (74, 0.0, .9), (69, 1.0, .9), (72, 2.0, .9), (74, 3.0, .9) },
            new[] { (76, 0.0, .9), (74, 1.0, .5), (72, 1.5, .5), (67, 2.0, .9), (72, 3.0, .9) },
            new[] { (65, 0.0, 3.2) },
        };

        for (int b = 0; b < bars; b++)
        {
            double t0 = .05 + b * beatsPerBar * beat;
            double barLen = beatsPerBar * beat;
            // Warm cozy pad
            foreach (int n in chords[b])
                foreach (int d in new[] { -6, 6 })
                    s.Tone(t0, SoundSynth.Hz(n), E(.35, .042, barLen - .35, .75), 1, SoundSynth.Wave.Triangle, filter: SoundSynth.Filter.Lowpass, filterF: 980, filterQ: .5, detuneCents: d);
            // Soft winter bass on beats 1 and 3
            s.Tone(t0, SoundSynth.Hz(bass[b]), E(.015, .13, beat * .7, .28), 1, SoundSynth.Wave.Triangle, filter: SoundSynth.Filter.Lowpass, filterF: 360);
            s.Tone(t0 + 2 * beat, SoundSynth.Hz(bass[b] + 7), E(.015, .09, beat * .6, .24), 1, SoundSynth.Wave.Triangle, filter: SoundSynth.Filter.Lowpass, filterF: 360);
            // Gentle sleigh-bell shimmer on every beat
            for (int k = 0; k < 4; k++)
            {
                double tk = t0 + k * beat;
                double amp = k % 2 == 1 ? .046 : .026;
                s.Noise(tk, E(.003, amp, .01, .085), 1, SoundSynth.Filter.Bandpass, 6800, q: 2.2);
                s.Noise(tk + .018, E(.003, amp * .65, 0, .06), 1, SoundSynth.Filter.Highpass, 8200);
            }
            // Celesta / glockenspiel bells
            foreach (var (note, at, len) in melody[b])
            {
                double tm = t0 + at * beat, f = SoundSynth.Hz(note), d = len * beat;
                s.Tone(tm, f, E(.004, .115, d * .18, Math.Max(.45, d * .85)), 1, also: echo);
                s.Tone(tm, f * 2, E(.003, .038, 0, .42), 1, also: echo);
                s.Tone(tm, f * 3.01, E(.002, .016, 0, .24), 1, also: echo);
            }
        }
        // Soft winter hall echo
        int delay = (int)Math.Round(beat * .75 * rate);
        var tone = new SoundSynth.Biquad(SoundSynth.Filter.Lowpass, 3200, .7, rate);
        var line = new double[s.Buffer.Length];
        for (int n = 0; n < line.Length; n++)
        {
            double input = n >= delay ? echo[n - delay] + .28 * line[n - delay] : 0;
            line[n] = tone.Run(input); s.Buffer[n] += (float)(.34 * line[n]);
        }
        int loopEnd = (int)Math.Round(length * rate);
        var outBuf = new float[loopEnd];
        Array.Copy(s.Buffer, outBuf, loopEnd);
        for (int n = loopEnd; n < s.Buffer.Length; n++) { int k = n - loopEnd; if (k < loopEnd) outBuf[k] += s.Buffer[n]; }
        for (int i = 0; i < outBuf.Length; i++) { double v = outBuf[i] * 1.45; outBuf[i] = (float)(Math.Abs(v) < .5 ? v : Math.Tanh(v)); }
        return (outBuf, 0);
    }
    private static void Play(SoundSynth s, float[] echo, MusicEvent ev, double t)
    {
        static SoundSynth.Env E(double a, double peak, double hold, double rel) => new(rel, a, Math.Max(0, hold), peak);
        switch (ev.Kind)
        {
            case "pad":
            {
                // Two detuned saws per note through a low-pass that breathes over the bar (sweep approximated per note).
                double len = ev.Len * Step;
                foreach (int n in ev.Notes) foreach (int d in new[] { -7, 7 })
                    s.Tone(t, SoundSynth.Hz(n), E(.7, .065, len - .5, 1.1), 1, SoundSynth.Wave.Sawtooth, filter: SoundSynth.Filter.Lowpass, filterF: 1100, filterQ: .4, detuneCents: d);
                break;
            }
            case "bass":
            {
                double len = ev.Len * Step; var env = E(.012, .15, Math.Max(.05, len - .12), .18);
                s.Tone(t, SoundSynth.Hz(ev.Notes[0]), env, 1, filter: SoundSynth.Filter.Lowpass, filterF: 420);
                s.Tone(t, SoundSynth.Hz(ev.Notes[0] + 12), env, .4, SoundSynth.Wave.Triangle, filter: SoundSynth.Filter.Lowpass, filterF: 420);
                break;
            }
            case "arp":
            {
                var env = E(.004, .085, 0, .32); double f = SoundSynth.Hz(ev.Notes[0]), cut = 900 + 2600 * ev.Bright;
                s.Tone(t, f, env, 1, SoundSynth.Wave.Triangle, filter: SoundSynth.Filter.Lowpass, filterF: (cut + 500) / 2, filterQ: 2, also: echo);
                s.Tone(t, f, env, .18, SoundSynth.Wave.Square, filter: SoundSynth.Filter.Lowpass, filterF: (cut + 500) / 2, filterQ: 2, also: echo);
                break;
            }
            case "bell":
            {
                double len = ev.Len * Step, f = SoundSynth.Hz(ev.Notes[0]); var env = E(.006, .13, Math.Min(.25, len * .3), Math.Max(.6, len * 1.1));
                s.Tone(t, f, env, 1, also: echo);
                s.Tone(t, f * 2.76, E(.004, .22 * .13, 0, .35), 1, also: echo);
                s.Tone(t, f * 2, env, .18, also: echo);
                break;
            }
            case "kick": s.Tone(t, 130, E(.002, .5, 0, .28), 1, fTo: 42, glide: .12); break;
            case "snare":
                s.Noise(t, E(.002, .16, 0, .16), 1, SoundSynth.Filter.Bandpass, 1900, q: .8);
                s.Tone(t, 190, E(.002, .12, 0, .09), 1, SoundSynth.Wave.Triangle);
                break;
            case "hat": s.Noise(t, E(.002, .08, 0, ev.Open ? .22 : .045), 1, SoundSynth.Filter.Highpass, 7500); break;
        }
    }
}
