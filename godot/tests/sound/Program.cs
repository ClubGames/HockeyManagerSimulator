using System;
using System.Diagnostics;
using System.Linq;
using HockeyManagerSimulator.Game;

// Every synthesized sound renders, is audible, does not clip and stays the same for the same seed.
static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
var clock = Stopwatch.StartNew();
foreach (var name in SoundBank.Names)
{
    var a = SoundBank.Render(name); var b = SoundBank.Render(name);
    double rms = SoundSynth.Rms(a), peak = SoundSynth.Peak(a), seconds = a.Length / (double)SoundBank.Rate;
    Check(a.All(float.IsFinite), name + ": not finite");
    Check(a.SequenceEqual(b), name + ": not deterministic");
    Check(peak > .02 && peak <= 1, $"{name}: peak {peak}");
    Check(rms > .001, $"{name}: silent (rms {rms})");
    Check(seconds is > .05 and < 9, $"{name}: length {seconds}");
    Console.WriteLine($"{name,-15} {seconds,5:0.00}s peak {peak:0.000} rms {rms:0.0000}");
}
// Pitch: the whistle sits near 2850 Hz and the horn's fundamental is low (zero crossings of the sustain).
static double Crossings(float[] d, int from, int to) { int n = 0; for (int i = from + 1; i < to; i++) if (d[i - 1] < 0 != d[i] < 0) n++; return n / 2.0 / ((to - from) / (double)SoundBank.Rate); }
var tone = new SoundSynth(SoundBank.Rate, .5); tone.Tone(0, 440, new(.1, .002, .3)); var f = Crossings(tone.Buffer, 1000, 9000);
Check(Math.Abs(f - 440) < 5, "sine pitch " + f);
var click = SoundBank.UiClick("on"); Check(click.Length < SoundBank.Rate * .2, "click too long");
var (music, loop) = SoundBank.MenuMusic();
int bars = SoundBank.IntroBars + SoundBank.LoopBars;
Check(Math.Abs(music.Length - bars * 16 * SoundBank.Step * 24000) < 2, "music length");
Check(Math.Abs(loop - SoundBank.IntroBars * 16 * SoundBank.Step * 24000) < 2, "loop start");
Check(music.All(float.IsFinite) && SoundSynth.Peak(music) <= 1 && SoundSynth.Rms(music) > .01, "music level");
// Loop seam: the end flows into the loop start without a jump bigger than ordinary sample-to-sample motion.
double maxStep = 0; for (int i = 1; i < music.Length; i++) maxStep = Math.Max(maxStep, Math.Abs(music[i] - music[i - 1]));
Check(Math.Abs(music[^1] - music[loop]) <= maxStep * 1.5 + 1e-3, "loop seam");
Check(SoundBank.BarInfo(4).Section == "verse" && SoundBank.BarInfo(12).Section == "chorus" && SoundBank.BarInfo(31).Section == "break" && SoundBank.BarInfo(32).Section == "verse", "song form");
var pcm = SoundSynth.Pcm16(new[] { 1f, -1f, 0f, 2f, float.NaN });
Check(pcm.Length == 10 && pcm[0] == 0xff && pcm[1] == 0x7f && pcm[3] == 0x80 && pcm[6] == 0xff && pcm[8] == 0, "pcm16");
Console.WriteLine($"Sound synthesis: {SoundBank.Names.Count()} effects and {music.Length / 24000.0:0.0}s of menu music (loop at {loop / 24000.0:0.00}s) in {clock.ElapsedMilliseconds} ms.");
