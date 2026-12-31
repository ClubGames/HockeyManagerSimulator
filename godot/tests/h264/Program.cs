// Writes test streams of the replay video encoder for check.py: for each case an Annex B stream (.h264) and the
// encoder's own reconstruction (.yuv, I420 cropped to the picture), plus an MP4 of a moving RGBA scene.
using HockeyManagerSimulator.Game;

var dir = args.Length > 0 ? args[0] : "h264-out";
Directory.CreateDirectory(dir);
var cases = new List<string>();
void Case(string name, int w, int h, int qp, bool deblock, int frames, int seed)
{
    var e = new H264IntraEncoder(w, h, 30, qp, deblock);
    var rnd = new Random(seed);
    int PW = e.PW, PH = e.PH, CW = PW / 2;
    using var es = File.Create(Path.Combine(dir, name + ".h264"));
    using var ys = File.Create(Path.Combine(dir, name + ".yuv"));
    void Nal(byte[] n) { es.Write(new byte[] { 0, 0, 0, 1 }); es.Write(n); }
    Nal(e.Sps()); Nal(e.Pps());
    for (int f = 0; f < frames; f++)
    {
        var y = new byte[PW * PH]; var u = new byte[CW * PH / 2]; var v = new byte[CW * PH / 2];
        int noise = (seed + f) % 3 == 0 ? 0 : (seed + f) % 3 == 1 ? 12 : 127;
        for (int r = 0; r < PH; r++) for (int c = 0; c < PW; c++)
            y[r * PW + c] = (byte)Math.Clamp(128 + rnd.Next(-noise, noise + 1) + (((c + f) / 5 + r / 3) % 2 == 1 ? 60 : -60) + (int)(40 * Math.Sin((c + r * 2 + f * 3) * 0.11)), 0, 255);
        for (int r = 0; r < PH / 2; r++) for (int c = 0; c < CW; c++)
        {
            u[r * CW + c] = (byte)Math.Clamp(128 + rnd.Next(-noise, noise + 1) + (c > CW / 2 ? 50 : -30), 0, 255);
            v[r * CW + c] = (byte)((c * 13 + r * 29 + f * 7) % 256);
        }
        Nal(e.Encode(y, u, v));
        for (int r = 0; r < h; r++) ys.Write(e.RecY, r * PW, w);
        for (int r = 0; r < h / 2; r++) ys.Write(e.RecU, r * CW, w / 2);
        for (int r = 0; r < h / 2; r++) ys.Write(e.RecV, r * CW, w / 2);
    }
    cases.Add($"{name} {w} {h} {qp} {(deblock ? 1 : 0)} {frames}");
}
int k = 0;
foreach (var qp in new[] { 0, 6, 12, 20, 26, 30, 37, 44, 51 }) Case($"q{qp}", 48, 32, qp, false, 3, k++ * 11);
Case("crop80x46", 80, 46, 28, false, 3, 101);
Case("crop34x18", 34, 18, 22, false, 2, 202);
Case("big320x180", 320, 180, 24, false, 2, 303);
Case("deblock", 96, 64, 30, true, 3, 404);

// an MP4 of a moving scene from RGBA, as the replay export makes it
{
    int w = 160, h = 90, fps = 30, frames = 45;
    var e = new H264IntraEncoder(w, h, fps, 24, true);
    var rgba = new byte[w * h * 4];
    var y = new byte[e.PW * e.PH]; var u = new byte[e.PW * e.PH / 4]; var v = new byte[e.PW * e.PH / 4];
    using var fs = File.Create(Path.Combine(dir, "scene.mp4"));
    using var mp4 = new Mp4Writer(fs, w, h, fps);
    for (int f = 0; f < frames; f++)
    {
        for (int r = 0; r < h; r++) for (int c = 0; c < w; c++)
        {
            int o = (r * w + c) * 4; bool puck = Math.Abs(c - (20 + f * 2.5)) < 6 && Math.Abs(r - 45) < 6;
            rgba[o] = (byte)(puck ? 20 : 200 + r / 3); rgba[o + 1] = (byte)(puck ? 20 : 225); rgba[o + 2] = (byte)(puck ? 30 : 240); rgba[o + 3] = 255;
            if (c > 76 && c < 84) { rgba[o] = 210; rgba[o + 1] = 30; rgba[o + 2] = 40; }
        }
        e.FromRgba(rgba, w, h, w * 4, 4, y, u, v);
        mp4.Add(e.Sps(), e.Pps(), e.Encode(y, u, v));
    }
    mp4.Finish();
    cases.Add($"scene.mp4 {w} {h} 24 1 {frames}");
    // the colour conversion: red, green, blue, white, black, grey through FromRgba (limited range BT.709)
    var c6 = new (int R, int G, int B)[] { (255, 0, 0), (0, 255, 0), (0, 0, 255), (255, 255, 255), (0, 0, 0), (128, 128, 128) };
    var e2 = new H264IntraEncoder(16, 16, 30); var one = new byte[16 * 16 * 4];
    var yy = new byte[256]; var uu = new byte[64]; var vv = new byte[64];
    var lines = new List<string>();
    foreach (var (R, G, B) in c6)
    {
        for (int i = 0; i < 256; i++) { one[i * 4] = (byte)R; one[i * 4 + 1] = (byte)G; one[i * 4 + 2] = (byte)B; one[i * 4 + 3] = 255; }
        e2.FromRgba(one, 16, 16, 64, 4, yy, uu, vv);
        lines.Add($"{R} {G} {B} {yy[0]} {uu[0]} {vv[0]}");
    }
    File.WriteAllLines(Path.Combine(dir, "colours.txt"), lines);
}
File.WriteAllLines(Path.Combine(dir, "cases.txt"), cases);
Console.WriteLine($"wrote {cases.Count} cases to {dir}");
