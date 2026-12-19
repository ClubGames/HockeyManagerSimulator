using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// «Скачать видео» (replayExport.ts): the 3D replay rendered offline — every frame at an exact clip time at the export
/// resolution, the TV graphics drawn in the picture — then encoded to H.264 (H264IntraEncoder, frames in parallel on
/// the worker threads) and written as an MP4 into the downloads folder (or the app's own folder where it cannot be
/// written). The edit is the web one: the whole clip in real time, a short hold, the shot and the goal again in slow
/// motion (×0.35) from the finish camera.
/// </summary>
internal static class ReplayVideo
{
    internal sealed record Options(int Height, int Fps, bool Fast, bool Slowmo, bool Graphics)
    {
        internal int Width => (int)Math.Round(Height * 16 / 9.0 / 2) * 2;
        internal static Options From(PreviewSettingsStore s) => new(
            s.Get("videoHeight") == "720" ? 720 : 1080, s.Get("videoFps") == "60" ? 60 : 30, s.Is("videoQuality", "fast"),
            s.Get("videoSlowmo") != "false", s.Get("videoGraphics") != "false");
        /// <summary>The fixed quantiser: a clear picture at a size a phone can send (smaller pictures need a finer one).</summary>
        internal int Qp => (Height > 720 ? 26 : 25) + (Fast ? 4 : 0);
    }
    internal sealed record Result(string Path, string Message, long Bytes, int Frames, double Seconds);
    /// <summary>One video frame: the clip time, the stage camera, whether it belongs to the slow-motion replay.</summary>
    internal readonly record struct Shot(double Time, string Camera, bool Replay, double Speed);

    internal const double SlowSpeed = .35;

    /// <summary>exportTimeline: the clip in real time (frame i at i/n), a 0.4 s hold on its last frame, then from 1.3 s
    /// before the shot to 0.7 s after the goal at ×0.35 from the finish camera (or the chosen fixed one).</summary>
    internal static List<Shot> Timeline(ReplayClip clip, string camera, int fps, bool slowmo)
    {
        var o = new List<Shot>();
        double dur = Math.Max(.5, clip.Duration);
        int n = Math.Max(1, (int)Math.Round(dur * fps));
        for (int i = 0; i <= n; i++) o.Add(new Shot((double)i / n, camera, false, 1));
        if (!slowmo) return o;
        double from = Math.Max(0, clip.Release - 1.3 / dur), to = Math.Min(1, clip.Goal + .7 / dur);
        string replayView = camera != "auto" ? camera : "finish";
        for (int i = 0, hold = (int)Math.Round(fps * .4); i < hold; i++) o.Add(o[^1]);
        int m = Math.Max(1, (int)Math.Round((to - from) * dur / SlowSpeed * fps));
        for (int i = 0; i <= m; i++) o.Add(new Shot(from + (to - from) * i / m, replayView, true, SlowSpeed));
        return o;
    }

    private static readonly Dictionary<char, string> Latin = new()
    {
        ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['е'] = "e", ['ё'] = "e", ['ж'] = "zh", ['з'] = "z", ['и'] = "i", ['й'] = "y",
        ['к'] = "k", ['л'] = "l", ['м'] = "m", ['н'] = "n", ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['у'] = "u", ['ф'] = "f",
        ['х'] = "kh", ['ц'] = "ts", ['ч'] = "ch", ['ш'] = "sh", ['щ'] = "shch", ['ъ'] = "", ['ы'] = "y", ['ь'] = "", ['э'] = "e", ['ю'] = "yu", ['я'] = "ya",
    };
    /// <summary>videoFileName: an ASCII name (some systems drop non-Latin names), e.g. Gol_Ivanov_2-1_SKA-CSK.mp4.</summary>
    internal static string FileName(IEnumerable<string> parts)
    {
        var sb = new StringBuilder();
        foreach (char ch in string.Join("_", parts))
        {
            char lower = char.ToLowerInvariant(ch);
            if (Latin.TryGetValue(lower, out var l)) sb.Append(ch == lower || l.Length == 0 ? l : char.ToUpperInvariant(l[0]) + l[1..]);
            else sb.Append(ch);
        }
        var name = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "[^A-Za-z0-9_.-]+", "_");
        name = System.Text.RegularExpressions.Regex.Replace(name, "_+", "_").Trim('_');
        return (name.Length == 0 ? "replay" : name) + ".mp4";
    }

    /// <summary>Where the video goes: the downloads folder when it can be written, else the app's «videos» folder.</summary>
    internal static (string Dir, string Where) Folder()
    {
        var tries = new List<(string, string)>();
        try { var d = OS.GetSystemDir(OS.SystemDir.Downloads); if (!string.IsNullOrEmpty(d)) tries.Add((d, "папка «Загрузки»")); } catch { }
        tries.Add((Path.Combine(OS.GetUserDataDir(), "videos"), "папка игры"));
        foreach (var (dir, where) in tries)
        {
            try
            {
                Directory.CreateDirectory(dir);
                var probe = Path.Combine(dir, ".hm-write-test"); File.WriteAllBytes(probe, new byte[] { 1 }); File.Delete(probe);
                return (dir, where);
            }
            catch { }
        }
        throw new IOException("нет папки, куда можно записать файл");
    }

    /// <summary>Renders the replay on `stage` and saves it. `progress` gets 0…1 on the main thread; cancelling stops
    /// between frames and removes the unfinished file. The stage gets its size, camera, zoom and quality back.</summary>
    internal static async Task<Result> Export(ReplayStage3D stage, Options o, Action<double> progress, CancellationToken ct)
    {
        var vp = stage.View?.Picture ?? throw new InvalidOperationException("3D-сцена ещё не готова");
        if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("нет видеокарты для рендеринга");
        var clip = stage.Clip; int w = o.Width, h = o.Height;
        var shots = Timeline(clip, stage.Camera, o.Fps, o.Slowmo);
        var (dir, where) = Folder();
        var b = stage.Broadcast;
        string lastName = (b?.Scorer ?? "").Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
        var parts = new List<string> { "Gol" };
        if (lastName.Length > 0) parts.Add(lastName);
        if (b?.After is { } af) parts.Add($"{af.H}-{af.A}");
        if (b != null) parts.Add($"{b.Home}-{b.Away}");
        string name = FileName(parts), path = Path.Combine(dir, name);
        for (int k = 2; File.Exists(path) && k < 1000; k++) path = Path.Combine(dir, Path.GetFileNameWithoutExtension(name) + "_" + k + ".mp4");
        string part = path + ".part";
        var started = System.Diagnostics.Stopwatch.StartNew();

        string camera0 = stage.Camera; double zoom0 = stage.Zoom, time0 = Math.Max(0, stage.Time);
        bool stretch0 = stage.View.Stretch, graphics0 = stage.Overlay.ShowGraphics; var size0 = vp.Size; var mode0 = vp.RenderTargetUpdateMode;
        var msaa0 = vp.Msaa3D; float scale0 = vp.Scaling3DScale;
        var tree = (SceneTree)Engine.GetMainLoop();
        long bytes = 0;
        try
        {
            stage.View.Stretch = false; vp.Size = new Vector2I(w, h); vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
            if (o.Fast) stage.SetQuality("standard");
            stage.Overlay.ShowGraphics = o.Graphics; stage.Overlay.Watermark = o.Graphics; stage.Zoom = 1;
            await using (var file = new FileStream(part, FileMode.Create, System.IO.FileAccess.Write, FileShare.None, 1 << 20))
            {
                var mp4 = new Mp4Writer(file, w, h, o.Fps);
                using var pipe = new EncodePipe(w, h, o.Fps, o.Qp, mp4);
                // the first frames settle the new size (the swap chain, the shadow maps): render, discard
                stage.Camera = shots[0].Camera; stage.Show(shots[0].Time);
                for (int i = 0; i < 2; i++) await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                byte[]? rgba = null; int stride = 0, channels = 4;
                for (int i = 0; i < shots.Count; i++)
                {
                    ct.ThrowIfCancellationRequested(); pipe.ThrowIfFailed();
                    var s = shots[i];
                    if (rgba == null || s != shots[i - 1])
                    {
                        stage.Camera = s.Camera; stage.Overlay.SlowSpeed = s.Replay ? s.Speed : null;
                        stage.Show(s.Time);
                        await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                        ct.ThrowIfCancellationRequested();
                        var img = vp.GetTexture()?.GetImage() ?? throw new InvalidOperationException("кадр не получен");
                        if (img.GetFormat() is not (Image.Format.Rgba8 or Image.Format.Rgb8)) img.Convert(Image.Format.Rgba8);
                        if (img.GetWidth() != w || img.GetHeight() != h) img.Resize(w, h, Image.Interpolation.Bilinear);
                        channels = img.GetFormat() == Image.Format.Rgb8 ? 3 : 4; stride = w * channels; rgba = img.GetData();
                    }
                    await pipe.Add(i, rgba, stride, channels, ct);
                    progress(pipe.Written / (double)shots.Count);
                }
                await pipe.Complete();
                progress(1);
                mp4.Finish(); bytes = file.Length;
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }
        catch
        {
            try { if (File.Exists(part)) File.Delete(part); } catch { }
            throw;
        }
        finally
        {
            if (GodotObject.IsInstanceValid(stage) && GodotObject.IsInstanceValid(vp))
            {
                vp.RenderTargetUpdateMode = mode0; stage.View.Stretch = stretch0; if (!stretch0) vp.Size = size0;
                vp.Msaa3D = msaa0; vp.Scaling3DScale = scale0;
                stage.Overlay.ShowGraphics = graphics0; stage.Overlay.Watermark = false; stage.Overlay.SlowSpeed = null;
                stage.Camera = camera0; stage.Zoom = zoom0; stage.Show(time0);
            }
        }
        double seconds = shots.Count / (double)o.Fps, took = started.Elapsed.TotalSeconds;
        string message = $"MP4 готов: {bytes / 1048576.0:0.0} МБ · {Math.Round(seconds):0} с видео · H.264 · {h}p{o.Fps} · за {Took(took)}. Сохранено — {where}: {path}";
        return new Result(path, message, bytes, shots.Count, seconds);
    }
    private static string Took(double s) => s < 60 ? $"{Math.Max(1, Math.Round(s)):0} с" : $"{(int)(s / 60)} мин {(int)Math.Round(s % 60)} с";

    /// <summary>
    /// The frames encoded on worker threads, each with its own encoder (every frame is an IDR picture, so they do not
    /// depend on each other), written to the MP4 in order. At most two frames a worker wait in the queue.
    /// </summary>
    private sealed class EncodePipe : IDisposable
    {
        private readonly Channel<(int I, byte[] Rgba, int Stride, int Ch)> _queue;
        private readonly Task[] _workers;
        private readonly Mp4Writer _mp4; private readonly int _w, _h, _fps;
        private readonly SortedDictionary<int, byte[]> _ready = new();
        private readonly object _lock = new();
        private readonly CancellationTokenSource _stop = new();
        private byte[]? _sps, _pps;
        private int _next; private volatile Exception? _failure;
        internal int Written { get { lock (_lock) return _next; } }
        internal EncodePipe(int w, int h, int fps, int qp, Mp4Writer mp4)
        {
            _mp4 = mp4; _w = w; _h = h; _fps = fps;
            int n = Math.Clamp(System.Environment.ProcessorCount - 1, 1, 8);
            _queue = Channel.CreateBounded<(int, byte[], int, int)>(new BoundedChannelOptions(n * 2) { SingleWriter = true });
            _workers = new Task[n];
            for (int k = 0; k < n; k++) _workers[k] = Task.Run(() => Work(qp));
        }
        private async Task Work(int qp)
        {
            try
            {
                var e = new H264IntraEncoder(_w, _h, _fps, qp, true);
                var y = new byte[e.PW * e.PH]; var u = new byte[e.PW * e.PH / 4]; var v = new byte[e.PW * e.PH / 4];
                lock (_lock) { _sps ??= e.Sps(); _pps ??= e.Pps(); }
                await foreach (var (i, rgba, stride, ch) in _queue.Reader.ReadAllAsync(_stop.Token))
                {
                    e.FromRgba(rgba, _w, _h, stride, ch, y, u, v);
                    var nal = e.Encode(y, u, v, i);
                    lock (_lock)
                    {
                        _ready[i] = nal;
                        while (_ready.TryGetValue(_next, out var ready)) { _ready.Remove(_next); _mp4.Add(_sps!, _pps!, ready); _next++; }
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { _failure ??= ex; _stop.Cancel(); }
        }
        internal void ThrowIfFailed() { if (_failure is Exception f) throw new IOException(f.Message, f); }
        internal async Task Add(int i, byte[] rgba, int stride, int ch, CancellationToken ct)
        {
            using var both = CancellationTokenSource.CreateLinkedTokenSource(ct, _stop.Token);
            try { await _queue.Writer.WriteAsync((i, rgba, stride, ch), both.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { ThrowIfFailed(); throw; }
        }
        internal async Task Complete()
        {
            _queue.Writer.TryComplete();
            await Task.WhenAll(_workers);
            ThrowIfFailed();
        }
        public void Dispose()
        {
            _queue.Writer.TryComplete(); _stop.Cancel();
            try { Task.WaitAll(_workers, 5000); } catch { }
            _stop.Dispose();
        }
    }

    /// <summary>The encoder and the MP4 writer without the GPU (the smoke test): a moving 96×54 picture into a file in
    /// memory, checked for its boxes, its 12 samples and the stream's parameter sets.</summary>
    internal static string SelfTest()
    {
        int w = 96, h = 54, frames = 12;
        var e = new H264IntraEncoder(w, h, 30, 26, true);
        var rgba = new byte[w * h * 4]; var y = new byte[e.PW * e.PH]; var u = new byte[e.PW * e.PH / 4]; var v = new byte[e.PW * e.PH / 4];
        using var ms = new MemoryStream();
        var mp4 = new Mp4Writer(ms, w, h, 30);
        long slices = 0;
        for (int f = 0; f < frames; f++)
        {
            for (int r = 0; r < h; r++) for (int c = 0; c < w; c++)
            {
                int o = (r * w + c) * 4; bool puck = Math.Abs(c - 10 - f * 6) < 4 && Math.Abs(r - 27) < 4;
                rgba[o] = (byte)(puck ? 10 : 210); rgba[o + 1] = (byte)(puck ? 10 : 228 - r); rgba[o + 2] = (byte)(puck ? 20 : 245); rgba[o + 3] = 255;
            }
            e.FromRgba(rgba, w, h, w * 4, 4, y, u, v);
            var nal = e.Encode(y, u, v); slices += nal.Length;
            if (nal[0] != 0x65) throw new Exception("video self-test: not an IDR slice");
            mp4.Add(e.Sps(), e.Pps(), nal);
        }
        mp4.Finish();
        var data = ms.ToArray();
        string Box(int at) => Encoding.ASCII.GetString(data, at + 4, 4);
        uint U32(int at) => (uint)(data[at] << 24 | data[at + 1] << 16 | data[at + 2] << 8 | data[at + 3]);
        if (Box(0) != "ftyp") throw new Exception("video self-test: no ftyp");
        int pos = (int)U32(0); if (Box(pos) != "mdat") throw new Exception("video self-test: no mdat");
        long mdat = (long)U32(pos + 8) << 32 | U32(pos + 12); int moov = (int)(pos + mdat);
        if (moov + 8 > data.Length || Box(moov) != "moov" || moov + U32(moov) != data.Length) throw new Exception("video self-test: moov misplaced");
        int stsz = IndexOf(data, "stsz"), avcc = IndexOf(data, "avcC");
        if (stsz < 0 || U32(stsz + 12) != frames) throw new Exception("video self-test: wrong sample count");
        if (avcc < 0 || data[avcc + 4] != 1 || data[avcc + 5] != 66) throw new Exception("video self-test: bad avcC");
        // the first sample: a 4-byte length and the slice it announces
        uint first = U32(pos + 16); if (first + 4 != U32(stsz + 16) || data[pos + 20] != 0x65) throw new Exception("video self-test: bad first sample");
        return $"video self-test {w}×{h}×{frames}: {data.Length} bytes MP4 ({slices} in slices)";
    }
    private static int IndexOf(byte[] data, string tag)
    {
        var t = Encoding.ASCII.GetBytes(tag);
        for (int i = 0; i + 4 <= data.Length; i++) if (data[i] == t[0] && data[i + 1] == t[1] && data[i + 2] == t[2] && data[i + 3] == t[3]) return i;
        return -1;
    }
}
