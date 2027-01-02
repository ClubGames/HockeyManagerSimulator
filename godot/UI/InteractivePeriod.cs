using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>An isolated 2D period or experimental friendly, never a career save.</summary>
internal partial class InteractivePeriod : Control
{
    private Rink3DView rink3d=null!;private Godot.Button viewButton=null!;private bool view3d;
    private readonly InteractiveShootoutKernel game;
    private readonly bool match, career;
    private bool careerRequested, careerSaving, wasBreak;
    private (int H,int A)? shownScore;
    private string careerMessage = "";
    /// <summary>Career only: raised once at the final siren; the owner saves and calls <see cref="SetCareerSaved"/>.</summary>
    internal event Action? CareerFinished;
    private readonly JsonObject metadata;
    private JsonObject state;
    private readonly InteractiveInput input = new();
    private PlayControls controls = null!;
    private Control rinkArea = null!, bg = null!, rinkStack = null!;
    private bool _cleanLayoutSet, _cleanLayoutLast, _cleanBgHidden;
    private LiveShootoutRink rink = null!;
    private ShootoutTouch touch = null!;
    private Button pause = null!, touchToggle = null!, next = null!, reportButton = null!, benchButton = null!, shootersButton = null!, replayButton = null!;
    private ConfirmationDialog shootersDialog = null!;
    private readonly List<OptionButton> shooterChoices = new();
    private readonly List<string> shooterCandidates = new(), shooterSelection = new();
    private AcceptDialog benchDialog = null!;
    private Label benchStatus = null!, benchEnergy = null!, benchClock = null!, benchMessage = null!;
    private Button benchTimeout = null!, benchPull = null!, benchForecheck = null!, benchBreakout = null!;
    private HBoxContainer reportActions = null!;
    private PlayedMatchReport? report;
    private LiveGoalReplay? liveGoalReplay;
    private string? liveGoalCaptureSnapshot, replayControlsCaptureSnapshot;
    private Label title = null!;
    private Label score = null!, status = null!, detail = null!, totals = null!;
    private Label homeName = null!, awayName = null!, periodLabel = null!, clockLabel = null!;
    private MarginContainer hudMargin = null!; private bool cleanOn, cleanHintShown;
    /// <summary>Under the CI smokes the HUD stays as it was (they drive its buttons); a normal start plays on the clean screen.</summary>
    internal static readonly bool CleanByDefault = OS.GetCmdlineUserArgs().Length == 0 || Array.Exists(OS.GetCmdlineUserArgs(), a => a == "--device-match-smoke"); // (the emulator run plays as a phone does)
    private bool cleanScreen = CleanByDefault;
    /// <summary>The rink's steps run on the session's thread while this screen draws (see InteractiveShootoutKernel.BeginTicks):
    /// a played match as the player runs it and the emulator's; the CI smokes keep stepping in step (they read the state at once).</summary>
    internal static bool TicksInBackground = CleanByDefault;
    /// <summary>
    /// The clean match screen: while the play runs only the ice and the broadcast graphics (the scorebug, the player chip,
    /// the minimap, the banners) — the bars with the menu, the buttons and the hints show on a pause (Esc, Start on the
    /// pad, the corner button on a phone), in a break and after the final horn. On a phone the pads and the pause stay.
    /// </summary>
    internal bool CleanScreen { get => cleanScreen; set { cleanScreen = value; ApplyClean(); } }
    internal bool CleanActive => cleanOn;
    private int _cleanEvCount = -1, _cleanAdv = -2, _cleanPpSec = -1, _cleanSh0 = -1, _cleanSh1 = -1;
    private bool _cleanFaceoff, _cleanOnCache;
    private string _cleanTitle = "", _cleanL1 = "", _cleanL2 = "";
    private void ApplyClean()
    {
        if (hudMargin == null || rink == null) return;
        bool on = cleanScreen && !paused && !Break && !Ended && !failed && !simBusy && report == null && liveGoalReplay == null;
        bool hideHudForPause = paused && !settingsOpen && !Break && !Ended && !failed && !simBusy && !ModalOpen && report == null && liveGoalReplay == null;
        bool cleanLayout = on || hideHudForPause;
        var sc = state["score"] as JsonArray;
        var shotsArr = state["shots"] as JsonArray;
        bool pulled = state["bench"]?["pulled"]?.GetValue<bool>() == true;
        int sh0 = shotsArr?[0]?.GetValue<int>() ?? -1, sh1 = shotsArr?[1]?.GetValue<int>() ?? -1;
        // Real live power-play timer from state["boxed"] (sides[0] = home boxed, sides[1] = away boxed).
        int advSide = -1; double ppLeft = 0;
        if (state["boxed"] is JsonArray bx && bx.Count >= 2)
        {
            var b0 = bx[0] as JsonArray; var b1 = bx[1] as JsonArray;
            int n0 = b0?.Count ?? 0, n1 = b1?.Count ?? 0;
            if (n0 > n1 && b0 != null && b0.Count > 0) { advSide = 1; ppLeft = Math.Max(0, b0[0]?["left"]?.GetValue<double>() ?? 0); }
            else if (n1 > n0 && b1 != null && b1.Count > 0) { advSide = 0; ppLeft = Math.Max(0, b1[0]?["left"]?.GetValue<double>() ?? 0); }
        }
        bool isFaceoff = state["hud"]?["faceoff"]?.GetValue<bool>() == true;
        int ppSec = ppLeft > 0.2 ? (int)Math.Ceiling(ppLeft) : 0;
        var evs = state["events"] as JsonArray;
        int evCount = evs?.Count ?? 0;
        // Cache event scan & strings so ApplyClean() does ZERO heap allocations per frame during live play!
        if (on != _cleanOnCache || evCount != _cleanEvCount || advSide != _cleanAdv || ppSec != _cleanPpSec || isFaceoff != _cleanFaceoff || sh0 != _cleanSh0 || sh1 != _cleanSh1)
        {
            _cleanOnCache = on; _cleanEvCount = evCount; _cleanAdv = advSide; _cleanPpSec = ppSec; _cleanFaceoff = isFaceoff; _cleanSh0 = sh0; _cleanSh1 = sh1;
            _cleanTitle = ""; _cleanL1 = ""; _cleanL2 = "";
            if (on && (isFaceoff || ppSec > 0))
            {
                int pim0 = 0, pim1 = 0, ppG0 = 0, ppG1 = 0, ppC0 = 0, ppC1 = 0;
                if (evs != null)
                {
                    for (int i = 0; i < evs.Count; i++)
                    {
                        var ev = evs[i]; if (ev == null) continue;
                        int sd = ev["side"]?.GetValue<int>() ?? -1; if (sd is not (0 or 1)) continue;
                        string t = Str(ev["type"]);
                        if (t == "penalty") { int m = ev["minutes"]?.GetValue<int>() ?? 2; if (sd == 0) { pim0 += m; ppC1++; } else { pim1 += m; ppC0++; } }
                        else if (t == "goal" && ev["pp"]?.GetValue<bool>() == true) { if (sd == 0) ppG0++; else ppG1++; }
                    }
                }
                string aH = ShortTeam(homeName.Text), aA = ShortTeam(awayName.Text);
                if (advSide is 0 or 1)
                {
                    int def = 1 - advSide;
                    int ag = advSide == 0 ? ppG0 : ppG1, ac = advSide == 0 ? ppC0 : ppC1;
                    int pct = ac > 0 ? (int)Math.Round(100.0 * ag / ac) : 0;
                    int pkPct = ac > 0 ? 100 - pct : 100;
                    _cleanTitle = $"СПЕЦБРИГАДЫ · {ppSec / 60}:{ppSec % 60:00}";
                    _cleanL1 = $"БОЛ {(advSide == 0 ? aH : aA)}: {ag}/{ac} ({pct}%)";
                    _cleanL2 = $"МЕН {(def == 0 ? aH : aA)}: {pkPct}%";
                }
                else
                {
                    _cleanTitle = "ВБРАСЫВАНИЕ · СТАТИСТИКА";
                    _cleanL1 = $"Броски: {Math.Max(0, sh0)} — {Math.Max(0, sh1)}";
                    _cleanL2 = $"Штраф: {pim0} — {pim1} мин";
                }
            }
        }
        rink.SetScorebug(on ? homeName.Text : null, awayName.Text, sc?[0]?.GetValue<int>() ?? 0, sc?[1]?.GetValue<int>() ?? 0, periodLabel.Text, clockLabel.Text, sh0, sh1, pulled);
        rink.SetScorebugExtra(advSide, ppLeft, on && (isFaceoff || ppSec > 0), _cleanTitle, _cleanL1, _cleanL2);
        touch.SetPauseShown(on && touch.Visible);
        UpdatePauseOverlay();
        bool hideBg = cleanLayout && view3d;
        if (!_cleanLayoutSet || cleanLayout != _cleanLayoutLast || hideBg != _cleanBgHidden)
        {
            _cleanLayoutSet = true; _cleanLayoutLast = cleanLayout; _cleanBgHidden = hideBg;
            bg.Visible = !hideBg;
            rinkStack.ClipContents = !hideBg;
            topBar.Visible = !cleanLayout; board.Visible = !cleanLayout; actionBar.Visible = !cleanLayout; status.Visible = !cleanLayout; detail.Visible = !cleanLayout;
            int m = cleanLayout ? 0 : 8;
            hudMargin.AddThemeConstantOverride("margin_left", m); hudMargin.AddThemeConstantOverride("margin_right", m);
            hudMargin.AddThemeConstantOverride("margin_top", m); hudMargin.AddThemeConstantOverride("margin_bottom", m);
            hudBody.AddThemeConstantOverride("separation", cleanLayout ? 0 : 6);
        }
        if (on == cleanOn) return;
        cleanOn = on;
        if (on && !cleanHintShown && !touch.Visible) { cleanHintShown = true; rink.Toast("Esc / Start — пауза и меню", 2.6); }
    }
    private Control? pauseOverlay;
    private Label pauseHome = null!, pauseAway = null!, pauseScoreH = null!, pauseScoreA = null!, pauseSub = null!, pauseStats = null!;
    private ColorRect pauseStripeH = null!, pauseStripeA = null!;
    private Button pauseBench = null!, pauseSettings = null!, pauseReplay = null!, pauseReport = null!, pauseSimRest = null!, pauseView = null!;
    private ProgressBar benchEnergyBar = null!;
    private bool settingsOpen;
    private static StyleBoxFlat GlassTileBox(Color bg, Color border, int bw = 1, int r = 10, int px = 12, int py = 8)
    {
        var sb = new StyleBoxFlat
        {
            BgColor = bg, BorderColor = border,
            CornerRadiusTopLeft = r, CornerRadiusTopRight = r, CornerRadiusBottomLeft = r, CornerRadiusBottomRight = r,
            ContentMarginLeft = px, ContentMarginRight = px, ContentMarginTop = py, ContentMarginBottom = py,
        };
        sb.SetBorderWidthAll(bw); return sb;
    }
    private static void StyleGlassTile(Button b, Color accent, bool danger = false)
    {
        var baseBg = danger ? new Color(0.22f, 0.06f, 0.09f, 0.65f) : new Color(0.08f, 0.135f, 0.22f, 0.88f);
        var hoverBg = danger ? new Color(0.32f, 0.09f, 0.12f, 0.88f) : new Color(0.12f, 0.20f, 0.33f, 0.96f);
        var pressBg = danger ? new Color(0.40f, 0.11f, 0.14f, 0.98f) : new Color(accent, 0.28f);
        var border = danger ? new Color(0.95f, 0.34f, 0.42f, 0.45f) : new Color(accent, 0.26f);
        var hiBorder = danger ? new Color(1f, 0.46f, 0.52f, 0.85f) : new Color(accent, 0.78f);
        b.AddThemeStyleboxOverride("normal", GlassTileBox(baseBg, border));
        b.AddThemeStyleboxOverride("hover", GlassTileBox(hoverBg, hiBorder));
        b.AddThemeStyleboxOverride("focus", GlassTileBox(hoverBg, hiBorder, 2));
        b.AddThemeStyleboxOverride("pressed", GlassTileBox(pressBg, hiBorder));
        b.AddThemeStyleboxOverride("hover_pressed", GlassTileBox(pressBg, Colors.White));
        b.AddThemeStyleboxOverride("disabled", GlassTileBox(new Color(0.05f, 0.08f, 0.13f, 0.45f), new Color(1, 1, 1, 0.06f)));
        var fg = danger ? new Color(1f, 0.74f, 0.78f) : new Color(0.93f, 0.96f, 1f);
        b.AddThemeColorOverride("font_color", fg);
        b.AddThemeColorOverride("font_hover_color", Colors.White);
        b.AddThemeColorOverride("font_pressed_color", Colors.White);
        b.AddThemeColorOverride("font_focus_color", Colors.White);
        b.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.62f, 0.72f, 0.55f));
        b.AddThemeColorOverride("icon_normal_color", danger ? new Color(1f, 0.60f, 0.66f) : accent);
        b.AddThemeColorOverride("icon_hover_color", Colors.White);
        b.AddThemeColorOverride("icon_pressed_color", Colors.White);
        b.AddThemeColorOverride("icon_focus_color", Colors.White);
        b.AddThemeColorOverride("icon_disabled_color", new Color(0.5f, 0.58f, 0.68f, 0.35f));
        b.AddThemeConstantOverride("icon_max_width", 18);
        b.AddThemeConstantOverride("h_separation", 8);
        if (UiTheme.Semibold != null) b.AddThemeFontOverride("font", UiTheme.Semibold);
        b.AddThemeFontSizeOverride("font_size", 12);
    }
    private static Color ClubColor(JsonNode? team, Color fallback)
    {
        string html = team?["primaryColor"] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
        return html.Length > 0 && Color.HtmlIsValid(html) ? Color.FromHtml(html) : fallback;
    }
    private void OpenMatchSettings()
    {
        var root = GetTree()?.Root;
        if (root == null || root.GetNodeOrNull("PeriodSettingsSheet") != null) return;
        settingsOpen = true;
        UpdatePauseOverlay();
        var sheet = new SettingsPreview { Name = "PeriodSettingsSheet" };
        root.AddChild(sheet);
        sheet.Closed += () =>
        {
            settingsOpen = false;
            if (GodotObject.IsInstanceValid(sheet)) { sheet.GetParent()?.RemoveChild(sheet); sheet.QueueFree(); }
            try
            {
                var s = PreviewSettingsStore.Open();
                ApplyViewSettings(s);
                touch.SetSkillEnabled(s.Get("touchSkill") == "true");
                touch.SetLefty(s.Get("touchLefty") == "true");
                touch.SetSimple(s.Get("touchSimple") == "true");
                touch.ApplySettings(s, 110);
                if (!Spectator) SetTouchVisible(s.Get("playTouch") == "on" || (s.Get("playTouch") == "auto" && OS.HasFeature("mobile")));
            }
            catch (Exception) { }
            UpdatePauseOverlay();
            if (GodotObject.IsInstanceValid(pauseSettings) && pauseSettings.IsVisibleInTree()) pauseSettings.GrabFocus();
        };
    }
    private void BuildPauseOverlay(Control host)
    {
        var dim = new ColorRect { Name = "PeriodPauseOverlay", Color = new Color(0.015f, 0.032f, 0.062f, 0.78f), Visible = false, MouseFilter = MouseFilterEnum.Stop };
        dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Pass };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        dim.AddChild(center);

        var shell = new PanelContainer { CustomMinimumSize = new Vector2(360, 0), SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        var shellStyle = new StyleBoxFlat
        {
            BgColor = new Color(0.042f, 0.068f, 0.118f, 0.97f),
            BorderColor = new Color(0.45f, 0.74f, 1.0f, 0.28f),
            CornerRadiusTopLeft = 16, CornerRadiusTopRight = 16, CornerRadiusBottomLeft = 16, CornerRadiusBottomRight = 16,
            ContentMarginLeft = 0, ContentMarginRight = 0, ContentMarginTop = 0, ContentMarginBottom = 0,
            ShadowColor = new Color(0, 0, 0, 0.62f), ShadowSize = 26, ShadowOffset = new Vector2(0, 10),
        };
        shellStyle.SetBorderWidthAll(1);
        shell.AddThemeStyleboxOverride("panel", shellStyle);
        shell.ClipChildren = CanvasItem.ClipChildrenMode.AndDraw;
        center.AddChild(shell);

        var outer = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        outer.AddThemeConstantOverride("separation", 0);
        shell.AddChild(outer);

        // Sleek 4 px broadcast club-colour top accent strip (home | ice | away).
        var stripeRow = new HBoxContainer { CustomMinimumSize = new Vector2(0, 4), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        stripeRow.AddThemeConstantOverride("separation", 0);
        pauseStripeH = new ColorRect { SizeFlagsHorizontal = SizeFlags.ExpandFill, Color = ClubColor(metadata["home"], new Color("1f4e8c")) };
        var stripeMid = new ColorRect { CustomMinimumSize = new Vector2(56, 0), Color = Ice };
        pauseStripeA = new ColorRect { SizeFlagsHorizontal = SizeFlags.ExpandFill, Color = ClubColor(metadata["away"], new Color("c8323f")) };
        stripeRow.AddChild(pauseStripeH); stripeRow.AddChild(stripeMid); stripeRow.AddChild(pauseStripeA);
        outer.AddChild(stripeRow);

        var pad = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string k in new[] { "margin_left", "margin_right" }) pad.AddThemeConstantOverride(k, 16);
        pad.AddThemeConstantOverride("margin_top", 12); pad.AddThemeConstantOverride("margin_bottom", 14);
        outer.AddChild(pad);

        var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeConstantOverride("separation", 10);
        pad.AddChild(v);

        // Broadcast scoreboard header inside the pause card.
        var hero = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        hero.AddThemeStyleboxOverride("panel", GlassTileBox(new Color(0.065f, 0.11f, 0.185f, 0.92f), new Color(1, 1, 1, 0.08f), 1, 12, 12, 8));
        v.AddChild(hero);
        var heroV = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        heroV.AddThemeConstantOverride("separation", 3);
        hero.AddChild(heroV);

        var boardRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center };
        boardRow.AddThemeConstantOverride("separation", 8);
        heroV.AddChild(boardRow);

        pauseHome = Label("", 13, Text, true); pauseHome.SizeFlagsHorizontal = SizeFlags.ExpandFill; pauseHome.HorizontalAlignment = HorizontalAlignment.Left; pauseHome.AutowrapMode = TextServer.AutowrapMode.Off; pauseHome.ClipText = true;
        pauseScoreH = Label("0", 26, Colors.White, true); pauseScoreH.AutowrapMode = TextServer.AutowrapMode.Off;
        var midCol = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter, Alignment = BoxContainer.AlignmentMode.Center, CustomMinimumSize = new Vector2(88, 0) };
        midCol.AddThemeConstantOverride("separation", 1);
        var pill = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        pill.AddThemeStyleboxOverride("panel", GlassTileBox(new Color(Ice, 0.16f), new Color(Ice, 0.55f), 1, 999, 12, 2));
        var pillLbl = Label("ПАУЗА", 10, Ice, true); pillLbl.AutowrapMode = TextServer.AutowrapMode.Off; pillLbl.HorizontalAlignment = HorizontalAlignment.Center; pill.AddChild(pillLbl);
        midCol.AddChild(pill);
        pauseSub = Label("", 10, Muted); pauseSub.HorizontalAlignment = HorizontalAlignment.Center; pauseSub.AutowrapMode = TextServer.AutowrapMode.Off;
        midCol.AddChild(pauseSub);
        pauseScoreA = Label("0", 26, Colors.White, true); pauseScoreA.AutowrapMode = TextServer.AutowrapMode.Off;
        pauseAway = Label("", 13, Text, true); pauseAway.SizeFlagsHorizontal = SizeFlags.ExpandFill; pauseAway.HorizontalAlignment = HorizontalAlignment.Right; pauseAway.AutowrapMode = TextServer.AutowrapMode.Off; pauseAway.ClipText = true;
        boardRow.AddChild(pauseHome); boardRow.AddChild(pauseScoreH); boardRow.AddChild(midCol); boardRow.AddChild(pauseScoreA); boardRow.AddChild(pauseAway);

        pauseStats = Label("", 10, new Color(0.68f, 0.78f, 0.90f));
        pauseStats.HorizontalAlignment = HorizontalAlignment.Center; pauseStats.AutowrapMode = TextServer.AutowrapMode.Off; pauseStats.ClipText = true;
        heroV.AddChild(pauseStats);

        // Hero resume button.
        var resumeBtn = Button("ПРОДОЛЖИТЬ МАТЧ"); resumeBtn.Name = "PauseResume";
        resumeBtn.Icon = PreviewUi.Icon("resume"); resumeBtn.CustomMinimumSize = new Vector2(0, 44);
        MakePrimary(resumeBtn, Ice);
        var rNorm = GlassTileBox(new Color("1e88e5"), new Color("64b5f6"), 1, 10, 14, 8); rNorm.BorderWidthBottom = 2; rNorm.BorderColor = new Color("0d47a1");
        var rHov = GlassTileBox(new Color("29a0ff"), Colors.White, 1, 10, 14, 8); rHov.BorderWidthBottom = 2; rHov.BorderColor = new Color("1565c0");
        var rPre = GlassTileBox(new Color("1565c0"), Ice, 1, 10, 14, 8);
        resumeBtn.AddThemeStyleboxOverride("normal", rNorm); resumeBtn.AddThemeStyleboxOverride("hover", rHov); resumeBtn.AddThemeStyleboxOverride("pressed", rPre); resumeBtn.AddThemeStyleboxOverride("focus", rHov);
        resumeBtn.AddThemeConstantOverride("icon_max_width", 18); resumeBtn.AddThemeConstantOverride("h_separation", 8);
        resumeBtn.AddThemeColorOverride("icon_normal_color", Colors.White); resumeBtn.AddThemeColorOverride("icon_hover_color", Colors.White);
        resumeBtn.AddThemeColorOverride("font_color", Colors.White); resumeBtn.AddThemeColorOverride("font_hover_color", Colors.White);
        resumeBtn.AddThemeFontSizeOverride("font_size", 13);
        resumeBtn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        resumeBtn.Pressed += () => { if (paused) TogglePause(); };
        v.AddChild(resumeBtn);

        // 3×2 modern icon action deck (with Настройки right inside Pause!).
        var grid = new GridContainer { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 6); grid.AddThemeConstantOverride("v_separation", 6);
        v.AddChild(grid);
        Button GridBtn(string text, string name, string icon, Color accent, Action click)
        {
            var b = Button(text); b.Name = name; b.Icon = PreviewUi.Icon(icon);
            b.CustomMinimumSize = new Vector2(106, 38); b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.ClipText = true; b.Alignment = HorizontalAlignment.Left;
            StyleGlassTile(b, accent);
            b.Pressed += click; grid.AddChild(b); return b;
        }
        pauseBench = GridBtn("Скамейка", "PauseBench", "bench", new Color("4fc3f7"), OpenBench);
        pauseSettings = GridBtn("Настройки", "PauseSettings", "settings", new Color("90caf9"), OpenMatchSettings);
        pauseReplay = GridBtn("Повтор гола", "PauseReplay", "replay", new Color("ffd54f"), OpenLiveGoalReplay);
        pauseReport = GridBtn("Статистика", "PauseReport", "nav-chart", new Color("81c784"), OpenReport);
        pauseView = GridBtn("Вид: 3D", "PauseViewToggle", "cube", new Color("b39ddb"), () => { ToggleView(); UpdatePauseOverlay(); });
        pauseSimRest = GridBtn("Досимулир.", "PauseSimRest", "forward", new Color("ffb74d"), () => { if (match && !Ended && !failed && !simBusy && !ModalOpen) PopupSized(simRestConfirm, this); });

        // Clean subtle footer row: Управление + Выйти из матча.
        var foot = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foot.AddThemeConstantOverride("separation", 6);
        v.AddChild(foot);
        var helpBtn = Button("Управление"); helpBtn.Name = "PauseHelp"; helpBtn.Icon = PreviewUi.Icon("help");
        helpBtn.CustomMinimumSize = new Vector2(0, 34); helpBtn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        StyleGlassTile(helpBtn, new Color("90a4ae")); helpBtn.Pressed += OpenHelp; foot.AddChild(helpBtn);
        var quitBtn = Button("Выйти из матча"); quitBtn.Name = "PauseExit"; quitBtn.Icon = PreviewUi.Icon("back");
        quitBtn.CustomMinimumSize = new Vector2(0, 34); quitBtn.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        StyleGlassTile(quitBtn, new Color("ef5350"), danger: true); quitBtn.Pressed += RequestExit; foot.AddChild(quitBtn);

        host.AddChild(dim);
        pauseOverlay = dim;
    }
    private void UpdatePauseOverlay()
    {
        if (pauseOverlay == null) return;
        bool show = paused && !settingsOpen && !Break && !Ended && !failed && !simBusy && !ModalOpen && report == null && liveGoalReplay == null;
        pauseOverlay.Visible = show;
        if (touch != null) touch.Modulate = show ? new Color(1, 1, 1, 0) : Colors.White;
        if (!show) return;
        var sc = state["score"] as JsonArray;
        var sh = state["shots"] as JsonArray;
        var men = state["men"] as JsonArray;
        int s0 = sc?[0]?.GetValue<int>() ?? 0, s1 = sc?[1]?.GetValue<int>() ?? 0;
        pauseHome.Text = homeName.Text; pauseAway.Text = awayName.Text;
        pauseScoreH.Text = s0.ToString(); pauseScoreA.Text = s1.ToString();
        pauseSub.Text = $"{periodLabel.Text} · {clockLabel.Text}" + (Online ? " · онлайн" : "");
        string shotsTxt = sh != null ? $"Броски {sh[0]} : {sh[1]}" : "";
        string menTxt = men != null ? $"{men[0]}×{men[1]}" : "";
        pauseStats.Text = string.Join("   ·   ", new[] { shotsTxt, menTxt }.Where(x => x.Length > 0));
        pauseStripeH.Color = ClubColor(metadata["home"], new Color("1f4e8c"));
        pauseStripeA.Color = ClubColor(metadata["away"], new Color("c8323f"));
        pauseBench.Visible = !Spectator; pauseBench.Disabled = benchButton.Disabled;
        pauseReplay.Disabled = replayButton.Disabled;
        pauseReport.Visible = match;
        pauseSimRest.Visible = match && !Online; pauseSimRest.Disabled = simBusy;
        pauseView.Text = rink3d?.Visible == true ? "Вид: 3D" : "Вид: 2D";
    }
    private HBoxContainer topBar = null!, actionBar = null!; private VBoxContainer infoBox = null!; private PanelContainer board = null!; private VBoxContainer hudBody = null!; private bool wideHud;
    private AcceptDialog help = null!;
    private RichTextLabel helpText = null!;
    private ConfirmationDialog exit = null!;
    // «Досимулировать» (PlayMatch simRest): the rest of the period by the rink AI, the rest of the match by the engine.
    private Button simRestButton = null!; private ConfirmationDialog simRestConfirm = null!; private bool simBusy;
    private Control? simIndicator; private Label? simIndicatorText; private ProgressBar? simIndicatorBar; private ulong simStarted;
    /// <summary>An honest busy indicator while «Досимулировать» runs on a background thread: the elapsed time, never
    /// a fake percentage.</summary>
    private void ShowSimIndicator(bool show)
    {
        if(show)
        {
            if(simIndicator==null)
            {
                simIndicator=new Control{Name="SimIndicator",MouseFilter=MouseFilterEnum.Ignore,Visible=false};
                simIndicator.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
                var center=new CenterContainer{MouseFilter=MouseFilterEnum.Ignore};center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);simIndicator.AddChild(center);
                var pill=new PanelContainer{Name="SimIndicatorPill",CustomMinimumSize=new Vector2(300,0),SizeFlagsHorizontal=SizeFlags.ShrinkCenter,MouseFilter=MouseFilterEnum.Ignore};
                pill.AddThemeStyleboxOverride("panel",GlassTileBox(new Color(0.03f,0.06f,0.11f,0.92f),new Color(Ice,0.35f),1,12,12,10));
                center.AddChild(pill);
                var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};col.AddThemeConstantOverride("separation",6);pill.AddChild(col);
                simIndicatorText=Label("Симуляция остатка матча…",13,Text,true);simIndicatorText.Name="SimIndicatorText";simIndicatorText.AutowrapMode=TextServer.AutowrapMode.Off;simIndicatorText.HorizontalAlignment=HorizontalAlignment.Center;simIndicatorText.ClipText=true;col.AddChild(simIndicatorText);
                simIndicatorBar=new ProgressBar{MinValue=0,MaxValue=100,Value=0,ShowPercentage=false,CustomMinimumSize=new Vector2(0,10),SizeFlagsHorizontal=SizeFlags.ExpandFill};
                simIndicatorBar.AddThemeStyleboxOverride("background",GlassTileBox(new Color(0.08f,0.12f,0.20f),new Color(1,1,1,0.08f),1,4,0,0));
                simIndicatorBar.AddThemeStyleboxOverride("fill",GlassTileBox(new Color("43a047"),new Color("81c784"),0,4,0,0));
                col.AddChild(simIndicatorBar);
                rinkArea.AddChild(simIndicator);
            }
            simIndicator!.Visible=true;
        }
        else if(simIndicator!=null)simIndicator.Visible=false;
    }
    private void UpdateSimIndicator()
    {
        if(!simBusy||simIndicatorText==null||simIndicatorBar==null)return;
        double elapsed=(Time.GetTicksMsec()-simStarted)/1000.0;
        simIndicatorText.Text=$"Симуляция остатка матча… {elapsed:0} с";
        simIndicatorBar.Value=Math.Min(92,elapsed*2.5);
    }
    private bool paused, failed, resultOpened;
    private double accumulator, connectionCheck;
    private readonly string[][] _padBufs = { new string[1], new string[2], new string[3], new string[4] };
    private const string TouchHint = "Сенсор: слева — стик, справа — бросок, пас, финт (свайп), рывок и кнопки по ситуации";
    private string HintNow => Spectator?"Боты против ботов: обе команды, смены и вратари под управлением ИИ · Пауза, камера и повторы доступны":touch!=null&&touch.Visible?TouchHint:Hint;
    private const string Hint = "WASD · Shift рывок · пробел/ЛКМ бросок · K/ПКМ пас · L финт · F вбрасывание · V смена · F1 справка";
    internal event Action? Closed;
    internal InteractivePeriod(InteractiveShootoutKernel game, JsonObject metadata, JsonObject state, bool match = false, bool career = false)
    { this.game=game;this.metadata=metadata;this.state=state;this.match=match||career;this.career=career;Name=career?"CareerPlayedMatch":"InteractivePeriod";game.Flushing=ApplyTicks; }
    internal bool CareerSaving => careerSaving;
    internal void SetCareerSaved(bool ok,string message)
    {
        careerSaving=false;careerMessage=message;UpdateState();
        if(!ok)status.AddThemeColorOverride("font_color",Accent);
    }
    private bool Ended => state["ended"]?.GetValue<bool>()==true;
    /// <summary>QuickPlay «Боты против ботов»: both teams are the AI's, the viewer only watches.</summary>
    internal bool Spectator => metadata["spectator"] is JsonValue sv && sv.TryGetValue<bool>(out bool spectating) && spectating;
    private bool Break => match && Str(state["phase"])=="break";
    private static string Str(JsonNode? node,string fallback="") => node is JsonValue v && v.TryGetValue<string>(out var s)?s:fallback;
    private string Player(string id) => Str(metadata["players"]?[id]?["name"],id);
    private static string ShortTeam(string name)
    {
        var w = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var t = w.Length > 0 ? w[^1] : name;
        return (t.Length <= 4 ? t : t[..3]).ToUpperInvariant();
    }
    private static string PenaltySummary(JsonNode? box)
    {
        if(box is not JsonArray sides||sides.Count<2)return "";
        var parts=new List<string>();
        for(int side=0;side<2;side++)if(sides[side] is JsonArray entries&&entries.Count>0)
        {
            double left=entries[0]?["left"]?.GetValue<double>()??0;
            int seconds=(int)Math.Ceiling(Math.Clamp(left,0,100000));
            parts.Add($"{(side==0?"Х":"Г")} {seconds/60:00}:{seconds%60:00}"+(entries.Count>1?$" +{entries.Count-1}":""));
        }
        return parts.Count==0?"":"Удаления · "+string.Join(" · ",parts)+" · игровое время";
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        bg=Background();AddChild(bg);bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var margin=new MarginContainer();AddChild(margin);hudMargin=margin;margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        foreach(string key in new[]{"margin_left","margin_right","margin_top","margin_bottom"})margin.AddThemeConstantOverride(key,8);
        var body=new VBoxContainer();body.AddThemeConstantOverride("separation",6);margin.AddChild(body);hudBody=body;
        // Top bar: exit · (title or, on wide screens, the scoreboard) · help · touch · pause, all icon buttons.
        var row=new HBoxContainer{Name="PeriodTopBar"};row.AddThemeConstantOverride("separation",6);body.AddChild(row);topBar=row;
        var back=IconButton("back","Выход");back.Name="PeriodBack";back.FocusMode=FocusModeEnum.None;row.AddChild(back);back.Pressed+=RequestExit;
        title=Label("1 ПЕРИОД · 2D",14,Text,true);title.Name="PeriodTitle";title.ClipText=true;title.AutowrapMode=TextServer.AutowrapMode.Off;title.HorizontalAlignment=HorizontalAlignment.Center;title.VerticalAlignment=VerticalAlignment.Center;row.AddChild(title);
        var helpButton=IconButton("help","Справка");helpButton.Name="PeriodHelp";helpButton.FocusMode=FocusModeEnum.None;row.AddChild(helpButton);
        touchToggle=IconButton("touch","Сенсор");touchToggle.Name="PeriodTouchToggle";touchToggle.FocusMode=FocusModeEnum.None;row.AddChild(touchToggle);touchToggle.Pressed+=()=>SetTouchVisible(!touch.Visible);
        pause=IconButton("pause","Пауза");pause.Name="PeriodPause";pause.FocusMode=FocusModeEnum.None;row.AddChild(pause);pause.Pressed+=TogglePause;
        // Broadcast-style scoreboard: kit · club · score · club · kit | period and clock.
        board=new PanelContainer{Name="PeriodScoreboard",SizeFlagsHorizontal=SizeFlags.ExpandFill};var boardStyle=UiTheme.Flat(new Color(UiTheme.Surface,.94f),UiTheme.Radius,10,3,new Color(1,1,1,.06f),1);
        boardStyle.ShadowColor=new Color(0,0,0,.35f);boardStyle.ShadowSize=8;boardStyle.ShadowOffset=new Vector2(0,2);board.AddThemeStyleboxOverride("panel",boardStyle);body.AddChild(board);
        var boardRow=new HBoxContainer();boardRow.AddThemeConstantOverride("separation",8);board.AddChild(boardRow);
        var kits=RinkPainter.KitsFrom(metadata);var homeKit=new KitSwatch(kits[0],0){Name="ScoreboardHomeKit"};var awayKit=new KitSwatch(kits[1],1){Name="ScoreboardAwayKit"};
        static Label ClubLabel(string name,HorizontalAlignment align){var l=Label(name,15,Text,true);l.ClipText=true;l.AutowrapMode=TextServer.AutowrapMode.Off;l.HorizontalAlignment=align;l.VerticalAlignment=VerticalAlignment.Center;l.SizeFlagsHorizontal=SizeFlags.ExpandFill;l.SizeFlagsStretchRatio=1;return l;}
        homeName=ClubLabel(Str(metadata["home"]?["short"],"ХОЗ"),HorizontalAlignment.Right);homeName.Name="ScoreboardHome";awayName=ClubLabel(Str(metadata["away"]?["short"],"ГОС"),HorizontalAlignment.Left);awayName.Name="ScoreboardAway";
        score=Label("",24,Colors.White,true);score.Name="PeriodScore";score.AutowrapMode=TextServer.AutowrapMode.Off;score.HorizontalAlignment=HorizontalAlignment.Center;score.SizeFlagsHorizontal=SizeFlags.ShrinkCenter;score.VerticalAlignment=VerticalAlignment.Center;score.CustomMinimumSize=new Vector2(58,0);
        var scorePill=new PanelContainer{SizeFlagsVertical=SizeFlags.ShrinkCenter};scorePill.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(0,0,0,.28f),8,8,0));scorePill.AddChild(score);
        var clockBox=new VBoxContainer{SizeFlagsVertical=SizeFlags.ShrinkCenter,CustomMinimumSize=new Vector2(54,0)};clockBox.AddThemeConstantOverride("separation",-3);
        periodLabel=Label("П1",10,Muted);periodLabel.Name="ScoreboardPeriod";periodLabel.AutowrapMode=TextServer.AutowrapMode.Off;periodLabel.HorizontalAlignment=HorizontalAlignment.Center;if(UiTheme.Semibold!=null)periodLabel.AddThemeFontOverride("font",UiTheme.Semibold);
        clockLabel=Label("20:00",16,Ice);clockLabel.Name="ScoreboardClock";clockLabel.AutowrapMode=TextServer.AutowrapMode.Off;clockLabel.HorizontalAlignment=HorizontalAlignment.Center;if(UiTheme.Bold!=null)clockLabel.AddThemeFontOverride("font",UiTheme.Bold);
        clockBox.AddChild(periodLabel);clockBox.AddChild(clockLabel);
        var divider=new Panel{CustomMinimumSize=new Vector2(1,26),SizeFlagsVertical=SizeFlags.ShrinkCenter,MouseFilter=MouseFilterEnum.Ignore};divider.AddThemeStyleboxOverride("panel",UiTheme.Flat(new Color(1,1,1,.1f),0,0,0));
        boardRow.AddChild(homeKit);boardRow.AddChild(homeName);boardRow.AddChild(scorePill);boardRow.AddChild(awayName);boardRow.AddChild(awayKit);boardRow.AddChild(divider);boardRow.AddChild(clockBox);
        string helpCopy="Один период вне карьеры. Хозяева атакуют вправо, гости влево. Результат не сохраняется.\n\n"+ControlReference.HelpText(false)+"\n\nЗолотое кольцо — управляемый хоккеист, голубое — владелец шайбы, прямоугольник — вратарь. Метка на воротах — прицел до ошибки, не гарантия попадания. Перехода к следующим периодам и карьере нет.";
        if(match)helpCopy="Товарищеский матч вне карьеры: три периода, при ничьей овертайм и буллиты. Результат не сохраняется. Во втором периоде команды меняются воротами. Между отрезками нажмите «Далее», R — протокол, Esc — выход. Во время игры поставьте матч на паузу и откройте «Протокол» кнопкой или клавишей T; после закрытия игра останется на паузе. Во время буллитов протокол показывает текущую серию. Перед буллитами можно выбрать трёх исполнителей.\n\n"+helpCopy.Replace("Один период вне карьеры. Хозяева атакуют вправо, гости влево. Результат не сохраняется.\n\n", "").Replace(" Перехода к следующим периодам и карьере нет.", "");
        if(career)helpCopy="Матч карьеры на льду: вы управляете хоккеистом своей команды, остальных ведёт компьютер. Три периода, при ничьей овертайм (в плей-офф — до гола 5×5), в регулярном сезоне затем буллиты. Результат, протокол, статистика игроков и остальные матчи дня записываются в карьеру один раз — после финальной сирены. Выход до сирены оставляет матч несыгранным. Между отрезками нажмите «Далее», R — протокол, Esc — выход."+helpCopy[helpCopy.IndexOf("\n\n",StringComparison.Ordinal)..];
        helpCopy+="\n\nПовторы голов: кнопка «Повтор» или R во время игры. Можно выбрать один из последних 20 голов. После закрытия игра остаётся на паузе.\n\nСкамейка: смены, тактику, вратаря и тайм-аут можно заказать на паузе или прямо во время игры клавишами, крестовиной геймпада или кнопками сверху справа.";
        helpCopy+="\n\nКлавиши и кнопки геймпада переназначаются в настройках: Управление → Клавиатура или Геймпад.";
        if(match)helpCopy+="\n\n«Досимулировать» (на паузе и в перерыве): остаток периода доигрывает ИИ за обе команды.";
        help=new AcceptDialog{Name="PeriodHelpDialog",Title="Управление периодом",OkButtonText="Закрыть"};AddChild(help);help.VisibilityChanged+=UpdatePauseOverlay;
        helpText=new RichTextLabel{Name="PeriodHelpText",Text=helpCopy,ScrollActive=true,FitContent=false,CustomMinimumSize=new Vector2(0,120),FocusMode=FocusModeEnum.All};
        helpText.AddThemeFontSizeOverride("normal_font_size",13);helpText.AddThemeColorOverride("default_color",Text);help.AddChild(helpText);
        help.WindowInput+=HandleHelpGamepad;GamepadUiBridge.MarkExplicit(help);
        helpButton.Pressed+=OpenHelp;
        exit=new ConfirmationDialog{Name="PeriodExitConfirm",Title=match?"Выйти из матча?":"Выйти из периода?",OkButtonText="Выйти",CancelButtonText="Отмена",DialogText=career?"Матч не будет засчитан: сегодняшняя игра останется несыгранной, её можно сыграть снова или провести тренером. Выйти?":"Результат не сохранится. Выйти? После отмены игра останется на паузе или в перерыве."};AddChild(exit);exit.VisibilityChanged+=UpdatePauseOverlay;exit.Confirmed+=()=>Closed?.Invoke();exit.WindowInput+=e=>HandleDialogGamepad(exit,e);GamepadUiBridge.MarkExplicit(exit);
        reportActions=new HBoxContainer{Name="PlayedReportActions",Visible=false};reportActions.AddThemeConstantOverride("separation",6);body.AddChild(reportActions);
        // A paused shootout has a live protocol too: its current series row is reported, not the final bonus point.
        next=Button("Следующий период →",true);next.Name="MatchNext";MakePrimary(next);next.SizeFlagsHorizontal=SizeFlags.ExpandFill;reportActions.AddChild(next);next.Pressed+=NextBlock;
        reportButton=IconButton("list","Протокол","Протокол");reportButton.Name="PlayedReportOpen";reportButton.SizeFlagsHorizontal=SizeFlags.ExpandFill;reportActions.AddChild(reportButton);reportButton.Pressed+=OpenReport;
        shootersButton=Button("Исполнители");shootersButton.Name="MatchShooters";shootersButton.SizeFlagsHorizontal=SizeFlags.ExpandFill;shootersButton.Visible=false;reportActions.AddChild(shootersButton);shootersButton.Pressed+=OpenShooters;
        shootersDialog=new ConfirmationDialog{Name="MatchShootersDialog",Title="Исполнители буллитов",OkButtonText="Применить",CancelButtonText="Отмена"};AddChild(shootersDialog);shootersDialog.VisibilityChanged+=UpdatePauseOverlay;shootersDialog.WindowInput+=HandleShootersGamepad;GamepadUiBridge.MarkExplicit(shootersDialog);
        var shooterBody=new VBoxContainer();shooterBody.AddThemeConstantOverride("separation",4);shootersDialog.AddChild(shooterBody);
        var shooterInfo=Label("Первые три броска · разные игроки",12,Muted);shooterInfo.AutowrapMode=TextServer.AutowrapMode.Off;shooterInfo.ClipText=true;shooterBody.AddChild(shooterInfo);
        for(int slot=0;slot<3;slot++){
            int index=slot;var rowChoice=new HBoxContainer();rowChoice.AddChild(Label($"{slot+1}.",12,Ice));
            var choice=new OptionButton{Name="MatchShooter"+slot,SizeFlagsHorizontal=SizeFlags.ExpandFill,FitToLongestItem=false,ClipText=true};
            rowChoice.AddChild(choice);shooterBody.AddChild(rowChoice);shooterChoices.Add(choice);
            choice.ItemSelected+=i=>ChooseShooter(index,(int)i);
        }
        var defaults=Button("Лучшие по умолчанию");defaults.Name="MatchShootersDefault";shooterBody.AddChild(defaults);defaults.Pressed+=()=>{shooterSelection.Clear();shooterSelection.AddRange(shooterCandidates.Take(3));RefreshShooterChoices();};
        shootersDialog.Confirmed+=ApplyShooters;
        status=Label("",13,Text);status.Name="PeriodStatus";if(UiTheme.Semibold!=null)status.AddThemeFontOverride("font",UiTheme.Semibold);status.ClipText=true;status.AutowrapMode=TextServer.AutowrapMode.Off;body.AddChild(status);
        detail=Label(Hint,11,Muted);detail.Name="PeriodDetail";detail.ClipText=true;detail.AutowrapMode=TextServer.AutowrapMode.Off;body.AddChild(detail);
        var statsRow=new HBoxContainer{Name="PeriodActionBar"};statsRow.AddThemeConstantOverride("separation",6);body.AddChild(statsRow);actionBar=statsRow;
        infoBox=new VBoxContainer{Name="PeriodInfo",SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsStretchRatio=2.2f,SizeFlagsVertical=SizeFlags.ShrinkCenter};infoBox.AddThemeConstantOverride("separation",0);
        totals=Label("",12,Ice);totals.Name="PeriodTotals";totals.VerticalAlignment=VerticalAlignment.Center;totals.ClipText=true;totals.AutowrapMode=TextServer.AutowrapMode.Off;totals.SizeFlagsHorizontal=SizeFlags.ExpandFill;statsRow.AddChild(totals);
        replayButton=IconButton("replay","Повтор гола");replayButton.Name="PeriodGoalReplay";replayButton.FocusMode=FocusModeEnum.None;statsRow.AddChild(replayButton);replayButton.Pressed+=OpenLiveGoalReplay;
        simRestButton=IconButton("forward","Досимулировать");simRestButton.Name="MatchSimRest";simRestButton.FocusMode=FocusModeEnum.None;simRestButton.Visible=false;statsRow.AddChild(simRestButton);
        simRestConfirm=new ConfirmationDialog{Name="MatchSimRestConfirm",Title="Досимулировать матч?",OkButtonText="Досимулировать",CancelButtonText="Отмена",
            DialogText="Остаток текущего периода доиграет ИИ за обе команды"+(career?"; результат будет засчитан в карьеру.":"; результат не сохраняется.")+" Серия буллитов: уже пробитые попытки сохраняются."};
        AddChild(simRestConfirm);simRestConfirm.VisibilityChanged+=UpdatePauseOverlay;GamepadUiBridge.MarkExplicit(simRestConfirm);simRestConfirm.Confirmed+=()=>_=SimRest();
        simRestButton.Pressed+=()=>{if(!match||Ended||failed||simBusy||ModalOpen)return;if(!paused&&!Break)TogglePause();PopupSized(simRestConfirm,this);};
        viewButton=IconButton("cube","3D","3D");viewButton.Name="PeriodView3D";viewButton.FocusMode=FocusModeEnum.None;viewButton.TooltipText="Переключить 2D/3D (настройка «Матч в 3D»)";statsRow.AddChild(viewButton);viewButton.Pressed+=ToggleView;
        benchButton=IconButton("bench","Скамейка");benchButton.Name="PeriodBench";benchButton.FocusMode=FocusModeEnum.None;statsRow.AddChild(benchButton);benchButton.Pressed+=OpenBench;
        benchDialog=new AcceptDialog{Name="PeriodBenchDialog",Title="Скамейка и тактика",OkButtonText="Закрыть"};AddChild(benchDialog);benchDialog.WindowInput+=e=>HandleDialogGamepad(benchDialog,e);GamepadUiBridge.MarkExplicit(benchDialog);
        benchDialog.VisibilityChanged+=UpdatePauseOverlay;
        benchDialog.AddThemeStyleboxOverride("panel", GlassTileBox(new Color(0.045f, 0.075f, 0.13f, 0.98f), new Color(0.45f, 0.74f, 1.0f, 0.35f), 1, 14, 14, 12));
        var benchScroll=new ScrollContainer{Name="BenchScroll",HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(240,120)};benchDialog.AddChild(benchScroll);
        var benchBody=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};benchBody.AddThemeConstantOverride("separation",5);benchScroll.AddChild(benchBody);
        benchStatus=Label("",14,Text,true);benchStatus.Name="BenchStatus";benchStatus.AutowrapMode=TextServer.AutowrapMode.Off;benchStatus.ClipText=true;benchBody.AddChild(benchStatus);
        benchEnergy=Label("",12,Ice);benchEnergy.Name="BenchEnergy";benchEnergy.AutowrapMode=TextServer.AutowrapMode.Off;benchEnergy.ClipText=true;benchBody.AddChild(benchEnergy);
        benchEnergyBar=new ProgressBar{MinValue=0,MaxValue=100,Value=100,ShowPercentage=false,CustomMinimumSize=new Vector2(0,8),SizeFlagsHorizontal=SizeFlags.ExpandFill};
        benchEnergyBar.AddThemeStyleboxOverride("background",GlassTileBox(new Color(0.08f,0.12f,0.20f),new Color(1,1,1,0.08f),1,4,0,0));
        benchEnergyBar.AddThemeStyleboxOverride("fill",GlassTileBox(new Color("43a047"),new Color("81c784"),0,4,0,0));
        benchBody.AddChild(benchEnergyBar);
        benchClock=Label("",12,Ice);benchClock.Name="BenchClock";benchClock.AutowrapMode=TextServer.AutowrapMode.Off;benchClock.ClipText=true;benchBody.AddChild(benchClock);
        benchMessage=Label("Пауза. Закройте окно и продолжите игру.",11,Muted);benchMessage.Name="BenchMessage";benchMessage.AutowrapMode=TextServer.AutowrapMode.Off;benchMessage.ClipText=true;benchBody.AddChild(benchMessage);
        var changeAll=Button("Сменить всех");changeAll.Name="Bench_change";changeAll.Icon=PreviewUi.Icon("bench");changeAll.CustomMinimumSize=new Vector2(0,38);MakePrimary(changeAll);benchBody.AddChild(changeAll);changeAll.Pressed+=()=>BenchCommand("change");
        HBoxContainer BenchRow(){var row=new HBoxContainer();row.AddThemeConstantOverride("separation",6);benchBody.AddChild(row);return row;}
        Button BenchAction(HBoxContainer row,string text,string command){var b=Button(text);b.Name="Bench_"+command;b.CustomMinimumSize=new Vector2(0,34);b.SizeFlagsHorizontal=SizeFlags.ExpandFill;b.ClipText=true;StyleGlassTile(b,new Color("64b5f6"));row.AddChild(b);b.Pressed+=()=>BenchCommand(command);return b;}
        var changeRow=BenchRow();BenchAction(changeRow,"Смена нападения","changeF");BenchAction(changeRow,"Смена защиты","changeD");
        var benchActions=BenchRow();benchTimeout=BenchAction(benchActions,"Тайм-аут","timeout");benchPull=BenchAction(benchActions,"Снять вратаря","pull");
        var tacticsRow=BenchRow();benchForecheck=BenchAction(tacticsRow,"Форчек: баланс","forecheck");benchBreakout=BenchAction(tacticsRow,"Выход: стандарт","breakout");
        rink=new LiveShootoutRink{Name="PeriodRink",SizeFlagsVertical=SizeFlags.ExpandFill,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,80)};rinkStack=new Control{Name="PeriodRinkStack",SizeFlagsVertical=SizeFlags.ExpandFill,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,80),ClipContents=true};body.AddChild(rinkStack);rink3d=new Rink3DView{Visible=false};rinkStack.AddChild(rink3d);rink3d.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);rink3d.SetMetadata(metadata);rinkStack.AddChild(rink);rink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);rink.SetMetadata(metadata);
        // The rink right under the scoreboard; status, hints and actions below it, near the thumbs.
        body.MoveChild(rinkStack,status.GetIndex());
        // The touch controls lie over the lower part of the ice (transparent pads), not in a band of their own.
        touch=new ShootoutTouch{Name="PeriodTouch",MouseFilter=MouseFilterEnum.Ignore};rinkStack.AddChild(touch);ShootoutTouch.DockBottom(touch);rinkArea=rinkStack;
        BuildPauseOverlay(this);
        controls=new PlayControls(input,touch){Pick=PickRink,OverRink=screenAt=>rinkArea.GetGlobalRect().HasPoint(screenAt)};controls.Command+=LiveCommand;
        var settings=PreviewSettingsStore.Open();ApplyViewSettings(settings);touch.SetPassEnabled(true);touch.SetSkillEnabled(settings.Get("touchSkill")=="true");touch.SetLefty(settings.Get("touchLefty")=="true");touch.SetSimple(settings.Get("touchSimple")=="true");touch.ApplySettings(settings,110);
        SetMeta(GameAudio.MatchScope,true);GameAudio.EnterMatch(this);
        SetTouchVisible(!Spectator&&(settings.Get("playTouch")=="on"||(settings.Get("playTouch")=="auto"&&OS.HasFeature("mobile"))));
        if(Spectator)
        {
            // PlayMatch spectator: no pad, no bench calls; the «ИИ × ИИ» badge next to the title (data-spectator-badge).
            touchToggle.Visible=false;benchButton.Visible=false;
            var badge=Label("ИИ × ИИ",10,Ice);badge.Name="PeriodSpectatorBadge";badge.AutowrapMode=TextServer.AutowrapMode.Off;badge.SizeFlagsVertical=SizeFlags.ShrinkCenter;topBar.AddChild(badge);topBar.MoveChild(badge,title.GetIndex()+1);
        }
        GetWindow().FocusExited+=FocusLost;UpdateState();
        // quiet toolbar buttons: fewer boxes around the ice
        foreach(var ghost in new Button[]{back,helpButton,touchToggle,pause,replayButton,simRestButton,viewButton,benchButton})MakeGhost(ghost);
        Resized+=ApplyHudLayout;ApplyHudLayout();
        if(Online){BuildOnline();exit.Title="Выйти из сетевого матча?";exit.DialogText=$"Матч закончится для обоих: {PeerName} увидит, что вы вышли. Выйти?";}
        Callable.From(MaybeStartIntro).CallDeferred();
    }
    /// <summary>
    /// Phones in portrait: title row, then the scoreboard, icon-only buttons. Wider screens (landscape phones, tablets,
    /// desktop): the scoreboard inside the top bar (one row less over the ice) and buttons with icon and text.
    /// </summary>
    private void ApplyHudLayout()
    {
        float width=Size.X>0?Size.X:GetViewportRect().Size.X;
        bool wide=width>=620;
        Node home=wide?topBar:hudBody;
        if(board.GetParent()!=home)
        {
            board.GetParent()?.RemoveChild(board);home.AddChild(board);
            home.MoveChild(board,wide?1:topBar.GetIndex()+1);
        }
        wideHud=wide;title.Visible=!wide;
        // wide: status and hint on the left of the action bar (one row less); narrow: their own rows above it
        if(wide&&status.GetParent()!=infoBox)
        {
            status.GetParent().RemoveChild(status);detail.GetParent().RemoveChild(detail);
            infoBox.AddChild(status);infoBox.AddChild(detail);
            if(infoBox.GetParent()==null)actionBar.AddChild(infoBox);actionBar.MoveChild(infoBox,0);
        }
        else if(!wide&&status.GetParent()!=hudBody)
        {
            infoBox.RemoveChild(status);infoBox.RemoveChild(detail);
            hudBody.AddChild(status);hudBody.AddChild(detail);
            hudBody.MoveChild(status,actionBar.GetIndex());hudBody.MoveChild(detail,actionBar.GetIndex());
        }
        infoBox.Visible=wide;
        bool roomy=width>=760;
        SetIconText(replayButton,"replay","Повтор",roomy);SetIconText(simRestButton,"forward","Досимулировать",roomy);SetIconText(benchButton,"bench","Скамейка",roomy);
        viewButton.IconAlignment=HorizontalAlignment.Left;
        SetIconText(reportButton,"list","Протокол",true);
        RefreshHudButtons();
    }
    private void RefreshHudButtons()
    {
        SetIconText(pause,paused?"resume":"pause",paused?"Продолжить":"Пауза",wideHud);
        SetIconText(touchToggle,"touch",touch.Visible?"Сенсор ✓":"Сенсор",wideHud);
        touchToggle.AddThemeColorOverride("icon_normal_color",touch.Visible?Ice:Text);
        pause.AddThemeColorOverride("icon_normal_color",paused?Ice:Text);
    }
    public override void _EnterTree()=>MatchFrameRate.Enter();
    public override void _ExitTree(){MatchFrameRate.Exit();GetWindow().FocusExited-=FocusLost;game.Flushing=null;try{game.Collect();}catch(Exception){}}
    private void ClearInput()=>controls.Clear();
    private void FocusLost(){if(!paused&&!Ended&&!failed&&!Break)TogglePause();else ClearInput();}
    private void SetTouchVisible(bool visible){ClearInput();touch.Visible=visible;rink.MinimapTop=visible;if(detail!=null&&(detail.Text==Hint||detail.Text==TouchHint))detail.Text=visible?TouchHint:Hint;if(topBar!=null)RefreshHudButtons();}
    private void Disconnect()=>controls.Disconnect();
    private void TogglePause(){if(Ended||failed||Break||simBusy)return;paused=!paused;accumulator=0;ClearInput();if(Online)try{game.Pause(paused);}catch(Exception){}RefreshHudButtons();UpdateState();if(paused&&reportActions.Visible)reportButton.GrabFocus();else if(!paused)reportButton.ReleaseFocus();}
    private bool ModalOpen=>settingsOpen||help.Visible||exit.Visible||benchDialog.Visible||shootersDialog.Visible||simRestConfirm.Visible;
    private void HandleHelpGamepad(InputEvent e)
    {
        if(e is not InputEventJoypadButton nav||!nav.Pressed)return;
        if(nav.ButtonIndex is JoyButton.B or JoyButton.A)help.Hide();
        else if(nav.ButtonIndex is JoyButton.DpadUp or JoyButton.DpadDown){var bar=helpText.GetVScrollBar();bar.Value+=Math.Max(40,bar.Page/3)*(nav.ButtonIndex==JoyButton.DpadUp?-1:1);}
        else return;
        help.SetInputAsHandled();GetViewport()?.SetInputAsHandled();
    }
    // OptionButton has no gamepad activation without ui_accept: A cycles the focused
    // slot through candidates (keeping the three shooters distinct), B closes the list.
    private void HandleShootersGamepad(InputEvent e)
    {
        if(e is not InputEventJoypadButton pad||!pad.Pressed)return;
        var popup=shooterChoices.Select(c=>c.GetPopup()).FirstOrDefault(p=>p.Visible);
        if(pad.ButtonIndex==JoyButton.B&&popup!=null){popup.Hide();shootersDialog.SetInputAsHandled();GetViewport()?.SetInputAsHandled();return;}
        if(pad.ButtonIndex==JoyButton.A&&shootersDialog.GuiGetFocusOwner() is OptionButton choice&&shooterChoices.IndexOf(choice) is int slot&&slot>=0&&!choice.Disabled&&shooterCandidates.Count>0)
        {
            ChooseShooter(slot,(shooterCandidates.IndexOf(shooterSelection[slot])+1)%shooterCandidates.Count);
            shootersDialog.SetInputAsHandled();GetViewport()?.SetInputAsHandled();return;
        }
        if(HandleDialogGamepad(shootersDialog,e))GetViewport()?.SetInputAsHandled();
    }
    private void RequestExit(){if(ModalOpen||careerSaving||simBusy)return;if(Ended||failed){Closed?.Invoke();return;}if(!paused&&!Break)TogglePause();exit.PopupCentered(new Vector2I((int)Math.Min(500,Math.Max(260,Size.X-32)),(int)Math.Min(240,Math.Max(160,Size.Y-32))));}
    public override void _Process(double delta)
    {
        using var _prof = PerfMeter.Scope("матч"); 
        { using var _p2 = PerfMeter.Scope("кнопки"); controls.Tick(delta); }
        input.ScreenToward=PadToward();
        if(Online){OnlineProcess(delta);return;}
        PerfMeter.Frame(this);
        if(game.Pending){JsonObject[] got;Exception? error=null;try{got=game.Collect();}catch(Exception e){got=Array.Empty<JsonObject>();error=e;}ApplyTicks(got,error);}
        if(IntroProcess())return; // (the teams' entrance: the match waits for it)
        OutroProcess(); // (the scene after the final siren: the report waits for it)
        if(simBusy){UpdateSimIndicator();return;}
        if(paused||failed||Ended||Break||report!=null||liveGoalReplay!=null)return;
        TrailTick(delta);
        if(ShowProcess(delta))return; // (a broadcast replay holds the match)
        connectionCheck+=Math.Max(0,delta);if(connectionCheck>=.5){connectionCheck=0;if(controls.Device>=0&&!Input.GetConnectedJoypads().Contains(controls.Device))Disconnect();}
        // (a frame of the 60 fps cap comes 16.7 ms ± a little: taken as exactly one step, so the jitter does not make
        // frames of 0 and 2 steps in turn — the play would judder at an even frame rate)
        double frameDt=Math.Clamp(delta,0,.1);if(Math.Abs(frameDt-1.0/60)<.0025)frameDt=1.0/60;
        accumulator=Math.Min(accumulator+frameDt,.1);int count=0;
        if(TicksInBackground)
        {
            // this frame's steps go to the session's thread; their states arrive at the next frame (above). At most two a
            // frame (real time down to 30 fps): when the phone cannot step the rink 60 times a second, the match slows a
            // little instead of the frame rate collapsing (four steps a frame waited for would make 12 fps out of 25)
            while(accumulator>=1.0/60&&count<2){accumulator-=1.0/60;count++;}
            if(accumulator>=1.0/60)accumulator=1.0/60*.999;
            if(count==0)return;
            var pads=count<=_padBufs.Length?_padBufs[count-1]:new string[count];for(int i=0;i<count;i++)pads[i]=input.NextPad();
            try{game.BeginTicks(pads);}catch(Exception e){TickFailed(e);}
            return;
        }
        try{while(accumulator>=1.0/60&&count++<4&&!Ended&&!Break){accumulator-=1.0/60;state=game.Tick(input.NextPad());GameAudio.Instance?.MatchEvents(state,metadata["userSide"]?.GetValue<int>()??0);ShowRecord();}if(count>0||Ended)UpdateState();}
        catch(Exception e){TickFailed(e);}
    }
    /// <summary>framePad: a 3D camera turned along the rink (or from its far side) turns the sticks with it — screen right
    /// stays right on the picture; the top view and the near-side cameras leave them as they are.</summary>
    private int PadToward()=>view3d&&rink3d.Visible?rink3d.ScreenTurn:0;
    private void TickFailed(Exception e){failed=true;ClearInput();pause.Disabled=true;status.Text="Ошибка движка: "+e.Message;}
    /// <summary>The states of a batch of background steps, in order (each as a step used to be taken), then the screen once.</summary>
    private void ApplyTicks(JsonObject[] states,Exception? error)
    {
        using var _prof = PerfMeter.Scope("состояния"); 
        try
        {
            foreach(var s in states){state=s;GameAudio.Instance?.MatchEvents(state,metadata["userSide"]?.GetValue<int>()??0);ShowRecord();}
            if(states.Length>0||error!=null)UpdateState();
        }
        catch(Exception e){error??=e;}
        if(error!=null&&!failed)TickFailed(error);
    }
    private static string GoalClock(JsonNode? node)
    {
        if(node==null)return "время неизвестно";
        double value=node.GetValue<double>();if(!double.IsFinite(value))return "время неизвестно";
        int seconds=(int)Math.Ceiling(Math.Clamp(value,0,1200));
        return $"{seconds/60:00}:{seconds%60:00} до конца по табло";
    }
    private void OpenLiveGoalReplay()
    {
        if(failed||(Ended&&match)||Break||report!=null||liveGoalReplay!=null||replayButton.Disabled||help.Visible||exit.Visible||benchDialog.Visible||shootersDialog.Visible)return;
        if(!paused&&!Ended)TogglePause();else ClearInput();
        try {
            var window=game.LiveGoalList();var goals=window["goals"] as JsonArray??throw new FormatException("Нет списка голов.");int count=goals.Count,omitted=window["omitted"]?.GetValue<int>()??0;
            if(count==0){status.Text=Ended?"Голов не было · период завершён":"Голов пока нет · игра на паузе";return;}
            string Description(JsonObject goal){
                int period=goal["period"]?.GetValue<int>()??1,side=goal["side"]?.GetValue<int>()??0;
                string scorer=Player(Str(goal["scorer"])),team=Str(metadata[side==0?"home":"away"]?["short"]);
                return $"{(period<=3?$"{period} период":"ОТ")} · {GoalClock(goal["clockRemaining"])} · {(side==0?"Х":"Г")} {team} · {scorer}";
            }
            liveGoalReplay=new LiveGoalReplay(goals,omitted,game.LiveGoalReplay,Description,Ended){Metadata=metadata};
            liveGoalReplay.Closed+=CloseLiveGoalReplay;AddChild(liveGoalReplay);
        }catch(Exception ex){if(liveGoalReplay!=null){liveGoalReplay.QueueFree();liveGoalReplay=null;}status.Text="Не удалось открыть запись: "+ex.Message;}
    }
    private void CloseLiveGoalReplay()
    {
        if(liveGoalReplay==null)return;RemoveChild(liveGoalReplay);liveGoalReplay.QueueFree();liveGoalReplay=null;liveGoalCaptureSnapshot=null;replayControlsCaptureSnapshot=null;
        ClearInput();UpdateState();if(match&&paused&&reportActions.Visible)reportButton.GrabFocus();
    }
    private void OpenReport()
    {
        bool live=!Break&&!Ended;
        if(!match||failed||report!=null||liveGoalReplay!=null||help.Visible||exit.Visible||benchDialog.Visible||shootersDialog.Visible||(live&&!paused))return;
        try {
            ClearInput();var reportData=live?game.LiveReport():game.Report();
            // The rink's box view is a current snapshot, not GameSim's end-of-period carry.
            if(live)reportData["boxed"]=state["boxed"]?.DeepClone();
            report=live
                ?new PlayedMatchReport(reportData,metadata,new JsonObject(),_=>throw new InvalidOperationException("Записи доступны в окне повтора."))
                :new PlayedMatchReport(reportData,metadata,game.GoalReplays(),game.GoalReplay);
            report.Closed+=CloseReport;
            // One-click escape hatch: close the report and exit all the way back to the menu.
            report.MenuClose+=()=>{CloseReport();RequestExit();};
            AddChild(report);
        } catch(Exception e) { if(report!=null){report.QueueFree();report=null;}status.Text="Не удалось открыть протокол: "+e.Message; }
    }
    private void CloseReport()
    {
        if(report==null)return;RemoveChild(report);report.QueueFree();report=null;
        ClearInput();if(Break)next.GrabFocus();else if(Ended||paused)reportButton.GrabFocus();
    }
    /// <summary>Runs simRest off the main thread (the rink AI may need a few hundred thousand steps).</summary>
    private async Task<bool> SimRest()
    {
        if(!match||Ended||failed||simBusy||report!=null)return false;
        game.Snapshot(); // (hands any background steps to the screen first: the rest is simulated from the latest state)
        if(Ended||failed)return false;
        simBusy=true;ClearInput();accumulator=0;simRestButton.Disabled=true;next.Disabled=true;status.Text="Симуляция остатка матча…";
        simStarted=Time.GetTicksMsec();ShowSimIndicator(true);
        JsonObject? result=null;string? error=null;
        try{result=await Task.Run(()=>game.SimRest());}catch(Exception e){error=e.Message;}
        if(!GodotObject.IsInstanceValid(this))return false;
        simBusy=false;simRestButton.Disabled=false;next.Disabled=false;ShowSimIndicator(false);
        if(result==null){failed=true;pause.Disabled=true;status.Text="Ошибка движка: "+error;return false;}
        paused=false;RefreshHudButtons();state=result;UpdateState();return Ended;
    }
    /// <summary>Smoke: a few seconds of play, then «Досимулировать» through its confirmation ends the match.</summary>
    internal async Task<bool> SimRestSmoke()
    {
        if(!match)return false;if(paused)TogglePause();
        for(int i=0;i<240&&!Ended&&!failed&&!Break;i++)_Process(1.0/60+.00000001);
        if(!paused&&!Break)TogglePause();UpdateState();
        if(!simRestButton.Visible||simRestButton.Disabled)throw new Exception("«Досимулировать» unavailable on pause");
        simRestButton.EmitSignal(Godot.Button.SignalName.Pressed);if(!simRestConfirm.Visible)throw new Exception("simRest confirmation missing");
        simRestConfirm.Hide();
        bool ended=await SimRest();
        return ended&&!failed&&Ended&&Str(state["phase"])=="done"&&(!career||careerRequested);
    }
    private void NextBlock()
    {
        if(!Break||failed||report!=null||shootersDialog.Visible)return;
        try{ClearInput();accumulator=0;state=game.Next();UpdateState();}
        catch(Exception e){failed=true;ClearInput();next.Disabled=true;pause.Disabled=true;status.Text="Ошибка движка: "+e.Message;}
    }
    private void OpenShooters()
    {
        if(!Break||failed||report!=null||ModalOpen||!shootersButton.Visible)return;
        try {
            var data=game.Shooters();if(data["available"]?.GetValue<bool>()!=true)return;
            shooterCandidates.Clear();shooterSelection.Clear();
            foreach(var id in data["candidates"]!.AsArray())shooterCandidates.Add(Str(id));
            foreach(var id in data["selected"]!.AsArray())shooterSelection.Add(Str(id));
            RefreshShooterChoices();
            shootersDialog.PopupCentered(new Vector2I((int)Math.Min(480,Math.Max(260,Size.X-32)),(int)Math.Min(330,Math.Max(220,Size.Y-32))));
            if(shooterSelection.Count>0)shooterChoices[0].GrabFocus();
        } catch(Exception e) { status.Text="Не удалось выбрать исполнителей: "+e.Message; }
    }
    private void RefreshShooterChoices()
    {
        for(int i=0;i<shooterChoices.Count;i++){
            var choice=shooterChoices[i];choice.Clear();
            foreach(string id in shooterCandidates)choice.AddItem(Player(id));
            choice.Disabled=i>=shooterSelection.Count;
            if(!choice.Disabled)choice.Select(shooterCandidates.IndexOf(shooterSelection[i]));
        }
    }
    private void ChooseShooter(int slot,int index)
    {
        if(slot<0||slot>=shooterSelection.Count||index<0||index>=shooterCandidates.Count)return;
        string id=shooterCandidates[index];int other=shooterSelection.IndexOf(id);
        if(other>=0&&other!=slot)shooterSelection[other]=shooterSelection[slot];
        shooterSelection[slot]=id;RefreshShooterChoices();
    }
    private void ApplyShooters()
    {
        if(!Break||failed)return;
        try { var ids=new JsonArray();foreach(string id in shooterSelection)ids.Add(id);game.SetShooters(ids.ToJsonString());status.Text="Исполнители выбраны · можно начинать серию";next.GrabFocus(); }
        catch(Exception e) { status.Text="Не удалось сохранить выбор: "+e.Message; }
    }
    private void OpenHelp()
    {
        if(ModalOpen||report!=null||liveGoalReplay!=null)return;
        if(!paused&&!Ended&&!failed&&!Break)TogglePause();
        helpText.GetVScrollBar().Value=0;
        help.PopupCentered(new Vector2I((int)Math.Min(600,Math.Max(260,Size.X-32)),(int)Math.Min(520,Math.Max(220,Size.Y-32))));
        helpText.GrabFocus();
    }
    private void OpenBench()
    {
        if(failed||Ended||Break||report!=null||ModalOpen||state["bench"] is not JsonObject)return;
        if(!paused)TogglePause();
        benchMessage.Text="Пауза. Закройте и продолжите.";UpdateBench();
        benchDialog.PopupCentered(new Vector2I((int)Math.Min(480,Math.Max(260,Size.X-32)),(int)Math.Min(360,Math.Max(220,Size.Y-32))));
        if(benchDialog.FindChild("Bench_change",true,false) is Button first)first.GrabFocus();
    }
    private void UpdateBench()
    {
        var data=state["bench"];int side=metadata["userSide"]?.GetValue<int>()??0;
        bool left=data?["timeouts"]?[side]?.GetValue<bool>()==true;
        var timeout=data?["timeout"];
        string ongoing=timeout==null?"":$" · идёт {(timeout["side"]?.GetValue<int>()==side?"ваш":"соперника")} {Math.Ceiling(timeout["left"]?.GetValue<double>()??0):0} с";
        benchStatus.Text=$"На льду: {Str(data?["line"],"—")}";
        double energy=Math.Clamp(data?["energy"]?.GetValue<double>()??0,0,1);
        int pct=(int)Math.Round(energy*100);
        benchEnergy.Text=$"Энергия полевых: {pct}%";
        if(benchEnergyBar!=null)
        {
            benchEnergyBar.Value=pct;
            var eColor=pct>=65?new Color("43a047"):pct>=35?new Color("fb8c00"):new Color("e53935");
            benchEnergyBar.AddThemeStyleboxOverride("fill",GlassTileBox(eColor,eColor.Lightened(0.25f),0,4,0,0));
        }
        benchClock.Text=$"Тайм-аут: {(left?"есть":"нет")}{ongoing}";
        benchTimeout.Text=timeout==null?"Тайм-аут":"Завершить ТО";
        benchPull.Text=data?["pulled"]?.GetValue<bool>()==true?"Вернуть вратаря":"Снять вратаря";
        int forecheck=data?["forecheck"]?.GetValue<int>()??0,breakout=data?["breakout"]?.GetValue<int>()??0;
        benchForecheck.Text=forecheck==1?"Форчек: давление":forecheck==-1?"Форчек: пассивный":"Форчек: баланс";
        benchBreakout.Text=breakout==1?"Выход: длинный":breakout==2?"Выход: надёжный":"Выход: стандарт";
    }
    private void BenchCommand(string command)
    {
        if(!paused||failed||Ended||Break||state["bench"] is not JsonObject)return;
        try {
            var result=game.Command(command);state=game.Snapshot();
            string r=Str(result["result"]);
            if(Online)benchMessage.Text=OnlineCommandText(command);else benchMessage.Text=command is "forecheck" or "breakout"?$"{(command=="forecheck"?"Форчекинг":"Выход из зоны")}: {r}":command=="pull"?(r=="pull"?"Снятие вратаря запрошено.":"Возврат вратаря запрошен."):command!="timeout"?"Смена запрошена: при возможности.":r=="now"?"Тайм-аут назначен.":r=="next"?"Тайм-аут назначен: при свистке.":r=="skip"?"Тайм-аут завершится после паузы.":"Тайм-аут недоступен или назначен.";
            UpdateBench();UpdateState();
        } catch(Exception e) { benchMessage.Text="Команда не выполнена: "+e.Message; }
    }
    private string GoalieStatus()
    {
        if(state["bench"] is not JsonObject bench||state["frame"]?["skaters"] is not JsonArray skaters)return "";
        int side=metadata["userSide"]?.GetValue<int>()??0;
        bool onIce=skaters.Any(p=>p?["side"]?.GetValue<int>()==side&&p?["goalie"]?.GetValue<bool>()==true&&p?["box"]?.GetValue<bool>()!=true);
        bool pulled=bench["pulled"]?.GetValue<bool>()==true;
        return pulled?(onIce?"Вратарь уходит":"Без вратаря"):(onIce?"":"Вратарь возвращается");
    }
    /// <summary>matchView, matchCamera, matchZoom and matchMinimap: the 3D picture of the same frames, its camera and the 2D minimap over it.</summary>
    private void ApplyViewSettings(PreviewSettingsStore settings)
    {
        rink3d.CameraMode=settings.Get("matchCamera");
        rink3d.Zoom=double.TryParse(settings.Get("matchZoom"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out double zoom)?zoom:1;
        rink.Minimap=settings.Get("matchMinimap")=="true";SetView3D(settings.Get("matchView")=="3d");
        showEnabled=settings.Get("matchReplays")=="true";if(!showEnabled)EndShow();
    }
    internal bool View3D=>view3d;
    /// <summary>
    /// The 3D view's switch. The arena and its figures are the most expensive thing built at match start (a
    /// SubViewport of swept meshes, canvas/mipmap textures, several glowing-style materials), so a managed failure
    /// there must not take the match down: the arrow shows the target text and a fall back to the 2D layer takes
    /// effect, instead of an unhandled exception in the match-start path. A native failure still dies as it dies;
    /// the trail records where we got.
    /// </summary>
    private void SetView3D(bool on)
    {
        if (on)
        {
            try
            {
                view3d = true; rink3d.Visible = true; rink.Overlay3D = true; viewButton.Text = "2D"; ApplyClean();
                if (state != null) PushFrame3D();
                if (state != null && title != null) title.Text = title.Text.Replace("· 2D", "· 3D");
                return;
            }
            catch (Exception e)
            {
                GD.PushWarning("3D view off: " + e.Message);
                SessionTrail.Mark("3D view off: " + e.Message);
            }
        }
        Disable3DView();
    }
    private void Disable3DView()
    {
        if(rink3d.IntroActive)rink3d.EndIntro(); // (the entrance is 3D only)
        EndShow(); // (and so are the broadcast's replays)
        if(rink3d.OutroActive)rink3d.EndOutro(); // (and so is the scene after the siren)
        view3d=false;rink3d.Visible=false;rink.Overlay3D=false;viewButton.Text="3D";ApplyClean();
        if(state!=null&&title!=null)title.Text=title.Text.Replace("· 3D","· 2D");
    }
    /// <summary>Smoke: the 3D view over the same frame, the 2D layer reduced to HUD + minimap, and back to the chosen view.</summary>
    private void View3DSmoke()
    {
        bool was=view3d;
        SetView3D(true);if(!rink3d.Visible||!rink.Overlay3D||viewButton.Text!="2D")throw new Exception("3D view did not switch on");
        rink3d.Smoke();PushFrame3D();if(rink3d.FigureCount==0)throw new Exception("3D view shows no players of the real frame");
        SetView3D(false);if(rink3d.Visible||rink.Overlay3D||viewButton.Text!="3D")throw new Exception("3D view did not switch off");
        SetView3D(was);
    }
    private void ToggleView(){SetView3D(!view3d);PreviewSettingsStore.Open().Set("matchView",view3d?"3d":"2d");}
    private void PushFrame3D()
    {
        int side=metadata["userSide"]?.GetValue<int>()??0;bool flip=state["flip"] is JsonValue fv&&fv.TryGetValue<bool>(out bool f)&&f;
        rink3d.Attack=(side==0)!=flip?1:-1;
        double? matchTime=state["tau"] is JsonValue tau&&tau.TryGetValue<double>(out double t)?t:null;
        rink3d.SetFrame(state["frame"] as JsonObject,state["aim"] as JsonObject,matchTime);
    }
    private string _lastTitle="",_lastScore="",_lastPeriod="",_lastClock="",_lastStatus="",_lastDetail="",_lastTotals="",_lastBoardKey="",_lastPlayerId="",_lastPlayerLabel="",_lastMen="";
    private int _lastMen0=-1,_lastMen1=-1,_lastHome=-1,_lastAway=-1,_lastRemain=-1,_lastPeriodNum=-1;
    private string _lastKind="",_lastDim="",_lastCtx="",_lastShL="",_lastPaL="",_lastDkL="";
    private bool _lastBreak,_lastFo,_lastBenchOk,_lastPulled,_lastToOk;
    private static void SetText(Label l,ref string cache,string value){if(cache==value)return;cache=value;l.Text=value;}
    private PanelContainer? _soBar;
    private Label? _soTitle, _soHomeRow, _soAwayRow, _soSeries;
    private void EnsureShootoutBar()
    {
        if (_soBar != null) return;
        var bar = new PanelContainer { Name = "ShootoutBar", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        var bs = UiTheme.Flat(new Color(0.03f, 0.06f, 0.11f, 0.90f), 8, 12, 6, new Color(Ice, 0.35f), 1);
        bar.AddThemeStyleboxOverride("panel", bs);
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 2); bar.AddChild(col);
        _soTitle = Label("БУЛЛИТЫ · 3 ОСН.", 10, Ice, true); _soTitle.HorizontalAlignment = HorizontalAlignment.Center; _soTitle.AutowrapMode = TextServer.AutowrapMode.Off; col.AddChild(_soTitle);
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; row.AddThemeConstantOverride("separation", 12); col.AddChild(row);
        _soHomeRow = Label("", 12, Text, true); _soHomeRow.AutowrapMode = TextServer.AutowrapMode.Off; row.AddChild(_soHomeRow);
        _soSeries = Label("0 : 0", 14, Gold, true); _soSeries.AutowrapMode = TextServer.AutowrapMode.Off; row.AddChild(_soSeries);
        _soAwayRow = Label("", 12, Text, true); _soAwayRow.AutowrapMode = TextServer.AutowrapMode.Off; row.AddChild(_soAwayRow);
        var wrap = new CenterContainer { Name = "ShootoutBarWrap", MouseFilter = MouseFilterEnum.Ignore };
        wrap.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide); wrap.OffsetTop = 58;
        wrap.AddChild(bar); rinkStack.AddChild(wrap);
        _soBar = bar;
    }
    private static string ShootoutMarks(JsonArray? attempts, int side, int rounds)
    {
        var list = attempts == null ? new List<JsonNode?>() : attempts.Where(x => x?["side"]?.GetValue<int>() == side).ToList();
        var sb = new System.Text.StringBuilder();
        int total = Math.Max(rounds, list.Count);
        for (int i = 0; i < total; i++)
        {
            if (i > 0) sb.Append(' ');
            if (i == rounds && rounds == 3) sb.Append("| ");
            sb.Append(i < list.Count ? (list[i]?["goal"]?.GetValue<bool>() == true ? "●" : "○") : "◌");
        }
        return sb.ToString();
    }
    private void UpdateShootoutBar(bool shootout, JsonArray? attempts, JsonArray? so, int round)
    {
        if (!shootout) { if (_soBar != null) _soBar.Visible = false; _soAttemptsSeen = -1; return; }
        EnsureShootoutBar();
        if (_soBar == null) return;
        _soBar.Visible = true;
        int h = so?[0]?.GetValue<int>() ?? 0, a = so?[1]?.GetValue<int>() ?? 0;
        string hs = Str(metadata["home"]?["short"], "ХОЗ"), as_ = Str(metadata["away"]?["short"], "ГОС");
        if (_soTitle != null) _soTitle.Text = round > 3 ? $"БУЛЛИТЫ · ДОП. РАУНД {round}" : $"БУЛЛИТЫ · РАУНД {Math.Max(1, round)} ИЗ 3";
        if (_soHomeRow != null) _soHomeRow.Text = $"{hs}  {ShootoutMarks(attempts, 0, 3)}";
        if (_soSeries != null) _soSeries.Text = $"{h} : {a}";
        if (_soAwayRow != null) _soAwayRow.Text = $"{ShootoutMarks(attempts, 1, 3)}  {as_}";
        // Auto-replay after every shootout shot (goal AND miss/save), then FastForwardShootoutPrep resets puck & next shooter!
        int cnt = attempts?.Count ?? 0;
        if (_soAttemptsSeen < 0) _soAttemptsSeen = cnt;
        else if (cnt > _soAttemptsSeen)
        {
            var last = attempts![cnt - 1];
            _soAttemptsSeen = cnt;
            if (last != null && !Ended && !paused && tv == null)
                ShowShootoutAttempt(last["side"]?.GetValue<int>() ?? 0, Str(last["shooter"]), last["goal"]?.GetValue<bool>() == true, last["round"]?.GetValue<int>() ?? Math.Max(1, round));
        }
    }
    private void UpdateState()
    {
        using var _prof = PerfMeter.Scope("табло"); 
        rink.SetFrame(state["frame"] as JsonObject,state["aim"] as JsonObject);if(view3d)PushFrame3D();
        string kind=match?Str(state["kind"]):"reg";bool shootout=kind=="so";
        int period=state["period"]?.GetValue<int>()??1;
        string dim=view3d?"3D":"2D";
        if(period!=_lastPeriodNum||kind!=_lastKind||dim!=_lastDim)
        {
            _lastPeriodNum=period;_lastKind=kind;_lastDim=dim;
            SetText(title,ref _lastTitle,shootout?$"БУЛЛИТЫ · {dim}":kind is "ot3" or "ot5"?$"ОВЕРТАЙМ · {dim}":$"{period} ПЕРИОД · {dim}");
        }
        bool chooseShooters=match&&Break&&game.Shooters()["available"]?.GetValue<bool>()==true;
        benchButton.Disabled=Break||Ended||failed||shootout;reportActions.Visible=match&&(Break||Ended||(paused&&!failed));next.Visible=Break;shootersButton.Visible=chooseShooters;if(Break)next.Text=chooseShooters?"К буллитам →":period<3?"Следующий период →":"Далее →";pause.Disabled=Break||Ended||failed;
        simRestButton.Visible=match&&!Ended&&!failed&&(paused||Break);simRestButton.Disabled=simBusy;
        var sc=state["score"] as JsonArray;int home=sc?[0]?.GetValue<int>()??0,away=sc?[1]?.GetValue<int>()??0;
        if(shownScore!=null&&!shootout&&(home>shownScore.Value.H||away>shownScore.Value.A))
        {int side=home>shownScore.Value.H?0:1;string team=Str(metadata[side==0?"home":"away"]?["name"],side==0?"Хозяева":"Гости");
         rink.Flash("ГОЛ!",$"{team} · {home}:{away}",rink.KitFor(side).Jersey.Luminance>.85f?rink.KitFor(side).Trim:rink.KitFor(side).Jersey);rink3d.Goal(side);ShowGoal(side);}
        else if(Break&&!wasBreak)rink.Flash(kind=="ot3"||kind=="ot5"?"КОНЕЦ ОВЕРТАЙМА":$"КОНЕЦ {period} ПЕРИОДА",$"{home}:{away}",Ice,1.8);
        shownScore=(home,away);wasBreak=Break;if((Break||Ended||failed)&&tv!=null)EndShow();
        replayButton.Disabled=failed||(Ended&&match)||Break||shootout||home+away==0;
        int remaining=(int)Math.Ceiling(Math.Max(0,(state["length"]?.GetValue<double>()??1200)-(state["clock"]?.GetValue<double>()??0)));
        if(home!=_lastHome||away!=_lastAway||remaining!=_lastRemain||Break!=_lastBreak||shootout)
        {
            var so=shootout?state["shootout"]?["so"] as JsonArray:null;
            var soLive=shootout?(state["shootout"]?["live"]??state["shootout"]?["next"]):null;
            int soRound=soLive?["round"]?.GetValue<int>()??1;
            string pStr=shootout?(soRound>3?$"ДОП. Р{soRound}":$"БУЛЛИТЫ Р{soRound}/3"):kind is "ot3" or "ot5"?"ОТ":Break?"ПЕРЕРЫВ":$"{period} ПЕРИОД";
            string soKey=shootout?$"Б {so?[0]??0}:{so?[1]??0}":"";
            string cStr=shootout?soKey:$"{remaining/60:00}:{remaining%60:00}";
            if(home!=_lastHome||away!=_lastAway){_lastHome=home;_lastAway=away;SetText(score,ref _lastScore,$"{home}:{away}");}
            SetText(periodLabel,ref _lastPeriod,pStr);
            SetText(clockLabel,ref _lastClock,cStr);
            _lastRemain=remaining;_lastBreak=Break;
            string bKey=shootout?$"so|{home}|{away}|{soKey}|{soRound}":$"{home}|{away}|{pStr}|{cStr}";
            if(bKey!=_lastBoardKey){_lastBoardKey=bKey;rink3d.SetScoreboard(home,away,shootout?$"{soKey} · {(soRound>3?$"ДОП.{soRound}":$"Р{soRound}/3")}":$"{pStr} · {cStr}");}
            UpdateShootoutBar(shootout,state["attempts"] as JsonArray,so,soRound);
        }
        var hud=state["hud"];string id=Str(hud?["ctl"]),context=Str(hud?["context"]),cue=Str(hud?["foCue"]),move=Str(hud?["move"]);
        {
            var bench=state["bench"];int me=metadata["userSide"]?.GetValue<int>()??0;
            var lbls=hud?["labels"];string shL=Str(lbls?["shoot"]),paL=Str(lbls?["pass"]),dkL=Str(lbls?["deke"]);
            bool fo=hud?["faceoff"]?.GetValue<bool>()==true,bOk=!shootout&&bench is JsonObject,pulled=bench?["pulled"]?.GetValue<bool>()==true,toOk=bench?["timeouts"]?[me]?.GetValue<bool>()==true&&bench?["timeout"]==null;
            if(context!=_lastCtx||shL!=_lastShL||paL!=_lastPaL||dkL!=_lastDkL||fo!=_lastFo||bOk!=_lastBenchOk||pulled!=_lastPulled||toOk!=_lastToOk)
            {
                _lastCtx=context;_lastShL=shL;_lastPaL=paL;_lastDkL=dkL;_lastFo=fo;_lastBenchOk=bOk;_lastPulled=pulled;_lastToOk=toOk;
                controls.Situation(context.Length>0?context:null,shL,paL,dkL,fo,bOk,pulled,toOk);
            }
        }
        var men=state["men"] as JsonArray;double power=hud?["power"]?.GetValue<double>()??0;
        {
            int userSide=metadata["userSide"]?.GetValue<int>()??0;
            if(id!=_lastPlayerId)
            {
                _lastPlayerId=id;
                string number=id.Length>0&&metadata["players"]?[id]?["number"] is JsonValue nv?"#"+nv.ToJsonString().Trim('"')+" ":"";
                _lastPlayerLabel=id.Length>0?number+Player(id):"";
            }
            int m0=men?[0]?.GetValue<int>()??-1,m1=men?[1]?.GetValue<int>()??-1;
            if(m0!=_lastMen0||m1!=_lastMen1){_lastMen0=m0;_lastMen1=m1;_lastMen=men!=null?$"{m0}×{m1}":"";}
            double energy=hud?["energy"] is JsonValue ev&&ev.TryGetValue<double>(out double en)?en:-1;
            rink.SetHud(id.Length>0&&!shootout&&!Ended?_lastPlayerLabel:"",userSide,energy,power,!shootout&&!Ended?_lastMen:"");
        }
        // In clean full-screen play the bar labels below are hidden — skip string formatting and relayout unless visible.
        if(!cleanOn||paused||Break||Ended||failed||simBusy)
        {
            string action=cue=="now"?"Вбрасывание — сейчас!":cue=="ready"?"Вбрасывание — ждите шайбу":context=="carry"?"С шайбой":context=="defend"?"Оборона":context=="support"?"Поддержка":"Остановка";
            if(shootout&&!Ended){var live=state["shootout"]?["live"]??state["shootout"]?["next"];string shooter=Str(live?["shooter"]);int turn=live?["side"]?.GetValue<int>()??-1;int user=metadata["userSide"]?.GetValue<int>()??0;
                action=shooter.Length>0?$"Раунд {live?["round"]} · {(turn==user?"ваш бросок":"соперник")} {(turn==0?"→":"←")} · {Player(shooter)}":"Подготовка буллита";}
            string nextStatus=Ended?(career?(careerSaving?"Матч завершён · сохранение в карьеру…":"Матч завершён · "+(careerMessage.Length>0?careerMessage:"результат передан в карьеру")):match?"Матч завершён · результат не сохраняется":"Период завершён · результат не сохраняется"):Break?"Перерыв · счёт и удаления перенесены":paused?"Пауза":$"{action}{(id.Length>0&&!shootout?" · "+Player(id):"")}";
            if(!paused&&!Break&&!Ended&&state["bench"]?["timeout"] is JsonObject to)
                nextStatus=$"Тайм-аут {(to["side"]?.GetValue<int>()==metadata["userSide"]?.GetValue<int>()?"вашей команды":"соперника")} · {Math.Ceiling(to["left"]?.GetValue<double>()??0):0} с";
            else if(!Break&&!Ended&&!shootout&&GoalieStatus() is string goalie&&goalie.Length>0)nextStatus=paused?"Пауза · "+goalie:goalie;
            SetText(status,ref _lastStatus,nextStatus);
            string caption=Str(state["frame"]?["caption"]),penalties=PenaltySummary(state["boxed"]);
            SetText(detail,ref _lastDetail,move.Length>0?$"Действие: {move}":caption.Length>0?caption:!shootout&&!Break&&penalties.Length>0?penalties:HintNow);
            var shots=state["shots"] as JsonArray;
            if(shootout){var attempts=state["attempts"] as JsonArray;
                string Marks(int side)=>attempts==null?"":string.Join(" ",attempts.Where(x=>x?["side"]?.GetValue<int>()==side).Select(x=>x?["goal"]?.GetValue<bool>()==true?"●":"○"));
                SetText(totals,ref _lastTotals,$"Буллиты Х {Marks(0)}  ·  Г {Marks(1)}"+(power>.01?$" · замах {Math.Round(power*100):0}%":""));
            } else SetText(totals,ref _lastTotals,$"Броски {shots?[0]}:{shots?[1]} · на льду {_lastMen}"+(power>.01?$" · замах {Math.Round(power*100):0}%":""));
        }
        if(Break){ClearInput();next.GrabFocus();}
        OnlineDecorate();
        ApplyClean();
        if(Ended){pause.Disabled=true;touchToggle.Disabled=true;touch.Visible=false;ClearInput();
            bool outroOn=match&&!resultOpened&&MaybeStartOutro(); // (the scene after the siren first: its spec read before the career save)
            if(career&&!careerRequested){careerRequested=true;careerSaving=true;status.Text="Матч завершён · сохранение в карьеру…";CareerFinished?.Invoke();}
            if(match&&!resultOpened&&!outroOn){resultOpened=true;OpenReport();}}
    }
    public override void _Input(InputEvent e)
    {
        if(IntroInput(e)||OutroInput(e)||ShowInput(e))return;
        if(report!=null){
            if((e is InputEventKey close&&!close.Echo&&close.Pressed&&(close.Keycode==Key.Escape||close.PhysicalKeycode==Key.Escape))||(e is InputEventJoypadButton joy&&joy.Pressed&&joy.ButtonIndex==JoyButton.B)){if(!report.CloseReplay())CloseReport();GetViewport().SetInputAsHandled();}
            else if(e is InputEventKey reportKey&&!reportKey.Echo&&reportKey.Pressed){Key reportK=reportKey.PhysicalKeycode!=Key.None?reportKey.PhysicalKeycode:reportKey.Keycode;if(report.PlaybackKey(reportK))GetViewport().SetInputAsHandled();}
            else if(e is InputEventJoypadButton reportPad&&reportPad.Pressed&&report.PlaybackButton(reportPad.ButtonIndex))GetViewport().SetInputAsHandled();
            return;
        }
        if(liveGoalReplay!=null){
            if((e is InputEventKey close&&!close.Echo&&close.Pressed&&(close.Keycode is Key.Escape or Key.R||close.PhysicalKeycode is Key.Escape or Key.R))||
               (e is InputEventJoypadButton joy&&joy.Pressed&&joy.ButtonIndex is JoyButton.B or JoyButton.Start)){CloseLiveGoalReplay();GetViewport().SetInputAsHandled();}
            else if(e is InputEventKey playbackKey&&!playbackKey.Echo&&playbackKey.Pressed){
                Key k=playbackKey.PhysicalKeycode!=Key.None?playbackKey.PhysicalKeycode:playbackKey.Keycode;
                if(liveGoalReplay.PlaybackKey(k))GetViewport().SetInputAsHandled();
            }
            else if(e is InputEventJoypadButton playbackButton&&playbackButton.Pressed&&liveGoalReplay.PlaybackButton(playbackButton.ButtonIndex))GetViewport().SetInputAsHandled();
            return;
        }
        if(help.Visible){HandleHelpGamepad(e);return;}
        if(shootersDialog.Visible){HandleShootersGamepad(e);return;}
        if(exit.Visible){if(HandleDialogGamepad(exit,e))GetViewport()?.SetInputAsHandled();return;}
        if(benchDialog.Visible){if(HandleDialogGamepad(benchDialog,e))GetViewport()?.SetInputAsHandled();return;}
        if(e is InputEventKey key&&!key.Echo)
        {
            Key k=key.PhysicalKeycode!=Key.None?key.PhysicalKeycode:key.Keycode;
            if(k==Key.F1&&key.Pressed){OpenHelp();GetViewport().SetInputAsHandled();return;}
            // Mark handled before RequestExit: an ended/failed screen closes synchronously and leaves the tree.
            if(k==Key.Escape&&key.Pressed&&(Ended||failed||(match&&Break))){GetViewport()?.SetInputAsHandled();RequestExit();return;}
            if((k==Key.Escape||KeyBindings.Is("pause",k))&&key.Pressed){TogglePause();GetViewport().SetInputAsHandled();return;}
            if(match&&paused&&k==Key.T&&key.Pressed){OpenReport();GetViewport().SetInputAsHandled();return;}
            if(match&&(Break||Ended)){if(KeyBindings.Is("replay",k)&&key.Pressed){OpenReport();GetViewport().SetInputAsHandled();}return;}
            if(KeyBindings.Is("replay",k)&&key.Pressed){OpenLiveGoalReplay();GetViewport().SetInputAsHandled();return;}
            // the bench's calls during play, without a pause (PlayMatch command)
            if(KeyBindings.CommandOf(k) is string command){if(key.Pressed)LiveCommand(command);GetViewport().SetInputAsHandled();return;}
            if(controls.KeyInput(k,key.Pressed,Live)){GetViewport().SetInputAsHandled();return;}
        }
        if(e is InputEventJoypadMotion trigger&&controls.TriggerEdge(trigger) is InputEventJoypadButton edge)e=edge;
        if(e is InputEventJoypadButton button)
        {
            bool mine=controls.FromDevice(button.Device);
            if(button.ButtonIndex==JoyButton.B&&button.Pressed&&(Ended||failed||(match&&Break))){GetViewport()?.SetInputAsHandled();RequestExit();return;}
            // ui_accept has no gamepad button in Godot 4.4.1: A presses the focused report/next/shooters action.
            if(button.ButtonIndex==JoyButton.A&&button.Pressed&&reportActions.Visible&&(paused||Break||Ended)&&GetViewport()?.GuiGetFocusOwner() is Godot.Button focused&&!focused.Disabled&&focused.IsVisibleInTree()&&reportActions.IsAncestorOf(focused))
            {GetViewport().SetInputAsHandled();focused.EmitSignal(Godot.Button.SignalName.Pressed);return;}
            if(match&&(Break||Ended))return;
            if(button.ButtonIndex==JoyButton.Start&&button.Pressed&&mine){TogglePause();GetViewport().SetInputAsHandled();return;}
            // the NHL scheme's d-pad and Back: line changes, tactics and the goalie, made during play
            var commands=PadBindings.CommandsOf(button.ButtonIndex).ToArray();
            if(commands.Length>0&&Live&&mine){if(button.Pressed)foreach(var c in commands)LiveCommand(c);GetViewport().SetInputAsHandled();if(PadBindings.ActionsOf(button.ButtonIndex).Any())controls.PadButton(button.ButtonIndex,button.Device,button.Pressed,Live);return;}
            if(controls.PadButton(button.ButtonIndex,button.Device,button.Pressed,Live))GetViewport().SetInputAsHandled();
            return;
        }
        if(e is InputEventMouseButton click){if(controls.MouseButtonInput(click,Live))GetViewport().SetInputAsHandled();return;}
        if(e is InputEventMouseMotion hover){controls.MouseMotion(hover);return;}
        if(!Live)return;
        if(e is InputEventJoypadMotion motion){if(controls.Stick(motion.Axis,motion.AxisValue,motion.Device))GetViewport().SetInputAsHandled();return;}
        if(e is InputEventScreenTouch screen&&touch.Visible)
        {
            if(screen.Pressed?controls.TouchPress(screen.Index,screen.Position):controls.Fingers.ContainsKey(screen.Index)){if(!screen.Pressed)controls.TouchRelease(screen.Index,screen.Position);GetViewport().SetInputAsHandled();}
        }
        else if(e is InputEventScreenDrag drag&&touch.Visible&&controls.Fingers.ContainsKey(drag.Index)){controls.TouchMove(drag.Index,drag.Position);GetViewport().SetInputAsHandled();}
    }
    private bool Live=>!paused&&!failed&&!Ended&&!Break&&!simBusy&&report==null&&liveGoalReplay==null;
    /// <summary>The mouse's point on the ice: the 3D camera's ray or the 2D rink as drawn (PlayMatch svgPick).</summary>
    private Vector2? PickRink(Vector2 global)
    {
        if(view3d)return rink3d.PickPercent(global);
        var local=rink.GetGlobalTransformWithCanvas().AffineInverse()*global;var r=RinkPainter.Fit(rink.Size,4);
        if(r.Size.X<8)return null;
        float x=(local.X-r.Position.X)/r.Size.X*100,y=(local.Y-r.Position.Y)/r.Size.Y*100;
        if(x<-2||x>102||y<-2||y>102)return null;
        return new Vector2(Math.Clamp(x,0,100),Math.Clamp(y,0,100));
    }
    /// <summary>A bench call during play, without a pause (PlayMatch command): keys, pad buttons and the touch row.</summary>
    private void LiveCommand(string command)
    {
        if(command=="pause"){TogglePause();return;}
        if(command=="replay"){OpenLiveGoalReplay();return;}
        if(!Live||state["bench"] is not JsonObject||(match&&Str(state["kind"])=="so"))return;
        try{var result=game.Command(command);state=game.Snapshot();rink.Toast(Online?OnlineCommandText(command):CommandToast(command,Str(result["result"])));UpdateState();}
        catch(Exception e){rink.Toast("Команда не выполнена: "+e.Message);}
    }
    private string CommandToast(string command,string r)=>command switch
    {
        "change"=>"Смена звена","changeF"=>"Смена звена нападения","changeD"=>"Смена пары защитников",
        "pull"=>r=="pull"?"Вратарь уходит — шестой полевой":"Вратарь возвращается в ворота",
        "forecheck"=>"Форчекинг: "+r,"breakout"=>"Выход из зоны: "+r,
        _=>r=="now"?"Тайм-аут":r=="next"?"Тайм-аут — при следующей остановке игры":r=="skip"?"Тайм-аут завершится":"Тайм-аут уже взят или заказан",
    };
    internal void PrepareForSmoke(){touch.SetSkillEnabled(true);SetTouchVisible(true);}
    /// <summary>Review captures: the 3D picture through a given camera (null = back to the settings).</summary>
    internal bool Camera3DForCapture(string? mode,double zoom)
    {
        if(mode==null){ApplyViewSettings(PreviewSettingsStore.Open());return true;}
        SetView3D(true);rink3d.CameraMode=mode;rink3d.Zoom=zoom;PushFrame3D();
        return view3d&&rink3d.Visible;
    }
    internal Rect2 Rink3DRectForCapture()=>rink3d.GetGlobalRect();
    /// <summary>Review capture of the clean match screen: on = back to play with the bars hidden; off = paused, bars back.</summary>
    internal bool CleanForCapture(bool on)
    {
        if(on){CleanScreen=true;if(paused)TogglePause();return cleanOn&&!paused;}
        if(!paused)TogglePause();CleanScreen=CleanByDefault;return paused&&!cleanOn&&!topBar.Visible&&!board.Visible&&!actionBar.Visible&&(pauseOverlay?.Visible==true);
    }
    internal bool CleanLayoutForCapture()
    {
        var viewport=GetViewport().GetVisibleRect().Size;var area=rinkArea.GetGlobalRect();
        if(!cleanOn||topBar.IsVisibleInTree()||board.IsVisibleInTree()||actionBar.IsVisibleInTree()||status.IsVisibleInTree()||reportActions.IsVisibleInTree())
            throw new Exception($"Clean screen still shows the HUD: clean={cleanOn}, top={topBar.IsVisibleInTree()}, board={board.IsVisibleInTree()}, actions={actionBar.IsVisibleInTree()}, report={reportActions.IsVisibleInTree()}");
        if(area.Position.X>1||area.Position.Y>1||area.End.X<viewport.X-1||area.End.Y<viewport.Y-1)throw new Exception($"Clean screen ice {area} does not fill {viewport}");
        if(!rink.ScorebugShown)throw new Exception("Clean screen scorebug missing");
        var bug=rink.LastScorebug;
        if(bug.Size.X<=0||bug.End.X>rink.Size.X-8)throw new Exception($"Scorebug {bug} outside the ice {rink.Size}");
        if(rink.Overlay3D&&rink.MinimapRect.Intersects(bug))throw new Exception($"Scorebug {bug} covers the minimap {rink.MinimapRect}");
        if(touch.Visible)
        {
            if(!touch.PauseShown)throw new Exception("Clean screen without the touch pause button");
            var pr=touch.PauseRect;var global=touch.GetGlobalTransformWithCanvas()*pr.GetCenter();
            if(touch.Region(global)!=ShootoutTouch.PauseRegion)throw new Exception($"Touch pause not reachable at {global}");
            if(!touch.PauseClear())throw new Exception("Touch pause button overlaps the call row");
            var bugGlobal=new Rect2(rink.GetGlobalTransformWithCanvas()*bug.Position,bug.Size);var pauseGlobal=new Rect2(touch.GetGlobalTransformWithCanvas()*pr.Position,pr.Size);
            if(bugGlobal.Intersects(pauseGlobal))throw new Exception($"Scorebug {bugGlobal} under the pause button {pauseGlobal}");
            touch.ValidateRegions();
        }
        return true;
    }
    internal bool LiveForCapture()
    {
        for(int i=0;i<1800&&!failed&&!Ended&&Str(state["hud"]?["ctl"]).Length==0;i++)_Process(1.0/60+.00000001);
        if(failed||Ended||Str(state["hud"]?["ctl"]).Length==0)return false;
        TogglePause();return paused;
    }
    internal bool BenchForCapture()
    {
        OpenBench();return paused&&benchDialog.Visible&&benchStatus.Text.Length>0;
    }
    internal bool BenchLayoutForCapture()
    {
        if(!benchDialog.Visible)throw new Exception("Bench dialog closed before capture");
        foreach(string command in new[]{"change","changeF","changeD","timeout","pull","forecheck","breakout"})
        {
            if(benchDialog.FindChild("Bench_"+command,true,false) is not Button button)throw new Exception("Missing bench button "+command);
            if(!button.IsVisibleInTree()||button.Size.X<=0||button.Size.Y<=0)throw new Exception($"Bench button {command}: visible={button.IsVisibleInTree()}, size={button.Size}, parent={button.GetParent()?.Name}, dialog={benchDialog.Size}");
            var font=button.GetThemeFont("font");int fontSize=button.GetThemeFontSize("font_size");
            if(font!=null&&font.GetStringSize(button.Text,fontSize:fontSize).X>button.Size.X-8)throw new Exception($"Bench button {command} text clipped: {button.Text}/{button.Size}");
        }
        foreach(var label in new[]{benchStatus,benchEnergy,benchClock,benchMessage})
        {
            var font=label.GetThemeFont("font");int fontSize=label.GetThemeFontSize("font_size");
            if(font!=null&&font.GetStringSize(label.Text,fontSize:fontSize).X>label.Size.X+1)throw new Exception($"Bench label {label.Name} is clipped: {label.Text}/{label.Size}");
        }
        var viewport=GetViewport().GetVisibleRect().Size;
        if(benchDialog.Size.X>viewport.X||benchDialog.Size.Y>viewport.Y)throw new Exception($"Bench dialog size {benchDialog.Size} exceeds viewport {viewport}");
        return true;
    }
    internal bool TacticsForCapture(bool restore=false)
    {
        if(!paused||!benchDialog.Visible)return false;double before=state["tau"]!.GetValue<double>();
        int times=restore?2:1;
        for(int i=0;i<times;i++){benchForecheck.EmitSignal(Godot.Button.SignalName.Pressed);benchBreakout.EmitSignal(Godot.Button.SignalName.Pressed);}
        int value=restore?0:1;
        return state["tau"]!.GetValue<double>()==before&&state["bench"]?["forecheck"]?.GetValue<int>()==value&&state["bench"]?["breakout"]?.GetValue<int>()==value;
    }
    internal bool HelpForCapture()
    {
        benchDialog.Hide();OpenHelp();return paused&&help.Visible;
    }
    internal bool HelpLayoutForCapture()
    {
        var viewport=GetViewport().GetVisibleRect().Size;var bar=helpText.GetVScrollBar();
        if(!help.Visible||help.Size.X>viewport.X||help.Size.Y>viewport.Y||helpText.Size.X<=0||helpText.Size.Y<=0||helpText.GetContentHeight()<=0||(viewport.Y<=400&&bar.MaxValue<=bar.Page))
            throw new Exception($"Help layout: visible={help.Visible}, dialog={help.Size}, viewport={viewport}, text={helpText.Size}, content={helpText.GetContentHeight()}, scroll={bar.Value}/{bar.MaxValue}/{bar.Page}");
        return true;
    }
    internal bool GoalieForCapture()
    {
        help.Hide();OpenBench();if(!benchDialog.Visible)return false;
        benchPull.EmitSignal(Godot.Button.SignalName.Pressed);benchDialog.Hide();TogglePause();
        for(int i=0;i<4000&&!Ended&&!failed&&GoalieStatus()!="Без вратаря";i++)_Process(1.0/60+.00000001);
        if(GoalieStatus()!="Без вратаря")return false;TogglePause();return paused&&status.Text.Contains("Без вратаря");
    }
    internal bool HelpScrollForCapture()
    {
        var bar=helpText.GetVScrollBar();if(bar.MaxValue<=bar.Page)return true;bar.Value=0;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadDown,Pressed=true});
        if(bar.Value<=0)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadUp,Pressed=true});
        if(bar.Value>0)return false;
        bar.Value=bar.MaxValue;return bar.Value>0;
    }
    internal bool FinishForSmoke()
    {
        if(paused&&!Ended)TogglePause();ClearInput();
        for(int i=0;i<40000&&!Ended&&!failed;i++)_Process(1.0/60+.00000001);
        if(failed||!Ended||!pause.Disabled||touch.Visible||!status.Text.Contains("Период завершён"))return false;
        var tally=state["score"] as JsonArray;int h=tally?[0]?.GetValue<int>()??-1,a=tally?[1]?.GetValue<int>()??-1;
        double clock=state["clock"]?.GetValue<double>()??-1,length=state["length"]?.GetValue<double>()??1200;
        string before=game.Snapshot().ToJsonString();_Process(.1);
        return h>=0&&a>=0&&clock>=length&&score.Text.Contains($"{h}:{a}")&&clockLabel.Text.Contains("00:00")&&game.Snapshot().ToJsonString()==before;
    }
    internal bool MatchForSmoke()
    {
        if(!match)return false;IntroSmoke();GD.Print("3D show: ",ShowSmokeRun());int breaks=0,steps=0;
        // A timeout can start synchronously at a faceoff; its event must survive snapshots and a skip.
        for(int i=0;i<1000&&!failed&&!Ended&&state["hud"]?["faceoff"]?.GetValue<bool>()!=true;i++)_Process(1.0/60+.00000001);
        if(failed||Ended||state["hud"]?["faceoff"]?.GetValue<bool>()!=true||reportActions.Visible)return false;
        string liveBefore=game.Snapshot().ToJsonString();OpenReport();if(report!=null)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Start,Pressed=true});
        if(!paused||!reportActions.Visible||!reportButton.HasFocus())return false;
        _Input(new InputEventKey{Keycode=Key.T,Pressed=true});
        if(report==null||report.FindChild("PlayedReportStats",true,false)==null||report.FindChild("PlayedReportCarry",true,false)!=null||report.FindChild("PlayedReportLiveBox",true,false) is not Label emptyBox||!emptyBox.Text.Contains("Нет игроков")||report.FindChild("PlayedReportPeriods",true,false) is not Label livePeriods||!livePeriods.Text.Contains("текущий отрезок"))return false;
        report.MapSmoke();report.LiveBoxSmoke();_Process(.1);if(game.Snapshot().ToJsonString()!=liveBefore)return false;
        _Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});if(report!=null||!paused||!reportButton.HasFocus())return false;
        reportButton.EmitSignal(Godot.Button.SignalName.Pressed);if(report==null)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(report!=null||!paused||game.Snapshot().ToJsonString()!=liveBefore||!reportButton.HasFocus())return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Start,Pressed=true});
        if(paused||reportActions.Visible)return false;
        double beforeTimeout=state["tau"]!.GetValue<double>();
        benchButton.EmitSignal(Godot.Button.SignalName.Pressed);if(!paused||!benchDialog.Visible)return false;
        benchForecheck.EmitSignal(Godot.Button.SignalName.Pressed);benchBreakout.EmitSignal(Godot.Button.SignalName.Pressed);
        if(state["bench"]?["forecheck"]?.GetValue<int>()!=1||state["bench"]?["breakout"]?.GetValue<int>()!=1)return false;
        benchTimeout.EmitSignal(Godot.Button.SignalName.Pressed);
        int user=metadata["userSide"]?.GetValue<int>()??0;
        if(state["bench"]?["timeouts"]?[user]?.GetValue<bool>()!=false||state["bench"]?["timeout"] is not JsonObject||!benchMessage.Text.Contains("Тайм-аут назначен"))return false;
        benchTimeout.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!benchMessage.Text.Contains("завершится")||state["tau"]!.GetValue<double>()!=beforeTimeout)return false;
        benchDialog.Hide();TogglePause();_Process(1.0/60+.00000001);
        if(state["bench"]?["timeout"]!=null||state["events"] is not JsonArray timeoutEvents||timeoutEvents.Count(e=>Str(e?["type"])=="timeout"&&e?["side"]?.GetValue<int>()==user)!=1)return false;
        while(!Ended&&!failed&&steps++<100000)
        {
            if(Break){
                breaks++;string before=game.Snapshot().ToJsonString();_Process(.1);
                if(game.Snapshot().ToJsonString()!=before||!next.Visible||!pause.Disabled||!reportButton.Visible||!benchButton.Disabled)return false;
                _Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});if(!exit.Visible||game.Snapshot().ToJsonString()!=before)return false;exit.Hide();
                _Input(new InputEventKey{Keycode=Key.R,Pressed=true});if(report==null)return false;CloseReport();
                if(!next.HasFocus())return false;reportButton.GrabFocus();
                _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
                if(report==null||game.Snapshot().ToJsonString()!=before||report.FindChild("PlayedReportStats",true,false)==null||report.FindChild("PlayedReportCarry",true,false)==null)return false;
                report.MapSmoke();if(game.Snapshot().ToJsonString()!=before)return false;
                if(report.FindChild("PlayedReportBack",true,false) is not Button reportBack)return false;reportBack.EmitSignal(Godot.Button.SignalName.Pressed);
                if(report!=null||game.Snapshot().ToJsonString()!=before)return false;
                int period=state["period"]!.GetValue<int>();var sc=state["score"]!.ToJsonString();next.EmitSignal(Godot.Button.SignalName.Pressed);
                if(failed||Break||state["score"]!.ToJsonString()!=sc||state["period"]!.GetValue<int>()!=period+1)return false;
                if(Str(state["kind"])!="so"&&(state["bench"]?["timeouts"]?[user]?.GetValue<bool>()!=false||state["bench"]?["forecheck"]?.GetValue<int>()!=1||state["bench"]?["breakout"]?.GetValue<int>()!=1))return false;
                if(Str(state["kind"])!="so"&&state["flip"]!.GetValue<bool>()!=(state["period"]!.GetValue<int>()%2==0))return false;
            } else _Process(1.0/60+.00000001);
        }
        var tally=state["score"] as JsonArray;
        if(!failed&&Ended){if(report==null||report.FindChild("PlayedReportGoals",true,false)==null||report.FindChild("PlayedReportPeriods",true,false)==null)return false;
            var before=game.Snapshot().ToJsonString();report.MapSmoke();if(game.Snapshot().ToJsonString()!=before)return false;
            if(report.FindChild("PlayedReportBack",true,false) is not Button reportBack)return false;reportBack.EmitSignal(Godot.Button.SignalName.Pressed);if(report!=null)return false;
            OutroSmoke();}
        return !failed&&Ended&&breaks>=2&&pause.Disabled&&!touch.Visible&&status.Text.Contains("Матч завершён")&&
            tally!=null&&tally[0]!.GetValue<int>()!=tally[1]!.GetValue<int>();
    }
    /// <summary>Career fixture: neutral input through every break to the final siren and the save request.</summary>
    internal bool CareerPlayForSmoke()
    {
        if(!career)return false;IntroSmoke();if(paused&&!Ended&&!Break)TogglePause();
        for(int i=0;i<200000&&!Ended&&!failed;i++){if(Break)NextBlock();else _Process(1.0/60+.00000001);}
        if(Ended&&!failed)OutroSmoke();
        var tally=state["score"] as JsonArray;
        return !failed&&Ended&&careerRequested&&tally!=null&&tally[0]!.GetValue<int>()!=tally[1]!.GetValue<int>();
    }
    // The fixture is a real neutral-input match seeded to reach the post-OT break.
    internal bool MatchShootersForCapture()
    {
        if(!match)return false;
        for(int i=0;i<100000&&!Ended&&!failed;i++){
            if(Break){if(shootersButton.Visible){OpenShooters();return shootersDialog.Visible;}NextBlock();}
            else _Process(1.0/60+.00000001);
        }
        return false;
    }
    internal bool ShootersLayoutForCapture()
    {
        var viewport=GetViewport().GetVisibleRect().Size;
        if(!shootersDialog.Visible||shootersDialog.Size.X>viewport.X||shootersDialog.Size.Y>viewport.Y||shooterSelection.Count!=3)
            throw new Exception($"Shooters layout: visible={shootersDialog.Visible}, dialog={shootersDialog.Size}, viewport={viewport}, selected={shooterSelection.Count}");
        foreach(var choice in shooterChoices)if(!choice.IsVisibleInTree()||choice.Size.X<=0||choice.Size.Y<=0)throw new Exception($"Shooter choice missing or clipped: {choice.Name} {choice.Size}");
        return true;
    }
    internal bool ShootersSmoke()
    {
        if(!shootersDialog.Visible||shooterCandidates.Count<4||shooterSelection.Count!=3)return false;
        string rinkBefore=game.Snapshot().ToJsonString(), initial=game.Shooters().ToJsonString();
        string oldFirst=shooterSelection[0],oldSecond=shooterSelection[1];
        shooterChoices[0].EmitSignal(OptionButton.SignalName.ItemSelected,(long)shooterCandidates.IndexOf(oldSecond));
        if(shooterSelection[0]!=oldSecond||shooterSelection[1]!=oldFirst)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(shootersDialog.Visible||game.Shooters().ToJsonString()!=initial||game.Snapshot().ToJsonString()!=rinkBefore)return false;
        shootersButton.EmitSignal(Godot.Button.SignalName.Pressed);if(!shootersDialog.Visible)return false;
        shooterChoices[0].EmitSignal(OptionButton.SignalName.ItemSelected,3L);
        if(shooterSelection[0]!=shooterCandidates[3])return false;
        shooterChoices[1].GrabFocus();string secondBefore=shooterSelection[1];
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        if(!shootersDialog.Visible||shooterSelection[1]==secondBefore||shooterSelection.Distinct().Count()!=3||game.Shooters().ToJsonString()!=initial)return false;
        if(shootersDialog.FindChild("MatchShootersDefault",true,false) is not Button defaults)return false;
        defaults.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!shooterSelection.SequenceEqual(shooterCandidates.Take(3)))return false;
        shooterChoices[0].EmitSignal(OptionButton.SignalName.ItemSelected,3L);string selected=shooterSelection[0];
        shootersDialog.GetOkButton().GrabFocus();_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        if(shootersDialog.Visible||!next.HasFocus())return false;
        if(Str(game.Shooters()["selected"]?[0])!=selected||game.Snapshot().ToJsonString()!=rinkBefore)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        return !failed&&!Break&&Str(state["kind"])=="so"&&Str(state["shootout"]?["next"]?["shooter"])==selected&&!shootersButton.Visible;
    }
    internal bool MatchPenaltyForCapture()
    {
        if(!match)return false;
        for(int i=0;i<40000&&!Break&&!Ended&&!failed;i++){
            _Process(1.0/60+.00000001);
            if(detail.Text.StartsWith("Удаления · ",StringComparison.Ordinal)){TogglePause();return paused;}
        }
        return false;
    }
    internal bool MatchLiveBoxForCapture()
    {
        if(!match||!paused||Break||Ended||state["boxed"] is not JsonArray boxed)return false;
        string before=game.Snapshot().ToJsonString();OpenReport();
        if(report?.FindChild("PlayedReportLiveBox",true,false) is not Label box||report.FindChild("PlayedReportCarry",true,false)!=null||!box.Text.Contains("Взаимные"))return false;
        int count=0;
        for(int side=0;side<2;side++)if(boxed[side] is JsonArray entries)foreach(var entry in entries){
            count++;string name=Player(Str(entry?["id"]));int seconds=(int)Math.Ceiling(Math.Clamp(entry?["left"]?.GetValue<double>()??0,0,100000));
            if(!box.Text.Contains(name)||!box.Text.Contains($"{seconds/60:00}:{seconds%60:00}"))return false;
        }
        _Process(.1);return count>0&&game.Snapshot().ToJsonString()==before;
    }
    internal bool MatchLiveBoxScrollForCapture()=>report?.ScrollLiveBoxForCapture()==true;
    internal bool MatchLiveBoxLayoutForCapture()=>report?.LiveBoxLayoutForCapture()==true;
    internal bool MatchLiveBoxCloseForCapture()
    {
        if(report==null||!paused)return false;string before=game.Snapshot().ToJsonString();
        _Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        return report==null&&paused&&game.Snapshot().ToJsonString()==before;
    }
    internal bool MatchBreakForCapture()
    {
        if(!match)return false;if(paused)TogglePause();
        for(int i=0;i<40000&&!Break&&!Ended&&!failed;i++)_Process(1.0/60+.00000001);
        if(!Break||failed)return false;OpenReport();return report!=null;
    }
    internal bool MatchFinishForCapture()
    {
        if(!match||!Break)return false;CloseReport();
        for(int i=0;i<100000&&!Ended&&!failed;i++){
            if(Break)NextBlock();else _Process(1.0/60+.00000001);
        }
        return Ended&&!failed&&report!=null;
    }
    internal bool ReportLayoutForCapture()=>report?.LayoutForCapture()==true;
    internal bool ReportMapForCapture()=>report?.ShowMapForCapture()==true;
    internal bool ReportMapScrollForCapture()=>report?.ScrollMapForCapture()==true;
    internal bool ReportReplayForCapture()
    {
        if(report==null)return false;string before=game.Snapshot().ToJsonString();
        report.MissingReplaySmoke();
        if(!report.ReplaySmoke(true)||report.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)return false;
        _Input(new InputEventKey{Keycode=Key.Space,Pressed=true});if(replay.Playing)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});if(!replay.Playing)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.RightShoulder,Pressed=true});if(replay.Playing||Math.Abs(replay.Time-Math.Min(2,replay.Duration))>1e-9)return false;
        _Input(new InputEventKey{Keycode=Key.Left,Pressed=true});if(replay.Time!=0||game.Snapshot().ToJsonString()!=before)return false;
        _Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        if(report==null||report.FindChild("CareerGoalReplay",true,false)!=null||!report.ReplaySmoke(true))return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(report==null||report.FindChild("CareerGoalReplay",true,false)!=null||!report.ReplaySmoke(true))return false;
        return game.Snapshot().ToJsonString()==before;
    }
    internal bool ReportReplayScrollForCapture()=>report?.ScrollReplayForCapture()==true;
    internal bool ReportGoalScrollForCapture(int index)=>report?.ScrollGoalSummaryForCapture(index)==true;
    internal bool ReportGoalLayoutForCapture(int index)=>report?.GoalSummaryLayoutForCapture(index)==true;
    // Seeded real PlayRink goal, opened immediately while its tail is incomplete.
    internal bool LiveGoalForCapture()
    {
        if(replayButton.Disabled!=true)return false;
        for(int i=0;i<12000&&!failed&&!Ended&&!Break&&replayButton.Disabled;i++)_Process(1.0/60+.00000001);
        if(failed||Ended||Break||replayButton.Disabled)return false;
        var before=game.Snapshot().ToJsonString();var early=game.LastGoalReplay();
        if(early["goal"]?["available"]?.GetValue<bool>()!=true||early["goal"]?["shortEnd"]?.GetValue<bool>()!=true)return false;
        // Inputs held before opening must not leak into resumed play.
        _Input(new InputEventKey{Keycode=Key.D,Pressed=true});_Input(new InputEventKey{Keycode=Key.Space,Pressed=true});
        input.SetTouchDirection(1,0,true);input.SetGamepadAction(2,true);
        _Input(new InputEventKey{Keycode=Key.R,Pressed=true});
        if(liveGoalReplay==null||!paused||game.LiveGoalCount()["count"]?.GetValue<int>()!=1)return false;
        _Input(new InputEventKey{Keycode=Key.I,Pressed=true});_Input(new InputEventKey{Keycode=Key.O,Pressed=true});
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.DpadUp,Pressed=true});_Input(new InputEventJoypadButton{ButtonIndex=JoyButton.DpadDown,Pressed=true});
        if(liveGoalReplay.SelectedIndex!=0||game.Snapshot().ToJsonString()!=before)return false;
        liveGoalReplay.Smoke();liveGoalReplay.NavigationSmoke();
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.X,Pressed=true});
        if(GetViewport().GuiGetFocusOwner()?.Name!="ReplayPlay")return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.DpadDown,Pressed=true});
        if(GetViewport().GuiGetFocusOwner()?.Name!="ReplayRestart")return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.A,Pressed=true});
        if(!liveGoalReplay.PlaybackPlaying||liveGoalReplay.PlaybackTime!=0)return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.X,Pressed=true});
        _Input(new InputEventKey{Keycode=Key.Space,Pressed=true});if(liveGoalReplay.PlaybackPlaying)return false;
        if(game.Snapshot().ToJsonString()!=before)return false;
        double at=liveGoalReplay.PlaybackTime,expected=Math.Min(liveGoalReplay.PlaybackDuration,at+2);
        _Input(new InputEventKey{Keycode=Key.Space,Pressed=true});if(!liveGoalReplay.PlaybackPlaying)return false;
        _Input(new InputEventKey{Keycode=Key.Right,Pressed=true});
        if(liveGoalReplay.PlaybackPlaying||Math.Abs(liveGoalReplay.PlaybackTime-expected)>1e-9)return false;
        for(int i=0;i<40;i++)_Input(new InputEventJoypadButton{ButtonIndex=JoyButton.DpadLeft,Pressed=true});
        if(liveGoalReplay.PlaybackTime!=0||liveGoalReplay.PlaybackPlaying)return false;
        for(int i=0;i<40;i++)_Input(new InputEventJoypadButton{ButtonIndex=JoyButton.DpadRight,Pressed=true});
        if(liveGoalReplay.PlaybackTime!=liveGoalReplay.PlaybackDuration||liveGoalReplay.PlaybackPlaying)return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.A,Pressed=true});
        if(!liveGoalReplay.PlaybackPlaying||liveGoalReplay.PlaybackTime!=0)return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.A,Pressed=true});if(liveGoalReplay.PlaybackPlaying)return false;
        _Process(.1);
        using(var cleared=JsonDocument.Parse(input.NextPad()))if(cleared.RootElement.GetProperty("mx").GetDouble()!=0||cleared.RootElement.GetProperty("shoot").GetBoolean()||cleared.RootElement.GetProperty("deke").GetBoolean())return false;
        if(game.Snapshot().ToJsonString()!=before)return false;
        _Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});
        if(liveGoalReplay!=null||!paused||(match&&!reportButton.HasFocus())||game.Snapshot().ToJsonString()!=before)return false;
        _Input(new InputEventKey{Keycode=Key.R,Pressed=true});
        if(liveGoalReplay==null||!paused)return false;
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(liveGoalReplay!=null||!paused||(match&&!reportButton.HasFocus())||game.Snapshot().ToJsonString()!=before)return false;
        replayButton.EmitSignal(Godot.Button.SignalName.Pressed);
        return liveGoalReplay!=null&&paused&&game.Snapshot().ToJsonString()==before;
    }
    internal bool LiveGoalLayoutForCapture()=>liveGoalReplay?.LayoutForCapture()==true;
    internal bool ReplayControlsForCapture()
    {
        if(liveGoalReplay==null||!paused)return false;replayControlsCaptureSnapshot=game.Snapshot().ToJsonString();
        return liveGoalReplay.ControlModeForCapture()&&game.Snapshot().ToJsonString()==replayControlsCaptureSnapshot;
    }
    internal bool ReplayControlsLayoutForCapture()=>replayControlsCaptureSnapshot!=null&&game.Snapshot().ToJsonString()==replayControlsCaptureSnapshot&&liveGoalReplay?.ControlModeLayoutForCapture()==true;
    internal bool ReplayControlsCloseForCapture()
    {
        bool ok=replayControlsCaptureSnapshot!=null&&game.Snapshot().ToJsonString()==replayControlsCaptureSnapshot&&liveGoalReplay?.ControlModeCloseForCapture()==true;
        replayControlsCaptureSnapshot=null;return ok;
    }
    internal bool LiveGoalResumeSmoke()
    {
        if(liveGoalReplay==null||!paused)return false;
        double before=game.LastGoalReplay()["goal"]?["clip"]?["duration"]?.GetValue<double>()??0;
        CloseLiveGoalReplay();if(!paused)return false;
        TogglePause();for(int i=0;i<270&&!failed&&!Ended&&!Break;i++)_Process(1.0/60+.00000001);
        if(failed||Ended||Break)return false;
        var after=game.LastGoalReplay()["goal"];
        return after?["available"]?.GetValue<bool>()==true&&after["shortEnd"]?.GetValue<bool>()==false&&(after["clip"]?["duration"]?.GetValue<double>()??0)>before;
    }
    // A real seeded match scores in consecutive periods: test navigation end-to-end,
    // not only the synthetic unavailable/error choices in LiveGoalReplay.NavigationSmoke.
    internal bool MultiGoalHistorySmoke(bool leaveListOpen=false)
    {
        if(!match||paused||failed||Ended||Break)return false;
        for(int i=0;i<40000&&!failed&&!Ended;i++){
            if(Break){NextBlock();continue;}
            if(Str(state["kind"])=="so")return false;
            var score=state["score"] as JsonArray;
            if((score?[0]?.GetValue<int>()??0)+(score?[1]?.GetValue<int>()??0)>=2)break;
            _Process(1.0/60+.00000001);
        }
        if(failed||Ended||Break||game.LiveGoalCount()["count"]?.GetValue<int>()!=2)return false;
        var first=game.LiveGoalReplay(0)["goal"];var second=game.LiveGoalReplay(1)["goal"];
        if(first?["available"]?.GetValue<bool>()!=true||second?["available"]?.GetValue<bool>()!=true||first?["period"]?.GetValue<int>()!=1||second?["period"]?.GetValue<int>()!=2)return false;
        string before=game.Snapshot().ToJsonString();replayButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(liveGoalReplay==null||!paused||liveGoalReplay.SelectedIndex!=1||liveGoalReplay.FindChild("ReplayDescription",true,false) is not Label latest||!latest.Text.Contains("2 период")||!latest.Text.Contains(GoalClock(second?["clockRemaining"])))return false;
        if(liveGoalReplay.FindChild("LiveGoalReplayListToggle",true,false) is not Button listToggle)return false;
        listToggle.EmitSignal(Godot.Button.SignalName.Pressed);
        if(liveGoalReplay.FindChild("LiveGoalReplaySummary_0",true,false) is not Label summary||!summary.Text.Contains("1 период")||!summary.Text.Contains(GoalClock(first?["clockRemaining"]))||liveGoalReplay.FindChild("LiveGoalReplayChoose_0",true,false) is not Button choose)return false;
        choose.EmitSignal(Godot.Button.SignalName.Pressed);
        if(liveGoalReplay.SelectedIndex!=0||liveGoalReplay.FindChild("ReplayDescription",true,false) is not Label older||!older.Text.Contains("1 период")||!older.Text.Contains(GoalClock(first?["clockRemaining"])))return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.DpadDown,Pressed=true});
        if(liveGoalReplay.SelectedIndex!=1||liveGoalReplay.FindChild("ReplayDescription",true,false) is not Label newer||!newer.Text.Contains("2 период")||!newer.Text.Contains(GoalClock(second?["clockRemaining"])))return false;
        _Input(new InputEventJoypadButton{ButtonIndex=JoyButton.B,Pressed=true});
        if(liveGoalReplay!=null||!paused||game.Snapshot().ToJsonString()!=before)return false;
        OpenReport();
        if(report==null||report.FindChild("PlayedReportGoals",true,false) is not Label liveGoals||!liveGoals.Text.Contains("1 период")||!liveGoals.Text.Contains("2 период")||report.FindChild("PlayedGoalReplay_0",true,false)!=null)return false;
        report.MapSmoke();CloseReport();if(!paused||game.Snapshot().ToJsonString()!=before)return false;
        if(!leaveListOpen)return true;
        replayButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(liveGoalReplay==null||!paused)return false;
        _Input(new InputEventKey{Keycode=Key.G,Pressed=true});
        if(!liveGoalReplay.GoalListOpen||game.Snapshot().ToJsonString()!=before)return false;
        liveGoalCaptureSnapshot=before;return true;
    }
    internal bool LiveGoalListScrollForCapture(int index)=>liveGoalCaptureSnapshot!=null&&game.Snapshot().ToJsonString()==liveGoalCaptureSnapshot&&liveGoalReplay?.ScrollListForCapture(index)==true;
    internal bool LiveGoalListLayoutForCapture(int index)=>liveGoalCaptureSnapshot!=null&&game.Snapshot().ToJsonString()==liveGoalCaptureSnapshot&&liveGoalReplay?.ListLayoutForCapture(index)==true;
    internal bool FinishedPeriodGoalSmoke()
    {
        if(match||failed||paused||Ended)return false;
        for(int i=0;i<40000&&!Ended&&!failed;i++)_Process(1.0/60+.00000001);
        if(failed||!Ended||replayButton.Disabled)return false;
        string before=game.Snapshot().ToJsonString();replayButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(liveGoalReplay==null||game.Snapshot().ToJsonString()!=before)return false;
        _Process(.1);_Input(new InputEventKey{Keycode=Key.R,Pressed=true});
        return liveGoalReplay==null&&Ended&&game.Snapshot().ToJsonString()==before;
    }
    internal bool LayoutForCapture()
    {
        var bounds=GetViewport().GetVisibleRect();
        foreach(Control c in new Control[]{score,clockLabel,homeName,awayName,status,detail,totals,rink,touch,pause,touchToggle,benchButton,replayButton,viewButton})
        {if(!c.IsVisibleInTree())continue;var r=c.GetGlobalRect();if(r.Size.X<=0||r.Size.Y<=0||r.Position.X<bounds.Position.X-1||r.Position.Y<bounds.Position.Y-1||r.End.X>bounds.End.X+1||r.End.Y>bounds.End.Y+1)throw new Exception($"Period control {c.Name} exceeds viewport: {r}/{bounds}");}
        if(touch.Visible)touch.ValidateRegions();
        var font=score.GetThemeFont("font");int fontSize=score.GetThemeFontSize("font_size");
        if(font!=null&&font.GetStringSize(score.Text,fontSize:fontSize).X>score.Size.X+1)throw new Exception("Period score text is clipped");
        foreach(var l in new[]{clockLabel,periodLabel}){var f=l.GetThemeFont("font");if(f!=null&&f.GetStringSize(l.Text,fontSize:l.GetThemeFontSize("font_size")).X>l.Size.X+1)throw new Exception($"Scoreboard {l.Name} is clipped: {l.Text}/{l.Size}");}
        return true;
    }
    /// <summary>Smoke: touch (a tap held for TAP_MS, the swiped deke, the extras by the situation, the calls), the mouse
    /// (a click shoots, a drag is the skill stick, the right button passes, the cursor aims) and the pad's triggers.</summary>
    private void ControlsSmoke()
    {
        JsonElement Pad(JsonDocument d)=>d.RootElement;
        bool On(string json,string key){using var d=JsonDocument.Parse(json);return Pad(d).TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;}
        ClearInput();
        controls.Situation("carry",null,null,null,false,true,false,true);
        int passRegion=ShootoutTouch.ButtonBase+InteractiveInput.Pass;var at=touch.CenterOf(passRegion);
        if(touch.Region(at)!=passRegion)throw new Exception($"Period touch pass region missing: got {touch.Region(at)} at {touch.LocalPoint(at)} ({at}), size {touch.Size}, pos {touch.GlobalPosition}, visible {touch.IsVisibleInTree()}, regions {string.Join(",",touch.Regions())}, view3d {view3d}");
        _Input(new InputEventScreenTouch{Index=1,Position=at,Pressed=true});_Input(new InputEventScreenTouch{Index=1,Position=at,Pressed=false});
        if(!On(input.NextPad(),"pass"))throw new Exception("Period touch pass lost");
        if(!On(input.NextPad(),"pass"))throw new Exception("Period touch tap not held for TAP_MS");
        controls.Tick(.2);if(On(input.NextPad(),"pass"))throw new Exception("Period touch pass stuck");
        // the deke swiped up: a spin-o-rama with the press
        var deke=touch.CenterOf(ShootoutTouch.ButtonBase+InteractiveInput.Deke);
        _Input(new InputEventScreenTouch{Index=2,Position=deke,Pressed=true});
        _Input(new InputEventScreenDrag{Index=2,Position=deke+new Vector2(0,-30)});
        using(var d=JsonDocument.Parse(input.NextPad()))if(!Pad(d).GetProperty("deke").GetBoolean()||!Pad(d).TryGetProperty("dekeKind",out var kind)||kind.GetString()!="spin")throw new Exception("Swiped deke lost");
        _Input(new InputEventScreenTouch{Index=2,Position=deke,Pressed=false});controls.Tick(.2);
        if(On(input.NextPad(),"deke"))throw new Exception("Swiped deke stuck");
        // the extras follow the situation: «Подбить» (lift) on defence, «Драка» at a stoppage
        controls.Situation("defend",null,null,null,false,true,false,true);
        var lift=touch.CenterOf(ShootoutTouch.ButtonBase+InteractiveInput.Lift);
        _Input(new InputEventScreenTouch{Index=3,Position=lift,Pressed=true});
        if(!On(input.NextPad(),"lift"))throw new Exception("Touch extra button lost");
        controls.Situation("stop",null,null,null,false,true,false,true);
        if(touch.Regions().Contains(ShootoutTouch.ButtonBase+InteractiveInput.Lift)||!touch.Regions().Contains(ShootoutTouch.ButtonBase+InteractiveInput.Fight))throw new Exception("Touch extras do not follow the situation");
        input.NextPad();if(On(input.NextPad(),"lift"))throw new Exception("Vanished touch button not let go");
        _Input(new InputEventScreenTouch{Index=3,Position=lift,Pressed=false});
        controls.Situation("carry",null,null,null,true,true,false,true);
        if(!touch.Regions().Contains(ShootoutTouch.ButtonBase+InteractiveInput.Faceoff)||touch.CallsShown!=touch.Regions().Contains(ShootoutTouch.CallBase))throw new Exception("Faceoff or call buttons missing");
        touch.ValidateRegions();ClearInput();
        // the mouse: a click over the ice shoots and aims, a right press passes, a drag is the skill stick
        var ice=rink.GetGlobalRect().GetCenter();
        _Input(new InputEventMouseMotion{Position=ice});
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice,Pressed=true});_Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice,Pressed=false});
        using(var d=JsonDocument.Parse(input.NextPad())){if(!Pad(d).GetProperty("shoot").GetBoolean())throw new Exception("Mouse click shot lost");if(!Pad(d).TryGetProperty("aimPct",out var aim)||aim.GetProperty("x").GetDouble() is < 0 or > 100)throw new Exception("Mouse aim missing");}
        controls.Tick(.1);input.NextPad();if(On(input.NextPad(),"shoot"))throw new Exception("Mouse click shot stuck");
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Position=ice,Pressed=true});if(!On(input.NextPad(),"pass"))throw new Exception("Mouse pass lost");
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Right,Position=ice,Pressed=false});
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice,Pressed=true});_Input(new InputEventMouseMotion{Position=ice+new Vector2(0,60)});
        using(var d=JsonDocument.Parse(input.NextPad()))if(Pad(d).GetProperty("sy").GetDouble()<=.3)throw new Exception("Mouse drag skill stick lost");
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice+new Vector2(0,60),Pressed=false});
        _Input(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Position=ice,Pressed=true,Device=PlayControls.DeviceIdEmulation});if(On(input.NextPad(),"shoot"))throw new Exception("Emulated touch mouse shot");
        for(int i=0;i<8;i++)controls.Tick(.5);using(var d=JsonDocument.Parse(input.NextPad()))if(d.RootElement.TryGetProperty("aimPct",out _))throw new Exception("Mouse aim did not time out");
        // the pad: RT (a trigger) passes, RB pokes and takes the draw, the NHL flag is set
        _Input(new InputEventJoypadMotion{Device=0,Axis=JoyAxis.TriggerRight,AxisValue=1});
        using(var d=JsonDocument.Parse(input.NextPad()))if(!Pad(d).GetProperty("pass").GetBoolean()||!On(d.RootElement.GetRawText(),"nhl"))throw new Exception("Pad trigger pass lost");
        _Input(new InputEventJoypadMotion{Device=0,Axis=JoyAxis.TriggerRight,AxisValue=0});if(On(input.NextPad(),"pass"))throw new Exception("Pad trigger pass stuck");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.RightShoulder,Pressed=true});
        using(var d=JsonDocument.Parse(input.NextPad()))if(!On(d.RootElement.GetRawText(),"poke")||!Pad(d).GetProperty("faceoff").GetBoolean())throw new Exception("Pad RB poke/faceoff lost");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.RightShoulder,Pressed=false});
        ClearInput();
    }
    internal void Smoke()
    {
        View3DSmoke();
        if(GoalClock(null)!="время неизвестно"||GoalClock(JsonValue.Create(0.0))!="00:00 до конца по табло"||GoalClock(JsonValue.Create(.01))!="00:01 до конца по табло"||GoalClock(JsonValue.Create(60.0))!="01:00 до конца по табло"||GoalClock(JsonValue.Create(60.01))!="01:01 до конца по табло"||GoalClock(JsonValue.Create(1200.0))!="20:00 до конца по табло")throw new Exception("Goal clock formatting incorrect");
        var boxes=JsonNode.Parse("[[{\"id\":\"p1\",\"left\":61.2},{\"id\":\"p2\",\"left\":90}],[{\"id\":\"p3\",\"left\":5}]]");
        if(PenaltySummary(boxes)!="Удаления · Х 01:02 +1 · Г 00:05 · игровое время"||PenaltySummary(JsonNode.Parse("[[],[]]"))!="")throw new Exception("Penalty clock HUD incorrect");
        double initial=state["tau"]!.GetValue<double>();
        pause.EmitSignal(Godot.Button.SignalName.Pressed);_Process(.1);
        if(state["tau"]!.GetValue<double>()!=initial)throw new Exception("Period pause advanced");pause.EmitSignal(Godot.Button.SignalName.Pressed);
        _Input(new InputEventKey{Keycode=Key.K,Pressed=true});_Input(new InputEventKey{Keycode=Key.K,Pressed=false});
        using(var p=JsonDocument.Parse(input.NextPad()))if(!p.RootElement.GetProperty("pass").GetBoolean())throw new Exception("Period pass press lost");
        using(var p=JsonDocument.Parse(input.NextPad()))if(p.RootElement.GetProperty("pass").GetBoolean())throw new Exception("Period pass release lost");ClearInput();
        ControlsSmoke();
        _Input(new InputEventKey{Keycode=Key.D,Pressed=true});
        bool controlled=false,moved=false;string id="";double? start=null;
        for(int i=0;i<1200&&!Ended&&!failed;i++)
        {
            _Process(1.0/60+.00000001);string current=Str(state["hud"]?["ctl"]);if(current.Length==0)continue;controlled=true;
            if(id.Length==0)id=current;
            var sk=(state["frame"]?["skaters"] as JsonArray)?.FirstOrDefault(s=>Str(s?["id"])==id);
            if(sk?["pos"]?["x"] is JsonValue value&&value.TryGetValue<double>(out double x)){start??=x;if(Math.Abs(x-start.Value)>1)moved=true;}
            if(moved)break;
        }
        _Input(new InputEventKey{Keycode=Key.D,Pressed=false});
        if(failed||!controlled||!moved)throw new Exception("Period control or movement failed");
        initial=state["tau"]!.GetValue<double>();
        benchButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!benchDialog.Visible||!paused||!benchEnergy.Text.Contains("Энергия полевых:"))throw new Exception("Bench did not pause or show on-ice energy");
        foreach(string command in new[]{"change","changeF","changeD"}){
            if(benchDialog.FindChild("Bench_"+command,true,false) is not Button button)throw new Exception("Bench button missing");
            button.EmitSignal(Godot.Button.SignalName.Pressed);
            if(!benchMessage.Text.Contains("Смена запрошена"))throw new Exception("Bench change rejected");
        }
        foreach(var (button,key,values) in new[]{(benchForecheck,"forecheck",new[]{1,-1,0}),(benchBreakout,"breakout",new[]{1,2,0})}){
            foreach(int value in values){button.EmitSignal(Godot.Button.SignalName.Pressed);if(state["bench"]?[key]?.GetValue<int>()!=value)throw new Exception("Tactical cycle failed: "+key);}
        }
        benchPull.EmitSignal(Godot.Button.SignalName.Pressed);
        if(state["bench"]?["pulled"]?.GetValue<bool>()!=true||!benchPull.Text.Contains("Вернуть")||!benchMessage.Text.Contains("Снятие"))throw new Exception("Pull goalie request missing");
        benchPull.EmitSignal(Godot.Button.SignalName.Pressed);
        if(state["bench"]?["pulled"]?.GetValue<bool>()!=false||!benchPull.Text.Contains("Снять")||!benchMessage.Text.Contains("Возврат"))throw new Exception("Return goalie request missing");
        _Process(.1);if(state["tau"]!.GetValue<double>()!=initial)throw new Exception("Bench advanced simulation");
        benchDialog.Hide();TogglePause();
        // the bench's calls during play, without a pause: B (breakout) on the keyboard, d-pad up (forecheck) on the pad
        int breakout=state["bench"]?["breakout"]?.GetValue<int>()??0,forecheck=state["bench"]?["forecheck"]?.GetValue<int>()??0;
        _Input(new InputEventKey{Keycode=Key.B,Pressed=true});_Input(new InputEventKey{Keycode=Key.B,Pressed=false});
        if(paused||benchDialog.Visible||state["bench"]?["breakout"]?.GetValue<int>()==breakout||!rink.ToastText.Contains("Выход из зоны"))throw new Exception("Keyboard breakout call failed");
        for(int i=0;i<2;i++){_Input(new InputEventKey{Keycode=Key.B,Pressed=true});_Input(new InputEventKey{Keycode=Key.B,Pressed=false});}
        if(state["bench"]?["breakout"]?.GetValue<int>()!=breakout)throw new Exception("Breakout call did not cycle");
        for(int i=0;i<3;i++){_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadUp,Pressed=true});if(i==0&&(paused||state["bench"]?["forecheck"]?.GetValue<int>()==forecheck))throw new Exception("Gamepad forecheck call failed");_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.DpadUp,Pressed=false});}
        if(state["bench"]?["forecheck"]?.GetValue<int>()!=forecheck)throw new Exception("Forecheck call did not cycle");
        OpenBench();
        if(!benchDialog.Visible||!paused)throw new Exception("Bench did not open");
        if(benchDialog.FindChild("Bench_change",true,false) is not Button benchChange||!benchChange.HasFocus())throw new Exception("Bench dialog did not focus its first command");
        benchMessage.Text="";_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        if(!benchDialog.Visible||!benchMessage.Text.Contains("Смена запрошена"))throw new Exception("Gamepad A did not press focused bench command");
        _Input(new InputEventKey{Keycode=Key.P,Pressed=true});_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Start,Pressed=true});
        if(!paused||!benchDialog.Visible)throw new Exception("Pause input escaped bench dialog");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});
        if(benchDialog.Visible||!paused)throw new Exception("Gamepad B did not close bench dialog");TogglePause();
        if(state["tau"]!.GetValue<double>()!=initial)throw new Exception("Bench shortcuts advanced simulation");
        if(FindChild("PeriodHelp",true,false) is not Button helpButton)throw new Exception("Period help missing");
        helpButton.EmitSignal(Godot.Button.SignalName.Pressed);
        if(!help.Visible||!paused||!helpText.Text.Contains("Скамейка"))throw new Exception("Period help failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});if(help.Visible||!paused)throw new Exception("Gamepad help close failed");TogglePause();
        _Input(new InputEventKey{Keycode=Key.F1,Pressed=true});if(!help.Visible||!paused)throw new Exception("Keyboard help shortcut failed");help.Hide();TogglePause();
        // Back pulls and returns the goalie during play (the NHL scheme)
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Back,Pressed=true});_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Back,Pressed=false});
        if(paused||help.Visible||state["bench"]?["pulled"]?.GetValue<bool>()!=true)throw new Exception("Gamepad pull call failed");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Back,Pressed=true});_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Back,Pressed=false});
        if(state["bench"]?["pulled"]?.GetValue<bool>()!=false)throw new Exception("Gamepad return call failed");
        if(state["tau"]!.GetValue<double>()!=initial)throw new Exception("Help advanced simulation");
        OpenBench();benchPull.EmitSignal(Godot.Button.SignalName.Pressed);benchDialog.Hide();TogglePause();
        for(int i=0;i<4000&&!Ended&&!failed&&GoalieStatus()!="Без вратаря";i++)_Process(1.0/60+.00000001);
        if(GoalieStatus()!="Без вратаря"||!status.Text.Contains("Без вратаря"))throw new Exception("Goalie did not leave in UI smoke");
        OpenBench();benchPull.EmitSignal(Godot.Button.SignalName.Pressed);benchDialog.Hide();TogglePause();
        for(int i=0;i<4000&&!Ended&&!failed&&GoalieStatus().Length>0;i++)_Process(1.0/60+.00000001);
        if(GoalieStatus().Length>0||state["bench"]?["pulled"]?.GetValue<bool>()!=false)throw new Exception("Goalie did not return in UI smoke");
        double before=state["tau"]!.GetValue<double>();RequestExit();_Process(.1);if(!exit.Visible||!paused||state["tau"]!.GetValue<double>()!=before)throw new Exception("Period exit confirmation failed");
        OpenHelp();OpenBench();if(help.Visible||benchDialog.Visible)throw new Exception("Second dialog opened over exit confirmation");
        _Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.B,Pressed=true});if(exit.Visible||!paused||!IsInsideTree())throw new Exception("Gamepad B did not cancel period exit");
        RequestExit();exit.GetCancelButton().GrabFocus();_Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.A,Pressed=true});
        if(exit.Visible||!paused||!IsInsideTree()||state["tau"]!.GetValue<double>()!=before)throw new Exception("Gamepad A on Cancel did not keep the period");
        RequestExit();exit.Hide();
    }
}
