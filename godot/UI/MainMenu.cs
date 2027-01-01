using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// First-stage native Godot port of src/components/MainMenu.tsx. Only the menu
/// and its Play submenu are wired; destinations remain explicit placeholders.
/// </summary>
public partial class MainMenu : Control
{
    /// <summary>The browser-based mod editor: build and edit a mod without code, then download the finished .zip.</summary>
    internal const string ModEditorUrl = "https://clubgames.github.io/HockeyManager_modEditor/";

    private static Color Bg => PreviewUi.Bg;
    private static Color Panel => PreviewUi.Panel;
    private static Color Panel2 => PreviewUi.Panel2;
    private static Color Line => PreviewUi.Line;
    private static Color Text => PreviewUi.Text;
    private static Color Muted => PreviewUi.Muted;
    private static Color Accent => PreviewUi.Accent;
    private static Color Ice => PreviewUi.Ice;
    private Control _brand = null!, _nav = null!;
    private TextureRect _arena = null!;
    private ColorRect _shade = null!;
    private SnowOverlay? _snow;
    private Tween? _navFade;
    private float _panProgress;
    private TextureRect _logo = null!;
    private Label _english = null!, _description = null!, _footer = null!, _notice = null!;
    private RichTextLabel _heading = null!;
    private Button _fullscreen = null!;
    private AcceptDialog _unavailable = null!;
    private GamepadUiBridge _gamepad = null!;
    private GameAudio _audio = null!;
    private FpsOverlay _fps = null!;
    private Font? _cyrillicBold, _cyrillicMedium, _latinMedium;
    private bool _play;
    private SettingsPreview? _settings;
    private Control? _screen;
    private bool _compact;
    private bool _densityScaling;
    private Vector2I _pixelSize;
    private int _densityDpi;
    private readonly List<Button> _items = new();

    public override void _Ready()
    {
        SessionTrail.Begin();
        PerfMeter.OnMainThread();
        AppWindow.ApplyStart();
        GcMark("menu _Ready entered");
        // First child: it must observe every later dialog/popup through SceneTree.NodeAdded.
        _gamepad = new GamepadUiBridge { Name = "GamepadUiBridge" }; AddChild(_gamepad);
        // Finger drag-scroll with momentum for every ScrollContainer in the app on mobile.
        AddChild(new TouchScrollHelper { Name = "TouchScrollHelper" });
        // Sound (synthesized; follows the sound settings) and the FPS counter (showFps), both for the whole session.
        _audio = new GameAudio { Name = "GameAudio" }; AddChild(_audio);
        GcMark("gamepad + audio nodes");
        _fps = new FpsOverlay(); AddChild(_fps);
        ConfigureMobileScale();
        // One theme for the whole app (dialogs and popups included): supports Dark, Light, New Year Light (default Dec 25–Jan 10), and New Year Dark.
        GetTree().Root.Theme = UiTheme.Build(rebuild: true);
        SeasonalTheme.ApplyWindowIcon();
        PreviewSettingsStore.SettingsChanged += ApplyActiveTheme;
        _cyrillicBold = GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-700-normal.woff2");
        _cyrillicMedium = GD.Load<Font>("res://assets/reference/fonts/oswald-cyrillic-500-normal.woff2");
        _latinMedium = GD.Load<Font>("res://assets/reference/fonts/oswald-latin-500-normal.woff2");
        _arena = new TextureRect { Name = "Arena", Texture = GD.Load<Texture2D>(SeasonalTheme.MenuBackgroundPath()),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_arena); _arena.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        // menu-pan in src/index.css: 38s ease-in-out alternate, pivot at 50% 60%.
        var pan = CreateTween().SetLoops().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        pan.TweenMethod(Callable.From<float>(SetPan), 0.0, 1.0, 38);
        pan.TweenMethod(Callable.From<float>(SetPan), 1.0, 0.0, 38);
        _shade = new ColorRect { Name = "ArenaShade", MouseFilter = MouseFilterEnum.Ignore };
        UpdateShadeShader();
        AddChild(_shade); _shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _snow = new SnowOverlay { Name = "NewYearSnow", Visible = SeasonalTheme.IsNewYearStyle(), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_snow); _snow.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var glint = new ColorRect { Name = "MenuGlint", MouseFilter = MouseFilterEnum.Ignore };
        glint.Material = new ShaderMaterial { Shader = new Shader { Code = @"shader_type canvas_item;
void fragment() {
  float p = smoothstep(0.55, 1.0, mod(TIME, 9.0) / 9.0);
  float center = mix(1.55, -0.35, p);
  float band = max(0.0, 1.0 - abs(UV.x + UV.y * 0.15 - center) / 0.22);
  COLOR = vec4(1.0, 1.0, 1.0, band * 0.06);
}" } };
        AddChild(glint); glint.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        _brand = new Control { Name = "Brand", MouseFilter = MouseFilterEnum.Ignore }; AddChild(_brand);
        _logo = new TextureRect { Name = "GameLogo", Texture = GD.Load<Texture2D>(SeasonalTheme.MenuIconPath()),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore }; _brand.AddChild(_logo);
        _english = Label("HOCKEY SIMULATOR MANAGER", Ice, 12, _latinMedium); _brand.AddChild(_english);
        _heading = new RichTextLabel { Name = "GameTitle", BbcodeEnabled = true, ScrollActive = false,
            Text = "ХОККЕЙНЫЙ СИМУЛЯТОР [color=#e5323e]МЕНЕДЖЕРА[/color]", MouseFilter = MouseFilterEnum.Ignore };
        _heading.AddThemeColorOverride("default_color", Text);
        if (_cyrillicBold != null) _heading.AddThemeFontOverride("normal_font", _cyrillicBold);
        _brand.AddChild(_heading);
        _description = Label("Ведите клуб через сезон и плей-офф, выходите на лёд сами, играйте с другом по сети.", Muted, 14);
        _description.AutowrapMode = TextServer.AutowrapMode.WordSmart; _brand.AddChild(_description);
        _nav = new Control { Name = "Navigation" }; AddChild(_nav);
        _footer = Label("Хоккейный Симулятор Менеджера", new Color(Muted.R, Muted.G, Muted.B, .7f), 10);
        _footer.HorizontalAlignment = HorizontalAlignment.Center; AddChild(_footer);
        _notice = Label("GODOT · ПРЕДПРОСМОТР", Muted, 10); _notice.ClipText = true; _notice.Visible = false; AddChild(_notice); // the original menu has no such badge
        if (UiTheme.Semibold != null) _notice.AddThemeFontOverride("font", UiTheme.Semibold);
        _fullscreen = new Button { Name = "Fullscreen", Text = "Во весь экран", FocusMode = FocusModeEnum.All };
        _fullscreen.AddThemeFontSizeOverride("font_size", 12); _fullscreen.AddThemeColorOverride("font_color", Muted);
        _fullscreen.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Bg, .68f), 4, 12, 5, new Color(1, 1, 1, .12f), 1));
        _fullscreen.AddThemeStyleboxOverride("hover", UiTheme.Flat(new Color(Panel2, .96f), 4, 12, 5, Ice, 1));
        _fullscreen.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Ice, .22f), 4, 12, 5, Ice, 1));
        _fullscreen.Pressed += ToggleFullscreen; AddChild(_fullscreen); _fullscreen.Text = IsFullscreen ? "Обычный режим" : "Во весь экран"; _fullscreen.TooltipText = "F11"; AppWindow.Changed += FullscreenChanged;
        _unavailable = new AcceptDialog { Title = "Перенос интерфейса", DialogText = "Этот раздел ещё не перенесён в Godot. Исходная игра остаётся доступной." };
        AddChild(_unavailable);
        AddChild(new UpdateBanner(() => _screen == null && _settings == null && _nav.Visible)); // UpdateBanner.tsx: only over the idle menu
        Resized += Layout;
        Layout();
        _brand.Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(_brand, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        FadeNavigation();
        GcMark("menu built");
        SessionTrail.Say("Main menu ready");
        if (SessionTrail.PreviousCrash is string crash && OS.GetCmdlineUserArgs().Length == 0) CallDeferred(MethodName.ShowPreviousCrash, crash);
        if (Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--menu-smoke")) RunSmoke();
        if (Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--startup-smoke")) RunStartupSmoke();
        if (Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--layout-capture")) RunLayoutCapture();
        if (Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--device-match-smoke")) RunDeviceMatchSmoke();
        if (Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--jint-probe")) RunJintProbe();
        if (Array.Find(OS.GetCmdlineUserArgs(), x => x.StartsWith("--probe-step=", StringComparison.Ordinal)) is string step) RunStepProbe(step["--probe-step=".Length..]);
    }

    /// <summary>
    /// CI on an Android emulator: one suspect operation per launch, then full collections. LeagueCatalog.Load()
    /// leaves the Mono heap broken (the next major GC asserts in sgen-scan-object.h); this narrows it down.
    /// </summary>
    private async void RunStepProbe(string step)
    {
        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
        const string roster = LeagueCatalog.Base + "roster.json";
        try
        {
            GD.Print($"Step probe: {step}");
            object? keep = null;
            switch (step)
            {
                case "string": keep = Godot.FileAccess.GetFileAsString(roster); break;
                case "bytes": keep = Godot.FileAccess.GetFileAsBytes(roster); break;
                case "utf8": keep = System.Text.Encoding.UTF8.GetString(Godot.FileAccess.GetFileAsBytes(roster)); break;
                case "utf32":
                {
                    var b = System.Text.Encoding.UTF32.GetBytes(System.Text.Encoding.UTF8.GetString(Godot.FileAccess.GetFileAsBytes(roster)));
                    GcMark("utf32 bytes"); keep = System.Text.Encoding.UTF32.GetString(b); break;
                }
                case "document":
                {
                    string text = System.Text.Encoding.UTF8.GetString(Godot.FileAccess.GetFileAsBytes(roster)); GcMark("text");
                    using var doc = System.Text.Json.JsonDocument.Parse(text); GcMark("parsed");
                    int n = 0; foreach (var t in doc.RootElement.GetProperty("teams").EnumerateArray()) foreach (var pl in t.GetProperty("players").EnumerateArray()) { n++; keep = pl.GetProperty("name").GetString(); }
                    GD.Print($"Step probe: {n} players"); break;
                }
                case "document-bytes":
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsBytes(roster)); GcMark("parsed");
                    int n = 0; foreach (var t in doc.RootElement.GetProperty("teams").EnumerateArray()) foreach (var pl in t.GetProperty("players").EnumerateArray()) { n++; keep = pl.GetProperty("name").GetString(); }
                    GD.Print($"Step probe: {n} players"); break;
                }
                case "node": keep = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Encoding.UTF8.GetString(Godot.FileAccess.GetFileAsBytes(roster))); break;
                case "builtin": keep = LeagueCatalog.IsBuiltIn; break;
                case "jint-new": keep = new Jint.Engine(); break;
                case "jint-exec":
                {
                    var e = new Jint.Engine(); e.Execute("var a = []; for (var i = 0; i < 1000; i++) a.push({ i: i, s: 'x' + i }); var j = JSON.stringify(a);");
                    keep = e.Evaluate("j.length").ToString(); GD.Print($"Step probe: {keep}"); break;
                }
                case "jint-v8math": { var e = new Jint.Engine(); HockeyManagerSimulator.Game.V8Math.Install(e); keep = e.Evaluate("Math.sin(1) + Math.pow(2, .5)").ToString(); break; }
                case "modkernel": keep = LeagueCatalog.Kernel; break;
                case "mods-list": keep = LeagueCatalog.Library.List(); break;
                case "load": keep = LeagueCatalog.Load(); break;
                case "simd":
                {
                    var sb = new System.Text.StringBuilder(); for (int i = 0; i < 200000; i++) sb.Append((char)('a' + i % 26));
                    string big = sb.ToString(); int hits = 0;
                    for (int i = 0; i < 200; i++) { hits += big.IndexOfAny(new[] { '"', '\\' }); hits += big.AsSpan().IndexOf("xyzq".AsSpan()); keep = big.Replace('q', 'Q'); }
                    GD.Print($"Step probe: simd {hits}"); break;
                }
            }
            GcMark(step + " done");
            GC.KeepAlive(keep);
            await ToSignal(GetTree().CreateTimer(.5), SceneTreeTimer.SignalName.Timeout);
            GcMark(step + " again");
            GD.Print("Step probe passed");
        }
        catch (Exception e) { GD.PrintErr("Step probe failed: " + e); }
        GetTree().Quit();
    }

    /// <summary>With --gc-probe: a full collection and a log line, to find where the managed heap breaks on Android.</summary>
    internal static void GcMark(string where)
    {
        if (!GcProbe) return;
        GD.Print($"GC probe: {where} …");
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        GD.Print($"GC probe: {where} ok (heap {GC.GetTotalMemory(false) / 1024} KB, gen2 {GC.CollectionCount(2)})");
    }
    internal static readonly bool GcProbe = Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--gc-probe");

    /// <summary>
    /// CI on an Android emulator: the steps of a rink session one by one, each followed by a full garbage
    /// collection, so that a runtime crash (Mono on Android, not CoreCLR as on the desktop) shows which step.
    /// </summary>
    private async void RunJintProbe()
    {
        int code = 0;
        try
        {
            GD.Print($"Jint probe: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}, {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}, server GC {System.Runtime.GCSettings.IsServerGC}");
            GcMark("probe start");
            await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
            GcMark("one second later");
            await ToSignal(GetTree().CreateTimer(4), SceneTreeTimer.SignalName.Timeout);
            GcMark("five seconds later (sounds rendered)");
            if (!LeagueCatalog.IsBuiltIn) LeagueCatalog.Select(LeagueCatalog.BuiltInId);
            var teams = LeagueCatalog.Load();
            GcMark("catalog loaded");
            string roster = LeagueCatalog.NormalizedRoster().ToJsonString();
            GcMark("roster normalized");
            string rink = RuntimeAssets.Read("res://assets/runtime/interactive-shootout.js");
            string quick = RuntimeAssets.Read("res://assets/runtime/quick-simulation.js");
            GcMark("scripts read");
            string request = new System.Text.Json.Nodes.JsonObject { ["mine"] = teams[0].Id, ["theirs"] = teams[1].Id, ["side"] = 0, ["difficulty"] = "pro", ["periodMinutes"] = 1, ["penaltyClock"] = "period", ["autoSwitch"] = true }.ToJsonString();
            foreach (bool bigStack in new[] { false, true })
            {
                string lane = bigStack ? "big-stack thread" : "thread pool";
                void Probe()
                {
                    void Ok(string what) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); GD.Print($"Jint probe [{lane}]: {what} ok"); }
                    Ok("baseline");
                    var e = new Jint.Engine(); e.Execute("var x = 1 + 1;"); Ok("tiny engine");
                    e.Execute("var big = []; for (var i = 0; i < 100000; i++) big.push({ i: i, s: 'p' + i }); big = null;"); Ok("100k objects");
                    e.SetValue("__r", roster); e.Execute("var parsed = JSON.parse(__r); var n = Object.keys(parsed).length;"); Ok("roster JSON.parse");
                    HockeyManagerSimulator.Game.V8Math.Install(e); e.Execute("var m = Math.sin(1) + Math.exp(2) + Math.pow(2, .5);"); Ok("V8Math");
                    var q = new Jint.Engine(); q.Execute(quick); Ok("quick-simulation.js");
                    var k = new Jint.Engine(); HockeyManagerSimulator.Game.V8Math.Install(k); k.Execute(rink); Ok("interactive-shootout.js");
                    k.SetValue("__roster", roster); k.SetValue("__request", request); k.SetValue("__seed", 7.0);
                    k.Execute("var __s = HockeyInteractiveShootout.createMatch(__roster, __request, __seed);"); Ok("createMatch");
                    k.Evaluate("__s.metadata()"); k.Evaluate("__s.snapshot()"); Ok("metadata + snapshot");
                    var pad = new HockeyManagerSimulator.Game.InteractiveInput();
                    for (int i = 0; i < 120; i++) { k.SetValue("__pad", pad.NextPad()); k.Evaluate("__s.tick(__pad)"); }
                    Ok("120 ticks");
                }
                if (bigStack) await HockeyManagerSimulator.Game.JsThread.Run(Probe); else await System.Threading.Tasks.Task.Run(Probe);
            }
            GD.Print("Jint probe passed");
        }
        catch (Exception e) { GD.PrintErr("Jint probe failed: " + e); code = 1; }
        GetTree().Quit(code);
    }

    /// <summary>
    /// CI on an Android emulator: the played match, the single period and the shootout opened the way their buttons
    /// open them (the device's own settings), then some seconds on the ice each. Progress goes to the log (logcat).
    /// </summary>
    private async void RunDeviceMatchSmoke()
    {
        try
        {
            GD.Print($"Device smoke: menu up, GPU {RenderingServer.GetVideoAdapterName()} ({RenderingServer.GetVideoAdapterApiVersion()}), {OS.GetName()} {OS.GetVersion()}, {OS.GetProcessorName()}");
            // The device smoke must exercise the 3D path explicitly — the shipped phones default to 2D (see
            // PreviewSettingsStore), so the smoke sets 3D itself instead of relying on the default.
            PreviewSettingsStore.Open().Set("matchView", "3d");
            await ToSignal(GetTree().CreateTimer(2), SceneTreeTimer.SignalName.Timeout);
            if (!LeagueCatalog.IsBuiltIn) LeagueCatalog.Select(LeagueCatalog.BuiltInId);
            foreach (string what in new[] { "match", "period", "shootout" })
            {
                OpenLeague(what == "shootout" ? LeagueScreen.ScreenKind.Shootout : LeagueScreen.ScreenKind.Friendly);
                if (_screen is not LeagueScreen league) throw new Exception("league screen missing");
                GD.Print($"Device smoke: starting the {what}");
                string error = what == "shootout" ? await league.DeviceShootoutSmoke() : await league.DeviceMatchSmoke(what == "match");
                if (error.Length > 0) throw new Exception($"{what}: {error}");
                for (int i = 1; i <= 8; i++)
                {
                    await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
                    GD.Print($"Device smoke: {what} on the ice {i} s, {Godot.Engine.GetFramesPerSecond():0} fps");
                }
                if (what == "match")
                {
                    // past the teams' entrance (the 8 s above are inside it): the play itself in 3D, then the broadcast's
                    // replays (a goal's celebration, its replay twice, a save's replay) drawn on the device's renderer
                    GD.Print($"Device smoke: intro skipped {league.DeviceSkipIntro()}");
                    for (int i = 1; i <= 15; i++)
                    {
                        await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout);
                        GD.Print($"Device smoke: match play {i} s, {Godot.Engine.GetFramesPerSecond():0} fps, {OS.GetStaticMemoryUsage() / 1048576} MB + .NET {GC.GetTotalMemory(false) / 1048576} MB; {PerfMeter.Line}");
                    }
                    // then the match as a phone plays it — 60 engine frames per drawn one, the broadcast's own replays at its
                    // goals and stoppages — with a full collection every 30 s of play (a broken Mono heap fails there)
                    for (int i = 1; i <= 90; i++)
                    {
                        string where = league.DevicePlay(60);
                        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                        if (i % 30 == 0) { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
                        if (i % 10 == 0 || where.Contains("break") || where.Contains("FAILED")) GD.Print($"Device smoke: fast play {i} s: {where}, {OS.GetStaticMemoryUsage() / 1048576} MB + .NET {GC.GetTotalMemory(false) / 1048576} MB; {PerfMeter.Line}");
                        if (where.Contains("FAILED")) throw new Exception("fast play: " + where);
                        if (where.Contains("break") || where.Contains("paused")) break;
                    }
                    for (int step = 0; step < 4; step++)
                    {
                        if (!league.PeriodShowForCapture(step)) throw new Exception("live replay step " + step + " did not start");
                        for (int i = 1; i <= 3; i++) { await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout); GD.Print($"Device smoke: replay step {step}, {i} s, {Godot.Engine.GetFramesPerSecond():0} fps"); }
                    }
                    league.PeriodShowForCapture(-1);
                    // the touch controls' buzz (touchHaptics, on by default): without VIBRATE in the manifest Android kills the app
                    Input.VibrateHandheld(12); GD.Print("Device smoke: haptics ok");
                    for (int i = 1; i <= 5; i++) { await ToSignal(GetTree().CreateTimer(1), SceneTreeTimer.SignalName.Timeout); GD.Print($"Device smoke: match after replays {i} s"); }
                }
                CloseScreen();
                await ToSignal(GetTree().CreateTimer(.5), SceneTreeTimer.SignalName.Timeout);
            }
            GD.Print("Device match smoke passed"); GetTree().Quit(0);
        }
        catch (Exception e) { GD.PrintErr("Device match smoke failed: " + e); GetTree().Quit(1); }
    }

    // Android reports density in mdpi buckets; use logical pixels so controls stay usable on high-DPI screens.
    // The override is only for CI visual tests. Desktop scaling is unchanged.
    private void ConfigureMobileScale()
    {
        string forced=OS.GetEnvironment("HMS_TEST_DPI");
        _densityScaling=OS.HasFeature("mobile")||int.TryParse(forced,out _);
        if(!_densityScaling)return;
        _densityDpi=int.TryParse(forced,out int dpi)?dpi:DisplayServer.ScreenGetDpi();
        GetTree().Root.ContentScaleMode=Window.ContentScaleModeEnum.CanvasItems;
        UpdateMobileScale();
    }
    private void UpdateMobileScale()
    {
        var root=GetTree().Root;var size=root.Size;if(size.X<=0||size.Y<=0)return;
        float maxScale=Math.Max(1,Math.Min(size.X,size.Y)/360f);
        float factor=Math.Clamp(_densityDpi/160f,1,Math.Min(4,maxScale));
        if(size==_pixelSize && Math.Abs(root.ContentScaleFactor-factor)<.001f)return;
        _pixelSize=size;root.ContentScaleSize=size;root.ContentScaleFactor=factor;
    }
    public override void _Process(double delta) { if(_densityScaling)UpdateMobileScale(); }

    private static Label Label(string text, Color color, int size, Font? font = null)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", color); label.AddThemeFontSizeOverride("font_size", size);
        if (font != null) label.AddThemeFontOverride("font", font);
        return label;
    }
    private void SetPan(float progress)
    {
        _panProgress = progress;
        float scale = Mathf.Lerp(1.06f, 1.12f, progress);
        _arena.Scale = new Vector2(scale, scale);
        _arena.Position = new Vector2(Mathf.Lerp(-.012f, .012f, progress) * Size.X, -.01f * progress * Size.Y);
    }
    /// <summary>Open the browser-based mod editor (the link that lives in the game, like the web menu's).</summary>
    internal static void OpenModEditor() => OS.ShellOpen(ModEditorUrl);

    private void Layout()
    {
        float w = Size.X, h = Size.Y;
        if (w <= 0 || h <= 0) return;
        _arena.PivotOffset = new Vector2(w * .5f, h * .6f);
        SetPan(_panProgress);
        bool landscape = w > h && h <= 560;
        bool columns = w >= 768 || landscape;
        _compact = landscape;
        float margin = w >= 640 ? 24 : 16;
        float content = Math.Min(w - margin * 2, 1152);
        float x = (w - content) / 2;
        float gap = landscape ? 24 : 40;
        float navWidth = columns ? Math.Min(landscape ? 400 : 430, Math.Max(landscape ? 320 : 340, content * .38f)) : content;
        float leftWidth = columns ? Math.Max(80, content - navWidth - gap) : content;
        float logoSize = landscape ? 64 : w >= 768 ? 160 : w >= 640 ? 112 : 80;
        float brandHeight = columns ? (landscape ? 185 : 370) : 160;
        int navTiles = _play ? 3 : 4;
        float navHeight = (_play ? 35 : 0) + navTiles * (landscape ? 66 : 82) + (navTiles - 1) * (landscape ? 8 : 10);
        float brandY = columns ? Math.Max(12, (h - brandHeight) / 2) : Math.Max(45, (h - brandHeight - navHeight - 28) / 2);
        float navY = columns ? Math.Max(12, (h - navHeight) / 2) : brandY + brandHeight + 28;
        _brand.Position = new Vector2(x, brandY); _brand.Size = new Vector2(leftWidth, brandHeight);
        _logo.Position = Vector2.Zero; _logo.Size = new Vector2(logoSize, logoSize);
        bool inline = !columns;
        float textX = inline ? logoSize + 16 : 0;
        float textY = inline ? 0 : logoSize + (landscape ? 8 : 20);
        float textWidth = Math.Max(40, leftWidth - textX);
        _english.Position = new Vector2(textX, textY); _english.Size = new Vector2(textWidth, 20);
        _heading.Position = new Vector2(textX, textY + 23); _heading.Size = new Vector2(textWidth, inline ? 132 : landscape ? 100 : 145); _heading.AddThemeConstantOverride("line_separation", -3);
        _heading.AddThemeFontSizeOverride("normal_font_size", inline ? (w < 640 ? 30 : 40) : landscape ? 30 : w < 768 ? 42 : 46);
        _description.Visible = columns && !landscape;
        _description.Position = new Vector2(0, textY + 170); _description.Size = new Vector2(Math.Min(leftWidth, 450), 44);
        _nav.Position = new Vector2(columns ? x + leftWidth + gap : x, navY); _nav.Size = new Vector2(navWidth, navHeight);
        _footer.Visible = !landscape; _footer.Position = new Vector2(0, h - 20); _footer.Size = new Vector2(w, 16);
        _notice.Position = new Vector2(12, 8); _notice.Size = new Vector2(Math.Max(0, w - 180), 18);
        _fullscreen.Position = new Vector2(w - 146, 10); _fullscreen.Size = new Vector2(134, 30);
        _fullscreen.Visible = !OS.HasFeature("mobile"); // phones are always full screen
        BuildMenu();
    }
    private void BuildMenu()
    {
        foreach (Node child in _nav.GetChildren()) { _nav.RemoveChild(child); child.QueueFree(); }
        _items.Clear();
        float y = 0, height = _compact ? 66 : 82, gap = _compact ? 8 : 10, width = _nav.Size.X;
        if (_play)
        {
            var back = new Button { Name = "Back", Text = "← Назад", Position = Vector2.Zero, Size = new Vector2(88, 30) };
            back.AddThemeFontSizeOverride("font_size", 12); back.AddThemeColorOverride("font_color", Text); back.AddThemeColorOverride("font_hover_color", UiTheme.IsLight ? Text : Colors.White);
            back.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Bg, .82f), 3, 10, 4, new Color(1, 1, 1, .12f), 1));
            back.AddThemeStyleboxOverride("hover", UiTheme.Flat(new Color(Panel2, .96f), 3, 10, 4, Ice, 1));
            back.Pressed += () => SetLevel(false); _nav.AddChild(back);
            var slash = new Panel { Position = new Vector2(98, 6), Size = new Vector2(4, 18), MouseFilter = MouseFilterEnum.Ignore }; slash.AddThemeStyleboxOverride("panel", UiTheme.Flat(Accent, 0, 0, 0)); _nav.AddChild(slash);
            var title = Label("ИГРАТЬ", Text, 19, _cyrillicBold ?? _cyrillicMedium); title.Position = new Vector2(110, 0); title.Size = new Vector2(width - 110, 30); title.VerticalAlignment = VerticalAlignment.Center; _nav.AddChild(title);
            y = 38;
            Tile("career", "КАРЬЕРА", "Звенья, обмены, контракты, плей-офф", "trophy", Accent, y, width, height, () => OpenLeague(LeagueScreen.ScreenKind.Career)); y += height + gap;
            Tile("shootout", "БУЛЛИТЫ", "Вы бьёте, вратарь — компьютер", "1:1", Ice, y, width, height, () => OpenLeague(LeagueScreen.ScreenKind.Shootout)); y += height + gap;
            Tile("friendly", "ТОВАРИЩЕСКИЙ МАТЧ", "Любые два клуба, вы на льду — без сохранения", "play", Line, y, width, height, () => OpenLeague(LeagueScreen.ScreenKind.Friendly));
        }
        else
        {
            Tile("play", "ИГРАТЬ", "Карьера, буллиты и матчи", "play", Accent, y, width, height, () => SetLevel(true)); y += height + gap;
            Tile("online", "ОНЛАЙН", "Матч с другом по Wi-Fi", "online", Ice, y, width, height, OpenOnline); y += height + gap;
            Tile("settings", "НАСТРОЙКИ", "Графика, звук, управление", "settings", Line, y, width, height, OpenSettings); y += height + gap;
            Tile("mod-editor", "РЕДАКТОР МОДОВ", "Создайте свою лигу в браузере", "cube", Ice, y, width, height, OpenModEditor);
        }
        for (int i = 0; i < _items.Count; i++)
        {
            if (_settings != null || _screen != null) _items[i].FocusMode = FocusModeEnum.None;
            _items[i].FocusNeighborTop = _items[(i + _items.Count - 1) % _items.Count].GetPath();
            _items[i].FocusNeighborBottom = _items[(i + 1) % _items.Count].GetPath();
        }
    }
    private void Tile(string id, string title, string subtitle, string icon, Color tone, float y, float width, float height, Action action)
    {
        // NHL 27 sharp athletic hub card: 4 px radius, bold vertical left accent stripe, crisp matte slate surface
        bool isHero = tone == Accent;
        bool light = UiTheme.IsLight;
        var accentCol = isHero ? Accent : tone == Ice ? Ice : light ? new Color(0.15f, 0.3f, 0.45f, .45f) : new Color(1, 1, 1, .35f);
        var button = new Button { Name = id, Position = new Vector2(0, y), Size = new Vector2(width, height), FocusMode = FocusModeEnum.All, ClipContents = true };
        Color baseFill = light
            ? (isHero ? new Color(Color.FromHtml("#fff1f3"), .94f) : new Color(UiTheme.Surface, .92f))
            : (isHero ? Color.FromHtml("#1f0a11") : new Color(Color.FromHtml("#0b1019"), .93f));
        Color hoverFill = light
            ? (isHero ? new Color(Color.FromHtml("#ffe4e8"), .98f) : new Color(UiTheme.Surface2, .98f))
            : (isHero ? Color.FromHtml("#2d0d17") : new Color(Color.FromHtml("#141d2c"), .97f));
        Color edge = isHero ? new Color(Accent, light ? .65f : .55f) : tone == Ice ? new Color(Ice, light ? .48f : .35f) : light ? new Color(0, 0.1f, 0.2f, .16f) : new Color(1, 1, 1, .10f);
        Color edgeHover = isHero ? Accent.Lightened(light ? -.05f : .12f) : tone == Ice ? Ice : new Color(Ice, .65f);
        StyleBoxFlat Card(Color c, Color border, int bLeft)
        {
            var box = UiTheme.Flat(c, 4, 0, 0, border, 1);
            box.BorderWidthLeft = bLeft;
            box.ShadowColor = isHero ? new Color(Accent, light ? .16f : .18f) : new Color(0, 0, 0, light ? .12f : .35f); box.ShadowSize = isHero ? 14 : 8; box.ShadowOffset = new Vector2(0, 3);
            return box;
        }
        button.AddThemeStyleboxOverride("normal", Card(baseFill, edge, 4));
        button.AddThemeStyleboxOverride("hover", Card(hoverFill, edgeHover, 5));
        Color pressHero = light ? Color.FromHtml("#ffd0d8") : Color.FromHtml("#18070d");
        button.AddThemeStyleboxOverride("pressed", Card(isHero ? pressHero : new Color(UiTheme.Raised, .98f), edgeHover, 5));
        button.AddThemeStyleboxOverride("hover_pressed", Card(isHero ? pressHero : new Color(UiTheme.Raised, .98f), edgeHover, 5));
        var focus = UiTheme.Flat(new Color(0, 0, 0, 0), 4, 0, 0, Ice, 2); focus.SetExpandMarginAll(1);
        button.AddThemeStyleboxOverride("focus", focus);
        // crisp solid left accent strip inside clip bounds
        var bar = new Panel { Position = new Vector2(0, 0), Size = new Vector2(4, height), MouseFilter = MouseFilterEnum.Ignore };
        bar.AddThemeStyleboxOverride("panel", UiTheme.Flat(accentCol, 0, 0, 0)); button.AddChild(bar);
        // razor-thin top specular line
        var sheen = new Panel { Position = new Vector2(4, 0), Size = new Vector2(Math.Max(0, width - 4), 1), MouseFilter = MouseFilterEnum.Ignore };
        sheen.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(1, 1, 1, isHero ? .16f : .08f), 0, 0, 0)); button.AddChild(sheen);
        button.Pressed += () => action(); _nav.AddChild(button); _items.Add(button);
        Tween? motion = null; bool hovered = false, focused = false;
        void MoveTile()
        {
            motion?.Kill(); motion = button.CreateTween();
            motion.TweenProperty(button, "position:x", hovered || focused && !GamepadUiBridge.PointerMode ? 6.0 : 0.0, .14).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }
        button.MouseEntered += () => { hovered = true; MoveTile(); };
        button.MouseExited += () => { hovered = false; MoveTile(); };
        button.FocusEntered += () => { focused = true; MoveTile(); };
        button.FocusExited += () => { focused = false; MoveTile(); };
        float iconBox = _compact ? 40 : 46, pad = 16;
        var iconColor = isHero ? Colors.White : tone == Line ? new Color(Text, .90f) : tone;
        var square = new Panel { Position = new Vector2(pad, (height - iconBox) / 2), Size = new Vector2(iconBox, iconBox), MouseFilter = MouseFilterEnum.Ignore };
        square.AddThemeStyleboxOverride("panel", isHero
            ? UiTheme.Flat(Accent, 3, 0, 0, new Color(1, 1, 1, .22f), 1)
            : UiTheme.Flat(tone == Line ? (light ? new Color(0, 0.1f, 0.2f, .07f) : new Color(1, 1, 1, .06f)) : new Color(tone, .14f), 3, 0, 0, new Color(tone == Line ? (light ? Text : Colors.White) : tone, .28f), 1));
        button.AddChild(square);
        if (icon is "play" or "settings" or "trophy" or "online" or "cube")
        {
            float g = iconBox * .44f;
            var image = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Texture = GD.Load<Texture2D>($"res://assets/ui/{icon}.svg"), Modulate = iconColor, MouseFilter = MouseFilterEnum.Ignore };
            square.AddChild(image); image.Position = new Vector2((iconBox - g) / 2, (iconBox - g) / 2); image.Size = new Vector2(g, g);
        }
        else { var symbol = Label(icon, iconColor, 19, _latinMedium); symbol.HorizontalAlignment = HorizontalAlignment.Center; symbol.VerticalAlignment = VerticalAlignment.Center; symbol.Position = Vector2.Zero; symbol.Size = new Vector2(iconBox, iconBox); square.AddChild(symbol); }
        float textX = pad + iconBox + 14, textW = width - textX - 46;
        var header = Label(title, light ? Text : Colors.White, _compact ? 20 : 22, _cyrillicBold ?? _cyrillicMedium); header.Position = new Vector2(textX, height / 2 - (_compact ? 22 : 25)); header.Size = new Vector2(textW, 28); header.ClipText = true; button.AddChild(header);
        var sub = Label(subtitle, isHero ? (light ? new Color(Text, .82f) : new Color(1, 1, 1, .78f)) : Muted, 12, UiTheme.Regular); sub.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; sub.Position = new Vector2(textX, height / 2 + 4); sub.Size = new Vector2(textW, 18); sub.ClipText = true; button.AddChild(sub);
        var chevron = new Panel { Position = new Vector2(width - 38, (height - 28) / 2), Size = new Vector2(26, 28), MouseFilter = MouseFilterEnum.Ignore };
        chevron.AddThemeStyleboxOverride("panel", isHero ? UiTheme.Flat(new Color(Accent, light ? .16f : .32f), 3, 0, 0, new Color(Accent, .55f), 1) : UiTheme.Flat(light ? new Color(0, 0.1f, 0.2f, .06f) : new Color(1, 1, 1, .05f), 3, 0, 0, light ? new Color(0, 0.1f, 0.2f, .14f) : new Color(1, 1, 1, .08f), 1)); button.AddChild(chevron);
        var arrow = Label("›", isHero ? (light ? Accent : Colors.White) : tone == Line ? Muted : tone, 18); arrow.HorizontalAlignment = HorizontalAlignment.Center; arrow.VerticalAlignment = VerticalAlignment.Center; arrow.Position = new Vector2(0, -2); arrow.Size = new Vector2(26, 28); chevron.AddChild(arrow);
    }
    private void SetLevel(bool play)
    {
        _play = play; Layout(); FadeNavigation();
        if (_items.Count > 0) _items[0].GrabFocus();
    }
    private void FadeNavigation()
    {
        _navFade?.Kill(); _nav.Modulate = new Color(1, 1, 1, 0);
        _navFade = CreateTween();
        _navFade.TweenProperty(_nav, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationPaused) SessionTrail.ToBackground();
        else if (what == NotificationApplicationResumed) SessionTrail.Resumed();
        // (not on leaving the tree: an app torn down by a crash leaves it too, and the next start would not say so)
        else if (what == NotificationWMCloseRequest) SessionTrail.Closed();
        else if (what == NotificationWMGoBackRequest) BackRequested();
    }

    /* Android's back button / gesture. project.godot turns off quit_on_go_back (Godot's default quits the app on any
       screen, mid-match included): the back press becomes an Escape key press (so ui_cancel too) that the open screen
       handles as on a desktop — a match pauses, a dialog or panel closes; one nobody handles at the top of the main menu
       asks for a second press within two seconds to leave the game. */
    /// <summary>True while BackRequested pushes its Escape (synchronously) through the viewport.</summary>
    private bool _backInFlight;
    private ulong _lastBack;
    private Label? _backToast;
    private void BackRequested()
    {
        // straight into the root viewport (its embedded dialogs included), not through Input's buffer: that is only
        // flushed by a platform's event loop (never in a headless smoke)
        // (the default device: ui_cancel's Escape matches only its own device)
        var root = GetTree().Root;
        _backInFlight = true;
        try { root.PushInput(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = true }); }
        finally { _backInFlight = false; }
        root.PushInput(new InputEventKey { Keycode = Key.Escape, PhysicalKeycode = Key.Escape, Pressed = false });
    }
    private void BackAtTop()
    {
        ulong now = Time.GetTicksMsec();
        if (_lastBack != 0 && now - _lastBack < 2000) { SessionTrail.Closed(); GetTree().Quit(); return; }
        _lastBack = now;
        if (_backToast == null)
        {
            _backToast = new Label { Name = "BackToast", Text = "Нажмите «Назад» ещё раз, чтобы выйти", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            _backToast.AddThemeColorOverride("font_color", new Color(1, 1, 1));
            _backToast.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .85f));
            _backToast.AddThemeConstantOverride("outline_size", 8);
            _backToast.AddThemeFontSizeOverride("font_size", 20);
            AddChild(_backToast);
            _backToast.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom); _backToast.GrowHorizontal = GrowDirection.Both;
            _backToast.OffsetTop = -96; _backToast.OffsetBottom = -60;
        }
        _backToast.Modulate = Colors.White; _backToast.Visible = true; MoveChild(_backToast, -1);
        var t = CreateTween(); t.TweenInterval(1.4); t.TweenProperty(_backToast, "modulate:a", 0f, .5f); t.TweenCallback(Callable.From(() => { if (_backToast != null) _backToast.Visible = false; }));
    }
    internal bool BackToastShown => _backToast?.Visible == true;

    /// <summary>The previous session stopped without closing or going to the background: show its last steps.</summary>
    private void ShowPreviousCrash(string trail)
    {
        var dialog = new AcceptDialog
        {
            Title = "Прошлый запуск завершился аварийно",
            DialogText = "Игра закрылась сама. Последние шаги перед этим:\n\n" + trail + "\n\nЕсли это повторяется, скопируйте текст и приложите его к сообщению об ошибке.",
            OkButtonText = "Закрыть", DialogAutowrap = true,
        };
        dialog.AddButton("Скопировать", true, "copy");
        dialog.CustomAction += action => { if (action == "copy") DisplayServer.ClipboardSet(trail); };
        AddChild(dialog);
        dialog.PopupCentered(new Vector2I(Math.Min(720, (int)GetViewportRect().Size.X - 24), 0));
    }

    private void OpenLeague(LeagueScreen.ScreenKind kind)
    {
        if (_screen != null || _settings != null) return;
        SessionTrail.Mark("экран " + kind);
        var screen = new LeagueScreen(kind) { Name = "LeagueScreen" };
        _screen = screen; foreach (var item in _items) item.FocusMode = FocusModeEnum.None;
        _fullscreen.FocusMode = FocusModeEnum.None; _fullscreen.Hide(); _nav.Hide(); AddChild(screen); screen.Closed += CloseScreen;
    }
    private void OpenOnline()
    {
        if (_screen != null || _settings != null) return;
        SessionTrail.Mark("экран сети");
        var screen = new OnlineScreen { Name = "OnlineScreen" };
        _screen = screen; foreach (var item in _items) item.FocusMode = FocusModeEnum.None;
        _fullscreen.FocusMode = FocusModeEnum.None; _fullscreen.Hide(); _nav.Hide(); AddChild(screen); screen.Closed += CloseScreen;
    }
    private void CloseScreen()
    {
        if (_screen == null) return;
        SessionTrail.Mark("главное меню");
        RemoveChild(_screen); _screen.QueueFree(); _screen = null;
        foreach (var item in _items) item.FocusMode = FocusModeEnum.All;
        _fullscreen.FocusMode = FocusModeEnum.All; _nav.Show(); _fullscreen.Show();
        if (_items.Count > 0) _items[0].GrabFocus();
    }
    private void OpenSettings()
    {
        if (_settings != null) return;
        _settings = new SettingsPreview { Name = "SettingsPreview" };
        foreach (var item in _items) item.FocusMode = FocusModeEnum.None;
        _fullscreen.FocusMode = FocusModeEnum.None;
        AddChild(_settings);
        _settings.Closed += CloseSettings;
    }
    private void CloseSettings()
    {
        if (_settings == null) return;
        RemoveChild(_settings); _settings.QueueFree(); _settings = null;
        foreach (var item in _items) item.FocusMode = FocusModeEnum.All;
        _fullscreen.FocusMode = FocusModeEnum.All;
        if (_items.Count > 2) _items[2].GrabFocus();
    }
    private void ShowUnavailable() => PreviewUi.PopupSized(_unavailable, this);
    private static bool IsFullscreen => AppWindow.IsFullscreen;
    private void ToggleFullscreen() => AppWindow.Toggle();
    private void FullscreenChanged(bool on) { if (IsInstanceValid(_fullscreen)) _fullscreen.Text = on ? "Обычный режим" : "Во весь экран"; }
    private void UpdateShadeShader()
    {
        if (_shade == null) return;
        bool light = UiTheme.IsLight, ny = UiTheme.IsNewYear;
        string code = light
            ? @"shader_type canvas_item;
void fragment() {
  vec4 base = vec4(0.93, 0.96, 0.99, clamp(max(mix(0.28, 0.88, UV.x), mix(0.20, 0.82, UV.y * UV.y)), 0.0, 0.90));
  float warm = max(0.0, 1.0 - distance(UV, vec2(0.18, 0.05)) / 0.55) * " + (ny ? "0.14" : "0.06") + @";
  float pine = max(0.0, 1.0 - distance(UV, vec2(0.92, 1.0)) / 0.55) * " + (ny ? "0.12" : "0.08") + @";
  base.rgb = mix(base.rgb, vec3(1.0, 0.94, 0.84), warm);
  base.rgb = mix(base.rgb, vec3(0.84, 0.93, 0.90), pine);
  COLOR = base;
}"
            : @"shader_type canvas_item;
void fragment() {
  vec4 base = vec4(" + (ny ? "0.024, 0.068, 0.098" : "0.027, 0.047, 0.086") + @", clamp(max(mix(0.35, 0.96, UV.x), mix(0.30, 0.94, UV.y * UV.y)), 0.0, 0.96));
  float red = max(0.0, 1.0 - distance(UV, vec2(0.2, 0.0)) / 0.55) * 0.16;
  float gold = max(0.0, 1.0 - distance(UV, vec2(0.9, 1.0)) / 0.5) * 0.14;
  base.rgb += " + (ny ? "vec3(0.88, 0.22, 0.28) * red + vec3(0.95, 0.78, 0.30) * gold" : "vec3(0.90, 0.20, 0.24) * red + vec3(0.56, 0.85, 0.94) * gold") + @";
  COLOR = base;
}";
        _shade.Material = new ShaderMaterial { Shader = new Shader { Code = code } };
    }

    private void ApplyActiveTheme()
    {
        if (!IsInsideTree()) return;
        bool wasLight = UiTheme.IsLight, wasNy = UiTheme.IsNewYear;
        GetTree().Root.Theme = UiTheme.Build(rebuild: true);
        if (wasLight == UiTheme.IsLight && wasNy == UiTheme.IsNewYear) return;
        SeasonalTheme.ApplyWindowIcon();
        _arena.Texture = GD.Load<Texture2D>(SeasonalTheme.MenuBackgroundPath());
        _logo.Texture = GD.Load<Texture2D>(SeasonalTheme.MenuIconPath());
        UpdateShadeShader();
        if (_snow != null) _snow.Visible = UiTheme.IsNewYear;
        _english.AddThemeColorOverride("font_color", Ice);
        _heading.AddThemeColorOverride("default_color", Text);
        _description.AddThemeColorOverride("font_color", Muted);
        _footer.AddThemeColorOverride("font_color", new Color(Muted.R, Muted.G, Muted.B, .7f));
        _fullscreen.AddThemeColorOverride("font_color", Muted);
        _fullscreen.AddThemeStyleboxOverride("normal", UiTheme.Flat(new Color(Bg, .72f), 4, 12, 5, new Color(Line, .55f), 1));
        _fullscreen.AddThemeStyleboxOverride("hover", UiTheme.Flat(new Color(Panel2, .96f), 4, 12, 5, Ice, 1));
        _fullscreen.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Ice, .22f), 4, 12, 5, Ice, 1));
        BuildMenu();
    }

    public override void _ExitTree()
    {
        AppWindow.Changed -= FullscreenChanged;
        PreviewSettingsStore.SettingsChanged -= ApplyActiveTheme;
    }
    public override void _Input(InputEvent e)
    {
        // F11 everywhere (menu, career, the match): full screen ⇄ window
        if (AppWindow.Desktop && AppWindow.IsToggleKey(e)) { AppWindow.Toggle(); GetViewport().SetInputAsHandled(); }
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (_settings == null && _screen == null && _play && !_unavailable.Visible && e.IsActionPressed("ui_cancel")) { SetLevel(false); GetViewport().SetInputAsHandled(); }
        else if (_backInFlight && e is InputEventKey { Pressed: true } && _settings == null && _screen == null && !_unavailable.Visible) { GetViewport().SetInputAsHandled(); BackAtTop(); }
    }
    // Wait several frames before exiting to exercise an exported build's real startup/render loop.
    private async void RunStartupSmoke()
    {
        await ToSignal(GetTree().CreateTimer(3), SceneTreeTimer.SignalName.Timeout);
        if (_items.Count != 4 || _items[0].Name.ToString() != "play")
        {
            GD.PushError("Startup smoke: main menu missing"); GetTree().Quit(1); return;
        }
        if (_nav.Modulate.A < .99f || _arena.Scale.X <= 1.06f)
        {
            GD.PushError("Startup smoke: menu animation did not advance"); GetTree().Quit(1); return;
        }
        OpenSettings();
        await ToSignal(GetTree().CreateTimer(.5), SceneTreeTimer.SignalName.Timeout);
        if (_settings == null || !_settings.LayoutIsVisible())
        {
            GD.PushError("Startup smoke: settings layout is not visible"); GetTree().Quit(1); return;
        }
        foreach (var viewport in new[] { new Vector2(1366, 768), new Vector2(844, 390), new Vector2(390, 844) })
        {
            Size = viewport; Layout();
            await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
            if (_settings == null || !_settings.LayoutIsVisible())
            { GD.PushError($"Startup smoke: settings outside viewport {viewport}"); GetTree().Quit(1); return; }
        }
        _settings.CloseForSmoke();
        await ToSignal(GetTree().CreateTimer(.4), SceneTreeTimer.SignalName.Timeout);
        if (_settings != null) { GD.PushError("Startup smoke: settings close animation failed"); GetTree().Quit(1); return; }
        OpenLeague(LeagueScreen.ScreenKind.Friendly);
        if (_screen is not LeagueScreen league) { GD.PushError("Startup smoke: league screen missing"); GetTree().Quit(1); return; }
        league.Smoke();
        foreach (var viewport in new[] { new Vector2(1366, 768), new Vector2(844, 390), new Vector2(390, 844) })
        {
            Size = viewport; Layout();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            if (!league.LayoutIsVisible()) { GD.PushError($"Startup smoke: league layout invalid {viewport}"); GetTree().Quit(1); return; }
        }
        CloseScreen();
        OpenLeague(LeagueScreen.ScreenKind.Career);
        if (_screen is not LeagueScreen career || !career.ShowCareerFixtureForSmoke()) { GD.PushError("Startup smoke: save preview missing"); GetTree().Quit(1); return; }
        foreach (var viewport in new[] { new Vector2(1366, 768), new Vector2(844, 390), new Vector2(390, 844) })
        {
            Size = viewport; Layout();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            foreach (string page in new[] { "standings", "roster", "schedule", "club", "lineup", "leaders" })
            {
                career.SetSavePageForSmoke(page);
                await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
                if (!career.SaveLayoutIsVisible()) { GD.PushError($"Startup smoke: save preview {page} layout invalid {viewport}"); GetTree().Quit(1); return; }
            }
        }
        CloseScreen();
        OpenLeague(LeagueScreen.ScreenKind.Career);
        if (_screen is not LeagueScreen generatedCareer || !generatedCareer.ShowGeneratedForSmoke()) { GD.PushError("Startup smoke: generated calendar missing"); GetTree().Quit(1); return; }
        foreach (var viewport in new[] { new Vector2(1366, 768), new Vector2(844, 390), new Vector2(390, 844) })
        {
            Size = viewport; Layout();
            await ToSignal(GetTree().CreateTimer(.15), SceneTreeTimer.SignalName.Timeout);
            if (!generatedCareer.GeneratedLayoutIsVisible()) { GD.PushError($"Startup smoke: generated calendar layout invalid {viewport}"); GetTree().Quit(1); return; }
        }
        CloseScreen();
        GD.Print("Exported startup smoke passed"); GetTree().Quit(0);
    }
    // Render real viewport screenshots for visual review in CI (not used by the release).
    private async void RunLayoutCapture()
    {
        try
        {
            string output = OS.GetEnvironment("HMS_LAYOUT_OUTPUT");
            if (string.IsNullOrEmpty(output)) throw new Exception("HMS_LAYOUT_OUTPUT is required");
            System.IO.Directory.CreateDirectory(output);
            var captureNames = new HashSet<string>(StringComparer.Ordinal);
            async System.Threading.Tasks.Task Wait() { await ToSignal(GetTree().CreateTimer(.35), SceneTreeTimer.SignalName.Timeout); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
            async System.Threading.Tasks.Task Capture(string name)
            {
                if (!captureNames.Add(name)) throw new Exception("Duplicate screenshot name: " + name);
                await Wait();
                if (_screen == null && _settings == null && _heading.GetContentHeight() > _heading.Size.Y + 1) throw new Exception($"Menu title is clipped: {name}; content={_heading.GetContentHeight()} box={_heading.Size.Y}");
                if (_screen == null && _settings == null && _description.Visible && _heading.Position.Y + _heading.GetContentHeight() > _description.Position.Y + 1) throw new Exception($"Menu title overlaps description: {name}; bottom={_heading.Position.Y+_heading.GetContentHeight()} description={_description.Position.Y}");
                var image = GetViewport().GetTexture().GetImage();
                if (image == null || image.IsEmpty() || image.SavePng(System.IO.Path.Combine(output, name + ".png")) != Error.Ok) throw new Exception("Screenshot failed: " + name);
            }
            string dimensions=OS.GetEnvironment("HMS_LAYOUT_SIZE");
            var parts=dimensions.Split('x');if(parts.Length!=2||!int.TryParse(parts[0],out int width)||!int.TryParse(parts[1],out int height))throw new Exception("Invalid HMS_LAYOUT_SIZE");
            foreach (var viewport in new[] { new Vector2I(width,height) })
            {
                await Wait(); string suffix = $"{viewport.X}x{viewport.Y}" + OS.GetEnvironment("HMS_LAYOUT_SUFFIX");
                var actual=GetViewport().GetVisibleRect().Size;
                if (Math.Abs(actual.X-viewport.X)>1||Math.Abs(actual.Y-viewport.Y)>1) throw new Exception($"Unexpected viewport {actual}; expected {viewport}");
                SetLevel(false); await Capture("menu_" + suffix);
                SetLevel(true); await Capture("play_" + suffix);
                OpenSettings(); await Capture("settings_" + suffix); CloseSettings();
                OpenOnline(); await Wait(); await Capture("online_" + suffix); CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Friendly); await Capture("friendly_" + suffix);
                if(_screen is not LeagueScreen friendly||!await friendly.PeriodForCapture())throw new Exception("Interactive period capture fixture missing");
                await Wait();if(!friendly.PeriodLayoutForCapture())throw new Exception("Interactive period layout exceeds viewport");await Capture("interactive_period_"+suffix);
                // the clean match screen: only the ice, the scorebug and (touch) the pads with the pause corner
                if(!friendly.PeriodCleanForCapture(true))throw new Exception("Clean match screen did not start");
                await Wait();await Wait();if(!friendly.PeriodCleanLayoutForCapture())throw new Exception("Clean match screen layout invalid");await Capture("interactive_clean_"+suffix);
                if(!friendly.PeriodCleanForCapture(false))throw new Exception("Clean match screen did not return to the pause");
                // review JPEGs of the 3D match (outside the counted PNG set): the whole screen and the play up close
                string preview3d=OS.GetEnvironment("HMS_3D_PREVIEW");
                if(preview3d.Length>0&&viewport.X==1366)
                {
                    if(!friendly.Period3DCameraForCapture("broadcast",1))throw new Exception("3D view missing in the played period");
                    await Wait();await Wait();
                    var full=GetViewport().GetTexture().GetImage();full.Resize(400,225,Image.Interpolation.Bilinear);
                    if(full.SaveJpg(preview3d+"-full.jpg",.5f)!=Error.Ok)throw new Exception("3D preview failed");
                    if(!friendly.Period3DCameraForCapture("broadcast",.45))throw new Exception("3D view missing in the played period");
                    await Wait();await Wait();
                    var r3=friendly.Period3DRectForCapture();var rect=new Rect2I((int)r3.Position.X,(int)r3.Position.Y,(int)r3.Size.X,(int)r3.Size.Y);var close=GetViewport().GetTexture().GetImage();
                    rect=rect.Intersection(new Rect2I(Vector2I.Zero,close.GetSize()));if(rect.Size.X<50||rect.Size.Y<50)throw new Exception("3D view too small: "+rect);
                    close=close.GetRegion(rect);close.Resize(480,Math.Max(1,rect.Size.Y*480/rect.Size.X),Image.Interpolation.Bilinear);
                    if(close.SaveJpg(preview3d+"-close.jpg",.5f)!=Error.Ok)throw new Exception("3D close preview failed");
                    friendly.Period3DCameraForCapture(null,0);await Wait();
                    // the teams' entrance (matchIntro): four moments of it on one sheet
                    var moments=friendly.PeriodIntroMomentsForCapture();if(moments.Length!=4)throw new Exception("3D intro did not start for the review picture");
                    Image? introSheet=null;
                    for(int m=0;m<moments.Length;m++)
                    {
                        if(!friendly.PeriodIntroForCapture(moments[m]))throw new Exception("3D intro capture failed at "+moments[m]);
                        await Wait();await Wait();
                        var shot=GetViewport().GetTexture().GetImage();shot.Resize(400,225,Image.Interpolation.Bilinear);
                        introSheet??=Image.CreateEmpty(800,450,false,shot.GetFormat());
                        introSheet.BlitRect(shot,new Rect2I(Vector2I.Zero,shot.GetSize()),new Vector2I(m%2*400,m/2*225));
                    }
                    friendly.PeriodIntroForCapture(-1);await Wait();
                    if(introSheet==null||introSheet.SaveJpg(preview3d+"-intro.jpg",.85f)!=Error.Ok)throw new Exception("3D intro picture failed");
                    // after the final siren (matchOutro, a Cup final over the opening faceoff's frame): four moments on one sheet
                    var outroMoments=friendly.PeriodOutroMomentsForCapture();if(outroMoments.Length!=4)throw new Exception("3D outro did not start for the review picture");
                    Image? outroSheet=null;
                    for(int m=0;m<outroMoments.Length;m++)
                    {
                        if(!friendly.PeriodOutroForCapture(outroMoments[m]))throw new Exception("3D outro capture failed at "+outroMoments[m]);
                        await Wait();await Wait();
                        var shot=GetViewport().GetTexture().GetImage();shot.Resize(400,225,Image.Interpolation.Bilinear);
                        outroSheet??=Image.CreateEmpty(800,450,false,shot.GetFormat());
                        outroSheet.BlitRect(shot,new Rect2I(Vector2I.Zero,shot.GetSize()),new Vector2I(m%2*400,m/2*225));
                    }
                    friendly.PeriodOutroForCapture(-1);await Wait();
                    if(outroSheet==null||outroSheet.SaveJpg(preview3d+"-outro.jpg",.85f)!=Error.Ok)throw new Exception("3D outro picture failed");
                    // the broadcast between the plays (matchReplays): the celebration, the goal's replay twice, a save's replay
                    Image? showSheet=null;
                    for(int m=0;m<4;m++)
                    {
                        if(!friendly.PeriodShowForCapture(m))throw new Exception("3D show capture failed at "+m);
                        await Wait();await Wait();await Wait();
                        var shot=GetViewport().GetTexture().GetImage();shot.Resize(400,225,Image.Interpolation.Bilinear);
                        showSheet??=Image.CreateEmpty(800,450,false,shot.GetFormat());
                        showSheet.BlitRect(shot,new Rect2I(Vector2I.Zero,shot.GetSize()),new Vector2I(m%2*400,m/2*225));
                    }
                    friendly.PeriodShowForCapture(-1);await Wait();
                    if(showSheet==null||showSheet.SaveJpg(preview3d+"-show.jpg",.85f)!=Error.Ok)throw new Exception("3D show picture failed");
                    // the rig itself in fixed poses on Godot's renderer: front three-quarter, then side
                    var studio=new RigStudio();AddChild(studio);await Wait();await Wait();
                    var front=studio.Snapshot();studio.View(true);await Wait();await Wait();var sideView=studio.Snapshot();
                    var sheet=Image.CreateEmpty(front.GetWidth(),front.GetHeight()*2,false,front.GetFormat());
                    sheet.BlitRect(front,new Rect2I(Vector2I.Zero,front.GetSize()),Vector2I.Zero);sheet.BlitRect(sideView,new Rect2I(Vector2I.Zero,sideView.GetSize()),new Vector2I(0,front.GetHeight()));
                    sheet.Resize(960,630,Image.Interpolation.Bilinear);
                    if(sheet.SaveJpg(preview3d+"-rig.jpg",.5f)!=Error.Ok)throw new Exception("rig studio picture failed");
                    studio.QueueFree();await Wait();
                }
                if(!friendly.BenchForCapture())throw new Exception("Bench capture fixture missing");await Wait();
                if(!friendly.BenchLayoutForCapture())throw new Exception("Bench layout exceeds viewport or controls missing");await Capture("interactive_bench_"+suffix);
                if(!friendly.TacticsForCapture())throw new Exception("Tactical controls failed");await Wait();if(!friendly.BenchLayoutForCapture())throw new Exception("Tactical layout exceeds viewport");await Capture("interactive_tactics_"+suffix);
                if(!friendly.TacticsForCapture(true))throw new Exception("Tactical reset failed");
                if(!friendly.HelpForCapture())throw new Exception("Interactive help capture fixture missing");await Wait();
                if(!friendly.HelpLayoutForCapture())throw new Exception("Interactive help does not fit or scroll");await Capture("interactive_help_"+suffix);
                if(!friendly.HelpScrollForCapture())throw new Exception("Interactive help cannot scroll to the end");await Capture("interactive_help_end_"+suffix);
                if(!friendly.GoalieForCapture())throw new Exception("Goalie pull capture fixture missing");await Wait();if(!friendly.PeriodLayoutForCapture())throw new Exception("Pulled goalie layout exceeds viewport");await Capture("interactive_pulled_goalie_"+suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Friendly);
                if(_screen is not LeagueScreen played||!await played.MatchPenaltyForCapture())throw new Exception("Played match penalty clock fixture missing");
                await Wait();if(!played.PeriodLayoutForCapture())throw new Exception("Played penalty clock layout exceeds viewport");await Capture("played_penalty_clock_"+suffix);
                if(!played.MatchLiveBoxForCapture())throw new Exception("Live penalty box report missing or advanced the match");
                await Wait();if(!played.MatchLiveBoxScrollForCapture())throw new Exception("Could not scroll to live penalty box");
                await Wait();if(!played.MatchLiveBoxLayoutForCapture())throw new Exception("Live penalty box exceeds viewport");await Capture("played_live_box_"+suffix);
                if(!played.MatchLiveBoxCloseForCapture())throw new Exception("Closing live penalty box report did not preserve pause");
                if(!played.MatchBreakForCapture())throw new Exception("Played match break report fixture missing");
                await Wait();if(!played.MatchReportLayoutForCapture())throw new Exception("Played match break report exceeds viewport");await Capture("played_report_break_"+suffix);
                if(!played.MatchReportMapForCapture())throw new Exception("Played shot map fixture missing");await Wait();
                if(!played.MatchReportMapScrollForCapture())throw new Exception("Played shot map exceeds viewport");await Capture("played_report_map_"+suffix);
                if(!played.MatchFinishForCapture())throw new Exception("Played match final report fixture missing");
                await Wait();if(!played.MatchReportLayoutForCapture())throw new Exception("Played match final report exceeds viewport");await Capture("played_report_final_"+suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Friendly);
                if(_screen is not LeagueScreen liveGoal||!await liveGoal.LiveGoalForCapture())throw new Exception("Live goal replay fixture missing");
                await Wait();if(!liveGoal.LiveGoalLayoutForCapture())throw new Exception("Live goal replay exceeds viewport");await Capture("played_live_goal_"+suffix);
                if(!liveGoal.ReplayControlsForCapture())throw new Exception("Live replay gamepad controls unavailable");
                await Wait();if(!liveGoal.ReplayControlsLayoutForCapture())throw new Exception("Focused live replay control exceeds viewport");await Capture("played_live_goal_controls_"+suffix);
                if(!liveGoal.ReplayControlsCloseForCapture())throw new Exception("Live replay gamepad controls did not close");
                if(!liveGoal.LiveGoalResumeSmoke()||!liveGoal.LiveGoalListForCapture())throw new Exception("Real multi-goal list capture fixture missing");
                await Wait();if(!liveGoal.LiveGoalListScrollForCapture(0))throw new Exception("Could not scroll to oldest goal");
                await Wait();if(!liveGoal.LiveGoalListLayoutForCapture(0))throw new Exception("Oldest goal list entry missing");await Capture("played_live_goal_list_first_"+suffix);
                if(!liveGoal.LiveGoalListScrollForCapture(1))throw new Exception("Could not scroll to newest goal");
                await Wait();if(!liveGoal.LiveGoalListLayoutForCapture(1))throw new Exception("Newest goal list entry missing");await Capture("played_live_goal_list_last_"+suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Friendly);
                if(_screen is not LeagueScreen replayMatch||!await replayMatch.MatchReplayForCapture())throw new Exception("Recorded match goal fixture missing");
                await Wait();if(!replayMatch.MatchReportGoalScrollForCapture(0))throw new Exception("Could not scroll to recorded goal");
                await Wait();if(!replayMatch.MatchReportGoalLayoutForCapture(0))throw new Exception("Recorded goal description exceeds viewport");await Capture("played_goal_entry_"+suffix);
                if(!replayMatch.MatchReplayScrollForCapture())throw new Exception("Recorded goal replay exceeds viewport");await Capture("played_goal_replay_"+suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Friendly);
                if(_screen is not LeagueScreen selection||!await selection.MatchShootersForCapture())throw new Exception("Played match shooter picker fixture missing");
                await Wait();if(!selection.ShootersLayoutForCapture())throw new Exception("Played match shooter picker exceeds viewport");await Capture("played_shooters_"+suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Shootout);
                if(_screen is not LeagueScreen shootout||!await shootout.ShootoutReplayForCapture())throw new Exception("Shootout replay capture fixture missing");
                await Wait();if(!shootout.ScrollQuickReplayForCapture())throw new Exception("Shootout replay layout exceeds viewport");await Capture("shootout_replay_" + suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Shootout);
                if(_screen is not LeagueScreen interactive||!await interactive.InteractiveForCapture())throw new Exception("Interactive shootout capture fixture missing");
                await Wait();if(!interactive.InteractiveLayoutForCapture())throw new Exception("Interactive shootout layout exceeds viewport");await Capture("interactive_shootout_"+suffix);
                if(!interactive.InteractiveHelpForCapture())throw new Exception("Interactive shootout help fixture missing");await Wait();if(!interactive.InteractiveHelpLayoutForCapture())throw new Exception("Interactive shootout help layout exceeds viewport");await Capture("interactive_shootout_help_"+suffix);
                if(!interactive.InteractiveHelpScrollForCapture())throw new Exception("Interactive shootout help scroll failed");await Wait();await Capture("interactive_shootout_help_bottom_"+suffix);interactive.InteractiveCloseHelpForCapture();
                if(!interactive.InteractiveAimForCapture())throw new Exception("Interactive aim capture fixture missing");await Wait();if(!interactive.InteractiveLayoutForCapture())throw new Exception("Interactive aim layout exceeds viewport");await Capture("interactive_aim_"+suffix);
                if(!interactive.InteractiveReplayForCapture())throw new Exception("Interactive replay capture fixture missing");await Wait();if(!interactive.InteractiveLayoutForCapture())throw new Exception("Interactive replay layout exceeds viewport");await Capture("interactive_replay_"+suffix);
                if(!interactive.InteractiveFinishForCapture())throw new Exception("Interactive finished series fixture missing");await Wait();if(!interactive.InteractiveLayoutForCapture())throw new Exception("Interactive result layout exceeds viewport");await Capture("interactive_result_"+suffix);
                if(!interactive.InteractiveResultScrollForCapture())throw new Exception("Interactive result list scroll failed");await Wait();
                if(!interactive.InteractiveFinishedReplayForCapture())throw new Exception("Finished interactive replay fixture missing");await Wait();if(!interactive.InteractiveLayoutForCapture())throw new Exception("Finished interactive replay layout exceeds viewport");await Capture("interactive_finished_replay_"+suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if (_screen is not LeagueScreen career) throw new Exception("Career missing");
                await Capture("career_" + suffix);
                if (!career.ShowCareerFixtureForSmoke()) throw new Exception("Career fixture missing");
                foreach (string page in new[] { "standings", "roster", "schedule", "club", "lineup", "leaders" }) { career.SetSavePageForSmoke(page); await Capture(page + "_" + suffix); }
                career.ShowReportForSmoke(); await Wait(); career.ScrollReportForSmoke(); await Capture("report_" + suffix);
                if(!career.OpenTeamCardForSmoke())throw new Exception("Team card did not open");await Wait();await Capture("teamcard_" + suffix);career.CloseTeamCardForSmoke();
                CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if(_screen is not LeagueScreen map || !map.ShowShotMapFixtureForSmoke())throw new Exception("Shot map fixture missing");
                await Wait();if(!map.SaveLayoutIsVisible())throw new Exception("Shot map layout exceeds viewport");map.ScrollShotMapForSmoke();await Capture("shot_map_" + suffix);map.ShowHeatForSmoke();await Wait();if(!map.SaveLayoutIsVisible())throw new Exception("Heat map layout exceeds viewport");map.ScrollShotMapForSmoke();await Capture("heat_map_" + suffix);
                CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if (_screen is not LeagueScreen management || !management.ShowManagementFixtureForSmoke()) throw new Exception("Management fixture missing");
                await Wait(); if (!management.SaveLayoutIsVisible()) throw new Exception("Management layout exceeds viewport");
                await Capture("management_" + suffix); if(management.OpenSeasonDeskForSmoke()){await Wait();var wrap=management.SeasonDeskWindow();if(wrap?.FindChild("SeasonDesk",true,false) is not CareerSeasonDesk desk)throw new Exception("Season desk missing");for(int q=0;q<60&&!desk.Loaded;q++)await Wait();desk.Smoke();await Wait();management.ScrollSeasonDeskForSmoke();await Wait();if(!management.SaveLayoutIsVisible())throw new Exception("Season desk layout exceeds viewport");await Capture("desk_" + suffix);management.CloseSeasonDeskForSmoke();await Wait();management.FindChild("ManageTab_staff",true,false)?.EmitSignal(BaseButton.SignalName.Pressed);await Wait();} management.SetSavePageForSmoke("overview"); await Wait(); if(!management.SaveLayoutIsVisible())throw new Exception("Overview layout exceeds viewport"); await Capture("overview_" + suffix);
                foreach (string page in new[] { "lineup", "inbox", "trades", "schedule", "market", "contracts" }) { management.SetSavePageForSmoke(page); await Wait(); if(!management.SaveLayoutIsVisible())throw new Exception("Career " + page + " layout exceeds viewport"); if((page=="market"&&management.FindChild("MarketRows",true,false)==null)||(page=="contracts"&&management.FindChild("ContractRows",true,false)==null))throw new Exception("Career "+page+" player list missing");
                    // Market.tsx asks and interest come from the career kernel on the JS thread
                    if(page=="market"&&management.FindChildren("MarketRow_*","",true,false).Count>0){for(int q=0;q<60&&!CareerPlayerList.MarketQuotesShown(management);q++)await Wait();if(!CareerPlayerList.MarketQuotesShown(management))throw new Exception("Market quotes did not arrive");await Wait();}
                    await Capture("career_" + page + "_" + suffix); }
                management.SetSavePageForSmoke("schedule"); await Wait(); management.ScrollSaveToForSmoke("CalendarMonths"); await Wait(); await Capture("career_schedulegrid_" + suffix);
                if(!management.OpenMoreSheetForSmoke())throw new Exception("All sections sheet missing"); await Wait(); await Capture("career_more_" + suffix);
                CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if (_screen is not LeagueScreen saves || !saves.ShowSavesFixtureForSmoke()) throw new Exception("Saves sheet or copy failed");
                await Wait(); await Capture("career_saves_" + suffix); saves.CleanupSavesFixtureForSmoke(); CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if (_screen is not LeagueScreen decisions || !decisions.ShowDecisionFixtureForSmoke()||!await decisions.InboxReadyForSmoke()) throw new Exception("Decision fixture missing");
                await Wait(); if(!decisions.SaveLayoutIsVisible())throw new Exception("Decision layout exceeds viewport");
                await Capture("decisions_" + suffix); CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if (_screen is not LeagueScreen match || !match.ShowMatchFixtureForSmoke()) throw new Exception("Coach match fixture missing");
                await Wait(); if(!match.SaveLayoutIsVisible())throw new Exception("Coach match layout exceeds viewport: " + match.MatchLayoutReport());
                await Capture("coach_match_" + suffix);match.ScrollMatchForSmoke();await Capture("coach_controls_" + suffix);
                if(!await match.IntermissionForCapture())throw new Exception("Intermission statistics unavailable for capture");await Wait();match.ScrollControlForSmoke("BreakStatsValues");if(!match.SaveLayoutIsVisible())throw new Exception("Intermission statistics layout exceeds viewport");await Capture("intermission_stats_" + suffix);
                match.ToggleForCapture("MatchLogToggle");await Wait();match.ScrollControlForSmoke("MatchLogCount");if(!match.SaveLayoutIsVisible())throw new Exception("Match history layout exceeds viewport");await Capture("match_history_" + suffix);match.ToggleForCapture("MatchLogToggle");
                match.ToggleForCapture("MatchShotMapToggle");await Wait();match.ScrollControlForSmoke("ShotRink");if(!match.SaveLayoutIsVisible())throw new Exception("Match shot map layout exceeds viewport");await Capture("match_shot_map_" + suffix);match.ToggleForCapture("MatchShotMapToggle");
                if(!await match.ReplaySmoke())throw new Exception("Replay goal fixture missing");await Wait();if(!match.SaveLayoutIsVisible())throw new Exception("Replay layout exceeds viewport");match.ScrollReplayForSmoke();await Capture("goal_replay_" + suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if(_screen is not LeagueScreen period||!period.ShowMatchFixtureForSmoke(true)||!await period.ShowPeriodForCapture())throw new Exception("Period playback fixture missing");
                await Wait();if(!period.SaveLayoutIsVisible())throw new Exception("Period layout exceeds viewport");await Capture("period_playback_" + suffix);period.ScrollPeriodControlsForSmoke();await Capture("period_coach_controls_" + suffix);
                if(!await period.PeriodReplaySmoke(true))throw new Exception("Live period replay fixture missing");await Wait();if(!period.SaveLayoutIsVisible())throw new Exception("Live replay layout exceeds viewport");period.ScrollReplayForSmoke();await Capture("period_goal_replay_" + suffix);
                period.ToggleForCapture("PeriodShotMapToggle");await Wait();period.ScrollControlForSmoke("ShotRink");if(!period.SaveLayoutIsVisible())throw new Exception("Live shot map layout exceeds viewport");await Capture("period_shot_map_" + suffix);period.ToggleForCapture("PeriodShotMapToggle");
                period.ToggleForCapture("PeriodLogToggle");await Wait();period.ScrollControlForSmoke("PeriodLogCount");if(!period.SaveLayoutIsVisible())throw new Exception("Live event log layout exceeds viewport");await Capture("period_event_log_" + suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if(_screen is not LeagueScreen archived||!archived.ShowArchivedReplayFixtureForSmoke())throw new Exception("Archived replay fixture missing");await Wait();if(!archived.SaveLayoutIsVisible())throw new Exception("Archived replay layout exceeds viewport");archived.ScrollReplayForSmoke();await Capture("archived_replay_" + suffix);CloseScreen();
                OpenLeague(LeagueScreen.ScreenKind.Career);
                if (_screen is not LeagueScreen offseason || !offseason.ShowOffseasonFixtureForSmoke()) throw new Exception("Offseason fixture missing");
                await Wait();if(!offseason.SaveLayoutIsVisible())throw new Exception("Offseason layout exceeds viewport");
                await Capture("offseason_" + suffix);offseason.ScrollOffseasonForSmoke(false);await Capture("offseason_contracts_" + suffix);
                offseason.ScrollOffseasonForSmoke(true);await Capture("offseason_draft_" + suffix);CloseScreen();
            }
            GD.Print("Layout captures complete: " + output); GetTree().Quit(0);
        }
        catch (Exception e) { GD.PushError("Layout capture failed: " + e); GetTree().Quit(1); }
    }

    private Task PadForSmoke(JoyButton button) => GamepadUiBridge.SendForSmoke(this, button);
    private async Task GamepadMenuSmoke()
    {
        for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_play || _items.Count != 4) throw new Exception("Gamepad smoke needs the top menu");
        GetViewport().GuiReleaseFocus(); await PadForSmoke(JoyButton.DpadDown);
        if (GetViewport().GuiGetFocusOwner() != _items[0]) throw new Exception("D-pad did not restore focus to the first menu item");
        int translated = _gamepad.Translated;
        _items[0].GrabFocus(); await PadForSmoke(JoyButton.A);
        if (!_play || _items[0].Name.ToString() != "career" || _gamepad.Translated != translated + 2) throw new Exception("Gamepad A did not press the focused menu button");
        await PadForSmoke(JoyButton.B);
        if (_play || _items[0].Name.ToString() != "play") throw new Exception("Gamepad B did not go back in the menu");
        ShowUnavailable(); await PadForSmoke(JoyButton.B);
        if (_unavailable.Visible) throw new Exception("Gamepad B did not close a plain dialog");
        ShowUnavailable(); await PadForSmoke(JoyButton.A);
        if (_unavailable.Visible || _play) throw new Exception("Gamepad A did not confirm a plain dialog or leaked to the menu");
        _items[0].GrabFocus(); await PadForSmoke(JoyButton.A);
        var friendly = _items.Find(x => x.Name.ToString() == "friendly") ?? throw new Exception("Friendly menu item missing");
        friendly.GrabFocus(); await PadForSmoke(JoyButton.A);
        if (_screen is not LeagueScreen league) throw new Exception("Gamepad A did not open the friendly screen");
        GetViewport().GuiReleaseFocus(); await PadForSmoke(JoyButton.DpadDown);
        if (GetViewport().GuiGetFocusOwner() is not Control woke || !league.IsAncestorOf(woke)) throw new Exception("D-pad focus wake-up chose a control outside the open screen");
        await PadForSmoke(JoyButton.B);
        if (_screen != null || !_play) throw new Exception("Gamepad B did not leave the friendly screen");
        await PadForSmoke(JoyButton.B);
        if (_play) throw new Exception("Gamepad B did not return to the top menu");
    }
    /// <summary>Android back: the play submenu goes back to the top, the top shows the "press again" hint and stays open.</summary>
    private async System.Threading.Tasks.Task BackButtonSmoke()
    {
        SetLevel(true);
        _Notification((int)NotificationWMGoBackRequest);
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (_play) throw new Exception("Android back did not leave the play submenu");
        if (BackToastShown) throw new Exception("Android back hinted at quitting from the play submenu");
        _Notification((int)NotificationWMGoBackRequest);
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!BackToastShown) throw new Exception("Android back at the top did not ask for a second press");
        _lastBack = 0; _backToast!.Visible = false;
    }
    private async void RunSmoke()
    {
        try
        {
            await GamepadMenuSmoke();
            await BackButtonSmoke();
            var juniorNames = System.Text.Json.Nodes.JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/junior-names.json")) as System.Text.Json.Nodes.JsonObject;
            if (juniorNames?["RU_FIRST"] is not System.Text.Json.Nodes.JsonArray names || names.Count == 0)
                throw new Exception("Junior name resource missing or empty");
            var coachData = System.Text.Json.Nodes.JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/coaches.json")) as System.Text.Json.Nodes.JsonObject;
            if (coachData?["staff"] is not System.Text.Json.Nodes.JsonObject staff || staff.Count == 0)
                throw new Exception("Coach resource missing or empty");
            if (_items.Count != 4 || _items[0].Name.ToString() != "play") throw new Exception("Main menu was not built");
            UpdateBanner.Smoke(); if (FindChild("UpdateBanner", false, false) is not UpdateBanner) throw new Exception("Update banner missing");
            if (!LeagueCatalog.IsBuiltIn) LeagueCatalog.Select(LeagueCatalog.BuiltInId);
            _items[0].EmitSignal(Button.SignalName.Pressed);
            if (!_play || _items.Count != 3 || _items[0].Name.ToString() != "career") throw new Exception("Play submenu failed");
            for (int i = 0; i < 3; i++)
            {
                _items[i].EmitSignal(Button.SignalName.Pressed);
                if (_screen is not LeagueScreen screen) throw new Exception("League screen did not open");
                screen.Smoke();
                if(i!=0)await screen.QuickFlowSmoke();
                if (i == 0) { await screen.CareerFlowSmoke(); await screen.ModSmoke(); if(!screen.ShowMatchFixtureForSmoke()||!await screen.ReplaySmoke())throw new Exception("Replay UI smoke failed"); var close=screen.FindChild("StandingsBack",true,false) as Button;if(close==null)throw new Exception("Replay back missing");close.EmitSignal(Button.SignalName.Pressed); if(!screen.ShowArchivedReplayFixtureForSmoke())throw new Exception("Archived replay UI smoke failed");close=screen.FindChild("StandingsBack",true,false) as Button;if(close==null)throw new Exception("Archive back missing");close.EmitSignal(Button.SignalName.Pressed);if(!screen.ShowMatchFixtureForSmoke(true)||!await screen.ShowPeriodForCapture()||!await screen.PeriodReplaySmoke())throw new Exception("Live replay UI smoke failed");close=screen.FindChild("StandingsBack",true,false) as Button;if(close==null)throw new Exception("Live replay back missing");close.EmitSignal(Button.SignalName.Pressed); }
                var back = screen.FindChild("Back", true, false) as Button;
                if (back == null) throw new Exception("League back button missing");
                back.EmitSignal(Button.SignalName.Pressed);
                if (_screen != null) throw new Exception("League back navigation failed");
            }
            SetLevel(false);
            _items[1].EmitSignal(Button.SignalName.Pressed);
            if (_screen is not OnlineScreen online || !online.SmokeMenu()) throw new Exception("Online screen did not open"); CloseScreen(); await OnlineScreen.PairSmoke(this);
            if (_play || _items.Count != 4 || _items[0].Name.ToString() != "play") throw new Exception("Back navigation failed");
            _items[2].EmitSignal(Button.SignalName.Pressed);
            if (_settings == null) throw new Exception("Settings did not open");
            _settings.Smoke(); CloseSettings();
            GameAudio.Smoke(this); FpsOverlay.Smoke(_fps);
            if (_settings != null) throw new Exception("Settings did not close");
            foreach (var viewport in new[] { new Vector2(1366, 768), new Vector2(844, 390), new Vector2(390, 844) })
            {
                Size = viewport; Layout();
                if (_nav.Position.X < 0 || _nav.Position.Y < 0 || _nav.Position.X + _nav.Size.X > viewport.X + 1 || _nav.Position.Y + _nav.Size.Y > viewport.Y + 1)
                    throw new Exception($"Menu outside viewport: {viewport}");
            }
            GD.Print("Main menu smoke passed"); GetTree().Quit(0);
        }
        catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); }
    }
}

/// <summary>Lightweight animated snow flurries & top garland twinkle shown on the main menu during Dec 25–Jan 10.</summary>
internal sealed partial class SnowOverlay : Control
{
    private readonly (float X, float Y, float R, float Speed, float Drift, float Phase)[] _flakes;
    private float _t;
    internal SnowOverlay()
    {
        var rng = new Random(20261225);
        _flakes = new (float, float, float, float, float, float)[56];
        for (int i = 0; i < _flakes.Length; i++)
            _flakes[i] = ((float)rng.NextDouble(), (float)rng.NextDouble(), 1.2f + (float)rng.NextDouble() * 2.6f,
                0.03f + (float)rng.NextDouble() * 0.055f, 0.012f + (float)rng.NextDouble() * 0.022f, (float)rng.NextDouble() * Mathf.Tau);
    }
    public override void _Process(double delta)
    {
        if (!Visible) return;
        _t += (float)delta;
        QueueRedraw();
    }
    public override void _Draw()
    {
        if (!Visible || Size.X < 20 || Size.Y < 20) return;
        // Soft falling snow
        Color flakeCol = UiTheme.IsLight ? new Color(1, 1, 1, .82f) : new Color(.94f, .97f, 1f, .62f);
        for (int i = 0; i < _flakes.Length; i++)
        {
            var f = _flakes[i];
            float y = (f.Y + _t * f.Speed) % 1f;
            float x = (f.X + Mathf.Sin(_t * 0.9f + f.Phase) * f.Drift + 1f) % 1f;
            var p = new Vector2(x * Size.X, y * Size.Y);
            DrawCircle(p, f.R, flakeCol);
        }
        // Subtle warm twinkling festive garland lights draped along the top edge
        int lamps = Math.Clamp((int)(Size.X / 54f), 8, 28);
        Color[] palette = { Color.FromHtml("#f5c852"), Color.FromHtml("#e63547"), Color.FromHtml("#28c882"), Color.FromHtml("#68c4ff") };
        Vector2 prev = Vector2.Zero;
        for (int i = 0; i <= lamps; i++)
        {
            float u = i / (float)lamps;
            float sag = Mathf.Abs(Mathf.Sin(u * Mathf.Pi * 3f)) * 12f + 4f;
            var pt = new Vector2(u * Size.X, sag);
            if (i > 0) DrawLine(prev, pt, new Color(0.15f, 0.25f, 0.2f, UiTheme.IsLight ? .38f : .55f), 1.5f, true);
            prev = pt;
            if (i == 0 || i == lamps) continue;
            float pulse = 0.65f + 0.35f * Mathf.Sin(_t * 2.2f + i * 1.1f);
            var col = palette[i % palette.Length];
            DrawCircle(pt + new Vector2(0, 3), 7f * pulse, new Color(col, 0.16f * pulse));
            DrawCircle(pt + new Vector2(0, 3), 2.8f, new Color(col, 0.92f));
        }
    }
}

