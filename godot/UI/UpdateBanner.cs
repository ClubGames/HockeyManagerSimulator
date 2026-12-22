using System;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// UpdateBanner.tsx «Доступна новая версия» for the Godot previews: the build knows its stamp (res://build-stamp.json,
/// written by the preview workflow: the run id, the time, the commit), the menu asks GitHub for the newest
/// godot-preview-&lt;run&gt; prerelease and, when it is newer, shows a card at the bottom of the menu (never over a
/// screen or a match). «Скачать обновление» opens the release file for this platform; «Позже» hides this build's
/// reminder for a day (a newer build asks again at once), as in update.ts. Builds without a stamp (the editor,
/// local exports) never ask.
/// </summary>
internal sealed partial class UpdateBanner : PanelContainer
{
    internal readonly record struct Stamp(long Build, long Time, string Sha);
    internal readonly record struct Update(Stamp Latest, string Url);

    private const string Api = "https://api.github.com/repos/ClubGames/HockeyManagerSimulator/releases?per_page=30";
    private const string DismissPath = "user://update-dismissed.json";
    private static readonly Regex Tag = new(@"^godot-preview-(\d+)$", RegexOptions.CultureInvariant);

    private readonly Func<bool> _menuIdle;
    private HttpRequest? _http;
    private Update? _update;
    private bool _hidden;
    private Label _title = null!, _text = null!, _how = null!;
    private VBoxContainer _body = null!;

    internal UpdateBanner(Func<bool> menuIdle) { _menuIdle = menuIdle; Name = "UpdateBanner"; Visible = false; }

    /// <summary>This build's stamp (null: not a published preview).</summary>
    internal static Stamp? Current()
    {
        if (!FileAccess.FileExists("res://build-stamp.json")) return null;
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString("res://build-stamp.json"));
            var r = doc.RootElement;
            long build = r.TryGetProperty("build", out var b) && b.TryGetInt64(out long bv) ? bv : 0;
            long time = r.TryGetProperty("time", out var t) && t.TryGetInt64(out long tv) ? tv : 0;
            string sha = r.TryGetProperty("sha", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() ?? "" : "";
            return build > 0 ? new Stamp(build, time, sha) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>update.ts buildLabel: «сборка 06.12.2026 (abc1234)».</summary>
    internal static string BuildLabel(Stamp s)
    {
        string date = s.Time > 0 ? DateTimeOffset.FromUnixTimeSeconds(s.Time).ToLocalTime().ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : "№" + s.Build;
        return $"сборка {date}{(s.Sha.Length > 0 ? $" ({s.Sha})" : "")}";
    }

    /// <summary>The newest preview release newer than <paramref name="current"/> and its file for this platform (null: none).</summary>
    internal static Update? Newest(string releasesJson, Stamp current, bool android)
    {
        using var doc = JsonDocument.Parse(releasesJson);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
        Update? best = null;
        foreach (var rel in doc.RootElement.EnumerateArray())
        {
            if (rel.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) continue;
            var m = Tag.Match(rel.TryGetProperty("tag_name", out var tn) && tn.ValueKind == JsonValueKind.String ? tn.GetString() ?? "" : "");
            if (!m.Success || !long.TryParse(m.Groups[1].Value, out long run) || run <= current.Build || (best is { } b && b.Latest.Build >= run)) continue;
            string url = rel.TryGetProperty("html_url", out var h) && h.ValueKind == JsonValueKind.String ? h.GetString() ?? "" : "";
            bool hasFile = false;
            if (rel.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                foreach (var a in assets.EnumerateArray())
                {
                    string name = a.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
                    string link = a.TryGetProperty("browser_download_url", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() ?? "" : "";
                    if (link.StartsWith("https://", StringComparison.Ordinal) && (android ? name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) : name.EndsWith("Windows.zip", StringComparison.OrdinalIgnoreCase))) { url = link; hasFile = true; }
                }
            if (!hasFile) continue; // the release is still uploading its files: not offered yet
            long time = rel.TryGetProperty("published_at", out var p) && p.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(p.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) ? at.ToUnixTimeSeconds() : 0;
            string sha = rel.TryGetProperty("target_commitish", out var c) && c.ValueKind == JsonValueKind.String && Regex.IsMatch(c.GetString() ?? "", "^[0-9a-f]{7,40}$") ? c.GetString()![..7] : "";
            best = new Update(new Stamp(run, time, sha), url);
        }
        return best;
    }

    public override void _Ready()
    {
        AddThemeStyleboxOverride("panel", UiTheme.Flat(UiTheme.Surface, UiTheme.RadiusSmall, 14, 12, new Color(Ice, .5f), 1));
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); AddChild(row);
        var icon = Label("i", 15, Ice, true); icon.AutowrapMode = TextServer.AutowrapMode.Off; icon.SizeFlagsVertical = SizeFlags.ShrinkBegin; row.AddChild(icon);
        _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _body.AddThemeConstantOverride("separation", 4); row.AddChild(_body);
        _title = Label("ДОСТУПНА НОВАЯ ВЕРСИЯ", 14, Text, true); _body.AddChild(_title);
        _text = Label("", 12, Muted); _text.Name = "UpdateText"; _body.AddChild(_text);
        _how = Label(OS.GetName() == "Android"
            ? "Скачается новый APK — откройте его и нажмите «Обновить». Карьеры сохранятся."
            : "Скачается новая версия — распакуйте архив и запускайте новую папку. Карьеры сохранятся.", 12, new Color(Text, .8f)); _body.AddChild(_how);
        var buttons = new HBoxContainer(); buttons.AddThemeConstantOverride("separation", 8); _body.AddChild(buttons);
        var now = Button("Скачать обновление", true); now.Name = "UpdateNow"; now.Pressed += () => { if (_update is { } u) OS.ShellOpen(u.Url); }; buttons.AddChild(now);
        var later = Button("Позже", false); later.Name = "UpdateLater"; later.Pressed += Later; buttons.AddChild(later);
        GrowVertical = GrowDirection.Begin;
        GetViewport().SizeChanged += Place;
        MinimumSizeChanged += QueuePlace;
        Place();
        if (OS.GetCmdlineUserArgs().Length == 0 && Current() is { } cur) Check(cur);
    }

    public override void _ExitTree()
    {
        MinimumSizeChanged -= QueuePlace;
        if (IsInstanceValid(GetViewport())) GetViewport().SizeChanged -= Place;
    }

    public override void _Process(double delta)
    {
        bool show = _update != null && !_hidden && _menuIdle();
        if (Visible != show)
        {
            Visible = show;
            if (show) { Place(); CallDeferred(MethodName.Place); }
        }
    }

    private bool _placeQueued;
    private void QueuePlace()
    {
        if (_placeQueued || !IsInsideTree()) return;
        _placeQueued = true;
        CallDeferred(MethodName.RunQueuedPlace);
    }

    private void RunQueuedPlace()
    {
        _placeQueued = false;
        if (IsInsideTree()) Place();
    }

    private void Place()
    {
        var size = GetViewportRect().Size;
        if (size.X <= 0 || size.Y <= 0) return;
        float width = Mathf.Min(size.X * .92f, 480);
        // Reserve panel padding (14*2) + icon + gap so wrapped labels measure at the final width even before first layout.
        float inner = Mathf.Max(160, width - 56);
        if (_body != null) _body.CustomMinimumSize = new Vector2(inner, 0);
        if (_title != null) _title.CustomMinimumSize = new Vector2(inner, 0);
        if (_text != null) _text.CustomMinimumSize = new Vector2(inner, 0);
        if (_how != null) _how.CustomMinimumSize = new Vector2(inner, 0);
        var targetMin = new Vector2(width, 0);
        if ((CustomMinimumSize - targetMin).LengthSquared() > 0.25f) CustomMinimumSize = targetMin;
        float maxH = Mathf.Max(120, size.Y - 32);
        float h = Mathf.Clamp(GetCombinedMinimumSize().Y, 0, maxH);
        var targetSize = new Vector2(width, h);
        var targetPos = new Vector2((size.X - width) / 2, size.Y - h - 16);
        if ((Size - targetSize).LengthSquared() > 0.25f) Size = targetSize;
        if ((Position - targetPos).LengthSquared() > 0.25f) Position = targetPos;
    }

    private void Check(Stamp current)
    {
        _http = new HttpRequest { Name = "UpdateRequest", Timeout = 10 }; AddChild(_http);
        _http.RequestCompleted += (result, code, _, body) =>
        {
            if (result != (long)HttpRequest.Result.Success || code != 200) return;
            try { Offer(Newest(System.Text.Encoding.UTF8.GetString(body), current, OS.GetName() == "Android"), current); }
            catch (JsonException) { /* not a release list: stay quiet */ }
        };
        if (_http.Request(Api, new[] { "Accept: application/vnd.github+json", "User-Agent: HockeyManagerGodotPreview" }) != Error.Ok) _http.QueueFree();
    }

    internal void Offer(Update? update, Stamp current)
    {
        _update = update; if (update is not { } u) return;
        _hidden = Dismissed(u.Latest.Build);
        _text.Text = $"У вас {BuildLabel(current)}, актуальная — {BuildLabel(u.Latest)}.";
        Place();
        CallDeferred(MethodName.Place);
    }

    private void Later()
    {
        _hidden = true; Visible = false;
        if (_update is not { } u) return;
        using var f = FileAccess.Open(DismissPath, FileAccess.ModeFlags.Write);
        f?.StoreString(JsonSerializer.Serialize(new { build = u.Latest.Build, until = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds() }));
    }

    private static bool Dismissed(long build)
    {
        if (!FileAccess.FileExists(DismissPath)) return false;
        try
        {
            using var doc = JsonDocument.Parse(FileAccess.GetFileAsString(DismissPath));
            return doc.RootElement.GetProperty("build").GetInt64() == build && DateTimeOffset.UtcNow.ToUnixTimeSeconds() < doc.RootElement.GetProperty("until").GetInt64();
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException) { return false; }
    }

    /// <summary>Smoke: a release list with an older, a newer and an unfinished release picks the newer one's file.</summary>
    internal static void Smoke()
    {
        const string json = """
        [{"tag_name":"godot-preview-90","draft":false,"html_url":"https://x/90","published_at":"2026-12-01T10:00:00Z","target_commitish":"abcdef1234","assets":[{"name":"HockeyManagerGodotPreview-Windows.zip","browser_download_url":"https://x/90.zip"},{"name":"HockeyManagerGodotPreview-Android-arm64.apk","browser_download_url":"https://x/90.apk"}]},
         {"tag_name":"godot-preview-120","draft":false,"html_url":"https://x/120","published_at":"2026-12-05T10:00:00Z","target_commitish":"0123456789","assets":[{"name":"HockeyManagerGodotPreview-Windows.zip","browser_download_url":"https://x/120.zip"},{"name":"HockeyManagerGodotPreview-Android-arm64.apk","browser_download_url":"https://x/120.apk"}]},
         {"tag_name":"godot-preview-130","draft":false,"html_url":"https://x/130","assets":[]},
         {"tag_name":"app","draft":false,"assets":[]}]
        """;
        var cur = new Stamp(100, 0, "");
        if (Newest(json, cur, false) is not { } w || w.Latest.Build != 120 || w.Url != "https://x/120.zip" || w.Latest.Sha != "0123456") throw new Exception("Update check picked the wrong Windows build");
        if (Newest(json, cur, true) is not { } a || a.Url != "https://x/120.apk") throw new Exception("Update check picked the wrong APK");
        if (Newest(json, new Stamp(120, 0, ""), false) != null) throw new Exception("Update check offered the current build");
        if (!BuildLabel(new Stamp(5, 1764979200, "abc1234")).StartsWith("сборка ", StringComparison.Ordinal)) throw new Exception("Build label differs");
    }
}
