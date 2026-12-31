using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HockeyManagerSimulator.Game;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>Early UI-only port of Startup/TeamSelect and QuickPlay/ClubPicker.</summary>
public partial class LeagueScreen : Control
{
    public enum ScreenKind { Career, Friendly, Shootout }
    private readonly ScreenKind _kind;
    private List<LeagueCatalog.Team> _teams = new();
    private Dictionary<string, List<LeagueCatalog.Uniform>> _uniforms = new();
    private string _homeKit = "home", _awayKit = "away";
    private LeagueCatalog.Team? _mine, _opponent;
    private bool _opponentTab, _away, _spectator;
    private string _query = "", _conference = "", _sort = "conf";
    private ScrollContainer _scroll = null!;
    private GridContainer _grid = null!;
    private VBoxContainer _selection = null!, _details = null!, _kits = null!, _shooterBox = null!;
    private readonly List<string> _shooters = new();
    private Label _hint = null!, _saveStatus = null!;
    private FileDialog? _saveDialog;
    private LegacyStandingsPreview? _saveView;
    private Button? _inspectSave, _generateSchedule;
    private GeneratedScheduleView? _generatedSchedule;
    private PreviewCopyRepository _copies = null!;
    private CareerSaveRepository _careers = null!;
    private CareerSimulationKernel? _careerKernel;
    private bool _careerBusy, _quickBusy;
    private Button? _quickSimulate, _quickWatch, _interactiveStart, _matchStart;
    private InteractiveShootout? _interactive;
    private InteractivePeriod? _period;
    // A career match played on the ice: the session, the slot it was opened from, and its save.
    private InteractivePeriod? _careerPeriod;
    private InteractiveShootoutKernel? _careerPlayKernel;
    private CareerSaveRepository.Loaded? _careerPlaySlot;
    private Task? _careerPlaySave;
    private string? _careerPlayMessage;
    private bool _careerPlayFixture;
    private bool _periodFixture;
    private QuickPlayback? _quickPlayback;
    private QuickSimulationResult? _quickResult;
    private Task<bool>? _quickTask;
    private uint? _quickSmokeSeed;
    private VBoxContainer _careerSlots = null!;
    private Button? _createCareer;
    private ConfirmationDialog _createCareerConfirm = null!, _deleteCareerConfirm = null!, _restoreCareerConfirm = null!;
    private CareerSaveRepository.Slot? _selectedCareer;
    private VBoxContainer _copyList = null!;
    private int _saveDialogMode; // 0 = inspect, 1 = save preview copy, 2 = import playable career
    private Button? _importSave;
    private ConfirmationDialog _deleteCopy = null!;
    private AcceptDialog _renameCopy = null!;
    private LineEdit _renameText = null!;
    private string? _selectedCopy;
    public event Action? Closed;
    public LeagueScreen(ScreenKind kind) { _kind = kind; }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg = Background(); AddChild(bg); bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scroll = new ScrollContainer { Name = "PageScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; AddChild(_scroll);
        var content = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; content.AddThemeConstantOverride("separation", 12); _scroll.AddChild(content);
        var header = new HBoxContainer(); header.AddThemeConstantOverride("separation", 10); content.AddChild(header);
        var back = IconButton("back", "Меню"); SetIconText(back, "back", "Меню", true); back.Name = "Back"; _backButton = back; back.SizeFlagsVertical = SizeFlags.ShrinkCenter; back.Pressed += () => Closed?.Invoke(); header.AddChild(back);
        var head = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; header.AddChild(head);
        if (_kind == ScreenKind.Career)
        {
            head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
            // Startup.tsx: «Настройки» in the top right corner, opposite «← Меню»
            var settings = IconButton("settings", "Настройки"); SetIconText(settings, "settings", "Настройки", true); settings.Name = "StartupSettings"; settings.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            settings.Pressed += () => CareerChrome.OpenSettings(settings); header.AddChild(settings); _settingsButton = settings;
        }
        else
        {
            // As QuickPlay.tsx: «ВНЕ КАРЬЕРЫ · БЕЗ СОХРАНЕНИЯ» over «ТОВАРИЩЕСКИЙ МАТЧ» with the last word in red.
            head.AddChild(Label("ВНЕ КАРЬЕРЫ · БЕЗ СОХРАНЕНИЯ", 11, Ice, true));
            var title = new HFlowContainer { Name = "ScreenTitle" }; title.AddThemeConstantOverride("h_separation", 8); head.AddChild(title);
            var (first, last) = _kind == ScreenKind.Shootout ? ("СЕРИЯ", "БУЛЛИТОВ") : ("ТОВАРИЩЕСКИЙ", "МАТЧ");
            foreach (var (word, tone) in new[] { (first, Text), (last, Accent) }) { var w = Label(word, 27, tone, true); w.AutowrapMode = TextServer.AutowrapMode.Off; w.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; title.AddChild(w); _titleWords.Add(w); }
        }
        var fullscreen = IconButton("cube", "Во весь экран", "Экран"); fullscreen.Icon = null; fullscreen.Visible = !OS.HasFeature("mobile"); fullscreen.SizeFlagsVertical = SizeFlags.ShrinkCenter; fullscreen.TooltipText = "F11"; fullscreen.Pressed += AppWindow.Toggle; header.AddChild(fullscreen); _fullscreenButton = fullscreen;
        if (_kind == ScreenKind.Career) content.AddChild(CareerBanner());
        try { _teams = LeagueCatalog.Load(); _uniforms = LeagueCatalog.LoadUniforms(); }
        catch (Exception e) when (!LeagueCatalog.IsBuiltIn && ModError(e))
        {
            // The remembered mod broke (removed files, a bad edit): back to the built-in league, with the reason.
            _leagueMessage = $"Мод «{LeagueCatalog.CurrentId}» не загружен: {e.Message}. Выбрана встроенная лига.";
            LeagueCatalog.Select(LeagueCatalog.BuiltInId);
            try { _teams = LeagueCatalog.Load(); _uniforms = LeagueCatalog.LoadUniforms(); }
            catch (Exception inner) { content.AddChild(Label("Не удалось загрузить встроенную лигу: " + inner.Message, 14, Accent)); back.GrabFocus(); LayoutPage(); return; }
        }
        catch (Exception e) { content.AddChild(Label("Не удалось загрузить встроенную лигу: " + e.Message, 14, Accent)); back.GrabFocus(); LayoutPage(); return; }
        if (_kind == ScreenKind.Career) BuildCareer(content); else BuildQuick(content);
        Resized += LayoutPage; LayoutPage(); back.GrabFocus();
        Modulate = new Color(1, 1, 1, 0);
        CreateTween().TweenProperty(this, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    private Godot.Button? _backButton, _settingsButton, _fullscreenButton;
    private readonly List<Label> _titleWords = new();
    private void LayoutPage()
    {
        if (_scroll == null) return;
        float margin = Size.X >= 900 ? 28 : Size.X >= 640 ? 20 : 14;
        float width = Math.Max(1, Math.Min(1024, Size.X - margin * 2));
        _scroll.Position = new Vector2((Size.X - width) / 2, 16); _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - 32));
        // Narrow screens: icon-only header buttons, a smaller title, no window toggle (it would squeeze the title).
        bool narrow = width < 560;
        if (_backButton != null) SetIconText(_backButton, "back", "Меню", !narrow);
        if (_settingsButton != null) SetIconText(_settingsButton, "settings", "Настройки", !narrow);
        if (_fullscreenButton != null) _fullscreenButton.Visible = !OS.HasFeature("mobile") && !narrow;
        foreach (var w in _titleWords) w.AddThemeFontSizeOverride("font_size", narrow ? 23 : 27);
        // A landscape phone: the decorative game banner would take a third of the screen.
        if (FindChild("CareerBanner", true, false) is Control banner) banner.Visible = Size.Y >= 520;
        if (_grid != null) { int columns = width >= 850 ? 3 : width >= 480 || _kind != ScreenKind.Career ? 2 : 1; if (_grid.Columns != columns) { _grid.Columns = columns; if (_kind == ScreenKind.Career && _grid.GetChildCount() > 0) Callable.From(RefreshGrid).CallDeferred(); } }
        float bar = 0;
        if (_startBar != null)
        {
            _startBar.Visible = _mine != null && _scroll.Visible;
            if (_startBar.Visible) { _startBar.Size = new Vector2(Size.X, 0); _startBar.ResetSize(); bar = _startBar.GetCombinedMinimumSize().Y; _startBar.Size = new Vector2(Size.X, bar); _startBar.Position = new Vector2(0, Size.Y - bar); }
        }
        _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - 32 - bar));
    }
    /// <summary>Startup.tsx: the game emblem with «HOCKEY SIMULATOR MANAGER · КАРЬЕРА» and the Russian name.</summary>
    private static Control CareerBanner()
    {
        var card = new PanelContainer { Name = "CareerBanner", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var style = Card(new Color(Color.FromHtml("#0b1019"), .94f), 14);
        style.BorderColor = new Color(Accent, .55f); style.BorderWidthLeft = 4;
        card.AddThemeStyleboxOverride("panel", style);
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 14); card.AddChild(row);
        var logo = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new Vector2(60, 60),
            Texture = GD.Load<Texture2D>("res://assets/reference/icon-game.png"), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        row.AddChild(logo);
        var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; texts.AddThemeConstantOverride("separation", 0); row.AddChild(texts);
        texts.AddChild(Label("HOCKEY SIMULATOR MANAGER · КАРЬЕРА", 11, Ice, true));
        var name = new HFlowContainer(); name.AddThemeConstantOverride("h_separation", 7); texts.AddChild(name);
        foreach (var (word, tone) in new[] { ("ХОККЕЙНЫЙ", Text), ("СИМУЛЯТОР", Text), ("МЕНЕДЖЕРА", Accent) }) { var w = Label(word, 22, tone, true); w.AutowrapMode = TextServer.AutowrapMode.Off; w.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; name.AddChild(w); }
        return card;
    }
    /* ---- the sticky bar of the club list (Startup.tsx, phones): the picked club, «Подробнее», «Начать карьеру» ---- */
    private PanelContainer? _startBar; private HBoxContainer? _startClub;
    private void BuildStartBar(Button start)
    {
        _startBar = new PanelContainer { Name = "StartBar", Visible = false };
        _startBar.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(Color.FromHtml("#090e17"), .98f), BorderColor = Accent, BorderWidthTop = 2,
            ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 9, ContentMarginBottom = 10 });
        AddChild(_startBar);
        _scroll.VisibilityChanged += LayoutPage; // career, calendar and other screens hide the page and the bar with it
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); _startBar.AddChild(row);
        _startClub = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _startClub.AddThemeConstantOverride("separation", 8); row.AddChild(_startClub);
        var more = Button("Подробнее"); more.Name = "StartDetails"; more.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(more);
        more.Pressed += () => { if (_details?.GetParent() is Control panel) _scroll.EnsureControlVisible(panel); };
        start.Text = "Начать карьеру"; start.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(start);
    }
    private void RefreshStartBar()
    {
        if (_startBar == null || _startClub == null) return;
        foreach (Node child in _startClub.GetChildren()) { _startClub.RemoveChild(child); child.QueueFree(); }
        if (_mine != null)
        {
            var logo = Logo(_mine, 34); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; _startClub.AddChild(logo);
            var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; texts.AddThemeConstantOverride("separation", -2); _startClub.AddChild(texts);
            var name = Label(_mine.Name, 15, Text, true); name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; texts.AddChild(name);
            var meta = Label($"{_mine.City} · сила {_mine.Strength}", 11, Muted); meta.AutowrapMode = TextServer.AutowrapMode.Off; meta.ClipText = true; meta.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; texts.AddChild(meta);
        }
        LayoutPage();
    }
    private void BuildCareer(VBoxContainer content)
    {
        var slots = PanelBox(content, "Продолжить карьеру");
        _careers = new CareerSaveRepository(ProjectSettings.GlobalizePath("user://careers"));
        _careerSlots = new VBoxContainer { Name = "CareerSlots", SizeFlagsHorizontal = SizeFlags.ExpandFill }; slots.AddChild(_careerSlots);
        _deleteCareerConfirm = new ConfirmationDialog { Title = "Удалить карьеру?", DialogText = "Карьера и её резервная копия будут удалены." }; AddChild(_deleteCareerConfirm); _deleteCareerConfirm.Confirmed += DeleteCareer;
        _restoreCareerConfirm = new ConfirmationDialog { Title = "Восстановить резервную копию?", DialogText = "Будет восстановлена предыдущая версия слота. Изменения после неё могут быть потеряны." }; AddChild(_restoreCareerConfirm); _restoreCareerConfirm.Confirmed += RestoreCareer;
        _createCareerConfirm = new ConfirmationDialog { Title = "Создать карьеру?", DialogText = "Начать новую карьеру за выбранный клуб?" }; AddChild(_createCareerConfirm); _createCareerConfirm.Confirmed += CreateCareer;
        RefreshCareers();
        var saves = PanelBox(content, "Перенос сохранений из старой версии");
        saves.AddChild(Label("Сохранения можно перенести из общей папки Documents/Hockey Simulator Manager/saves.", 13, Muted));
        var saveButtons = new HFlowContainer(); saves.AddChild(saveButtons);
        _importSave = PrimaryButton("Импортировать в карьеру…", Accent); _importSave.Name = "ImportSave"; saveButtons.AddChild(_importSave);
        _inspectSave = Button("Просмотреть файл…"); _inspectSave.Name = "InspectSave"; saveButtons.AddChild(_inspectSave);
        var copyButton = Button("Сохранить копию…"); copyButton.Name = "CopyImport"; saveButtons.AddChild(copyButton);
        _saveStatus = Label("", 12, Muted); _saveStatus.Name = "SaveStatus"; saves.AddChild(_saveStatus);
        _saveDialog = new FileDialog { Title = "Экспортированное сохранение (.json)", FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem, UseNativeDialog = OS.HasFeature("mobile") };
        _saveDialog.AddFilter("*.json", "JSON"); AddChild(_saveDialog);
        _inspectSave.Pressed += () => { _saveDialogMode = 0; _saveDialog.Title = "Экспортированная карьера · только просмотр"; _saveDialog.PopupCenteredRatio(.85f); };
        copyButton.Pressed += () => { _saveDialogMode = 1; _saveDialog.Title = "Сохранить копию для просмотра"; _saveDialog.PopupCenteredRatio(.85f); };
        _importSave.Pressed += () => { _saveDialogMode = 2; _saveDialog.Title = "Импортировать карьеру из старой версии (.json)"; _saveDialog.PopupCenteredRatio(.85f); };
        _saveDialog.FileSelected += path => { if (_saveDialogMode == 2) ImportFileToCareer(path); else if (_saveDialogMode == 1) CopyFile(path); else InspectFile(path); };
        _copies = new PreviewCopyRepository(ProjectSettings.GlobalizePath("user://career-preview-copies"));
        _copyList = new VBoxContainer { Name = "CareerCopies", SizeFlagsHorizontal = SizeFlags.ExpandFill }; saves.AddChild(_copyList);
        _deleteCopy = new ConfirmationDialog { Title = "Удалить копию?", DialogText = "Копия будет удалена из списка сохранений." }; AddChild(_deleteCopy);
        _deleteCopy.Confirmed += DeleteSelectedCopy;
        _renameCopy = new AcceptDialog { Title = "Переименовать копию" }; _renameText = new LineEdit { MaxLength = 48, CustomMinimumSize = new Vector2(240, 32) }; _renameCopy.AddChild(_renameText); AddChild(_renameCopy);
        _renameCopy.Confirmed += RenameSelectedCopy;
        RefreshCopies();
        RunAutoImportLegacySaves();
        content.AddChild(Label("НОВАЯ КАРЬЕРА", 22, Text, true));
        var mod = PanelBox(content, "Мод (лига)");
        BuildLeaguePicker(mod);
        _leagueSummary = Label(LeagueSummary(), 12, Muted); _leagueSummary.Name = "LeagueSummary"; content.AddChild(_leagueSummary);
        var tools = new HFlowContainer(); content.AddChild(tools);
        var search = new LineEdit { Name = "TeamSearch", PlaceholderText = "Клуб или город", ClearButtonEnabled = true, CustomMinimumSize = new Vector2(190, 32), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        search.TextChanged += text => { _query = text.Trim(); RefreshGrid(); }; tools.AddChild(search);
        _conferenceChoice = new OptionButton { Name = "Conference" }; RebuildConferences();
        _conferenceChoice.ItemSelected += i => { var list = Conferences(); _conference = i >= 1 && i <= list.Count ? list[(int)i - 1] : ""; RefreshGrid(); RefreshConferenceSegments(); }; tools.AddChild(_conferenceChoice);
        // Startup.tsx: the conferences as a segmented control «Все / Запад / Восток» (the list stays for gamepads and old code paths, hidden).
        _conferenceChoice.Visible = false;
        _conferenceSegments = new HBoxContainer { Name = "ConferenceSegments" }; _conferenceSegments.AddThemeConstantOverride("separation", 2); tools.AddChild(_conferenceSegments); RefreshConferenceSegments();
        var sort = new OptionButton { Name = "Sort" }; foreach (var text in new[] { "По конференциям", "По силе", "А–Я", "По бюджету" }) sort.AddItem(text);
        sort.ItemSelected += i => { _sort = new[] { "conf", "strength", "name", "budget" }[(int)i]; RefreshGrid(); }; tools.AddChild(sort);
        var random = Button("Случайный"); random.Name = "TeamRandom"; random.TooltipText = "Выбрать случайный клуб"; tools.AddChild(random);
        random.Pressed += () =>
        {
            var pool = FilteredTeams().ToList(); if (pool.Count == 0) pool = _teams.ToList(); if (pool.Count == 0) return;
            _mine = pool[System.Random.Shared.Next(pool.Count)]; ResetKits(); RefreshGrid(); RefreshSelection();
            if (_grid.FindChild("Team_" + _mine.Id, true, false) is Control card) Callable.From(() => _scroll.EnsureControlVisible(card)).CallDeferred();
        };
        _hint = Label("Выберите клуб, которым будете управлять", 12, Muted); content.AddChild(_hint);
        _createCareer = Button("Создать карьеру"); _createCareer.Name = "StartCareer"; MakePrimary(_createCareer, Accent); _createCareer.CustomMinimumSize = new Vector2(0, 44); _createCareer.Disabled = true; BuildStartBar(_createCareer);
        _createCareer.Pressed += () => PopupSized(_createCareerConfirm, this);
        _generateSchedule = Button("Посмотреть календарь сезона"); _generateSchedule.Name = "GenerateSchedule"; _generateSchedule.Disabled = true; content.AddChild(_generateSchedule);
        _generateSchedule.Pressed += OpenGeneratedSchedule;
        var list = PanelBox(content, "Выберите клуб"); BuildGrid(list);
        _details = PanelBox(content, "Клуб");
        // The web-version save viewer is a side tool: after the club list, not between «continue» and «new career».
        if (saves.GetParent() is Control savesPanel) content.MoveChild(savesPanel, content.GetChildCount() - 1);
        RefreshGrid(); RefreshSelection();
    }
    private const string SmokeSave = """
        {"format":"khl-gm-save","state":{"userTeamId":"a","league":{"season":"2026/27"},"players":{},"schedule":[],"teamOrder":["a","b"],"teams":{"a":{"name":"A","conference":"Запад","record":{"gp":2,"w":1,"otw":0,"sow":0,"l":1,"otl":0,"sol":0,"gf":3,"ga":4,"points":2}},"b":{"name":"B","conference":"Восток","record":{"gp":1,"w":1,"otw":0,"sow":0,"l":0,"otl":0,"sol":0,"gf":3,"ga":1,"points":2}}}}}
        """;

    internal bool ShowSaveForSmoke() => InspectText(SmokeSave);
    internal bool SaveLayoutIsVisible() => _saveView != null && _saveView.LayoutIsVisible();
    internal bool ShowCareerFixtureForSmoke() => InspectText(Godot.FileAccess.GetFileAsString("res://assets/reference/career-views-smoke.json"));
    internal bool ShowShotMapFixtureForSmoke()
    {
        var fixture=JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/career-views-smoke.json"))!.AsObject();
        var state=fixture["state"]!.AsObject();var first=state["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g?["played"]?.GetValue<bool>()==true&&g["result"] is JsonObject)!;
        first["result"]!["shotMap"]=JsonNode.Parse("""[{"t":0,"x":80,"y":45,"xg":0.25,"zone":"slot","outcome":"save","period":1,"time":"12:30","strength":"PP"},{"t":1,"x":20,"y":55,"xg":0.05,"zone":"circles","outcome":"goal","period":2,"time":"08:15","strength":"SH"},{"t":0,"x":70,"y":40,"xg":0.12,"zone":"point","outcome":"miss","period":2,"time":"02:10"},{"t":3}]""");
        if(!InspectText(fixture.ToJsonString())||_saveView==null)return false;_saveView.OpenShotMapForSmoke();return true;
    }
    internal void ScrollShotMapForSmoke()=>_saveView?.ScrollShotMapForSmoke();
    /// <summary>Layout capture: the club card of another club over the standings (or of the user's club when alone).</summary>
    internal bool OpenTeamCardForSmoke(){if(_saveView==null)return false;_saveView.SetPage("standings");var link=_saveView.FindChildren("StandingsTeam_*","Button",true,false).LastOrDefault();if(link==null)return false;link.EmitSignal(Godot.Button.SignalName.Pressed);return _saveView.FindChild("TeamCard",true,false)!=null;}
    internal void CloseTeamCardForSmoke(){if(_saveView?.FindChild("TeamCard",true,false) is CareerTeamCard card){card.GetParent().RemoveChild(card);card.Free();}}
    internal void ShowHeatForSmoke()=>_saveView?.ShowHeatForSmoke();
    internal bool ShowDecisionFixtureForSmoke()
    {
        string temp=Path.Combine(OS.GetUserDataDir(),"smoke-inbox-"+Guid.NewGuid().ToString("N"));var previous=_careers;
        try
        {
            _careers=new CareerSaveRepository(temp);_mine=_teams[0];CreateCareer();if(_saveView==null)return false;CloseSaveView();
            var entry=_careers.List()[0];var slot=_careers.Load(entry.Id);
            slot.State["press"]=new JsonObject { ["id"]=99,["day"]=0,["gameId"]=1,["topic"]="Команда",["question"]="Как вы оцениваете игру вашей команды в предстоящем сезоне?",["options"]=new JsonArray(
                new JsonObject{["id"]="yes",["text"]="Мы верим в игроков и будем вместе работать над победами в каждом матче.",["effects"]=new JsonObject{["morale"]=2,["board"]=1,["fans"]=1},["hint"]="Ответ влияет на атмосферу в команде."},
                new JsonObject{["id"]="no",["text"]="Нам предстоит много работы, и никто не должен рассчитывать на лёгкие победы.",["effects"]=new JsonObject{["morale"]=-1,["board"]=1,["fans"]=0}}) };
            slot=_careers.Save(slot.Id,slot.Revision,slot.State);OpenCareer(slot.Id);if(_saveView==null)return false;_saveView.SetPage("inbox");return true;
        }
        finally{_careers=previous;if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    internal bool ShowMatchFixtureForSmoke(bool pending=false)
    {
        string temp=Path.Combine(OS.GetUserDataDir(),"smoke-match-layout-"+Guid.NewGuid().ToString("N"));var previous=_careers;
        try
        {
            _careers=new CareerSaveRepository(temp);_mine=_teams[0];CreateCareer();if(_saveView==null)return false;CloseSaveView();
            var slot=_careers.Load(_careers.List()[0].Id);string user=slot.State["userTeamId"]!.GetValue<string>();var schedule=slot.State["schedule"]!.AsArray();
            int day=Enumerable.Range(0,schedule.Count).First(i=>schedule[i]!.AsArray().Any(g=>g!["home"]!.GetValue<string>()==user||g["away"]!.GetValue<string>()==user));
            slot.State["day"]=day;slot.State["preseason"]!["done"]=true;slot.State["godotSimulationRandom"]=12345;slot=_careers.Save(slot.Id,slot.Revision,slot.State);
            var game=schedule[day]!.AsArray().First(g=>g!["home"]!.GetValue<string>()==user||g["away"]!.GetValue<string>()==user)!;
            string source=Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js");string liveSource=pending?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-kernel.js"):"",live3Source=pending?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v3.js"):"",live4Source=pending?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v4.js"):"",live5Source=pending?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v5.js"):"",live6Source=pending?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v6.js"):"",live7Source=pending?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v7.js"):"";var session=new CareerMatchSession(_careers,new CareerSimulationKernel(source),source,"",liveSource,live3Source,live4Source,live5Source,live6Source,live7Source);
            slot=session.Start(slot.Id,slot.Revision,game["id"]!.GetValue<long>(),1700000000000);
            JsonObject Decision()=>new(){["forecheck"]="balanced",["style"]="balanced",["pullGoalie"]="normal",["shortBench"]=false,["emptyNet"]=false,["timeout"]=false,["swapGoalie"]=false,["shooters"]=new JsonArray()};
            slot=session.Advance(slot.Id,slot.Revision,Decision());if(!pending)slot=session.Reveal(slot.Id,slot.Revision);
            // Layout and UI test must use an actual goal, not a fabricated event. Retry with the consumed RNG if the first period is scoreless.
            for(int attempts=0;attempts<8&&!slot.State["godotMatch"]!["view"]!["events"]!.AsArray().Any(e=>e?["type"]?.GetValue<string>()=="goal");attempts++)
            {slot=session.Cancel(slot.Id,slot.Revision);slot=session.Start(slot.Id,slot.Revision,game["id"]!.GetValue<long>(),1700000000000);slot=session.Advance(slot.Id,slot.Revision,Decision());if(!pending)slot=session.Reveal(slot.Id,slot.Revision);}
            if(!slot.State["godotMatch"]!["view"]!["events"]!.AsArray().Any(e=>e?["type"]?.GetValue<string>()=="goal"))return false;
            OpenCareer(slot.Id);return _saveView!=null;
        }
        finally{_careers=previous;if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    internal bool ShowArchivedReplayFixtureForSmoke()
    {
        string temp=Path.Combine(OS.GetUserDataDir(),"smoke-archived-replay-"+Guid.NewGuid().ToString("N"));var previous=_careers;
        try
        {
            _careers=new CareerSaveRepository(temp);_mine=_teams[0];CreateCareer();if(_saveView==null)return false;CloseSaveView();
            var slot=_careers.Load(_careers.List()[0].Id);string user=slot.State["userTeamId"]!.GetValue<string>();var schedule=slot.State["schedule"]!.AsArray();
            int day=Enumerable.Range(0,schedule.Count).First(i=>schedule[i]!.AsArray().Any(g=>g!["home"]!.GetValue<string>()==user||g["away"]!.GetValue<string>()==user));
            slot.State["day"]=day;slot.State["preseason"]!["done"]=true;slot.State["godotSimulationRandom"]=12345;slot=_careers.Save(slot.Id,slot.Revision,slot.State);
            long id=schedule[day]!.AsArray().First(g=>g!["home"]!.GetValue<string>()==user||g["away"]!.GetValue<string>()==user)!["id"]!.GetValue<long>();
            string source=Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js"),replaySource=Godot.FileAccess.GetFileAsString("res://assets/runtime/replay-kernel.js");
            var session=new CareerMatchSession(_careers,new CareerSimulationKernel(source),source,replaySource);
            JsonObject Decision()=>new(){["forecheck"]="balanced",["style"]="balanced",["pullGoalie"]="normal",["shortBench"]=false,["emptyNet"]=false,["timeout"]=false,["swapGoalie"]=false,["shooters"]=new JsonArray()};
            slot=session.Start(slot.Id,slot.Revision,id,1700000000000);slot=session.Advance(slot.Id,slot.Revision,Decision());
            for(int tries=0;tries<8&&!slot.State["godotMatch"]!["view"]!["events"]!.AsArray().Any(e=>e?["type"]?.GetValue<string>()=="goal");tries++)
            {slot=session.Cancel(slot.Id,slot.Revision);slot=session.Start(slot.Id,slot.Revision,id,1700000000000);slot=session.Advance(slot.Id,slot.Revision,Decision());}
            slot=session.Reveal(slot.Id,slot.Revision);
            for(int blocks=0;blocks<34&&slot.State["godotMatch"]!["view"]!["status"]!.GetValue<string>()!="done";blocks++){slot=session.Advance(slot.Id,slot.Revision,Decision());slot=session.Reveal(slot.Id,slot.Revision);}
            if(slot.State["godotMatch"]!["view"]!["status"]!.GetValue<string>()!="done")return false;
            slot=session.Commit(slot.Id,slot.Revision);slot=_careers.Load(slot.Id);
            var played=slot.State["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==id)!.AsObject();
            if(played["godotShootoutReplays"] is not JsonArray)
            {
                // UI fixture only: an illustrative attempt on the existing clubs. Actual archival
                // and reload of real shootouts are separately exercised by career parity.
                string home=played["home"]!.GetValue<string>(),away=played["away"]!.GetValue<string>();
                string shooter=slot.State["teams"]![home]!["lineup"]!["F"]![0]![0]!.GetValue<string>(),goalie=slot.State["teams"]![away]!["lineup"]!["starterG"]!.GetValue<string>();
                var attempt=new JsonObject{["type"]="so_miss",["team"]=home,["player"]=shooter,["goalie"]=goalie,["time"]="1-й раунд",["text"]="Тестовый буллит: не забит"};
                using var attemptDoc=JsonDocument.Parse(attempt.ToJsonString());using var playersDoc=JsonDocument.Parse(slot.State["players"]!.ToJsonString());
                var clip=ShootoutReplay.Create(attemptDoc.RootElement,playersDoc.RootElement,home,away)??throw new Exception("Archived shootout fixture invalid");
                played["godotShootoutReplays"]=new JsonArray(new JsonObject{["event"]=attempt,["clip"]=clip});slot=_careers.Save(slot.Id,slot.Revision,slot.State);slot=_careers.Load(slot.Id);
            }
            OpenCareer(slot.Id);if(_saveView==null)return false;_saveView.ShowArchivedShootoutReplayForSmoke();_saveView.ShowArchivedReplayForSmoke();return true;
        }
        finally{_careers=previous;if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    internal async Task<bool> IntermissionForCapture()=>_saveView?.FindChild("CareerMatchPanel",true,false) is CareerMatchPanel panel&&await panel.AdviceReady();
    internal void ToggleForCapture(string name){if(_saveView?.FindChild(name,true,false) is not Godot.Button button)throw new Exception("Capture toggle missing: "+name);button.EmitSignal(Godot.Button.SignalName.Pressed);}
    internal void ScrollControlForSmoke(string name)=>_saveView?.ScrollControlForSmoke(name);
    internal void ScrollMatchForSmoke() => _saveView?.ScrollMatchForSmoke();
    internal void ScrollPeriodControlsForSmoke()=>_saveView?.ScrollPeriodControlsForSmoke();
    internal async Task<bool> ShowPeriodForCapture()
    {
        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel panel||!await panel.PeriodReady())return false;
        if(_saveView.FindChild("PeriodPlay",true,false) is not Godot.Button play)throw new Exception("Period pause missing");play.EmitSignal(Godot.Button.SignalName.Pressed);_saveView.ScrollPeriodForSmoke();return true;
    }
    internal async Task<bool> InboxReadyForSmoke()=>_saveView?.FindChild("CareerInbox",true,false) is CareerInboxPanel inbox&&await inbox.TasksReady();
    internal bool OpenSeasonDeskForSmoke()=>_saveView?.OpenSeasonDeskForSmoke()==true;
    internal CareerSurfaceWindow? SeasonDeskWindow()=>_saveView?.SeasonDeskWindow();
    internal void ScrollSeasonDeskForSmoke()=>_saveView?.ScrollSeasonDeskForSmoke();
    internal void CloseSeasonDeskForSmoke()=>_saveView?.CloseSeasonDeskForSmoke();
    internal async Task<bool> PeriodReplaySmoke(bool leaveOpen=false)=>_saveView?.FindChild("CareerMatchPanel",true,false) is CareerMatchPanel panel && await panel.PeriodReplaySmoke(leaveOpen);
    internal async Task<bool> ReplaySmoke()=>_saveView?.FindChild("CareerMatchPanel",true,false) is CareerMatchPanel panel && await panel.ReplaySmoke();
    internal void ScrollReplayForSmoke()=>_saveView?.ScrollReplayForSmoke();
    internal void ScrollOffseasonForSmoke(bool draft) => _saveView?.ScrollOffseasonForSmoke(draft);
    internal string MatchLayoutReport() => _saveView?.MatchLayoutReport() ?? "missing view";
    internal void SetSavePageForSmoke(string page) => _saveView?.SetPage(page);
    internal void ScrollSaveToForSmoke(string name) => _saveView?.ScrollToForSmoke(name);
    internal bool OpenMoreSheetForSmoke() => _saveView?.OpenMoreSheetForSmoke() == true;
    internal void ShowReportForSmoke() => _saveView?.OpenCalendarReportForSmoke();
    internal void ScrollReportForSmoke() => _saveView?.ScrollReportForSmoke();
    private CareerSaveRepository.Loaded MakeOffseasonFixture(CareerSaveRepository.Loaded slot)
    {
        var state=slot.State;string user=state["userTeamId"]!.GetValue<string>();var team=state["teams"]![user]!.AsObject();var ids=team["players"]!.AsArray();
        string first=ids[0]!.GetValue<string>(),second=ids[1]!.GetValue<string>();
        state["players"]![first]!["age"]=25;state["players"]![first]!["contract"]!["years"]=0;state["players"]![second]!["contract"]!["years"]=0;
        var free=state["freeAgents"]!.AsArray()[0]!.GetValue<string>();var prospect=(JsonObject)state["players"]![free]!.DeepClone();prospect["id"]="smoke-prospect";prospect["teamId"]=null;state["players"]!["smoke-prospect"]=prospect;
        state["phase"]="offseason";state["press"]=null;
        state["offseason"]=new JsonObject{["expiring"]=new JsonArray(first,second),["progressions"]=new JsonArray(new JsonObject{["id"]=first,["from"]=70,["to"]=72,["plan"]="sniper"}),["revenue"]=10000000,["retired"]=new JsonArray(),["draft"]=new JsonObject{["rounds"]=1,["pickIndex"]=0,["order"]=new JsonArray(user),["prospects"]=new JsonArray(new JsonObject{["id"]="smoke-prospect",["grade"]="A",["school"]="Академия",["tag"]="Топ-проспект",["potRange"]=new JsonArray(75,85)}),["picks"]=new JsonArray(),["completed"]=false}};
        state["summaries"]=new JsonArray(new JsonObject{["season"]=state["league"]!["season"]!.DeepClone(),["champion"]=user,["regularWinner"]=user,["userResult"]="Чемпион",["userPoints"]=80,["userPlace"]=1,["awards"]=new JsonArray(new JsonObject{["title"]="Бомбардир",["player"]=first,["team"]=user,["value"]="60 очков"}),["revenue"]=100000000,["payroll"]=50000000,["boardBonus"]=1000000});
        state["hallOfFame"]=new JsonArray(new JsonObject{["id"]="legend-smoke",["name"]="Ветеран",["position"]="C",["number"]=9,["teamId"]=user,["teamName"]=team["name"]!.DeepClone(),["retiredSeason"]=state["league"]!["season"]!.DeepClone(),["age"]=40,["peakOverall"]=85,["gp"]=500,["goals"]=100,["assists"]=200,["wins"]=0,["shutouts"]=0,["jerseyRetired"]=false});
        return _careers.Save(slot.Id,slot.Revision,state);
    }
    internal bool ShowOffseasonFixtureForSmoke()
    {
        string temp=Path.Combine(OS.GetUserDataDir(),"smoke-offseason-layout-"+Guid.NewGuid().ToString("N"));var previous=_careers;
        try{_careers=new CareerSaveRepository(temp);_mine=_teams[0];CreateCareer();if(_saveView==null)return false;CloseSaveView();var slot=MakeOffseasonFixture(_careers.Load(_careers.List()[0].Id));OpenCareer(slot.Id);if(_saveView==null)return false;_saveView.SetPage("offseason");return true;}
        finally{_careers=previous;if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    internal bool ShowManagementFixtureForSmoke()
    {
        string temp = Path.Combine(OS.GetUserDataDir(), "smoke-layout-" + Guid.NewGuid().ToString("N")); var previous = _careers;
        try { _careers = new CareerSaveRepository(temp); _mine = _teams[0]; CreateCareer(); if (_saveView == null) return false; _saveView.SetPage("manage"); return true; }
        finally { _careers = previous; if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
    /// <summary>What reading a mod can throw: the file errors, the importer's own errors (Jint), a bad archive.</summary>
    private static bool ModError(Exception e) => CopyError(e) || e is TimeoutException or System.IO.InvalidDataException || (e.GetType().Namespace ?? "").Split('.')[0] is "Jint" or "Acornima" or "Esprima";
    private static bool CopyError(Exception e) => e is IOException or UnauthorizedAccessException or ArgumentException or FormatException or JsonException or InvalidOperationException or OverflowException;
    private void RefreshCareers()
    {
        foreach (Node child in _careerSlots.GetChildren()) { _careerSlots.RemoveChild(child); child.QueueFree(); }
        try
        {
            var entries = _careers.List();
            if (entries.Count == 0) _careerSlots.AddChild(Label("Сохранённых карьер пока нет — выберите клуб ниже и начните новую.", 13, Muted));
            foreach (var entry in entries)
            {
                // A saved career: a wide «open» button (the main action) and a quiet delete on the right.
                var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8); _careerSlots.AddChild(row);
                var open = Button(entry.Name); open.Name = "CareerOpen_" + entry.Id; open.ClipText = true; open.CustomMinimumSize = new Vector2(120, 44); open.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                open.Alignment = HorizontalAlignment.Left; open.Disabled = entry.Damaged; if (!entry.Damaged) MakePrimary(open); row.AddChild(open); open.Pressed += () => OpenCareer(entry.Id);
                if (entry.Damaged && entry.HasBackup)
                {
                    var restore = Button("Восстановить"); restore.Name = "CareerRestore_" + entry.Id; row.AddChild(restore);
                    restore.Pressed += () => { _selectedCareer = entry; PopupSized(_restoreCareerConfirm, this); };
                }
                var delete = Button("Удалить"); delete.Name = "CareerDelete_" + entry.Id; delete.CustomMinimumSize = new Vector2(0, 44); MakeGhost(delete); row.AddChild(delete);
                delete.Pressed += () => { _selectedCareer = entry; PopupSized(_deleteCareerConfirm, this); };
            }
        }
        catch (Exception e) when (CopyError(e)) { _careerSlots.AddChild(Label("Не удалось прочитать слоты: " + e.Message, 12, Accent)); }
    }
    private void CreateCareer()
    {
        if (_mine == null) return;
        try
        {
            var roster = LeagueCatalog.NormalizedRoster();
            var resources = new CoachingManagement.Resources(JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/coaches.json"))!.AsObject());
            var state = CareerCreation.Create(roster, _mine.Id, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Random.Shared.NextDouble, resources);
            var slot = _careers.Create(state); RefreshCareers(); _hint.Text = "Карьера создана."; OpenCareer(slot.Id);
        }
        catch (Exception e) when (CopyError(e)) { _hint.Text = "Не удалось создать карьеру: " + e.Message; }
    }
    private void OpenCareer(string id)
    {
        try { var slot = _careers.Load(id); if (InspectText(slot.State.ToJsonString(), slot)) _saveStatus.Text = ""; }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось открыть слот: " + e.Message; RefreshCareers(); }
    }
    private void RunCareerStep(CareerSaveRepository.Loaded slot, LegacyStandingsPreview view, string action, JsonObject args)
    {
        if (_careerBusy) return;
        if (action == "matchPlay") { _ = RunCareerPlay(slot, view, args); return; }
        string source = Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js");
        if (string.IsNullOrWhiteSpace(source)) { view.SetCareerBusy(false, "Движок симуляции не найден."); return; }
        _careerBusy = true; view.SetCareerBusy(true, "Выполнение и сохранение… Это может занять время.");
        var repository = _careers;
        string inboxSource=action=="dismissInbox"?Godot.FileAccess.GetFileAsString("res://assets/runtime/inbox-kernel.js"):"";
        string replaySource=action is "day" or "days"?Godot.FileAccess.GetFileAsString("res://assets/runtime/replay-kernel.js"):"";
        string liveSource=action.StartsWith("match",StringComparison.Ordinal)?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-kernel.js"):"",live3Source=action.StartsWith("match",StringComparison.Ordinal)?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v3.js"):"",live4Source=action.StartsWith("match",StringComparison.Ordinal)?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v4.js"):"",live5Source=action.StartsWith("match",StringComparison.Ordinal)?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v5.js"):"",live6Source=action.StartsWith("match",StringComparison.Ordinal)?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v6.js"):"",live7Source=action.StartsWith("match",StringComparison.Ordinal)?Godot.FileAccess.GetFileAsString("res://assets/runtime/live-career-v7.js"):"";
        _ = JsThread.Run(()=>
        {
            CareerSimulationService.Step? step = null; string? error = null;
            try
            {
                _careerKernel ??= new CareerSimulationKernel(source);
                if(action=="dismissInbox")
                {
                    var saved=new CareerInboxKernel(inboxSource).Dismiss(repository,slot.Id,slot.Revision,args["id"]!.GetValue<string>());
                    step=new CareerSimulationService.Step(saved,false,"Задача скрыта. Она появится снова, если изменятся её условия.");
                }
                else if (action.StartsWith("match", StringComparison.Ordinal))
                {
                    var match = new CareerMatchSession(repository, _careerKernel, source, replaySource,liveSource,live3Source,live4Source,live5Source,live6Source,live7Source);
                    var saved = action switch {
                        "matchStart" => match.Start(slot.Id,slot.Revision,args["gameId"]!.GetValue<long>(),DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()),
                        "matchAdvance" => match.Advance(slot.Id,slot.Revision,args),
                        "matchCommit" => match.Commit(slot.Id,slot.Revision),
                        "matchReveal" => match.Reveal(slot.Id,slot.Revision),
                        "matchCheckpoint" => match.Checkpoint(slot.Id,slot.Revision,args["position"]!.GetValue<double>()),
                        "matchLive" => match.Intervene(slot.Id,slot.Revision,args["elapsed"]!.GetValue<double>(),args["kind"]!.GetValue<string>()),
                        "matchCancel" => match.Cancel(slot.Id,slot.Revision),
                        _ => throw new InvalidOperationException("Неизвестная команда матча.")
                    };
                    step = new CareerSimulationService.Step(saved, action == "matchCommit", action == "matchCommit" ? "Матч и игровой день сохранены." : action == "matchCancel" ? "Матч отменён; сыгранные периоды не учтены." : "Ход матча сохранён.");
                }
                else
                {
                    var service = new CareerSimulationService(repository, _careerKernel);
                    step = service.Advance(slot.Id, slot.Revision, action, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), args, replaySource);
                }
            }
            catch (Exception e) { _careerKernel = null; error = e.Message; }
            Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(this)) return;
                _careerBusy = false;
                if (!GodotObject.IsInstanceValid(view) || _saveView != view) return;
                if (error != null) { view.SetCareerBusy(false, "Не удалось подтвердить результат. Откройте слот заново: " + error); return; }
                string page = view.CurrentPage, player = view.SelectedPlayer; int lineupSlot = view.SelectedLineupSlot, scroll = view.ScrollOffset; var form = view.ManagementForm; var leaders = view.LeadersView;
                // A completed trade transfers every selected player. Keep the editable draft after a
                // rejection or unrelated action, but clear it only after an actual exchange.
                if(action=="trade" && form!=null && step!=null && CareerTradeDraft.WasExecuted(step.Slot.State,args))
                    form=form with { Trade=form.Trade with { Give=Array.Empty<string>(), Get=Array.Empty<string>(), Cash=0 } };
                CloseSaveView(); RefreshCareers(); OpenCareer(slot.Id);
                bool showResult = page is "manage" or "offseason" || action is "contract" or "pitch" or "trade" or "buyRights" or "shop" or "qualify" or "letGo";
                _saveView?.RestoreCareerView(page, player, lineupSlot, scroll, form, leaders, step?.Message ?? (action == "day" ? "День сыгран и сохранён." : "Новый сезон сохранён."), showResult);
                // «Открывать протокол после симуляции» (simOpenReport, App.tsx track): when a fast simulation played
                // exactly one of the user's games, its report opens on the calendar page.
                if (action == "matchLive") _saveView?.ResumeMatchPlayback();
                if (action is "day" or "toGame" or "days" && step != null && PreviewSettingsStore.Open().Get("simOpenReport") == "true" && NewUserGames(slot.State, step.Slot.State) is [long played])
                    _saveView?.OpenGameReport(played);
            }).CallDeferred();
        });
    }
    /// <summary>Ids of the user's games that are played in <paramref name="after"/> but were not in <paramref name="before"/>.</summary>
    internal static List<long> NewUserGames(JsonNode before, JsonNode after)
    {
        static HashSet<long> Played(JsonNode state)
        {
            var set = new HashSet<long>(); string user = state?["userTeamId"]?.GetValue<string>() ?? "";
            if (state?["schedule"] is not JsonArray days) return set;
            foreach (var day in days) if (day is JsonArray games) foreach (var g in games)
                if (g is JsonObject o && o["played"] is JsonValue p && p.TryGetValue<bool>(out bool done) && done && (o["home"]?.ToString() == user || o["away"]?.ToString() == user) && o["id"] is JsonValue id && id.TryGetValue<long>(out long gid)) set.Add(gid);
            return set;
        }
        var old = Played(before); return Played(after).Where(id => !old.Contains(id)).ToList();
    }
    /// <summary>Opens today's career match on the ice. Nothing is saved until the final siren.</summary>
    private async Task<bool> RunCareerPlay(CareerSaveRepository.Loaded slot, LegacyStandingsPreview view, JsonObject args)
    {
        if (_careerBusy || _careerPeriod != null || args["gameId"] is not JsonValue gameValue || !gameValue.TryGetValue<long>(out long gameId)) return false;
        var settings = PreviewSettingsStore.Open(); string penalty = settings.Get("playPenaltyClock");
        var request = new JsonObject{["gameId"]=gameId,["difficulty"]=settings.Get("playDifficulty"),
            ["periodMinutes"]=_careerPlayFixture?1:int.Parse(settings.Get("playPeriod"),CultureInfo.InvariantCulture),
            ["penaltyClock"]=penalty is "2" or "4"?JsonValue.Create(int.Parse(penalty,CultureInfo.InvariantCulture)):JsonValue.Create(penalty),
            ["autoSwitch"]=settings.Get("playAutoSwitch")=="true"};
        string source = Godot.FileAccess.GetFileAsString("res://assets/runtime/career-play.js");
        if (string.IsNullOrWhiteSpace(source)) { view.SetCareerBusy(false, "Движок матча не найден."); return false; }
        _careerBusy = true; view.SetCareerBusy(true, "Подготовка льда… Это может занять несколько секунд.");
        var repository = _careers; string text = request.ToJsonString(); uint seed = _quickSmokeSeed ?? CareerSimulationKernel.NewSeed();
        InteractiveShootoutKernel? kernel = null; JsonObject? metadata = null, initial = null; CareerSaveRepository.Loaded? fresh = null; string? error = null;
        try { await JsThread.Run(()=> {
            fresh = repository.Load(slot.Id);
            if (fresh.Revision != slot.Revision) throw new InvalidOperationException("Карьера уже изменена; откройте её заново.");
            kernel = InteractiveShootoutKernel.Career(source, fresh.State.ToJsonString(), text, seed); metadata = kernel.Metadata(); initial = kernel.Snapshot();
        }); } catch (Exception e) { error = e.Message; }
        var done = new TaskCompletionSource<bool>();
        Callable.From(() =>
        {
            if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || IsQueuedForDeletion()) { done.TrySetResult(false); return; }
            _careerBusy = false;
            if (!GodotObject.IsInstanceValid(view) || _saveView != view) { done.TrySetResult(false); return; }
            if (kernel == null || metadata == null || initial == null || fresh == null) { view.SetCareerBusy(false, "Не удалось подготовить матч: " + error); done.TrySetResult(false); return; }
            try
            {
                _careerPlayKernel = kernel; _careerPlaySlot = fresh; _careerPlaySave = null; _careerPlayMessage = null;
                _careerPeriod = new InteractivePeriod(kernel, metadata, initial, match: true, career: true);
                _careerPeriod.Closed += CloseCareerPlay; _careerPeriod.CareerFinished += SaveCareerPlay;
                view.SetCareerBusy(false, ""); view.Hide(); AddChild(_careerPeriod); done.TrySetResult(true);
            }
            catch (Exception e) { _careerPeriod = null; _careerPlayKernel = null; view.Show(); view.SetCareerBusy(false, "Не удалось открыть матч: " + e.Message); done.TrySetResult(false); }
        }).CallDeferred();
        return await done.Task;
    }
    /// <summary>The final siren: one atomic save through the original commitUserResult.</summary>
    private void SaveCareerPlay()
    {
        if (_careerPlayKernel == null || _careerPlaySlot == null || _careerPlaySave != null) return;
        var kernel = _careerPlayKernel; var slot = _careerPlaySlot; var repository = _careers; var period = _careerPeriod;
        _careerBusy = true;
        _careerPlaySave = JsThread.Run(()=>
        {
            CareerPlayedMatch.Saved? saved = null; string? error = null;
            try { saved = CareerPlayedMatch.Commit(repository, slot.Id, slot.Revision, kernel, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()); }
            catch (Exception e) { error = e.Message; }
            Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(this)) return;
                _careerBusy = false;
                _careerPlayMessage = saved != null ? "Матч и игровой день сохранены." + (saved.Recordings > 0 ? $" Записей голов с площадки: {saved.Recordings}." : "") : "Результат не сохранён: " + error;
                if (period != null && GodotObject.IsInstanceValid(period)) period.SetCareerSaved(saved != null, saved != null ? "Результат сохранён в карьеру" : "Результат не сохранён: " + error);
            }).CallDeferred();
        });
    }
    private void CloseCareerPlay()
    {
        if (_careerPeriod == null || (_careerPlaySave != null && !_careerPlaySave.IsCompleted) || _careerBusy) return;
        RemoveChild(_careerPeriod); _careerPeriod.QueueFree(); _careerPeriod = null;
        var slot = _careerPlaySlot; string message = _careerPlayMessage ?? "Матч не завершён: результат не записан, сегодняшний матч можно сыграть снова.";
        _careerPlayKernel = null; _careerPlaySlot = null; _careerPlaySave = null; _careerPlayMessage = null;
        var view = _saveView; if (view == null) { RefreshCareers(); return; }
        view.Show();
        string page = view.CurrentPage, player = view.SelectedPlayer; int lineupSlot = view.SelectedLineupSlot, scroll = view.ScrollOffset; var form = view.ManagementForm; var leaders = view.LeadersView;
        CloseSaveView(); RefreshCareers();
        if (slot != null) OpenCareer(slot.Id);
        _saveView?.RestoreCareerView(page, player, lineupSlot, scroll, form, leaders, message, false);
    }
    private void DeleteCareer()
    {
        if (_selectedCareer == null) return;
        try { if (_selectedCareer.Damaged) _careers.DeleteDamaged(_selectedCareer.Id); else _careers.Delete(_selectedCareer.Id, _selectedCareer.Revision); _saveStatus.Text = "Карьера удалена."; }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось удалить слот: " + e.Message; }
        _selectedCareer = null; RefreshCareers();
    }
    private void RestoreCareer()
    {
        if (_selectedCareer == null) return;
        try { _careers.RestoreDamaged(_selectedCareer.Id); _saveStatus.Text = "Предыдущая версия слота восстановлена."; }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось восстановить слот: " + e.Message; }
        _selectedCareer = null; RefreshCareers();
    }
    private void RefreshCopies()
    {
        foreach (Node child in _copyList.GetChildren()) { _copyList.RemoveChild(child); child.QueueFree(); }
        try
        {
            var entries = _copies.List();
            if (entries.Count > 0) _copyList.AddChild(Label($"СОХРАНЁННЫЕ КОПИИ · {entries.Count}", 12, Ice, true));
            foreach (var entry in entries)
            {
                var row = new HFlowContainer(); _copyList.AddChild(row);
                var open = Button(entry.Name); open.Name = "CopyOpen_" + entry.Id; open.ClipText = true; open.CustomMinimumSize = new Vector2(120, 32); open.Disabled = entry.Damaged; row.AddChild(open);
                open.Pressed += () => OpenCopy(entry.Id);
                if (!entry.Damaged)
                {
                    var promote = PrimaryButton("В карьеру", Accent); promote.Name = "CopyToCareer_" + entry.Id; row.AddChild(promote);
                    promote.Pressed += () => PromoteCopyToCareer(entry.Id, entry.Name);
                    var rename = Button("Переименовать"); rename.Name = "CopyRename_" + entry.Id; row.AddChild(rename);
                    rename.Pressed += () => { _selectedCopy = entry.Id; _renameText.Text = entry.Name; PopupSized(_renameCopy, this); };
                }
                var delete = Button("Удалить"); delete.Name = "CopyDelete_" + entry.Id; row.AddChild(delete);
                delete.Pressed += () => { _selectedCopy = entry.Id; PopupSized(_deleteCopy, this); };
            }
        }
        catch (Exception e) when (CopyError(e)) { _copyList.AddChild(Label("Не удалось прочитать копии: " + e.Message, 12, Accent)); }
    }
    private void OpenCopy(string id)
    {
        try { InspectText(_copies.Read(id)); }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось открыть копию: " + e.Message; RefreshCopies(); }
    }
    private CoachingManagement.Resources? TryLoadCoachResources()
    {
        try
        {
            string raw = Godot.FileAccess.GetFileAsString("res://assets/reference/coaches.json");
            return string.IsNullOrEmpty(raw) ? null : new CoachingManagement.Resources(JsonNode.Parse(raw)!.AsObject());
        }
        catch { return null; }
    }
    private void RunAutoImportLegacySaves()
    {
        try
        {
            string? docs = null, downloads = null;
            try { docs = OS.GetSystemDir(OS.SystemDir.Documents); } catch { }
            try { downloads = OS.GetSystemDir(OS.SystemDir.Downloads); } catch { }
            var dirs = LegacySaveImporter.DefaultHandoffDirectories(docs, downloads);
            string indexPath = ProjectSettings.GlobalizePath("user://legacy-auto-import.json");
            var report = LegacySaveImporter.ScanAndImport(_careers, dirs, indexPath, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), TryLoadCoachResources());
            if (report.Imported > 0)
            {
                RefreshCareers();
                _saveStatus.Text = $"Автоматически перенесено сохранений из старой версии: {report.Imported} ({string.Join(", ", report.Names.Take(3))}{(report.Names.Count > 3 ? "…" : "")}).";
            }
        }
        catch
        {
            // Scoped storage or missing folders must never block the career screen.
        }
    }
    private void ImportFileToCareer(string path)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file == null) { _saveStatus.Text = "Не удалось открыть файл. Оригинал не изменён."; return; }
        if (file.GetLength() > LegacySaveImporter.MaxBytes) { _saveStatus.Text = "Файл слишком велик (максимум 32 МБ)."; return; }
        string name = Path.GetFileNameWithoutExtension(path).Trim();
        ImportTextToCareer(file.GetAsText(), name.Length > 0 ? name : null, openAfter: true);
    }
    private void PromoteCopyToCareer(string id, string name)
    {
        try { ImportTextToCareer(_copies.Read(id), name, openAfter: true); }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось перенести копию: " + e.Message; RefreshCopies(); }
    }
    private void ImportTextToCareer(string text, string? preferredName = null, bool openAfter = false)
    {
        try
        {
            var loaded = LegacySaveImporter.ImportText(_careers, text, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), TryLoadCoachResources(), preferredName);
            RefreshCareers();
            _saveStatus.Text = "Сохранение импортировано.";
            if (openAfter)
            {
                if (_saveView != null) CloseSaveView();
                OpenCareer(loaded.Id);
            }
        }
        catch (Exception e) when (CopyError(e))
        {
            _saveStatus.Text = "Не удалось импортировать карьеру: " + e.Message;
        }
    }
    private void CopyFile(string path)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file == null) { _saveStatus.Text = "Не удалось открыть файл. Оригинал не изменён."; return; }
        if (file.GetLength() > PreviewCopyRepository.MaxBytes) { _saveStatus.Text = "Файл слишком велик (максимум 32 МБ)."; return; }
        try
        {
            string name = Path.GetFileNameWithoutExtension(path).Trim();
            if (name.Length > 48) name = name[..48];
            if (name.Length == 0) name = "Копия карьеры";
            _copies.Add(file.GetAsText(), name);
            _saveStatus.Text = "Копия сохранена. Нажмите «В карьеру», чтобы перенести её в игровой слот."; RefreshCopies();
        }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось создать копию: " + e.Message; }
    }
    private void DeleteSelectedCopy()
    {
        if (_selectedCopy == null) return;
        try { _copies.Delete(_selectedCopy); _saveStatus.Text = "Копия удалена."; }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось удалить копию: " + e.Message; }
        _selectedCopy = null; RefreshCopies();
    }
    private void RenameSelectedCopy()
    {
        if (_selectedCopy == null) return;
        try { _copies.Rename(_selectedCopy, _renameText.Text); _saveStatus.Text = "Копия переименована."; }
        catch (Exception e) when (CopyError(e)) { _saveStatus.Text = "Не удалось переименовать копию: " + e.Message; }
        _selectedCopy = null; RefreshCopies();
    }
    private void InspectFile(string path)
    {
        using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
        if (file == null) { _saveStatus.Text = "Не удалось открыть файл. Оригинал не изменён."; return; }
        // Bound memory consumption on malformed or accidentally selected large files.
        if (file.GetLength() > 32 * 1024 * 1024) { _saveStatus.Text = "Файл слишком велик для просмотра (максимум 32 МБ)."; return; }
        InspectText(file.GetAsText());
    }
    private bool InspectText(string text, CareerSaveRepository.Loaded? slot = null)
    {
        if (!HockeyManagerSimulator.Game.LegacySaveEnvelope.TryRead(text, out var save) || save == null)
        { _saveStatus.Text = "Это не распознанное сохранение карьеры. Файл не изменён."; return false; }
        LegacyStandingsPreview view;
        try { view = new LegacyStandingsPreview(save, slot != null); }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        { _saveStatus.Text = "Не удалось прочитать таблицу: " + e.Message; return false; }
        _saveStatus.Text = slot == null
            ? "Сохранение открыто для просмотра. Нажмите «Импортировать в карьеру», чтобы продолжить игру."
            : "";
        _saveView = view; _scroll.Hide(); AddChild(view);
        view.Closed += CloseSaveView;
        if (slot != null) view.CareerAction += (action, args) => RunCareerStep(slot, view, action, args);
        if (slot != null) view.SavesRequested += () => OpenSavesSheet(slot.Id);
        if (slot == null) view.ImportRequested += () => ImportTextToCareer(text, openAfter: true);
        return true;
    }
    private void OpenGeneratedSchedule()
    {
        if (_mine == null || _generatedSchedule != null) return;
        try
        {
            var generated = BuiltInSeason.Generate(_teams);
            _generatedSchedule = new GeneratedScheduleView(BuiltInSeason.AsCalendarState(_teams, _mine.Id, generated));
            _scroll.Hide(); AddChild(_generatedSchedule); _generatedSchedule.Closed += CloseGeneratedSchedule;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException)
        { _hint.Text = "Не удалось сформировать календарь: " + e.Message; }
    }
    private void CloseGeneratedSchedule()
    {
        if (_generatedSchedule == null) return;
        RemoveChild(_generatedSchedule); _generatedSchedule.QueueFree(); _generatedSchedule = null; _scroll.Show(); _generateSchedule?.GrabFocus();
    }
    internal bool GeneratedLayoutIsVisible() => _generatedSchedule != null && _generatedSchedule.LayoutIsVisible();
    internal bool ShowGeneratedForSmoke()
    {
        _mine = _teams.FirstOrDefault(); OpenGeneratedSchedule(); return _generatedSchedule != null;
    }
    private void OpenSavesSheet(string currentId)
    {
        if (_saveView == null || _careerBusy || GetNodeOrNull("CareerSavesSheet") != null) return;
        var sheet = new CareerSavesSheet(_careers, currentId); AddChild(sheet);
        sheet.LoadRequested += id => { if (_careerBusy) return; CloseSaveView(); if (_saveView == null) OpenCareer(id); };
        sheet.ExitRequested += CloseSaveView;
        sheet.Closed += () => RefreshCareers();
    }
    private string? _savesSmokeTemp;
    /// <summary>Fresh career in a temporary folder, «Сохранения» opened and «Сделать копию» pressed: two slots, the copy named like state.ts.</summary>
    internal bool ShowSavesFixtureForSmoke()
    {
        string temp = Path.Combine(OS.GetUserDataDir(), "smoke-saves-" + Guid.NewGuid().ToString("N")); var previous = _careers; _savesSmokeTemp = temp;
        try
        {
            _careers = new CareerSaveRepository(temp); _mine = _teams[0]; CreateCareer(); if (_saveView == null || !OpenSavesForSmoke()) return false;
            if (GetNodeOrNull("CareerSavesSheet") is not CareerSavesSheet sheet || sheet.FindChild("SaveCopyCurrent", true, false) is not Godot.Button copy) return false;
            copy.EmitSignal(Godot.Button.SignalName.Pressed);
            var slots = _careers.List(); if (slots.Count != 2 || !slots.Any(x => x.Name.EndsWith(" (копия)", StringComparison.Ordinal))) return false;
            // the header's «Сохранения» (SaveIndicator) opens the same sheet
            RemoveChild(sheet); sheet.QueueFree();
            if (_saveView?.FindChild("CareerSavesButton", true, false) is not Godot.Button headSaves) return false;
            headSaves.EmitSignal(Godot.Button.SignalName.Pressed); if (GetNodeOrNull("CareerSavesSheet") == null) return false;
            return CareerSavesSheet.CopyName("Клуб (копия)") == "Клуб (копия 2)" && CareerSavesSheet.CopyName("Клуб (копия 2)") == "Клуб (копия 3)";
        }
        finally { _careers = previous; }
    }
    internal void CleanupSavesFixtureForSmoke()
    {
        if (GetNodeOrNull("CareerSavesSheet") is Node sheet) { RemoveChild(sheet); sheet.QueueFree(); }
        CloseSaveView(); if (_savesSmokeTemp != null && Directory.Exists(_savesSmokeTemp)) Directory.Delete(_savesSmokeTemp, true); _savesSmokeTemp = null;
    }
    internal bool OpenSavesForSmoke() { if (_saveView == null) return false; _saveView.OpenMoreSheetForSmoke(); if (_saveView.FindChild("CareerMoreSaves", true, false) is not Godot.Button b) return false; b.EmitSignal(Godot.Button.SignalName.Pressed); return GetNodeOrNull("CareerSavesSheet") != null; }
    private void CloseSaveView()
    {
        if (_saveView == null || _careerBusy) return;
        RemoveChild(_saveView); _saveView.QueueFree(); _saveView = null; _scroll.Show(); _inspectSave?.GrabFocus();
    }
    private void BuildQuick(VBoxContainer content)
    {
        content.AddChild(Label(_kind == ScreenKind.Shootout
            ? "Выберите два клуба и бейте сами — или доверьте серию компьютеру."
            : "Выберите два клуба: выйдите на лёд сами или посмотрите матч со стороны.", 13, Muted));
        Action applyWho = () => { };
        if (_kind == ScreenKind.Friendly)
        {
            // QuickPlay.tsx «Кто играет»: «Игрок против бота» / «Боты против ботов» (the full match only).
            var who = new VBoxContainer { Name = "QuickControl" }; who.AddThemeConstantOverride("separation", 4); content.AddChild(who);
            who.AddChild(Label("Кто играет", 12, Muted));
            var whoRow = new HFlowContainer(); whoRow.AddThemeConstantOverride("h_separation", 8); whoRow.AddThemeConstantOverride("v_separation", 8); who.AddChild(whoRow);
            var whoNote = Label("Обе команды под управлением ИИ. Вы смотрите матч, ставите паузу, меняете вид и смотрите повторы.", 11, Muted); whoNote.Name = "QuickSpectatorNote"; whoNote.Visible = false;
            foreach (bool watch in new[] { false, true })
            {
                var b = Button(watch ? "Боты против ботов" : "Игрок против бота", !watch); b.Name = "QuickSpectator_" + (watch ? "true" : "false"); whoRow.AddChild(b);
                bool value = watch; b.Pressed += () => { _spectator = value; applyWho(); };
            }
            who.AddChild(whoNote);
        }
        _selection = new VBoxContainer(); content.AddChild(_selection);
        _hint = Label("Выберите свой клуб", 12, Muted); content.AddChild(_hint);
        var playActions = new VBoxContainer { Name = "QuickActions" }; playActions.AddThemeConstantOverride("separation", 6); content.AddChild(playActions);
        SeasonalTheme.AddVenuePicker(playActions, _kind == ScreenKind.Shootout ? "ShootoutVenuePicker" : "FriendlyVenuePicker");
        var playPrimaryRow = new HFlowContainer(); playPrimaryRow.AddThemeConstantOverride("h_separation", 8); playPrimaryRow.AddThemeConstantOverride("v_separation", 8); playActions.AddChild(playPrimaryRow);
        if (_kind == ScreenKind.Friendly)
        {
            _matchStart = Button("Играть матч"); _matchStart.Name = "StartPlayedMatch"; MakePrimary(_matchStart, Accent); _matchStart.CustomMinimumSize = new Vector2(180, 46); _matchStart.SizeFlagsHorizontal = SizeFlags.ExpandFill; _matchStart.Disabled = true; playPrimaryRow.AddChild(_matchStart);
            _matchStart.Pressed += () => { if (!_quickBusy) _quickTask = RunPeriod(_periodFixture, true); };
        }
        var start = Button(_kind == ScreenKind.Shootout ? "Играть серию буллитов" : "Играть один период"); start.Name = "StartMatch"; MakePrimary(start); start.CustomMinimumSize = new Vector2(180, 46); start.SizeFlagsHorizontal = SizeFlags.ExpandFill; start.Disabled = true; playPrimaryRow.AddChild(start);
        _interactiveStart = start;
        start.Pressed += () => { if (!_quickBusy) _quickTask = _kind == ScreenKind.Shootout ? RunInteractive() : RunPeriod(_periodFixture); };
        var playSimRow = new HFlowContainer(); playSimRow.AddThemeConstantOverride("h_separation", 8); playSimRow.AddThemeConstantOverride("v_separation", 8); playActions.AddChild(playSimRow);
        _quickSimulate = Button(_kind == ScreenKind.Shootout ? "Симулировать серию буллитов" : "Быстро симулировать матч"); _quickSimulate.Name = "QuickSimulate"; _quickSimulate.SizeFlagsHorizontal = SizeFlags.ExpandFill; _quickSimulate.Disabled = true; playSimRow.AddChild(_quickSimulate);
        _quickSimulate.Pressed += () => { if (!_quickBusy) _quickTask = RunQuick(false); };
        _quickWatch = Button("Симулировать и смотреть"); _quickWatch.Name = "QuickWatch"; _quickWatch.SizeFlagsHorizontal = SizeFlags.ExpandFill; _quickWatch.Disabled = true; playSimRow.AddChild(_quickWatch);
        _quickWatch.Pressed += () => { if (!_quickBusy) _quickTask = RunQuick(true); };
        playActions.AddChild(Label(_kind == ScreenKind.Shootout
            ? "Серия не сохраняется и не влияет на карьеру."
            : "Длина периода, сложность и автосмена — в настройках. Результат не сохраняется.", 11, Muted));
        var sides = new HBoxContainer(); content.AddChild(sides);
        var home = Button(_kind == ScreenKind.Shootout ? "Вы бьёте первыми" : "Вы дома", true);
        var away = Button(_kind == ScreenKind.Shootout ? "Первым бьёт соперник" : "Вы в гостях");
        home.SizeFlagsHorizontal = SizeFlags.ExpandFill; away.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        home.Pressed += () => { _away = false; ResetKits(); home.AddThemeStyleboxOverride("normal", Box(new Color(Ice.R, Ice.G, Ice.B, .15f), Ice)); away.AddThemeStyleboxOverride("normal", Box(Panel2, Line)); RefreshSelection(); };
        away.Pressed += () => { _away = true; ResetKits(); away.AddThemeStyleboxOverride("normal", Box(new Color(Ice.R, Ice.G, Ice.B, .15f), Ice)); home.AddThemeStyleboxOverride("normal", Box(Panel2, Line)); RefreshSelection(); };
        sides.AddChild(home); sides.AddChild(away);
        _kits = new VBoxContainer { Name = "UniformPicker" }; content.AddChild(_kits);
        _shooterBox = new VBoxContainer { Name = "ShooterPicker" }; content.AddChild(_shooterBox);
        var picker = PanelBox(content, "Выберите клуб");
        BuildLeaguePicker(picker);
        BuildGrid(picker);
        applyWho = () =>
        {
            foreach (bool watch in new[] { false, true })
                if (content.FindChild("QuickSpectator_" + (watch ? "true" : "false"), true, false) is Godot.Button b)
                {
                    bool on = watch == _spectator;
                    b.AddThemeStyleboxOverride("normal", Box(on ? new Color(Ice.R, Ice.G, Ice.B, .15f) : Panel2, on ? Ice : Line));
                    b.AddThemeColorOverride("font_color", on ? Ice : Muted);
                }
            if (content.FindChild("QuickSpectatorNote", true, false) is Control note) note.Visible = _spectator;
            home.Text = _spectator ? "Команда 1 дома" : "Вы дома"; away.Text = _spectator ? "Команда 1 в гостях" : "Вы в гостях";
            start.Visible = !_spectator; // a single period stays the player's
            if (_matchStart != null) _matchStart.Text = _spectator ? "Смотреть матч (боты против ботов)" : "Играть матч";
            RefreshSelection();
        };
        RefreshGrid(); RefreshSelection();
    }
    /* ---- leagues: the built-in one and the user's mods (user://mods) ---- */
    private VBoxContainer? _leagueBox; private Label? _leagueSummary, _leagueStatus; private OptionButton? _conferenceChoice;
    private FileDialog? _modDialog, _modFallbackDialog; private ConfirmationDialog? _removeModConfirm; private AcceptDialog? _modAlert; private string _leagueMessage = "";
    private bool _modAlertEnabled => OS.GetCmdlineUserArgs().Length == 0;
    private void ShowModAlert(string title, string text)
    {
        if (!_modAlertEnabled || _modAlert == null || !IsInsideTree()) return;
        _modAlert.Title = title; _modAlert.DialogText = text;
        if (_modAlert.GetLabel() is Label lbl)
        {
            lbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            lbl.CustomMinimumSize = new Vector2((float)Math.Min(480, Math.Max(240, Size.X - 72)), 0);
        }
        _modAlert.PopupCentered(new Vector2I((int)Math.Min(540, Math.Max(300, Size.X - 32)), (int)Math.Min(300, Math.Max(200, Size.Y - 32))));
    }
    private static void RequestStorageAccessIfAndroid()
    {
        if (!OS.HasFeature("android")) return;
        try { OS.RequestPermissions(); } catch { }
    }
    private const string AndroidAppModsDir = "/storage/emulated/0/Android/data/com.clubgames.hockeymanager.godotpreview/files/mods";
    private void OpenModPicker()
    {
        RequestStorageAccessIfAndroid();
        if (OS.HasFeature("mobile") && DisplayServer.HasFeature(DisplayServer.Feature.NativeDialogFile))
        {
            // Keep empty filters on Android: OEM pickers (e.g. OriginOS / HyperOS) can cancel on "*.*"/"*.zip".
            var err = DisplayServer.FileDialogShow(
                "Мод игры (.zip)",
                "",
                "",
                false,
                DisplayServer.FileDialogMode.OpenFile,
                Array.Empty<string>(),
                Callable.From<bool, string[], int>((status, paths, filter) =>
                {
                    CallDeferred(MethodName.OnNativeModPicked, status, paths, filter);
                }));
            if (err == Error.Ok) return;
            _leagueMessage = $"Системный выбор файла недоступен ({err}). Открыт встроенный обзор.";
        }
        OpenFallbackModBrowser();
    }
    private void OnNativeModPicked(bool status, string[] paths, int filter)
    {
        if (!status || paths == null || paths.Length == 0)
        {
            // Android OEM pickers sometimes return status=False / empty list even after picking a file.
            // Auto-check common folders right away so the user can install with one tap instead of hitting a dead end.
            var (found, denied) = FindDeviceMods();
            if (found.Count > 0)
            {
                _leagueMessage = $"Системный выбор не передал файл, но найдено архивов в памяти: {found.Count}.";
                RefreshLeaguePicker();
                ShowFoundModsDialog(found);
                return;
            }
            string info = $"status={status}, файлов={paths?.Length ?? 0}, фильтр={filter}";
            string permHint = denied
                ? "\n\nНа Android 11+ включите разрешение «Доступ ко всем файлам» (Настройки → Приложения → Hockey Manager → Разрешения), затем нажмите «Из Загрузок»."
                : "\n\nПоложите .zip в Download/HockeyManagerMods, Download/Telegram или " + AndroidAppModsDir + " и нажмите «Из Загрузок», либо нажмите «Встроенный выбор».";
            _leagueMessage = $"Системный выбор не передал файл ({info}).{permHint}";
            RefreshLeaguePicker();
            ShowModAlert("Файл не выбран", _leagueMessage);
            return;
        }
        InstallModArchive(paths[0]);
    }
    private void OpenFallbackModBrowser()
    {
        RequestStorageAccessIfAndroid();
        if (_modFallbackDialog == null) return;
        if (OS.HasFeature("android"))
        {
            foreach (var start in new[] { "/storage/emulated/0/Download/HockeyManagerMods", "/storage/emulated/0/Download", AndroidAppModsDir, "/storage/emulated/0" })
            {
                try { if (Directory.Exists(start)) { _modFallbackDialog.CurrentDir = start; break; } } catch { }
            }
        }
        _modFallbackDialog.PopupCenteredRatio(.88f);
    }
    private List<string> Conferences() => _teams.Select(t => t.Conference).Where(c => c.Length > 0).Distinct().ToList();
    private void RebuildConferences()
    {
        if (_conferenceChoice == null) return;
        _conferenceChoice.Clear(); _conferenceChoice.AddItem("Все"); foreach (var c in Conferences()) _conferenceChoice.AddItem(c);
        _conference = ""; _conferenceChoice.Select(0); RefreshConferenceSegments();
    }
    private string LeagueSummary()
    {
        try
        {
            var r = LeagueCatalog.NormalizedRoster();
            string league = (string?)r["leagueName"] ?? "", farm = (string?)r["farmName"] ?? "", season = (string?)r["season"] ?? "";
            static string Plural(int n, string one, string few, string many) => n % 10 == 1 && n % 100 != 11 ? one : n % 10 is >= 2 and <= 4 && (n % 100 < 12 || n % 100 > 14) ? few : many;
            int players = _teams.Sum(t => t.Players.Count);
            return $"Лига «{league}» · фарм-лига «{farm}» · сезон {season} · {_teams.Count} {Plural(_teams.Count, "команда", "команды", "команд")} · {players} {Plural(players, "игрок", "игрока", "игроков")}";
        }
        catch (Exception e) when (ModError(e)) { return "Лига: " + e.Message; }
    }
    private void BuildLeaguePicker(VBoxContainer parent)
    {
        _leagueBox = new VBoxContainer { Name = "LeaguePicker", SizeFlagsHorizontal = SizeFlags.ExpandFill }; _leagueBox.AddThemeConstantOverride("separation", 4); parent.AddChild(_leagueBox);
        _modAlert = new AcceptDialog { Title = "Мод", OkButtonText = "Понятно" };
        if (_modAlert.GetLabel() is Label modLbl) modLbl.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (OS.HasFeature("mobile"))
        {
            var scanAction = _modAlert.AddButton("Из Загрузок", true, "scan");
            scanAction.Pressed += () => { _modAlert.Hide(); ScanDeviceMods(); };
            var browseAction = _modAlert.AddButton("Встроенный выбор", false, "browse");
            browseAction.Pressed += () => { _modAlert.Hide(); OpenFallbackModBrowser(); };
        }
        AddChild(_modAlert);
        _modDialog = new FileDialog { Title = "Мод игры (.zip)", FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem, UseNativeDialog = false };
        _modDialog.AddFilter("*.zip", "Мод (ZIP)");
        AddChild(_modDialog);
        _modDialog.FileSelected += InstallModArchive;
        _modFallbackDialog = new FileDialog { Title = "Выберите мод (.zip)", FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem, UseNativeDialog = false };
        _modFallbackDialog.AddFilter("*.zip,*.ZIP", "Мод (ZIP)");
        AddChild(_modFallbackDialog);
        _modFallbackDialog.FileSelected += InstallModArchive;
        _removeModConfirm = new ConfirmationDialog { Title = "Удалить мод?", DialogText = "Файлы мода будут удалены из памяти приложения. Карьеры, начатые в нём, останутся, но без его эмблем.", OkButtonText = "Удалить", CancelButtonText = "Отмена" };
        AddChild(_removeModConfirm); _removeModConfirm.Confirmed += RemoveCurrentMod;
        RefreshLeaguePicker();
    }
    private void RefreshLeaguePicker()
    {
        if (_leagueBox == null) return;
        foreach (Node child in _leagueBox.GetChildren()) { _leagueBox.RemoveChild(child); child.QueueFree(); }
        var choices = LeagueCatalog.Choices(); string current = LeagueCatalog.CurrentId;
        var row = new HFlowContainer(); row.AddThemeConstantOverride("h_separation", 8); row.AddThemeConstantOverride("v_separation", 8); _leagueBox.AddChild(row);
        var option = new OptionButton { Name = "LeagueChoice", SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(220, 32), FitToLongestItem = false, ClipText = true };
        for (int i = 0; i < choices.Count; i++) { option.AddItem(choices[i].BuiltIn ? choices[i].Name + " · встроенная" : choices[i].Name); if (choices[i].Id == current) option.Select(i); }
        option.ItemSelected += i => { if (i < 0 || i >= choices.Count || choices[(int)i].Id == LeagueCatalog.CurrentId) return; LeagueCatalog.Select(choices[(int)i].Id); _leagueMessage = ""; ReloadLeague(); };
        row.AddChild(option);
        var install = Button("Установить мод…"); install.Name = "InstallMod"; row.AddChild(install); install.Pressed += OpenModPicker;
        if (OS.HasFeature("mobile"))
        {
            var scan = Button("Из Загрузок"); scan.Name = "ScanMods"; row.AddChild(scan); scan.Pressed += ScanDeviceMods;
            var browse = Button("Обзор"); browse.Name = "BrowseMods"; row.AddChild(browse); browse.Pressed += OpenFallbackModBrowser;
        }
        var remove = Button("Удалить мод"); remove.Name = "RemoveMod"; remove.Disabled = LeagueCatalog.IsBuiltIn; remove.Visible = !LeagueCatalog.IsBuiltIn; row.AddChild(remove); remove.Pressed += () => { if (_removeModConfirm != null) PopupSized(_removeModConfirm, this); };
        var choice = choices.FirstOrDefault(c => c.Id == current);
        if (choice != null)
        {
            var meta = string.Join(" · ", new[] { choice.Name, choice.Author, choice.Version }.Where(x => !string.IsNullOrEmpty(x)));
            var title = Label(meta, 13, Muted); title.Name = "LeagueTitle"; title.Visible = !choice.BuiltIn; _leagueBox.AddChild(title);
            if (!string.IsNullOrEmpty(choice.Description)) _leagueBox.AddChild(Label(choice.Description!, 12, Muted));
        }
        try
        {
            var warnings = LeagueCatalog.Warnings;
            if (warnings.Count > 0) { var w = Label($"Предупреждения импорта ({warnings.Count}): " + string.Join("; ", warnings.Take(3)) + (warnings.Count > 3 ? "…" : ""), 11, Accent); w.Name = "LeagueWarnings"; _leagueBox.AddChild(w); }
        }
        catch (Exception e) when (ModError(e)) { _leagueMessage = "Мод не загружен: " + e.Message; }
        install.TooltipText = "Мод — архив .zip с roster.json (и по желанию mod.json, uniforms.json, schedule.json, logos/).";
        _leagueStatus = Label(_leagueMessage, 12, Ice); _leagueStatus.Name = "LeagueStatus"; _leagueStatus.Visible = _leagueMessage.Length > 0; _leagueBox.AddChild(_leagueStatus);
    }
    /// <summary>Re-reads the selected league; a mod that fails to import falls back to the built-in one with the reason shown.</summary>
    private void ReloadLeague()
    {
        try { _teams = LeagueCatalog.Load(); _uniforms = LeagueCatalog.LoadUniforms(); if (_teams.Count < 2) throw new InvalidOperationException("в лиге меньше двух клубов"); }
        catch (Exception e) when (ModError(e))
        {
            _leagueMessage = $"Мод «{LeagueCatalog.CurrentId}» не загружен: {e.Message}. Выбрана встроенная лига.";
            LeagueCatalog.Select(LeagueCatalog.BuiltInId); _teams = LeagueCatalog.Load(); _uniforms = LeagueCatalog.LoadUniforms();
        }
        _mine = null; _opponent = null; _shooters.Clear(); _opponentTab = false; ResetKits();
        RebuildConferences(); RefreshLeaguePicker(); if (_leagueSummary != null) _leagueSummary.Text = LeagueSummary();
        RefreshGrid(); RefreshSelection();
    }
    private (List<string> Found, bool AccessDenied) FindDeviceMods()
    {
        var dirs = new List<string>();
        bool denied = false;
        try { string drop = ProjectSettings.GlobalizePath("user://mods-drop"); Directory.CreateDirectory(drop); dirs.Add(drop); } catch { }
        try { string d = OS.GetSystemDir(OS.SystemDir.Downloads); if (!string.IsNullOrEmpty(d)) { dirs.Add(Path.Combine(d, "HockeyManagerMods")); dirs.Add(d); dirs.Add(Path.Combine(d, "Telegram")); dirs.Add(Path.Combine(d, "VK")); } } catch { }
        try { string doc = OS.GetSystemDir(OS.SystemDir.Documents); if (!string.IsNullOrEmpty(doc)) { dirs.Add(Path.Combine(doc, "Hockey Simulator Manager", "mods")); dirs.Add(doc); } } catch { }
        if (OS.HasFeature("android"))
        {
            try { Directory.CreateDirectory(AndroidAppModsDir); } catch { }
            dirs.Add(AndroidAppModsDir);
            dirs.Add("/storage/emulated/0/Download/HockeyManagerMods");
            dirs.Add("/storage/emulated/0/Download");
            dirs.Add("/storage/emulated/0/Download/Telegram");
            dirs.Add("/storage/emulated/0/Download/VK");
            dirs.Add("/storage/emulated/0/Downloads");
            dirs.Add("/storage/emulated/0/Documents/Hockey Simulator Manager/mods");
            dirs.Add("/storage/emulated/0/Documents");
        }
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var found = new List<string>();
        void ScanDir(string dir, int depth)
        {
            try
            {
                if (!Directory.Exists(dir)) return;
                foreach (var file in Directory.EnumerateFiles(dir))
                {
                    if (!file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) continue;
                    if (seen.Add(file)) found.Add(file);
                }
                if (depth > 0)
                {
                    foreach (var sub in Directory.EnumerateDirectories(dir).Take(24))
                        ScanDir(sub, depth - 1);
                }
            }
            catch (UnauthorizedAccessException) { denied = true; }
            catch { }
        }
        foreach (var dir in dirs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            bool deep = dir.EndsWith("/Download", StringComparison.OrdinalIgnoreCase) || dir.EndsWith("/Downloads", StringComparison.OrdinalIgnoreCase);
            ScanDir(dir, deep ? 1 : 0);
        }
        found = found.OrderByDescending(f => { try { return System.IO.File.GetLastWriteTimeUtc(f); } catch { return DateTime.MinValue; } }).Take(20).ToList();
        return (found, denied);
    }
    private void ShowFoundModsDialog(List<string> found)
    {
        var dlg = new AcceptDialog { Title = "Выберите мод (.zip)", OkButtonText = "Закрыть" };
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(Math.Min(420, Math.Max(260, Size.X - 60)), Math.Min(360, Math.Max(120, found.Count * 46))) };
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; box.AddThemeConstantOverride("separation", 6); scroll.AddChild(box); dlg.AddChild(scroll);
        foreach (var file in found)
        {
            string full = file;
            string parent = Path.GetFileName(Path.GetDirectoryName(full) ?? "") ?? "";
            var btn = Button(string.IsNullOrEmpty(parent) ? Path.GetFileName(full) : $"{Path.GetFileName(full)}  ({parent})");
            btn.Pressed += () => { dlg.QueueFree(); InstallModArchive(full); };
            box.AddChild(btn);
        }
        AddChild(dlg); dlg.Confirmed += () => dlg.QueueFree(); dlg.Canceled += () => dlg.QueueFree();
        dlg.PopupCentered(new Vector2I((int)Math.Min(460, Math.Max(300, Size.X - 32)), (int)Math.Min(480, Math.Max(200, 140 + found.Count * 46))));
    }
    private void ScanDeviceMods()
    {
        RequestStorageAccessIfAndroid();
        var (found, denied) = FindDeviceMods();
        if (found.Count == 0)
        {
            _leagueMessage = denied
                ? "Нет доступа к папке Загрузки на Android 11+. Включите разрешение «Доступ ко всем файлам» (Настройки → Приложения → Hockey Manager → Разрешения) или положите .zip в " + AndroidAppModsDir + " и повторите."
                : "Архивы .zip не найдены. Положите мод в Download, Download/HockeyManagerMods, Download/Telegram или " + AndroidAppModsDir + " и нажмите «Из Загрузок».";
            RefreshLeaguePicker();
            ShowModAlert(denied ? "Нужен доступ к файлам" : "Моды не найдены", _leagueMessage);
            return;
        }
        if (found.Count == 1) { InstallModArchive(found[0]); return; }
        ShowFoundModsDialog(found);
    }
    private void InstallModArchive(string path)
    {
        string temp = ProjectSettings.GlobalizePath("user://mods-incoming.zip");
        string fileLabel = string.IsNullOrEmpty(path) ? "(пустой путь)" : path;
        bool ok = false;
        try
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new System.IO.IOException("системный выбор файла вернул пустой путь.");
            // Godot reads the picked file (also an Android document URI); fall back to System.IO for plain paths.
            var bytes = Godot.FileAccess.GetFileAsBytes(path);
            var openErr = Godot.FileAccess.GetOpenError();
            if ((bytes == null || bytes.Length == 0) && !path.StartsWith("content://", StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(path))
                bytes = System.IO.File.ReadAllBytes(path);
            if (bytes == null || bytes.Length == 0)
                throw new System.IO.IOException($"не удалось прочитать файл (код: {openErr}, байт: 0, путь: {fileLabel}). На телефоне положите .zip в Загрузки (Download/HockeyManagerMods) и нажмите «Из Загрузок».");
            if (bytes.Length < 4 || bytes[0] != (byte)'P' || bytes[1] != (byte)'K')
                throw new InvalidDataException($"выбранный файл не является архивом ZIP (размер: {bytes.Length} байт, первые байты: {BitConverter.ToString(bytes, 0, Math.Min(4, bytes.Length))}).");
            System.IO.File.WriteAllBytes(temp, bytes);
            var result = LeagueCatalog.Library.InstallZip(temp, System.IO.Path.GetFileName(path));
            LeagueCatalog.Invalidate();
            var parts = result.Installed.Select(m => $"«{m.Name}»{(m.Replaced ? " (обновлён)" : "")}").ToList();
            _leagueMessage = (parts.Count > 0 ? "Установлено: " + string.Join(", ", parts) : "Ничего не установлено") + (result.Errors.Count > 0 ? ". Ошибки: " + string.Join("; ", result.Errors) : "");
            if (result.Installed.Count > 0) { LeagueCatalog.Select(result.Installed[0].Id); ok = true; }
        }
        catch (Exception e) { _leagueMessage = $"Мод не установлен ({fileLabel}): {e.Message}"; }
        finally { if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp); }
        ReloadLeague();
        ShowModAlert(ok ? "Мод установлен" : "Мод не установлен", _leagueMessage);
    }
    private void RemoveCurrentMod()
    {
        if (LeagueCatalog.IsBuiltIn) return;
        string id = LeagueCatalog.CurrentId;
        try { LeagueCatalog.Library.Remove(id); _leagueMessage = $"Мод «{id}» удалён."; }
        catch (Exception e) when (ModError(e)) { _leagueMessage = "Не удалось удалить мод: " + e.Message; }
        LeagueCatalog.Invalidate(); LeagueCatalog.Select(LeagueCatalog.BuiltInId); ReloadLeague();
    }
    private void BuildGrid(VBoxContainer parent)
    {
        _grid = new GridContainer { Name = "TeamGrid", Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _grid.AddThemeConstantOverride("h_separation", 6); _grid.AddThemeConstantOverride("v_separation", 6); parent.AddChild(_grid);
    }
    private HBoxContainer? _conferenceSegments;
    private void RefreshConferenceSegments()
    {
        if (_conferenceSegments == null) return;
        foreach (Node child in _conferenceSegments.GetChildren()) { _conferenceSegments.RemoveChild(child); child.QueueFree(); }
        var list = Conferences(); _conferenceSegments.Visible = list.Count > 1;
        for (int i = 0; i <= list.Count; i++)
        {
            string value = i == 0 ? "" : list[i - 1]; int index = i; bool on = value == _conference;
            var b = Button(i == 0 ? "Все" : value); b.Name = "ConferenceSeg_" + i; b.CustomMinimumSize = new Vector2(0, 34);
            // the active segment is filled red, as bg-accent in the original
            b.AddThemeStyleboxOverride("normal", UiTheme.Flat(on ? Accent : new Color(PreviewUi.Panel, .9f), UiTheme.RadiusSmall, 10, 4, on ? Accent : Line, 1));
            b.AddThemeStyleboxOverride("hover", UiTheme.Flat(on ? Accent.Lightened(.1f) : Panel2, UiTheme.RadiusSmall, 10, 4, on ? Accent : new Color(Ice, .4f), 1));
            foreach (string k in new[] { "font_color", "font_focus_color" }) b.AddThemeColorOverride(k, on ? Colors.White : Muted);
            b.Pressed += () => { _conference = value; _conferenceChoice?.Select(index); RefreshGrid(); RefreshConferenceSegments(); };
            _conferenceSegments.AddChild(b);
        }
    }
    private IEnumerable<LeagueCatalog.Team> FilteredTeams() => _teams.Where(t => (_conference.Length == 0 || t.Conference == _conference) && (_query.Length == 0 || $"{t.Name} {t.City} {t.Short}".Contains(_query, StringComparison.OrdinalIgnoreCase)));
    /// <summary>tierOf (Startup.tsx): the top third — favourites, the middle — mid-table, the rest — outsiders.</summary>
    private static (string Label, Color Color) Tier(int rank, int n) => rank <= (int)Math.Ceiling(n / 3.0) ? ("Фаворит", Color.FromHtml("#E5323E")) : rank <= (int)Math.Ceiling(2 * n / 3.0) ? ("Середняк", Color.FromHtml("#8FD8F0")) : ("Аутсайдер", Color.FromHtml("#93A4BC"));
    private void RefreshGrid()
    {
        foreach (Node child in _grid.GetChildren()) { _grid.RemoveChild(child); child.QueueFree(); }
        var teams = FilteredTeams();
        teams = _sort switch { "strength" => teams.OrderByDescending(t => t.Strength), "name" => teams.OrderBy(t => t.Name, StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), false)), "budget" => teams.OrderByDescending(t => t.Budget), _ when _kind == ScreenKind.Career => teams.OrderBy(t => Conferences().IndexOf(t.Conference)), _ => teams.OrderBy(t => t.Name, StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), false)) };
        // «Конференция «Запад»» headers over the groups (career, sorted by conference, no filter), each on its own grid row.
        bool grouped = _kind == ScreenKind.Career && _sort == "conf" && _conference.Length == 0 && Conferences().Count > 1;
        string group = ""; int cells = 0; int columns = Math.Max(1, _grid.Columns);
        foreach (var team in teams)
        {
            if (grouped && team.Conference != group)
            {
                group = team.Conference;
                while (cells % columns != 0) { _grid.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore }); cells++; }
                for (int c = 0; c < columns; c++)
                {
                    var head = c == 0 ? Label($"КОНФЕРЕНЦИЯ «{group.ToUpperInvariant()}»", 11, Muted, true) : new Label();
                    if (c == 0) head.Name = "ConferenceHeader"; head.AutowrapMode = TextServer.AutowrapMode.Off; head.CustomMinimumSize = new Vector2(0, 24); head.VerticalAlignment = VerticalAlignment.Bottom; _grid.AddChild(head); cells++;
                }
            }
            cells++;
            bool selected = (_kind == ScreenKind.Career || !_opponentTab ? _mine : _opponent)?.Id == team.Id;
            var tile = Button("", selected); tile.Name = "Team_" + team.Id; tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var clubCol = Color.FromString(team.PrimaryColor, Ice);
            if (clubCol.Luminance < 0.08f) clubCol = Ice;
            var norm = UiTheme.Flat(selected ? new Color(Ice, .14f) : new Color(Color.FromHtml("#0f1623"), .92f), UiTheme.RadiusSmall, 0, 0, selected ? Ice : new Color(1, 1, 1, .08f), 1);
            norm.BorderWidthLeft = 3;
            var hov = UiTheme.Flat(selected ? new Color(Ice, .20f) : UiTheme.Raised, UiTheme.RadiusSmall, 0, 0, selected ? Ice : new Color(Ice, .55f), 1);
            hov.BorderWidthLeft = 3;
            tile.AddThemeStyleboxOverride("normal", norm);
            tile.AddThemeStyleboxOverride("hover", hov);
            var stripe = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            stripe.AddThemeStyleboxOverride("panel", UiTheme.Flat(selected ? Ice : clubCol, 0, 0, 0)); tile.AddChild(stripe);
            stripe.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide); stripe.OffsetRight = 3;
            var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; row.AddThemeConstantOverride("separation", 10); tile.AddChild(row); row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); row.OffsetLeft = 12; row.OffsetRight = -10;
            var logo = Logo(team, 32); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(logo);
            var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; info.AddThemeConstantOverride("separation", 0); row.AddChild(info);
            bool career = _kind == ScreenKind.Career;
            var name = Label(career ? team.Name : team.Short, 15, Text, true); name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; name.AutowrapMode = TextServer.AutowrapMode.Off; info.AddChild(name);
            var city = Label(team.City, 11, Muted); city.ClipText = true; city.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; city.AutowrapMode = TextServer.AutowrapMode.Off; info.AddChild(city);
            if (career)
            {
                // Startup.tsx club card: the tier in its colour · players (+ farm) · budget · strength rank.
                int rank = 1 + _teams.Count(t => t.Id != team.Id && t.Strength > team.Strength); var tier = Tier(rank, _teams.Count);
                int farm = team.Players.Count(p => p.InFarm);
                var line = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; line.AddThemeConstantOverride("separation", 0); info.AddChild(line);
                var tierLabel = Label(tier.Label, 11, tier.Color); tierLabel.AutowrapMode = TextServer.AutowrapMode.Off; tierLabel.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; line.AddChild(tierLabel);
                var rest = Label($" · {team.Players.Count - farm} игр.{(farm > 0 ? $" + {farm} ВЛ" : "")} · бюджет {CareerChrome.Money(team.Budget)} · №{rank}", 11, Muted); rest.AutowrapMode = TextServer.AutowrapMode.Off; rest.ClipText = true; rest.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; line.AddChild(rest);
            }
            var strength = Chip(team.Strength.ToString(), team.Strength >= 80 ? Gold : Ice); strength.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; strength.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(strength);
            tile.CustomMinimumSize = new Vector2(0, career ? 70 : 58);
            tile.Pressed += () => { ResetKits(); if (_kind == ScreenKind.Career || !_opponentTab) { _mine = team; _shooters.Clear(); if (_kind != ScreenKind.Career && _opponent == null) _opponentTab = true; } else _opponent = team; RefreshGrid(); RefreshSelection(); };
            _grid.AddChild(tile);
        }
    }
    private void RefreshSelection()
    {
        if (_kind == ScreenKind.Career)
        {
            if (_generateSchedule != null) _generateSchedule.Disabled = _mine == null;
            if (_createCareer != null) _createCareer.Disabled = _mine == null;
            RefreshStartBar();
            foreach (Node child in _details.GetChildren()) { _details.RemoveChild(child); child.QueueFree(); }
            if (_mine == null) { _details.AddChild(Label("Выберите клуб — здесь появится его состав.", 13, Muted)); return; }
            var heading = new HBoxContainer(); _details.AddChild(heading); heading.AddChild(Logo(_mine, 56));
            var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; heading.AddChild(texts);
            texts.AddChild(Label(_mine.Name.ToUpperInvariant(), 21, Text, true)); texts.AddChild(Label($"{_mine.City} · {_mine.Conference} · {_mine.Division}", 12, Muted));
            texts.AddChild(Label($"Сила {_mine.Strength} · бюджет {_mine.Budget / 1_000_000:N0} млн ₽ · игроков {_mine.Players.Count}", 12, Ice));
            int rank = 1 + _teams.Count(t => t.Id != _mine.Id && t.Strength > _mine.Strength);
            _details.AddChild(Label($"СИЛА СОСТАВА · №{rank} В ЛИГЕ", 15, Text, true));
            foreach (var group in new[] { ("Атака", new[] { "Ц", "ЛК", "ПК" }, 9), ("Оборона", new[] { "ЛЗ", "ПЗ", "З" }, 6), ("Вратарь", new[] { "В", "G" }, 1) })
            {
                var ratings = _mine.Players.Where(p => !p.InFarm && group.Item2.Contains(p.Position)).OrderByDescending(p => p.Overall).Take(group.Item3).ToArray();
                int score = ratings.Length == 0 ? 0 : (int)Math.Floor(ratings.Average(p => p.Overall) + .5);
                _details.AddChild(Label($"{group.Item1}    {score}", 12, Ice));
            }
            var main = _mine.Players.Where(p => !p.InFarm).ToArray();
            double age = main.Length == 0 ? 0 : Math.Floor(main.Average(p => p.Age) * 10 + .5) / 10;
            _details.AddChild(Label($"Игроков: {main.Length} + {_mine.Players.Count(p => p.InFarm)} ВЛ · Средний возраст: {age:F1} · Молодёжь U23: {main.Count(p => p.Age <= 23)}", 12, Muted));
            _details.AddChild(Label("ТРЕНЕРСКИЙ ШТАБ", 15, Text, true));
            foreach (var coach in _mine.Coaches.OrderByDescending(c => c.Role == "head"))
                _details.AddChild(Label($"{coach.Name} · {(coach.Role == "head" ? "Главный тренер" : "Ассистент")} · {coach.Label}", 12));
            _details.AddChild(Label("СОСТАВ", 15, Text, true));
            foreach (var group in new[] { ("НАПАДАЮЩИЕ", new[] { "Ц", "ЛК", "ПК" }), ("ЗАЩИТНИКИ", new[] { "ЛЗ", "ПЗ", "З" }), ("ВРАТАРИ", new[] { "В", "G" }) })
            {
                _details.AddChild(Label(group.Item1, 15, Text, true));
                foreach (var player in _mine.Players.Where(p => group.Item2.Contains(p.Position)).OrderBy(p => p.InFarm).ThenByDescending(p => p.Overall))
                    _details.AddChild(Label($"#{player.Number}   {player.Name} · {player.Age} лет · {player.Country}{(player.InFarm ? " · ВЛ" : "")}    {player.Position}    {player.Overall}", 12, player.InFarm ? Muted : Text));
            }
            _hint.Text = $"Выбран клуб «{_mine.Name}» · доступны симуляция дней и часть управления клубом"; return;
        }
        foreach (Node child in _selection.GetChildren()) { _selection.RemoveChild(child); child.QueueFree(); }
        var cards = new HBoxContainer(); _selection.AddChild(cards);
        AddCard(cards, _spectator ? "Команда 1" : "Ваш клуб", _mine, !_opponentTab, _away ? "в гостях" : "дома", () => { _opponentTab = false; RefreshSelection(); RefreshGrid(); });
        AddCard(cards, _spectator ? "Команда 2" : "Соперник", _opponent, _opponentTab, _away ? "дома" : "в гостях", () => { _opponentTab = true; RefreshSelection(); RefreshGrid(); });
        RefreshKits(); RefreshShooters();
        _hint.Text = _mine == null ? "Выберите свой клуб" : _opponent == null ? "Выберите соперника" : _kind==ScreenKind.Shootout ? "Клубы выбраны · можно играть или симулировать" : "Клубы выбраны · можно играть или симулировать";
        if(_interactiveStart!=null)_interactiveStart.Disabled=_quickBusy||_mine==null||_opponent==null;
        if(_matchStart!=null)_matchStart.Disabled=_quickBusy||_mine==null||_opponent==null;
        if(_quickSimulate!=null)_quickSimulate.Disabled=_quickBusy||_mine==null||_opponent==null;
        if(_quickWatch!=null)_quickWatch.Disabled=_quickBusy||_mine==null||_opponent==null;
    }
    private async Task<bool> RunInteractive(string? repeatRequest=null)
    {
        if(_quickBusy||_mine==null||_opponent==null||_kind!=ScreenKind.Shootout)return false;
        var shooters=new JsonArray();foreach(string id in _shooters)shooters.Add(id);
        var request=repeatRequest==null?new JsonObject{["mine"]=_mine.Id,["theirs"]=_opponent.Id,["side"]=_away?1:0,["difficulty"]=PreviewSettingsStore.Open().Get("playDifficulty"),["shooters"]=shooters}:JsonNode.Parse(repeatRequest)!.AsObject();
        int side=request["side"]!.GetValue<int>();
        string source=Godot.FileAccess.GetFileAsString("res://assets/runtime/interactive-shootout.js"),roster=LeagueCatalog.NormalizedRoster().ToJsonString(),text=request.ToJsonString();
        uint seed=_quickSmokeSeed??CareerSimulationKernel.NewSeed();_quickBusy=true;RefreshSelection();_hint.Text="Подготовка льда…";
        InteractiveShootoutKernel? kernel=null;JsonObject? metadata=null,initial=null;string? error=null;
        SessionTrail.Say($"Shootout start: engine {source.Length} chars");
        try{await JsThread.Run(()=>{kernel=new InteractiveShootoutKernel(source,roster,text,seed);SessionTrail.Say("Shootout start: rink session created");metadata=kernel.Metadata();initial=kernel.Snapshot();});}catch(Exception e){error=e.Message;GD.PrintErr("Shootout start failed: "+e);}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()){done.TrySetResult(false);return;}
            _quickBusy=false;RefreshSelection();
            if(kernel==null||metadata==null||initial==null){_hint.Text="Не удалось подготовить серию: "+error;done.TrySetResult(false);return;}
            try{SessionTrail.Say("Shootout start: building the screen");_interactive=new InteractiveShootout(kernel,metadata,initial,side);_interactive.Closed+=CloseInteractive;_interactive.RestartRequested+=()=>{CloseInteractive();_quickTask=RunInteractive(text);};_scroll.Hide();AddChild(_interactive);done.TrySetResult(true);}
            catch(Exception e){_hint.Text="Не удалось открыть серию: "+e.Message;_scroll.Show();done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    private async Task<bool> RunPeriod(bool fixture=false, bool match=false)
    {
        if(_quickBusy||_mine==null||_opponent==null||_kind!=ScreenKind.Friendly)return false;
        var settings=PreviewSettingsStore.Open();string penalty=settings.Get("playPenaltyClock");
        var request=new JsonObject{["mine"]=_mine.Id,["theirs"]=_opponent.Id,["side"]=_away?1:0,["difficulty"]=settings.Get("playDifficulty"),
            ["periodMinutes"]=fixture?1:int.Parse(settings.Get("playPeriod"),CultureInfo.InvariantCulture),
            ["penaltyClock"]=penalty is "2" or "4"?JsonValue.Create(int.Parse(penalty,CultureInfo.InvariantCulture)):JsonValue.Create(penalty),
            ["autoSwitch"]=settings.Get("playAutoSwitch")=="true"};
        if(match&&_spectator)request["spectator"]=true;
        string source=Godot.FileAccess.GetFileAsString("res://assets/runtime/interactive-shootout.js"),roster=LeagueCatalog.NormalizedRoster().ToJsonString(),text=request.ToJsonString();
        uint seed=_quickSmokeSeed??CareerSimulationKernel.NewSeed();_quickBusy=true;RefreshSelection();_hint.Text=match?"Подготовка матча…":"Подготовка периода…";
        InteractiveShootoutKernel? kernel=null;JsonObject? metadata=null,initial=null;string? error=null;
        SessionTrail.Say($"Match start: {(match?"match":"period")}, engine {source.Length} chars, roster {roster.Length} chars");
        try{await JsThread.Run(()=>{kernel=new InteractiveShootoutKernel(source,roster,text,seed,period:!match,match:match);SessionTrail.Say("Match start: rink session created");metadata=kernel.Metadata();initial=kernel.Snapshot();});}catch(Exception e){error=e.Message;GD.PrintErr("Match start failed: "+e);}
        SessionTrail.Say("Match start: first frame ready");
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()){done.TrySetResult(false);return;}
            _quickBusy=false;RefreshSelection();
            if(kernel==null||metadata==null||initial==null){_hint.Text="Не удалось подготовить период: "+error;done.TrySetResult(false);return;}
            try{SessionTrail.Say("Match start: building the screen");_period=new InteractivePeriod(kernel,metadata,initial,match);_period.Closed+=ClosePeriod;_scroll.Hide();AddChild(_period);SessionTrail.Say("Match start: on the ice");done.TrySetResult(true);}
            catch(Exception e){_hint.Text="Не удалось открыть период: "+e.Message;_scroll.Show();done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    private void ClosePeriod()
    {
        if(_period==null)return;RemoveChild(_period);_period.QueueFree();_period=null;_scroll.Show();RefreshSelection();_interactiveStart?.GrabFocus();
    }
    private void CloseInteractive()
    {
        if(_interactive==null)return;RemoveChild(_interactive);_interactive.QueueFree();_interactive=null;_scroll.Show();RefreshSelection();_interactiveStart?.GrabFocus();
    }
    private async Task<bool> RunQuick(bool watch)
    {
        if(_quickBusy||_mine==null||_opponent==null)return false;
        var shooters=new JsonArray();if(_kind==ScreenKind.Shootout)foreach(string id in _shooters)shooters.Add(id);
        var request=new JsonObject{["mine"]=_mine.Id,["theirs"]=_opponent.Id,["side"]=_away?1:0,["kind"]=_kind==ScreenKind.Shootout?"so":"match",["shooters"]=shooters};
        string source=Godot.FileAccess.GetFileAsString("res://assets/runtime/quick-simulation.js"),roster=LeagueCatalog.NormalizedRoster().ToJsonString(),input=request.ToJsonString();uint seed=_quickSmokeSeed??CareerSimulationKernel.NewSeed();
        _quickBusy=true;if(_interactiveStart!=null)_interactiveStart.Disabled=true;if(_quickSimulate!=null)_quickSimulate.Disabled=true;if(_quickWatch!=null)_quickWatch.Disabled=true;_hint.Text="Расчёт матча…";JsonObject? output=null;string? error=null;
        try{output=await JsThread.Run(()=>QuickSimulationKernel.Run(source,roster,input,seed));}catch(Exception e){error=e.Message;}
        var done=new TaskCompletionSource<bool>();Callable.From(()=>{
            if(!GodotObject.IsInstanceValid(this)||!IsInsideTree()||IsQueuedForDeletion()){done.TrySetResult(false);return;}
            _quickBusy=false;if(_interactiveStart!=null)_interactiveStart.Disabled=_mine==null||_opponent==null;if(_quickSimulate!=null)_quickSimulate.Disabled=_mine==null||_opponent==null;if(_quickWatch!=null)_quickWatch.Disabled=_mine==null||_opponent==null;
            if(error!=null||output==null){_hint.Text="Не удалось рассчитать матч: "+error;done.TrySetResult(false);return;}
            try{using var doc=JsonDocument.Parse(output.ToJsonString());var data=doc.RootElement.Clone();_scroll.Hide();
                if(watch){_quickPlayback=new QuickPlayback(data);_quickPlayback.Closed+=()=>CloseQuickPlayback();_quickPlayback.ResultRequested+=()=>{CloseQuickPlayback(false);ShowQuickResult(data);};AddChild(_quickPlayback);}else ShowQuickResult(data);done.TrySetResult(true);}
            catch(Exception e){_hint.Text="Не удалось показать результат: "+e.Message;_scroll.Show();done.TrySetResult(false);}
        }).CallDeferred();return await done.Task;
    }
    private void ShowQuickResult(JsonElement data)
    {
        _quickResult=new QuickSimulationResult(data);_quickResult.Closed+=CloseQuickResult;_scroll.Hide();AddChild(_quickResult);
    }
    private void CloseQuickPlayback(bool returnToSelection=true)
    {
        if(_quickPlayback==null)return;RemoveChild(_quickPlayback);_quickPlayback.QueueFree();_quickPlayback=null;
        if(returnToSelection){_scroll.Show();RefreshSelection();_quickWatch?.GrabFocus();}
    }
    private void CloseQuickResult()
    {
        if(_quickResult==null)return;RemoveChild(_quickResult);_quickResult.QueueFree();_quickResult=null;_scroll.Show();RefreshSelection();_quickSimulate?.GrabFocus();
    }
    internal async Task<bool> ShootoutReplayForCapture()
    {
        if(_kind!=ScreenKind.Shootout)return false;_mine=_teams[0];_opponent=_teams[1];_quickSmokeSeed=31;RefreshSelection();
        bool ok=await RunQuick(false);_quickSmokeSeed=null;if(!ok||_quickResult==null)return false;
        await _quickResult.ReplaySmoke(true,true);return true;
    }
    internal bool ScrollQuickReplayForCapture()=>_quickResult?.ScrollReplayForCapture()==true;
    internal async Task<bool> PeriodForCapture()
    {
        if(_kind!=ScreenKind.Friendly)return false;_mine=_teams[0];_opponent=_teams[1];_away=false;_quickSmokeSeed=31;RefreshSelection();
        bool ok=await RunPeriod(true);_quickSmokeSeed=null;if(!ok||_period==null)return false;_period.PrepareForSmoke();return _period.LiveForCapture();
    }
    internal bool PeriodLayoutForCapture()=>_period?.LayoutForCapture()==true;
    internal bool PeriodCleanForCapture(bool on)=>_period?.CleanForCapture(on)==true;
    internal bool PeriodCleanLayoutForCapture()=>_period?.CleanLayoutForCapture()==true;
    internal bool Period3DCameraForCapture(string? mode,double zoom)=>_period?.Camera3DForCapture(mode,zoom)==true;
    internal Rect2 Period3DRectForCapture()=>_period?.Rink3DRectForCapture()??new Rect2();
    internal double[] PeriodIntroMomentsForCapture()=>_period?.IntroMomentsForCapture()??System.Array.Empty<double>();
    internal bool PeriodIntroForCapture(double t)=>_period?.IntroForCapture(t)==true;
    internal double[] PeriodOutroMomentsForCapture()=>_period?.OutroMomentsForCapture()??System.Array.Empty<double>();
    internal bool PeriodOutroForCapture(double t)=>_period?.OutroForCapture(t)==true;
    internal bool PeriodShowForCapture(int step)=>_period?.ShowForCapture(step)==true;
    internal bool DeviceSkipIntro()=>_period?.SkipIntroForDevice()==true;
    internal string DevicePlay(int frames)=>_period?.DevicePlayForSmoke(frames)??"no match";
    internal bool BenchForCapture()=>_period?.BenchForCapture()==true;
    internal bool BenchLayoutForCapture()=>_period?.BenchLayoutForCapture()==true;
    internal bool TacticsForCapture(bool restore=false)=>_period?.TacticsForCapture(restore)==true;
    internal bool HelpForCapture()=>_period?.HelpForCapture()==true;
    internal bool HelpLayoutForCapture()=>_period?.HelpLayoutForCapture()==true;
    internal bool HelpScrollForCapture()=>_period?.HelpScrollForCapture()==true;
    internal bool GoalieForCapture()=>_period?.GoalieForCapture()==true;
    internal async Task<bool> MatchPenaltyForCapture()
    {
        if(_kind!=ScreenKind.Friendly)return false;_mine=_teams[0];_opponent=_teams[1];_away=false;_quickSmokeSeed=37;RefreshSelection();
        bool ok=await RunPeriod(true,true);_quickSmokeSeed=null;if(!ok||_period==null)return false;_period.PrepareForSmoke();return _period.MatchPenaltyForCapture();
    }
    internal async Task<bool> MatchShootersForCapture()
    {
        if(_kind!=ScreenKind.Friendly)return false;_mine=_teams[0];_opponent=_teams[1];_away=false;_quickSmokeSeed=30;RefreshSelection();
        bool ok=await RunPeriod(true,true);_quickSmokeSeed=null;if(!ok||_period==null)return false;_period.PrepareForSmoke();return _period.MatchShootersForCapture();
    }
    internal bool ShootersLayoutForCapture()=>_period?.ShootersLayoutForCapture()==true;
    internal bool MatchLiveBoxForCapture()=>_period?.MatchLiveBoxForCapture()==true;
    internal bool MatchLiveBoxScrollForCapture()=>_period?.MatchLiveBoxScrollForCapture()==true;
    internal bool MatchLiveBoxLayoutForCapture()=>_period?.MatchLiveBoxLayoutForCapture()==true;
    internal bool MatchLiveBoxCloseForCapture()=>_period?.MatchLiveBoxCloseForCapture()==true;
    internal bool MatchBreakForCapture()=>_period?.MatchBreakForCapture()==true;
    internal bool MatchFinishForCapture()=>_period?.MatchFinishForCapture()==true;
    internal bool MatchReportLayoutForCapture()=>_period?.ReportLayoutForCapture()==true;
    internal bool MatchReportMapForCapture()=>_period?.ReportMapForCapture()==true;
    internal bool MatchReportMapScrollForCapture()=>_period?.ReportMapScrollForCapture()==true;
    internal async Task<bool> LiveGoalForCapture(bool match=true)
    {
        if(_kind!=ScreenKind.Friendly)return false;_mine=_teams[0];_opponent=_teams[1];_away=false;_quickSmokeSeed=1;RefreshSelection();
        bool ok=await RunPeriod(true,match);_quickSmokeSeed=null;
        return ok&&_period!=null&&_period.LiveGoalForCapture();
    }
    internal bool LiveGoalLayoutForCapture()=>_period?.LiveGoalLayoutForCapture()==true;
    internal bool ReplayControlsForCapture()=>_period?.ReplayControlsForCapture()==true;
    internal bool ReplayControlsLayoutForCapture()=>_period?.ReplayControlsLayoutForCapture()==true;
    internal bool ReplayControlsCloseForCapture()=>_period?.ReplayControlsCloseForCapture()==true;
    internal bool LiveGoalResumeSmoke()=>_period?.LiveGoalResumeSmoke()==true;
    internal bool LiveGoalListForCapture()=>_period?.MultiGoalHistorySmoke(true)==true;
    internal bool LiveGoalListScrollForCapture(int index)=>_period?.LiveGoalListScrollForCapture(index)==true;
    internal bool LiveGoalListLayoutForCapture(int index)=>_period?.LiveGoalListLayoutForCapture(index)==true;
    internal bool FinishedPeriodGoalSmoke()=>_period?.FinishedPeriodGoalSmoke()==true;
    internal async Task<bool> MatchReplayForCapture()
    {
        if(_kind!=ScreenKind.Friendly)return false;_mine=_teams[0];_opponent=_teams[1];_away=false;_quickSmokeSeed=1;RefreshSelection();
        bool ok=await RunPeriod(true,true);_quickSmokeSeed=null;if(!ok||_period==null)return false;
        return _period.MatchBreakForCapture()&&_period.ReportReplayForCapture();
    }
    internal bool MatchReplayScrollForCapture()=>_period?.ReportReplayScrollForCapture()==true;
    internal bool MatchReportGoalScrollForCapture(int index)=>_period?.ReportGoalScrollForCapture(index)==true;
    internal bool MatchReportGoalLayoutForCapture(int index)=>_period?.ReportGoalLayoutForCapture(index)==true;
    internal async Task<bool> InteractiveForCapture()
    {
        if(_kind!=ScreenKind.Shootout)return false;_mine=_teams[0];_opponent=_teams[1];_away=false;_quickSmokeSeed=31;RefreshSelection();
        bool ok=await RunInteractive();_quickSmokeSeed=null;if(ok&&_interactive!=null)_interactive.PrepareForSmoke();return ok&&_interactive!=null;
    }
    internal bool InteractiveLayoutForCapture()=>_interactive?.LayoutForCapture()==true;
    /// <summary>Android emulator smoke: the played match/period started exactly as from its button (real settings, real seed).</summary>
    internal async Task<string> DeviceMatchSmoke(bool match)
    {
        if(_kind!=ScreenKind.Friendly||_teams.Count<2)return "not the friendly screen";_mine=_teams[0];_opponent=_teams[1];_away=false;RefreshSelection();
        bool ok=await RunPeriod(false,match);return ok&&_period!=null?"":"did not open: "+_hint.Text;
    }
    internal async Task<string> DeviceShootoutSmoke()
    {
        if(_kind!=ScreenKind.Shootout||_teams.Count<2)return "not the shootout screen";_mine=_teams[0];_opponent=_teams[1];_away=false;RefreshSelection();
        bool ok=await RunInteractive();return ok&&_interactive!=null?"":"did not open: "+_hint.Text;
    }
    internal bool InteractiveHelpForCapture()=>_interactive?.HelpForCapture()==true;
    internal bool InteractiveHelpLayoutForCapture()=>_interactive?.HelpLayoutForCapture()==true;
    internal bool InteractiveHelpScrollForCapture()=>_interactive?.HelpScrollForCapture()==true;
    internal void InteractiveCloseHelpForCapture()=>_interactive?.CloseHelpForCapture();
    internal bool InteractiveAimForCapture()=>_interactive?.AimForCapture()==true;
    internal bool InteractiveReplayForCapture()=>_interactive?.ReplayForCapture()==true;
    internal bool InteractiveFinishedReplayForCapture()=>_interactive?.FinishedReplayForCapture()==true;
    internal bool InteractiveFinishForCapture()=>_interactive?.FinishForSmoke()==true;
    internal bool InteractiveResultScrollForCapture()=>_interactive?.ResultScrollForCapture()==true;
    internal async Task QuickFlowSmoke()
    {
        if(_quickSimulate==null||_quickSimulate.Disabled)throw new Exception("Quick simulation unavailable after club selection");
        bool oldAway=_away;if(_kind==ScreenKind.Shootout){_away=true;RefreshSelection();}
        _quickSmokeSeed=31;_quickSimulate.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;if(_quickTask==null||!await _quickTask||_quickResult==null)throw new Exception("Quick simulation failed: "+_hint.Text);
        if(_quickResult.FindChild("QuickResultScore",true,false) is not Label score||!score.Text.Contains(":")||_quickResult.FindChild("MatchLogToggle",true,false) is not Button log||_quickResult.FindChild("QuickResultBack",true,false) is not Button back)throw new Exception("Quick match result missing");
        if(_kind==ScreenKind.Shootout){await _quickResult.ReplaySmoke(true);var attempts=_quickResult.Data.GetProperty("result").GetProperty("events").EnumerateArray();var first=attempts.FirstOrDefault(e=>e.TryGetProperty("team",out var team)&&team.GetString()=="1~"+_mine!.Id&&e.TryGetProperty("type",out var type)&&(type.GetString() is "so_goal" or "so_miss"));if(first.ValueKind!=JsonValueKind.Object||first.GetProperty("player").GetString()!="1~"+_shooters[0])throw new Exception("Selected away-side shooter was not used");if(_quickResult.FindChild("QuickShootoutTally",true,false) is not Label tally||!tally.Text.Contains("попытки:"))throw new Exception("Shootout series tally missing");}
        if(_kind==ScreenKind.Friendly){if(_quickResult.FindChild("QuickShotMapToggle",true,false) is not Godot.Button mapToggle)throw new Exception("Quick shot map missing");mapToggle.EmitSignal(Godot.Button.SignalName.Pressed);if(_quickResult.FindChild("CareerShotMap",true,false) is not CareerShotMap map||map.TotalShotCount<1)throw new Exception("Quick shot map failed");mapToggle.EmitSignal(Godot.Button.SignalName.Pressed);await _quickResult.ReplaySmoke();}
        log.EmitSignal(Godot.Button.SignalName.Pressed);if(_quickResult.FindChild("MatchLogCount",true,false) is not Label count||count.Text.Contains("Событий: 0"))throw new Exception("Quick match events missing");
        back.EmitSignal(Godot.Button.SignalName.Pressed);if(_quickResult!=null||!_scroll.Visible||_quickSimulate.Disabled)throw new Exception("Quick result back failed");
        if(_quickWatch==null||_quickWatch.Disabled)throw new Exception("Quick watch unavailable");
        _quickSmokeSeed=31;_quickWatch.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;if(_quickTask==null||!await _quickTask||_quickPlayback==null||_quickResult!=null)throw new Exception("Quick watch did not start");
        await _quickPlayback.Smoke();if(_quickPlayback!=null||_quickResult==null)throw new Exception("Quick playback did not open result");
        _UnhandledInput(new InputEventAction{Action="ui_cancel",Pressed=true});
        if(_quickResult!=null||!_scroll.Visible||!IsInsideTree())throw new Exception("Esc did not return from quick result to the match screen");
        _quickSmokeSeed=31;_quickWatch.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;
        if(_quickTask==null||!await _quickTask||_quickPlayback==null)throw new Exception("Quick watch Esc fixture did not start");
        _UnhandledInput(new InputEventAction{Action="ui_cancel",Pressed=true});
        if(_quickPlayback!=null||_quickResult!=null||!_scroll.Visible||!IsInsideTree())throw new Exception("Esc did not return from quick playback to the match screen");
        if(_kind==ScreenKind.Friendly){
            _quickSmokeSeed=31;_quickWatch.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_quickPlayback==null||_quickResult!=null)throw new Exception("Quick skip fixture did not start");
            await _quickPlayback.SkipSmoke();if(_quickPlayback!=null||_quickResult==null)throw new Exception("Quick skip did not open result");CloseQuickResult();
        }
        if(_kind==ScreenKind.Friendly){
            _away=false;RefreshSelection();_periodFixture=true;_quickSmokeSeed=31;
            if(_interactiveStart==null||_interactiveStart.Disabled)throw new Exception("Playable period unavailable");
            _interactiveStart.EmitSignal(Godot.Button.SignalName.Pressed);_periodFixture=false;_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_period==null)throw new Exception("Playable period did not start: "+_hint.Text);
            _period.PrepareForSmoke();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);_period.Smoke();
            if(!_period.FinishForSmoke())throw new Exception("Playable period did not finish correctly");
            if(_period.FindChild("PeriodBack",true,false) is not Godot.Button)throw new Exception("Period back missing");
            // Gamepad B on a finished period leaves synchronously (handled before the screen is freed).
            await GamepadUiBridge.SendForSmoke(this,JoyButton.B);
            if(_period!=null||!_scroll.Visible||!IsInsideTree())throw new Exception("Completed period exit by gamepad B failed or leaked to the league screen");
            _away=true;RefreshSelection();_periodFixture=true;_quickSmokeSeed=31;_interactiveStart.EmitSignal(Godot.Button.SignalName.Pressed);_periodFixture=false;_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_period==null)throw new Exception("Away playable period did not start: "+_hint.Text);
            _period.PrepareForSmoke();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);_period.Smoke();
            if(_period.FindChild("PeriodExitConfirm",true,false) is not ConfirmationDialog exitPeriod)throw new Exception("Period exit confirmation missing");
            exitPeriod.EmitSignal(AcceptDialog.SignalName.Confirmed);exitPeriod.Hide();if(_period!=null||!_scroll.Visible)throw new Exception("Period exit failed");
            _away=false;RefreshSelection();_periodFixture=true;_quickSmokeSeed=200;
            if(_matchStart==null||_matchStart.Disabled)throw new Exception("Played match unavailable");
            _matchStart.EmitSignal(Godot.Button.SignalName.Pressed);_periodFixture=false;_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_period==null)throw new Exception("Played match did not start: "+_hint.Text);
            if(!_period.MatchForSmoke())throw new Exception("Played match transition failed");
            ClosePeriod();
            _periodFixture=true;_quickSmokeSeed=200;_matchStart.EmitSignal(Godot.Button.SignalName.Pressed);_periodFixture=false;_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_period==null)throw new Exception("Played match did not restart: "+_hint.Text);
            if(!await _period.SimRestSmoke())throw new Exception("«Досимулировать» did not finish the played match");
            ClosePeriod();
            foreach(bool fullMatch in new[]{false,true}){
                if(!await LiveGoalForCapture(fullMatch)||!LiveGoalResumeSmoke())throw new Exception("Live goal replay did not pause, close or extend");
                if(fullMatch&&(_period==null||!_period.MultiGoalHistorySmoke()))throw new Exception("Real multi-goal history navigation failed");
                if(!fullMatch){
                    if(!FinishedPeriodGoalSmoke()||_period==null)throw new Exception("Finished period goal replay failed");
                    _period._Input(new InputEventKey{Keycode=Key.Escape,Pressed=true});
                    if(_period!=null||!_scroll.Visible||!IsInsideTree())throw new Exception("Esc did not leave the finished period");
                }
                ClosePeriod();
            }
            if(!await MatchReplayForCapture())throw new Exception("Played match recorded goal replay failed");
            ClosePeriod();
            if(!await MatchShootersForCapture()||_period==null||!_period.ShootersSmoke())throw new Exception("Played match shooter selection failed");
            ClosePeriod();
        }
        if(_kind==ScreenKind.Shootout){
            _away=false;RefreshSelection();
            if(_interactiveStart==null||_interactiveStart.Disabled)throw new Exception("Interactive shootout unavailable");
            _quickSmokeSeed=31;_interactiveStart.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_interactive==null)throw new Exception("Interactive shootout failed: "+_hint.Text);
            _interactive.PrepareForSmoke();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);_interactive.Smoke("0~"+_shooters[0],true);
            if(!_interactive.FinishForSmoke()||_interactive.FindChild("InteractiveRestart",true,false) is not Godot.Button)throw new Exception("Interactive series did not finish");
            _interactive.ResultControlsSmoke();var finished=_interactive;
            if(finished.FindChild("InteractiveRestartConfirm",true,false) is not ConfirmationDialog restartConfirm||!restartConfirm.Visible)throw new Exception("Interactive restart confirmation missing");
            // Real Input pipeline: the embedded dialog gets the raw button first; nothing may leak to the bridge.
            await GamepadUiBridge.SendForSmoke(this,JoyButton.B);
            if(restartConfirm.Visible||_interactive!=finished||_scroll.Visible||!IsInsideTree())throw new Exception("Gamepad B through Input did not cancel the restart dialog only");
            finished._Input(new InputEventJoypadButton{Device=0,ButtonIndex=JoyButton.Y,Pressed=true});if(!restartConfirm.Visible)throw new Exception("Restart dialog did not reopen");
            restartConfirm.GetOkButton().GrabFocus();await GamepadUiBridge.SendForSmoke(this,JoyButton.A);
            if(_quickTask==null||!await _quickTask||_interactive==null||_interactive==finished||(GodotObject.IsInstanceValid(finished)&&finished.IsInsideTree()))throw new Exception("Interactive rematch failed");
            if(_interactive.FindChild("InteractiveBack",true,false) is not Button interactiveBack)throw new Exception("Interactive back missing");interactiveBack.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_interactive.FindChild("InteractiveExitConfirm",true,false) is not ConfirmationDialog exitConfirm||!exitConfirm.Visible)throw new Exception("Interactive rematch exit confirmation missing");exitConfirm.EmitSignal(AcceptDialog.SignalName.Confirmed);exitConfirm.Hide();
            if(_interactive!=null||!_scroll.Visible)throw new Exception("Interactive shootout back failed");
            _away=true;RefreshSelection();_quickSmokeSeed=31;_interactiveStart.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;
            if(_quickTask==null||!await _quickTask||_interactive==null)throw new Exception("Away interactive shootout failed");
            _interactive.SmokeAway("1~"+_shooters[0]);if(_interactive!=null||!_scroll.Visible)throw new Exception("Away interactive shootout back failed");
        }
        _away=oldAway;RefreshSelection();
    }
    private void ResetKits() { _homeKit = "home"; _awayKit = "away"; }
    private void RefreshKits()
    {
        foreach (Node child in _kits.GetChildren()) { _kits.RemoveChild(child); child.QueueFree(); }
        if (_mine == null || _opponent == null) return;
        var body = PanelBox(_kits, "Форма на матч");
        var cards = new HBoxContainer(); body.AddChild(cards);
        var home = _away ? _opponent : _mine;
        var away = _away ? _mine : _opponent;
        AddKitCard(cards, home, true); AddKitCard(cards, away, false);
        body.AddChild(Label("Выбор формы сохраняется только на время подготовки и не влияет на быструю симуляцию.", 11, Muted));
    }
    private void AddKitCard(HBoxContainer parent, LeagueCatalog.Team team, bool home)
    {
        var body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; parent.AddChild(body);
        body.AddChild(Label($"{team.Short} · {(home ? "хозяева" : "гости")}", 12, Muted));
        if (!_uniforms.TryGetValue(team.Id, out var kits) || kits.Count == 0) { body.AddChild(Label("Форма недоступна", 12, Accent)); return; }
        string selected = home ? _homeKit : _awayKit;
        int index = kits.FindIndex(k => k.Id == selected); if (index < 0) index = 0;
        var choice = new OptionButton { Name = home ? "HomeUniform" : "AwayUniform", SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true };
        foreach (var kit in kits) choice.AddItem(kit.Name);
        choice.Select(index); body.AddChild(choice);
        var preview = new UniformPreview(kits[index]); body.AddChild(preview);
        choice.ItemSelected += i => { var kit = kits[(int)i]; if (home) _homeKit = kit.Id; else _awayKit = kit.Id; preview.SetKit(kit); };
    }
    private void RefreshShooters()
    {
        foreach (Node child in _shooterBox.GetChildren()) { _shooterBox.RemoveChild(child); child.QueueFree(); }
        if (_kind != ScreenKind.Shootout || _mine == null || _opponent == null) return;
        var candidates = QuickLineup.Candidates(_mine);
        if (candidates.Count == 0) return;
        // As in QuickPlay, retain valid selected players then fill missing places in ranked order.
        var ids = candidates.Select(p => p.Id).ToHashSet();
        var current = _shooters.Where(ids.Contains).Concat(candidates.Select(p => p.Id).Where(id => !_shooters.Contains(id))).Take(3).ToList();
        _shooters.Clear(); _shooters.AddRange(current);
        var body = PanelBox(_shooterBox, "Исполнители буллитов");
        var choices = new HFlowContainer(); body.AddChild(choices);
        for (int slot = 0; slot < current.Count; slot++)
        {
            int index = slot;
            var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; choices.AddChild(column);
            column.AddChild(Label($"{slot + 1}-й бросок", 11, Muted));
            var choice = new OptionButton { Name = "Shooter" + slot, SizeFlagsHorizontal = SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true, CustomMinimumSize = new Vector2(100, 0) };
            foreach (var player in candidates) choice.AddItem($"{player.Name} · бросок {player.Shooting:0}");
            choice.Select(candidates.FindIndex(p => p.Id == current[slot])); column.AddChild(choice);
            choice.ItemSelected += i =>
            {
                string id = candidates[(int)i].Id;
                int other = _shooters.IndexOf(id);
                if (other >= 0 && other != index) _shooters[other] = _shooters[index];
                _shooters[index] = id; RefreshShooters();
            };
        }
        body.AddChild(Label("По три разных игрока от команды. Если счёт равный — по одному броску до первого промаха, бросать может любой полевой игрок.", 11, Muted));
    }
    private void AddCard(HBoxContainer parent, string title, LeagueCatalog.Team? team, bool active, string side, Action onPress)
    {
        var b = Button("", active); b.CustomMinimumSize = new Vector2(0, 125); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.Pressed += () => onPress(); parent.AddChild(b);
        // centred card: role chip, emblem (or an empty slot), club name, league and strength
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center }; box.AddThemeConstantOverride("separation", 4); b.AddChild(box); box.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); box.OffsetLeft = 8; box.OffsetRight = -8;
        var role = Chip(title.ToUpperInvariant() + " · " + side, active ? Ice : Muted, 10); role.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; box.AddChild(role);
        if (team == null)
        {
            var slot = new Panel { CustomMinimumSize = new Vector2(44, 44), SizeFlagsHorizontal = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            slot.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(1, 1, 1, .04f), 22, 0, 0, new Color(1, 1, 1, .12f), 1)); box.AddChild(slot);
            var pick = Label("Выберите клуб ниже", 12, Muted); pick.HorizontalAlignment = HorizontalAlignment.Center; box.AddChild(pick);
        }
        else
        {
            var logo = Logo(team, 48); logo.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; box.AddChild(logo);
            var name = Label(team.Name, 17, Text, true); name.HorizontalAlignment = HorizontalAlignment.Center; name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; box.AddChild(name);
            var meta = Label($"{LeagueCatalog.LeagueShort} · сила {team.Strength}", 11, Muted); meta.HorizontalAlignment = HorizontalAlignment.Center; box.AddChild(meta);
        }
    }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!e.IsActionPressed("ui_cancel")) return;
        if (_interactive != null || _period != null || _careerPeriod != null || (_saveDialog != null && _saveDialog.Visible) || _saveView != null || _generatedSchedule != null || (_kind == ScreenKind.Career && (_createCareerConfirm.Visible || _deleteCareerConfirm.Visible || _restoreCareerConfirm.Visible || _deleteCopy.Visible || _renameCopy.Visible))) return;
        // Esc first leaves the quick-match playback/result, not the whole screen.
        GetViewport()?.SetInputAsHandled();
        if (_quickPlayback != null) { CloseQuickPlayback(); return; }
        if (_quickResult != null) { CloseQuickResult(); return; }
        Closed?.Invoke();
    }
    /// <summary>Headless UI-to-engine-to-disk smoke on a real built-in match day.</summary>
    /// <summary>
    /// A user mod end to end: a .zip built from four built-in clubs (renamed league, PNG/SVG emblems, a calendar
    /// with games) is installed through the picker's path, selected, listed, used for a new career and a simulated
    /// match day, then removed — the built-in league comes back.
    /// </summary>
    /// <summary>Presses a fast-simulation button the way a player does: confirms the simConfirm question if one opens.</summary>
    private void PressSimulate(Godot.Button button)
    {
        button.EmitSignal(Godot.Button.SignalName.Pressed);
        if (!_careerBusy && _saveView?.FindChild("SimConfirm_day", true, false) is ConfirmationDialog confirm && confirm.Visible) { confirm.Hide(); confirm.EmitSignal(AcceptDialog.SignalName.Confirmed); }
    }
    internal async Task ModSmoke()
    {
        if (_kind != ScreenKind.Career) throw new Exception("Mod smoke requires career screen");
        string zip = Path.Combine(OS.GetUserDataDir(), "SmokeLeague.zip"), temp = Path.Combine(OS.GetUserDataDir(), "smoke-mod-" + Guid.NewGuid().ToString("N")); var previous = _careers;
        try
        {
            var raw = JsonNode.Parse(Godot.FileAccess.GetFileAsString(LeagueCatalog.Base + "roster.json"))!.AsObject();
            var teams = raw["teams"]!.AsArray(); while (teams.Count > 4) teams.RemoveAt(teams.Count - 1);
            raw["league"]!["name"] = "Смоук-лига"; raw["league"]!["gamesPerTeam"] = 6; raw.Remove("freeAgents");
            var ids = teams.Select(t => t!["id"]!.GetValue<string>()).ToArray(); var logos = teams.Select(t => t!["logo"]!.GetValue<string>()).ToArray();
            teams[0]!["logo"] = "logos/first.png";
            var games = new JsonArray(); int day = 4;
            for (int round = 0; round < 2; round++) for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { games.Add(new JsonObject { ["date"] = new DateTime(2026, 9, 1).AddDays(day).ToString("yyyy-MM-dd"), ["home"] = ids[round == 0 ? i : j], ["away"] = ids[round == 0 ? j : i] }); day += 1; }
            if (File.Exists(zip)) File.Delete(zip);
            using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                void Text(string name, string text) { using var w = new StreamWriter(archive.CreateEntry(name).Open(), new System.Text.UTF8Encoding(false)); w.Write(text); }
                // Emblems of the other clubs as shipped (SVG); an exported build keeps only imported textures, so there they go as PNG.
                var logoFiles = new List<(string Name, byte[] Bytes)>();
                for (int k = 1; k < logos.Length; k++)
                {
                    var bytes = Godot.FileAccess.GetFileAsBytes(LeagueCatalog.Base + logos[k]); string name = logos[k];
                    if (bytes.Length == 0) { bytes = GD.Load<Texture2D>(LeagueCatalog.Base + logos[k]).GetImage().SavePngToBuffer(); name = System.IO.Path.ChangeExtension(logos[k], ".png"); teams[k]!["logo"] = name; }
                    logoFiles.Add((name, bytes));
                }
                Text("SmokeLeague/roster.json", raw.ToJsonString());
                Text("SmokeLeague/mod.json", "\ufeff" + new JsonObject { ["name"] = "Смоук-лига 2026/27", ["author"] = "CI", ["version"] = "1" }.ToJsonString());
                Text("SmokeLeague/schedule.json", new JsonObject { ["season"] = "2026/27", ["games"] = games }.ToJsonString());
                // Kits of the four kept clubs only: the importer rightly warns about kits of clubs the roster lacks.
                var modKits = JsonNode.Parse(Godot.FileAccess.GetFileAsString(LeagueCatalog.Base + "uniforms.json"))!.AsObject(); var kitTeams = modKits["teams"]!.AsObject();
                foreach (var club in kitTeams.Select(kv => kv.Key).ToArray()) if (!ids.Contains(club)) kitTeams.Remove(club);
                Text("SmokeLeague/uniforms.json", modKits.ToJsonString());
                Text("__MACOSX/SmokeLeague/._roster.json", "junk");
                foreach (var (name, bytes) in logoFiles) { using var s = archive.CreateEntry("SmokeLeague/" + name).Open(); s.Write(bytes); }
                // The first club's emblem as PNG (rendered from the built-in SVG): both readers are checked.
                var png = GD.Load<Texture2D>(LeagueCatalog.Base + logos[0]).GetImage().SavePngToBuffer();
                using (var s = archive.CreateEntry("SmokeLeague/logos/first.png").Open()) s.Write(png);
            }
            InstallModArchive(zip);
            if (LeagueCatalog.CurrentId != "SmokeLeague" || LeagueCatalog.IsBuiltIn) throw new Exception("Installed mod not selected: " + _leagueMessage);
            if (!_leagueMessage.Contains("Смоук-лига 2026/27", StringComparison.Ordinal)) throw new Exception("Install message: " + _leagueMessage);
            if (_teams.Count != 4 || _teams.Any(t => t.Players.Count == 0) || _uniforms.Count != 4) throw new Exception($"Mod clubs not loaded: {_teams.Count} clubs, {_uniforms.Count} kits");
            if (LeagueCatalog.LogoTexture(_teams[0]) == null || LeagueCatalog.LogoTexture(_teams[3]) == null) throw new Exception("Mod emblems not loaded from user://mods");
            if (FindChild("LeagueChoice", true, false) is not OptionButton choice || choice.ItemCount < 2 || !choice.GetItemText(choice.Selected).Contains("Смоук", StringComparison.Ordinal)) throw new Exception("League picker does not show the mod");
            if (_leagueSummary == null || !_leagueSummary.Text.Contains("Смоук-лига", StringComparison.Ordinal) || !_leagueSummary.Text.Contains("4 команды", StringComparison.Ordinal)) throw new Exception("League summary: " + _leagueSummary?.Text);
            if (Conferences().Count == 0) throw new Exception("Mod conferences missing");
            if (LeagueCatalog.Warnings.Count != 0) throw new Exception("Unexpected import warnings: " + string.Join("; ", LeagueCatalog.Warnings));
            // A new career in the mod, and one simulated match day.
            _careers = new CareerSaveRepository(temp); _mine = _teams[1]; CreateCareer();
            if (_saveView == null || _careers.List().Count != 1) throw new Exception("Mod career create failed: " + _hint.Text);
            CloseSaveView(); var active = _careers.Load(_careers.List()[0].Id);
            if ((string?)active.State["mod"]?["id"] != "SmokeLeague" || (string?)active.State["mod"]?["name"] != "Смоук-лига 2026/27" || active.State["teams"]!.AsObject().Count != 4) throw new Exception("Mod career state wrong");
            var schedule = active.State["schedule"]!.AsArray(); int gamesTotal = schedule.Sum(d => d!.AsArray().Count);
            if (gamesTotal != games.Count) throw new Exception($"Mod calendar not used: {gamesTotal} games");
            active.State["preseason"]!["done"] = true; int first = Enumerable.Range(0, schedule.Count).First(i => schedule[i]!.AsArray().Count > 0); active.State["day"] = first;
            active = _careers.Save(active.Id, active.Revision, active.State); OpenCareer(active.Id);
            if (_saveView?.FindChild("SimulateCareerDay", true, false) is not Godot.Button sim) throw new Exception("Simulate button missing in mod career");
            PressSimulate(sim); if (!_careerBusy) throw new Exception("Mod career simulation did not start");
            while (_careerBusy) await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
            var saved = _careers.Load(active.Id);
            if (saved.State["schedule"]![first]!.AsArray().Any(g => g!["played"]!.GetValue<bool>() != true)) throw new Exception("Mod career day not simulated");
            CloseSaveView();
            // Remove: the built-in league is back.
            RemoveCurrentMod();
            if (!LeagueCatalog.IsBuiltIn || _teams.Count != 24 || Directory.Exists(Path.Combine(LeagueCatalog.Library.Root, "SmokeLeague"))) throw new Exception("Mod removal failed: " + _leagueMessage);
            GD.Print($"Mod smoke passed: installed a 4-club league from .zip, {gamesTotal}-game calendar, career created and a day simulated, removed.");
        }
        finally
        {
            _careers = previous; if (File.Exists(zip)) File.Delete(zip); if (Directory.Exists(temp)) Directory.Delete(temp, true);
            if (!LeagueCatalog.IsBuiltIn) { LeagueCatalog.Select(LeagueCatalog.BuiltInId); ReloadLeague(); }
        }
    }
    internal async Task CareerFlowSmoke()
    {
        if (_kind != ScreenKind.Career) throw new Exception("Career flow requires career screen");
        string temp = Path.Combine(OS.GetUserDataDir(), "smoke-flow-" + Guid.NewGuid().ToString("N")); var previous = _careers;
        try
        {
            _careers = new CareerSaveRepository(temp); _mine = _teams[0]; CreateCareer();
            if (_saveView == null || _careers.List().Count != 1) throw new Exception("Career flow create failed: " + _hint.Text);
            CloseSaveView(); var active = _careers.Load(_careers.List()[0].Id); active.State["preseason"]!["done"] = true;
            var schedule = active.State["schedule"]!.AsArray(); int day = Enumerable.Range(0, schedule.Count).First(i => schedule[i]!.AsArray().Count > 0);
            active.State["day"] = day; active = _careers.Save(active.Id, active.Revision, active.State); OpenCareer(active.Id);
            if (_saveView?.FindChild("SimulateCareerDay", true, false) is not Godot.Button button) throw new Exception("Simulate button missing");
            PressSimulate(button); if (!_careerBusy) throw new Exception("Simulate button did not start work");
            while (_careerBusy) await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
            var saved = _careers.Load(active.Id); var games = saved.State["schedule"]![day]!.AsArray();
            if (saved.Revision != active.Revision + 1 || saved.State["day"]!.GetValue<int>() != day + 1 || games.Any(g => g!["played"]!.GetValue<bool>() != true || g["result"] == null))
                throw new Exception("Simulated match day was not saved through the UI");
            if (_saveView == null || _saveView.FindChild("SimulateCareerDay", true, false) is not Godot.Button) throw new Exception("Career did not reopen after simulation");
            // simOpenReport (on by default): a day that played the user's game opens its report on the calendar.
            var userPlayed = NewUserGames(active.State, saved.State);
            bool openReport = PreviewSettingsStore.Open().Get("simOpenReport") == "true" && userPlayed.Count == 1;
            if (openReport) { if (!_saveView.GameReportOpenForSmoke(userPlayed[0])) throw new Exception("simOpenReport did not open the played game's report: " + _saveView.CurrentPage); _saveView.SetPage("overview"); }
            if(_saveView.CurrentPage!="overview" || _saveView.FindChild("Overview_leaders",true,false) is not Godot.Button overviewLink)throw new Exception("Career overview missing: " + _saveView.CurrentPage);
            overviewLink.EmitSignal(Godot.Button.SignalName.Pressed);if(_saveView.CurrentPage!="leaders")throw new Exception("Overview navigation failed");
            _saveView.OpenCalendarReportForSmoke();
            _saveView!.SetPage("manage");
            if (_saveView.FindChild("ManageAutoLineup", true, false) is not Godot.Button auto || _saveView.FindChild("CareerManagement", true, false) is not CareerManagementPanel management) throw new Exception("Management controls missing");
            // «Обмены» is its own section, as in App.tsx: the trade desk shows there and hides on «Управление командой»
            if(_saveView.FindChild("TradeDesk",true,false) is not Control tradeDesk||_saveView.FindChild("ManageTab_preparation",true,false) is not Godot.Button prepTab)throw new Exception("Management sections missing");
            if(tradeDesk.IsVisibleInTree())throw new Exception("Trade desk shown on the team management page");
            _saveView.SetPage("trades");if(!tradeDesk.IsVisibleInTree()||auto.IsVisibleInTree())throw new Exception("Trades page does not show the trade desk alone");
            _saveView.SetPage("manage");prepTab.EmitSignal(Godot.Button.SignalName.Pressed);if(!auto.IsVisibleInTree())throw new Exception("Preparation tab does not show lineup actions");
            if(_saveView.FindChild("TradeToggleOwn",true,false) is not Godot.Button tradeOwn || _saveView.FindChild("TradeToggleOther",true,false) is not Godot.Button tradeOther || _saveView.FindChild("TradeVerdict",true,false) is not Godot.Label tradeVerdict || _saveView.FindChild("TradeSelection",true,false) is not Godot.Label tradeSelection)throw new Exception("Trade preview controls missing");
            tradeOwn.EmitSignal(Godot.Button.SignalName.Pressed);tradeOther.EmitSignal(Godot.Button.SignalName.Pressed);
            for(int i=0;i<600&&!tradeVerdict.HasMeta("verdict");i++)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            if(!tradeVerdict.HasMeta("verdict") || tradeVerdict.Text.Contains("Не удалось") || tradeSelection.Text.Contains("Отдаём: —") || tradeSelection.Text.Contains("Получаем: —"))throw new Exception("Trade preview UI did not evaluate selected players: "+tradeVerdict.Text);
            if(_careers.Load(active.Id).Revision!=saved.Revision||_careers.Load(active.Id).State["godotSimulationRandom"]!.GetValue<uint>()!=saved.State["godotSimulationRandom"]!.GetValue<uint>())throw new Exception("Trade preview changed slot or RNG");
            tradeOwn.EmitSignal(Godot.Button.SignalName.Pressed);if(!tradeSelection.Text.Contains("Отдаём: —"))throw new Exception("Trade selection did not toggle off");tradeOwn.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_saveView.FindChild("TradeCash",true,false) is not SpinBox draftCash||_saveView.FindChild("ScoutPartnerInfo",true,false) is not Godot.Label scoutInfo||!scoutInfo.Text.Contains("потенциал")||_saveView.FindChild("TradePlayerScouting",true,false) is not Godot.Label tradeScout||!tradeScout.Text.Contains("потенциал")||_saveView.FindChild("TradeDetails",true,false) is not Godot.Label details||!details.Text.Contains("ФОТ"))throw new Exception("Trade/scout details missing");draftCash.Value=7.5;
            var beforeDraft=_saveView.ManagementForm!.Trade;
            if (_saveView.FindChild("ContractPlayer",true,false) is not OptionButton contractPlayer || _saveView.FindChild("ContractSalary",true,false) is not SpinBox contractSalary || contractPlayer.ItemCount<2) throw new Exception("Contract form missing");
            contractPlayer.Select(1);string targetId=contractPlayer.GetItemMetadata(1).AsString();contractSalary.Value=42.5;
            if(_saveView.FindChild("ContractBonusKind",true,false) is not OptionButton bonusKind||_saveView.FindChild("ContractBonusAmount",true,false) is not SpinBox bonusAmount||_saveView.FindChild("ContractBonusAdd",true,false) is not Godot.Button bonusAdd)throw new Exception("Multi-bonus form missing");
            bonusKind.Select(1);bonusAmount.Value=1;bonusAdd.EmitSignal(Godot.Button.SignalName.Pressed);bonusKind.Select(2);bonusAmount.Value=2;bonusAdd.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_saveView.FindChild("CoachBonus_playoffs",true,false) is not SpinBox coachBonus)throw new Exception("Coach bonus form missing");coachBonus.Value=3;

            auto.EmitSignal(Godot.Button.SignalName.Pressed);
            if (management.GetChildren().OfType<ConfirmationDialog>().Any(d => d.DialogText.Contains("текущие звенья")))
                throw new Exception("Unexpected lineup confirmation dialog");
            if (!_careerBusy) throw new Exception("Management did not start work");
            while (_careerBusy) await ToSignal(GetTree().CreateTimer(.1), SceneTreeTimer.SignalName.Timeout);
            var managed = _careers.Load(active.Id);
            if(managed.Revision != saved.Revision + 1 || _saveView?.CurrentPage != "manage" || _saveView.FindChild("ManagementStatus", true, false) is not Godot.Label status || !status.Text.Contains("Звенья")) throw new Exception("Management result not saved or displayed");
            var restoredForm=_saveView.ManagementForm;
            if(restoredForm==null || restoredForm.Bonuses.Length!=2 || restoredForm.CoachBonuses.Length!=5 || Math.Abs(restoredForm.CoachBonuses[0]-3)>0.0001 || restoredForm.Target!=targetId || Math.Abs(restoredForm.Salary-42.5)>0.0001)throw new Exception($"Contract form was lost after a decision: target {restoredForm?.Target} expected {targetId}, salary {restoredForm?.Salary}");
            if(restoredForm.Trade.Partner!=beforeDraft.Partner||!restoredForm.Trade.Give.SequenceEqual(beforeDraft.Give)||!restoredForm.Trade.Get.SequenceEqual(beforeDraft.Get)||Math.Abs(restoredForm.Trade.Cash-7.5)>0.001)throw new Exception("Trade draft was lost after unrelated decision");
            if(_saveView.FindChild("ScoutPartner",true,false) is not Godot.Button sendScout)throw new Exception("Scout assignment control missing");
            uint scoutRng=managed.State["godotSimulationRandom"]!.GetValue<uint>();sendScout.EmitSignal(Godot.Button.SignalName.Pressed);while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            var afterScout=_careers.Load(active.Id);string scoutPlayer=beforeDraft.Desired;
            if(afterScout.Revision!=managed.Revision+1||afterScout.State["godotSimulationRandom"]!.GetValue<uint>()!=scoutRng||!afterScout.State["scouting"]!["assignments"]!.AsArray().Any(x=>x?["kind"]?.GetValue<string>()=="player"&&x?["target"]?.GetValue<string>()==scoutPlayer))throw new Exception("Scout assignment was not persisted without RNG");
            if(_saveView?.FindChild("ScoutCancel_player_"+scoutPlayer,true,false) is not Godot.Button cancelScout)throw new Exception("Active scouting assignment missing");
            cancelScout.EmitSignal(Godot.Button.SignalName.Pressed);while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            managed=_careers.Load(active.Id);if(managed.Revision!=afterScout.Revision+1||managed.State["scouting"]!["assignments"]!.AsArray().Any(x=>x?["kind"]?.GetValue<string>()=="player"&&x?["target"]?.GetValue<string>()==scoutPlayer)||managed.State["godotSimulationRandom"]!.GetValue<uint>()!=scoutRng)throw new Exception("Scout cancellation not saved");
            CloseSaveView(); OpenCareer(active.Id); if (_saveView == null || _careers.Load(active.Id).Revision != managed.Revision) throw new Exception("Managed career did not reopen"); CloseSaveView();
            // Test a decision and manual lineup through the real controls and disk service.
            managed=_careers.Load(active.Id); var ownTeam=managed.State["teams"]![managed.State["userTeamId"]!.GetValue<string>()]!.AsObject();
            foreach(var id in ownTeam["players"]!.AsArray()) { var p=managed.State["players"]![id!.GetValue<string>()]!.AsObject(); p.Remove("injury"); p["inLtir"]=false; }
            managed.State["league"]!["salaryCap"]=10000000000L;managed.State["board"]!["confidence"]=20;
            string counterPartner=beforeDraft.Partner,counterOwn=beforeDraft.Give[0],counterOther=beforeDraft.Get[0];
            managed.State["offers"]=new JsonArray(new JsonObject{["id"]=777,["from"]=counterPartner,["give"]=new JsonArray(counterOther),["get"]=new JsonArray(counterOwn),["day"]=day,["expires"]=day+5,["reason"]="Тестовое предложение"});
            managed.State["press"]=new JsonObject { ["id"]=99,["day"]=day,["gameId"]=1,["topic"]="Тема",["question"]="Вопрос?",["options"]=new JsonArray(new JsonObject { ["id"]="yes",["text"]="Да",["effects"]=new JsonObject { ["morale"]=1,["board"]=0,["fans"]=0 } }) };
            managed=_careers.Save(active.Id,managed.Revision,managed.State); OpenCareer(active.Id); _saveView!.SetPage("inbox");
            if(_saveView.FindChild("InboxOpen_press",true,false) is not Godot.Button openPress)throw new Exception("Press decision missing");
            openPress.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_saveView.FindChild("PressOption_yes",true,false) is not Godot.Button answer)throw new Exception("Press decision missing");
            answer.EmitSignal(Godot.Button.SignalName.Pressed); if(!_careerBusy)throw new Exception("Press decision did not start");
            while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            var afterPress=_careers.Load(active.Id);if(afterPress.State["press"]!=null||_saveView?.CurrentPage!="inbox")throw new Exception("Press decision not saved");
            if(_saveView.FindChild("CareerInbox",true,false) is not CareerInboxPanel inbox||!await inbox.TasksReady())throw new Exception("Derived inbox tasks unavailable");
            if(_saveView.FindChild("InboxOpen_offer_777",true,false) is not Godot.Button openOffer)throw new Exception("Offer decision missing");
            openOffer.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_saveView.FindChild("InboxCounter_777",true,false) is not Godot.Button counter)throw new Exception("Counteroffer navigation missing");counter.EmitSignal(Godot.Button.SignalName.Pressed);
            var counterForm=_saveView.ManagementForm?.Trade;if(_saveView.CurrentPage!="trades"||counterForm==null||counterForm.Partner!=counterPartner||!counterForm.Give.SequenceEqual(new[]{counterOwn})||!counterForm.Get.SequenceEqual(new[]{counterOther})||counterForm.Cash!=0||_careers.Load(active.Id).Revision!=afterPress.Revision)throw new Exception("Counteroffer draft was not opened on trades desk without saving");_saveView.SetPage("inbox");
            string boardTask="board-"+(afterPress.State["day"]!.GetValue<int>()>>3);
            var boardCard=inbox.FindChildren("*","VBoxContainer",true,false).OfType<VBoxContainer>().FirstOrDefault(c=>c.HasMeta("task_id")&&c.GetMeta("task_id").AsString()==boardTask);
            if(boardCard?.FindChild("InboxTaskOpen",true,false) is not Godot.Button boardOpen)throw new Exception("Inbox navigation missing");boardOpen.EmitSignal(Godot.Button.SignalName.Pressed);if(_saveView.CurrentPage!="overview")throw new Exception("Inbox navigation opened wrong page");_saveView.SetPage("inbox");
            var taskButton=inbox.FindChildren("*","Button",true,false).OfType<Godot.Button>().FirstOrDefault(b=>b.Name.ToString().StartsWith("InboxDismissButton",StringComparison.Ordinal)&&b.HasMeta("task_id")&&b.GetMeta("task_id").AsString()==boardTask);
            if(taskButton==null)taskButton=inbox.FindChildren("*","Button",true,false).OfType<Godot.Button>().FirstOrDefault(b=>b.HasMeta("task_id")&&b.GetMeta("task_id").AsString()==boardTask);
            if(taskButton==null)throw new Exception("Board inbox task missing");uint beforeRng=afterPress.State["godotSimulationRandom"]!.GetValue<uint>();long beforeRev=afterPress.Revision;taskButton.EmitSignal(Godot.Button.SignalName.Pressed);
            while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            afterPress=_careers.Load(active.Id);if(afterPress.Revision!=beforeRev+1||afterPress.State["inboxDismissed"]?[boardTask]==null||afterPress.State["godotSimulationRandom"]!.GetValue<uint>()!=beforeRng)throw new Exception("Inbox dismissal did not save without changing RNG");
            if(_saveView?.FindChild("CareerInbox",true,false) is not CareerInboxPanel reopened||!await reopened.TasksReady())throw new Exception("Dismissed inbox failed to reload");
            if(reopened.FindChildren("*","Button",true,false).OfType<Godot.Button>().Any(b=>b.HasMeta("task_id")&&b.GetMeta("task_id").AsString()==boardTask))throw new Exception("Dismissed task remained visible");
            _saveView!.SetPage("lineup");
            var chosen=afterPress.State["teams"]![afterPress.State["userTeamId"]!.GetValue<string>()]!["lineup"]!["F"]![1]![0]!.GetValue<string>();
            if(_saveView.FindChild("LineupManualToggle",true,false) is not Godot.Button lineupToggle)throw new Exception("Lineup editor missing");
            lineupToggle.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_saveView.FindChild("LineupEditorWindow",true,false) is not CareerSurfaceWindow lineupWindow)throw new Exception("Lineup editor window missing");
            if(_saveView.FindChild("LineupPlayer",true,false) is not OptionButton candidates || _saveView.FindChild("LineupApply",true,false) is not Godot.Button apply)throw new Exception("Lineup editor missing");
            int playerIndex=-1;for(int i=0;i<candidates.ItemCount;i++)if(candidates.GetItemMetadata(i).AsString()==chosen){playerIndex=i;break;}
            if(playerIndex<0)throw new Exception("Lineup candidate missing");candidates.Select(playerIndex);apply.EmitSignal(Godot.Button.SignalName.Pressed);
            if(!_careerBusy)throw new Exception("Lineup edit did not start");while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            var afterLineup=_careers.Load(active.Id);if(afterLineup.State["teams"]![afterLineup.State["userTeamId"]!.GetValue<string>()]!["lineup"]!["F"]![0]![0]!.GetValue<string>()!=chosen || _saveView?.CurrentPage!="lineup")throw new Exception("Lineup edit not saved");
            CloseSaveView(); OpenCareer(active.Id);if(_careers.Load(active.Id).Revision!=afterLineup.Revision)throw new Exception("Decisions did not reopen");CloseSaveView();
            CareerPeriodPlayback.ShootoutSmoke(this);CareerPeriodPlayback.ReplayRevealSmoke(this);CareerPeriodPlayback.SettingsSmoke(this);CareerPeriodPlayback.BenchRevealSmoke(this);CareerPeriodPlayback.ManpowerSmoke(this);CareerPeriodPlayback.ShotRevealSmoke(this);CareerPeriodPlayback.GoalieRevealSmoke(this);CareerPeriodPlayback.EventLogSmoke(this);CareerRevealedLog.Smoke(this);CareerMatchPanel.AdviceSmoke(this);CareerBreakStats.Smoke(this);await CareerMatchPanel.ShootoutReplaySmoke(this);
            // Play today's user game on the ice; leaving before the siren saves nothing, the siren saves once.
            {
                var playSlot=_careers.Load(active.Id);string playUser=playSlot.State["userTeamId"]!.GetValue<string>();
                int playDay=Enumerable.Range(playSlot.State["day"]!.GetValue<int>(),playSlot.State["schedule"]!.AsArray().Count-playSlot.State["day"]!.GetValue<int>()).First(i=>playSlot.State["schedule"]![i]!.AsArray().Any(g=>g!["played"]!.GetValue<bool>()==false&&(g["home"]!.GetValue<string>()==playUser||g["away"]!.GetValue<string>()==playUser)));
                playSlot.State["day"]=playDay;playSlot.State["press"]=null;playSlot=_careers.Save(playSlot.Id,playSlot.Revision,playSlot.State);OpenCareer(playSlot.Id);
                long playGame=playSlot.State["schedule"]![playDay]!.AsArray().First(g=>g!["home"]!.GetValue<string>()==playUser||g!["away"]!.GetValue<string>()==playUser)!["id"]!.GetValue<long>();
                if(_saveView?.FindChild("CareerMatchPlay2D",true,false) is not Godot.Button play2d||_saveView.FindChild("CareerMatchStart",true,false) is not Godot.Button)throw new Exception("Career 2D match choice missing");
                _careerPlayFixture=true;_quickSmokeSeed=7;play2d.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;
                for(int i=0;i<600&&_careerPeriod==null;i++)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                if(_careerPeriod==null||_saveView==null||_saveView.Visible)throw new Exception("Career 2D match did not open");
                // Leave before the siren: no write, the game stays unplayed and can be chosen again.
                CloseCareerPlay();
                if(_careerPeriod!=null||_careers.Load(active.Id).Revision!=playSlot.Revision||_saveView?.FindChild("CareerMatchPlay2D",true,false) is not Godot.Button again)throw new Exception("Leaving a career 2D match changed the save");
                _quickSmokeSeed=7;again.EmitSignal(Godot.Button.SignalName.Pressed);_quickSmokeSeed=null;
                for(int i=0;i<600&&_careerPeriod==null;i++)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                if(_careerPeriod==null)throw new Exception("Career 2D match did not reopen");
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!_careerPeriod.CareerPlayForSmoke())throw new Exception("Career 2D match did not reach the siren");
                for(int i=0;i<1200&&(_careerBusy||_careerPeriod.CareerSaving);i++)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                if(_careerPeriod.CareerSaving||_careerPeriod.FindChild("PeriodStatus",true,false) is not Godot.Label playStatus||!playStatus.Text.Contains("сохранён в карьеру"))throw new Exception("Career 2D match was not saved: "+_careerPlayMessage);
                CloseCareerPlay();_careerPlayFixture=false;
                var played=_careers.Load(active.Id);
                var playedGame=played.State["schedule"]!.AsArray().SelectMany(d=>d!.AsArray()).First(g=>g!["id"]!.GetValue<long>()==playGame)!;
                if(played.Revision!=playSlot.Revision+1||playedGame["played"]?.GetValue<bool>()!=true||played.State["godotMatch"]!=null||played.State["day"]!.GetValue<int>()<=playDay)throw new Exception("Career 2D match result not committed once");
                // The saved snapshot is slimmed like the original (result.events emptied): goals come
                // from the score, minus the shootout winner's extra goal.
                var playedResult=playedGame["result"]!;
                int goals=playedResult["homeScore"]!.GetValue<int>()+playedResult["awayScore"]!.GetValue<int>()-(playedResult["so"]?.GetValue<bool>()==true?1:0);
                if(goals>0&&(playedGame["godotGoalReplays"] is not JsonArray recorded||recorded.Count==0||recorded.Count>goals||recorded.Any(r=>r?["event"]?["type"]?.GetValue<string>()!="goal")||playedGame["godotGoalReplaySource"]?.GetValue<string>()!="rink"))throw new Exception("Career 2D goal recordings do not match the goals");
                if(goals==0&&playedGame["godotGoalReplays"]!=null)throw new Exception("Career 2D recordings without goals");
                if(_saveView==null||!_saveView.Visible)throw new Exception("Career view did not return after the 2D match");
                CloseSaveView();
            }
            // Play an actual user game through the period controls; reopen between blocks.
            var matchSlot=_careers.Load(active.Id);string user=matchSlot.State["userTeamId"]!.GetValue<string>();
            int matchDay=Enumerable.Range(matchSlot.State["day"]!.GetValue<int>(),matchSlot.State["schedule"]!.AsArray().Count-matchSlot.State["day"]!.GetValue<int>()).First(i=>matchSlot.State["schedule"]![i]!.AsArray().Any(g=>g!["played"]!.GetValue<bool>()==false&&(g["home"]!.GetValue<string>()==user||g["away"]!.GetValue<string>()==user)));
            matchSlot.State["day"]=matchDay;matchSlot.State["press"]=null;matchSlot=_careers.Save(matchSlot.Id,matchSlot.Revision,matchSlot.State);OpenCareer(matchSlot.Id);
            if(_saveView?.FindChild("CareerMatchStart",true,false) is not Godot.Button startMatch)throw new Exception("Coach match start missing");startMatch.EmitSignal(Godot.Button.SignalName.Pressed);
            while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            string stagedPpA="",stagedPpB="",stagedSwapA="",stagedSwapB="";
            for(int block=0;block<34;block++)
            {
                matchSlot=_careers.Load(matchSlot.Id);if(matchSlot.State["godotMatch"]==null)throw new Exception("Match journal missing");if(matchSlot.State["godotMatch"]!["version"]!.GetValue<int>()!=7)throw new Exception("New match did not select snapshot-safe journal");
                CloseSaveView();OpenCareer(matchSlot.Id);
                if(matchSlot.State["godotMatch"]!["revealPending"]?.GetValue<bool>()==true)
                {
                    if(_saveView?.FindChild("CareerMatchCommit",true,false)!=null||_saveView?.FindChild("CareerMatchAdvance",true,false)!=null||_saveView?.FindChild("IntermissionStats",true,false)!=null||_saveView?.FindChild("FinalMatchStats",true,false)!=null)throw new Exception("Pending period leaked match controls or statistics");
                    if(block==2)
                    {
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel ppPanel||!await ppPanel.PeriodReady())throw new Exception("Power-play period unavailable");
                        string a=matchSlot.State["players"]![stagedPpA]!["name"]!.GetValue<string>(),b=matchSlot.State["players"]![stagedPpB]!["name"]!.GetValue<string>();
                        if(ppPanel.FindChild("PeriodPP1",true,false) is not Label pp1||!pp1.Text.Contains(a)||ppPanel.FindChild("PeriodPP2",true,false) is not Label pp2||!pp2.Text.Contains(b))throw new Exception("Power-play change not visible during next period");
                    }
                    if(block==1)
                    {
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel initial||!await initial.PeriodReady())throw new Exception("Period reconstruction failed");
                        if(initial.FindChild("PeriodLogToggle",true,false) is not Godot.Button eventLog)throw new Exception("Event log unavailable");eventLog.EmitSignal(Godot.Button.SignalName.Pressed);if(initial.FindChild("PeriodLogText",true,false) is not Godot.Label log||log.Text.Length==0)throw new Exception("Event log did not open");eventLog.EmitSignal(Godot.Button.SignalName.Pressed);
                        if(initial.FindChild("PeriodGoalieStats",true,false) is not Godot.Label goalieStats||!goalieStats.Text.Contains("Вратари"))throw new Exception("Live goalie statistics unavailable");
                        if(initial.FindChild("PeriodShotMapToggle",true,false) is not Godot.Button liveMap)throw new Exception("Live shot map unavailable");liveMap.EmitSignal(Godot.Button.SignalName.Pressed);if(initial.FindChild("PeriodShotMap",true,false) is not CareerShotMap)throw new Exception("Live shot map did not open");liveMap.EmitSignal(Godot.Button.SignalName.Pressed);
                        if(_saveView.FindChild("PeriodSave",true,false) is not Godot.Button save)throw new Exception("Period checkpoint missing");save.EmitSignal(Godot.Button.SignalName.Pressed);
                        while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                        matchSlot=_careers.Load(matchSlot.Id);if(matchSlot.State["godotMatch"]!["revealCursor"]==null)throw new Exception("Period checkpoint not saved");double savedCursor=matchSlot.State["godotMatch"]!["revealCursor"]!.GetValue<double>();
                        CloseSaveView();OpenCareer(matchSlot.Id);
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel coachPanel||!await coachPanel.PeriodReady())throw new Exception("Live coach playback unavailable");
                        if(_saveView.FindChild("PeriodCoach_timeout",true,false) is not Godot.Button timeout||timeout.Disabled)throw new Exception("Live timeout unavailable");timeout.EmitSignal(Godot.Button.SignalName.Pressed);
                        while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                        matchSlot=_careers.Load(matchSlot.Id);var interventions=matchSlot.State["godotMatch"]!["steps"]![0]!["interventions"] as JsonArray;
                        if(interventions?.Count!=1||interventions[0]!["kind"]!.GetValue<string>()!="timeout"||matchSlot.State["godotMatch"]!["view"]!["timeoutUsed"]!.GetValue<bool>()!=true)throw new Exception("Live timeout was not saved");
                        savedCursor=matchSlot.State["godotMatch"]!["revealCursor"]!.GetValue<double>();CloseSaveView();OpenCareer(matchSlot.Id);
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel advanced||!await advanced.PeriodReady())throw new Exception("Advanced bench unavailable");
                        if(_saveView.FindChild("PeriodCoachBench",true,false) is not Godot.Button bench||bench.Disabled)throw new Exception("Bench control missing");bench.EmitSignal(Godot.Button.SignalName.Pressed);
                        while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                        matchSlot=_careers.Load(matchSlot.Id);interventions=matchSlot.State["godotMatch"]!["steps"]![0]!["interventions"] as JsonArray;
                        if(interventions?.Count!=2||interventions[1]!["kind"]!.GetValue<string>() is not ("bench_short" or "bench_full"))throw new Exception("Bench intervention not saved");
                        savedCursor=matchSlot.State["godotMatch"]!["revealCursor"]!.GetValue<double>();CloseSaveView();OpenCareer(matchSlot.Id);
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel lines||!await lines.PeriodReady())throw new Exception("Line controls unavailable");
                        if(_saveView.FindChild("PeriodCoachSwap",true,false) is not Godot.Button swapLines||swapLines.Disabled)throw new Exception("Line swap control missing");swapLines.EmitSignal(Godot.Button.SignalName.Pressed);
                        while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                        matchSlot=_careers.Load(matchSlot.Id);interventions=matchSlot.State["godotMatch"]!["steps"]![0]!["interventions"] as JsonArray;
                        if(interventions?.Count!=3||interventions[2]!["kind"]!.GetValue<string>()!="swap_12")throw new Exception("Line swap not saved");
                        string firstGoalie=matchSlot.State["godotMatch"]!["view"]!["goalie"]!.GetValue<string>(),reserveGoalie=matchSlot.State["godotMatch"]!["view"]!["backup"]!.GetValue<string>();
                        savedCursor=matchSlot.State["godotMatch"]!["revealCursor"]!.GetValue<double>();CloseSaveView();OpenCareer(matchSlot.Id);
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel goaliePanel||!await goaliePanel.PeriodReady())throw new Exception("Goalie controls unavailable");
                        if(_saveView.FindChild("PeriodCoachGoalie",true,false) is not Godot.Button changeGoalie||changeGoalie.Disabled)throw new Exception("Goalie substitution unavailable");changeGoalie.EmitSignal(Godot.Button.SignalName.Pressed);
                        while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                        matchSlot=_careers.Load(matchSlot.Id);if(matchSlot.State["godotMatch"]!["view"]!["goalie"]!.GetValue<string>()!=reserveGoalie||matchSlot.State["godotMatch"]!["view"]!["backup"]!.GetValue<string>()!=firstGoalie)throw new Exception("Goalie intervention not saved");
                        savedCursor=matchSlot.State["godotMatch"]!["revealCursor"]!.GetValue<double>();CloseSaveView();OpenCareer(matchSlot.Id);
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel afterGoalie||!await afterGoalie.PeriodReady()||_saveView.FindChild("PeriodCoachSwap",true,false) is not Godot.Button swapAgain)throw new Exception("Replan after goalie swap unavailable");swapAgain.EmitSignal(Godot.Button.SignalName.Pressed);
                        while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                        matchSlot=_careers.Load(matchSlot.Id);if(matchSlot.State["godotMatch"]!["view"]!["goalie"]!.GetValue<string>()!=reserveGoalie||matchSlot.State["godotMatch"]!["view"]!["backup"]!.GetValue<string>()!=firstGoalie)throw new Exception("Later intervention lost goalie swap");
                        savedCursor=matchSlot.State["godotMatch"]!["revealCursor"]!.GetValue<double>();CloseSaveView();OpenCareer(matchSlot.Id);
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel panel||!await panel.PeriodSmoke(savedCursor))throw new Exception("Period reconstruction UI failed");
                    }
                    if(block==1)
                    {
                        if(_saveView?.FindChild("PeriodContinue",true,false) is not Godot.Button resume||resume.Disabled)throw new Exception("Period completion missing");resume.EmitSignal(Godot.Button.SignalName.Pressed);
                    }
                    else
                    {
                        if(_saveView?.FindChild("PeriodSkip",true,false) is not Godot.Button skip)throw new Exception("Period skip missing");skip.EmitSignal(Godot.Button.SignalName.Pressed);
                        var dialog=_saveView.FindChildren("*","ConfirmationDialog",true,false).OfType<ConfirmationDialog>().FirstOrDefault(x=>x.Title=="Пропустить просмотр?");if(dialog==null)throw new Exception("Period skip confirmation missing");dialog.EmitSignal(AcceptDialog.SignalName.Confirmed);dialog.Hide();
                    }
                    while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                    matchSlot=_careers.Load(matchSlot.Id);if(matchSlot.State["godotMatch"]!["revealPending"]?.GetValue<bool>()!=false)throw new Exception("Period reveal not saved");
                    string stage=matchSlot.State["godotMatch"]!["view"]!["status"]!.GetValue<string>();
                    if(stage is "playing" or "ot")
                    {
                        long revision=matchSlot.Revision;uint rng=matchSlot.State["godotSimulationRandom"]!.GetValue<uint>();
                        if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel advicePanel||!await advicePanel.AdviceReady()||advicePanel.FindChild("IntermissionAdvice",true,false)==null)throw new Exception("Intermission advice unavailable");
                        if(advicePanel.FindChild("CareerBreakStats",true,false) is not CareerBreakStats breakStats||breakStats.FindChild("BreakStatsMatch",true,false) is not Godot.Button matchStats||breakStats.FindChild("BreakStatsPeriod",true,false) is not Godot.Button periodStats)throw new Exception("Intermission statistics unavailable");
                        matchStats.EmitSignal(Godot.Button.SignalName.Pressed);periodStats.EmitSignal(Godot.Button.SignalName.Pressed);
                        if(advicePanel.FindChild("MatchShotMapToggle",true,false) is not Godot.Button matchMap)throw new Exception("Intermission shot map unavailable");matchMap.EmitSignal(Godot.Button.SignalName.Pressed);if(advicePanel.FindChild("MatchShotMap",true,false) is not CareerShotMap)throw new Exception("Intermission shot map did not open");matchMap.EmitSignal(Godot.Button.SignalName.Pressed);
                        if(advicePanel.FindChild("MatchLogTeam",true,false) is not OptionButton matchTeams||matchTeams.ItemCount!=3||advicePanel.FindChild("MatchLogPeriod",true,false) is not OptionButton matchPeriods||matchPeriods.ItemCount<2)throw new Exception("Match history filters unavailable");
                        if(advicePanel.FindChild("MatchLogToggle",true,false) is not Godot.Button matchLog)throw new Exception("Match history unavailable");matchLog.EmitSignal(Godot.Button.SignalName.Pressed);if(advicePanel.FindChild("MatchLogCount",true,false) is not Godot.Label logCount||logCount.Text.Contains("Событий: 0"))throw new Exception("Match history empty");matchLog.EmitSignal(Godot.Button.SignalName.Pressed);
                        var unchanged=_careers.Load(matchSlot.Id);if(unchanged.Revision!=revision||unchanged.State["godotSimulationRandom"]!.GetValue<uint>()!=rng)throw new Exception("Advice changed save or RNG");
                        if(block==1)
                        {
                            if(advicePanel.FindChild("IntermissionPpFirst",true,false) is not OptionButton ppFirst||advicePanel.FindChild("IntermissionPpSecond",true,false) is not OptionButton ppSecond||advicePanel.FindChild("IntermissionPpSelect",true,false) is not Godot.Button selectPp||selectPp.Disabled||advicePanel.FindChild("IntermissionPpClear",true,false) is not Godot.Button clearPp)throw new Exception("Intermission power-play selectors unavailable");
                            stagedPpA=ppSecond.GetItemMetadata(ppSecond.Selected).AsString();stagedPpB=ppFirst.GetItemMetadata(ppFirst.Selected).AsString();selectPp.EmitSignal(Godot.Button.SignalName.Pressed);
                            if(clearPp.Disabled||_careers.Load(matchSlot.Id).Revision!=revision)throw new Exception("Power-play staging saved prematurely");clearPp.EmitSignal(Godot.Button.SignalName.Pressed);if(!clearPp.Disabled)throw new Exception("Power-play staging did not clear");selectPp.EmitSignal(Godot.Button.SignalName.Pressed);
                            if(advicePanel.FindChild("IntermissionSwapFirst",true,false) is not OptionButton swapFirst||advicePanel.FindChild("IntermissionSwapSecond",true,false) is not OptionButton swapSecond||advicePanel.FindChild("IntermissionSwapSelect",true,false) is not Godot.Button selectSwap||advicePanel.FindChild("IntermissionSwapClear",true,false) is not Godot.Button clearSwap)throw new Exception("Skater swap controls unavailable");
                            var swapChoices=Enumerable.Range(0,swapFirst.ItemCount).Where(i=>swapFirst.GetItemMetadata(i).AsString()!=stagedPpA&&swapFirst.GetItemMetadata(i).AsString()!=stagedPpB).Take(2).ToArray();if(swapChoices.Length<2)throw new Exception("Not enough skaters for swap");swapFirst.Select(swapChoices[0]);swapFirst.EmitSignal(OptionButton.SignalName.ItemSelected,(long)swapChoices[0]);swapSecond.Select(swapChoices[1]);swapSecond.EmitSignal(OptionButton.SignalName.ItemSelected,(long)swapChoices[1]);stagedSwapA=swapFirst.GetItemMetadata(swapFirst.Selected).AsString();stagedSwapB=swapSecond.GetItemMetadata(swapSecond.Selected).AsString();if(selectSwap.Disabled)throw new Exception("Valid skater swap disabled");selectSwap.EmitSignal(Godot.Button.SignalName.Pressed);if(clearSwap.Disabled||_careers.Load(matchSlot.Id).Revision!=revision)throw new Exception("Skater swap saved prematurely");clearSwap.EmitSignal(Godot.Button.SignalName.Pressed);if(!clearSwap.Disabled)throw new Exception("Skater swap did not clearSwap");selectSwap.EmitSignal(Godot.Button.SignalName.Pressed);
                        }
                    }
                    else
                    {
                        if(_saveView?.FindChild("IntermissionAdvice",true,false)!=null)throw new Exception("Advice visible outside intermission");
                        if(stage is "so" or "done")
                        {
                            long revision=matchSlot.Revision;uint rng=matchSlot.State["godotSimulationRandom"]!.GetValue<uint>();
                            if(_saveView?.FindChild("CareerMatchPanel",true,false) is not CareerMatchPanel statsPanel||!await statsPanel.StatsReady()||statsPanel.FindChild("FinalMatchStats",true,false)==null||statsPanel.FindChild("CareerBreakStats",true,false)==null)throw new Exception("Final match statistics unavailable");
                            if(statsPanel.FindChild("MatchShotMapToggle",true,false) is not Godot.Button finalMap)throw new Exception("Final shot map unavailable");finalMap.EmitSignal(Godot.Button.SignalName.Pressed);if(statsPanel.FindChild("MatchShotMap",true,false) is not CareerShotMap)throw new Exception("Final shot map did not open");finalMap.EmitSignal(Godot.Button.SignalName.Pressed);
                            if(statsPanel.FindChild("MatchLogToggle",true,false) is not Godot.Button finalLog)throw new Exception("Final match history unavailable");finalLog.EmitSignal(Godot.Button.SignalName.Pressed);if(statsPanel.FindChild("MatchLogCount",true,false) is not Godot.Label finalCount||finalCount.Text.Contains("Событий: 0"))throw new Exception("Final match history empty");
                            var unchanged=_careers.Load(matchSlot.Id);if(unchanged.Revision!=revision||unchanged.State["godotSimulationRandom"]!.GetValue<uint>()!=rng)throw new Exception("Final statistics changed save or RNG");
                        }
                    }
                }
                if(_saveView?.FindChild("CareerMatchCommit",true,false) is Godot.Button finish){finish.EmitSignal(Godot.Button.SignalName.Pressed);while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);break;}
                if(_saveView?.FindChild("CareerMatchAdvance",true,false) is not Godot.Button next)throw new Exception("Period control missing");next.EmitSignal(Godot.Button.SignalName.Pressed);
                while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
                if(block==1){var savedPp=_careers.Load(matchSlot.Id).State["godotMatch"]!["steps"]![1]!["ppChange"];if(savedPp?["a"]?.GetValue<string>()!=stagedPpA||savedPp?["b"]?.GetValue<string>()!=stagedPpB)throw new Exception("Power-play selection not saved with next period");var savedSwap=_careers.Load(matchSlot.Id).State["godotMatch"]!["steps"]![1]!["swapChange"];if(savedSwap?["a"]?.GetValue<string>()!=stagedSwapA||savedSwap?["b"]?.GetValue<string>()!=stagedSwapB)throw new Exception("Skater swap not saved with next period");}
            }
            matchSlot=_careers.Load(matchSlot.Id);if(matchSlot.State["godotMatch"]!=null||matchSlot.State["day"]!.GetValue<int>()!=matchDay+1)throw new Exception("Coached match was not committed");CloseSaveView();
            // Offseason decisions exercise actual controls and are persisted before the next season.
            var off=MakeOffseasonFixture(_careers.Load(matchSlot.Id));string first=off.State["offseason"]!["expiring"]![0]!.GetValue<string>(),second=off.State["offseason"]!["expiring"]![1]!.GetValue<string>();
            OpenCareer(off.Id);_saveView!.SetPage("offseason");
            if(_saveView.FindChild("OffseasonNegotiate_"+first,true,false) is not Godot.Button negotiate)throw new Exception("Offseason negotiation missing");negotiate.EmitSignal(Godot.Button.SignalName.Pressed);
            if(_saveView.CurrentPage!="contracts"||_saveView.FindChild("ContractPlayer",true,false) is not OptionButton offTarget||offTarget.GetItemMetadata(offTarget.Selected).AsString()!=first)throw new Exception("Offseason negotiation target failed");_saveView.SetPage("offseason");
            void Confirm(string name,string text){if(_saveView?.FindChild(name,true,false) is not Godot.Button b)throw new Exception("Missing "+name);b.EmitSignal(Godot.Button.SignalName.Pressed);var d=_saveView.FindChildren("*","ConfirmationDialog",true,false).OfType<ConfirmationDialog>().FirstOrDefault(x=>x.DialogText.Contains(text));if(d==null)throw new Exception("Confirmation missing: "+name);d.EmitSignal(AcceptDialog.SignalName.Confirmed);d.Hide();}
            Confirm("OffseasonQualify_"+first,"права ОСА");while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            off=_careers.Load(off.Id);if(off.State["players"]![first]!["teamId"]!=null||off.State["players"]![first]!["rightsTeamId"]!.GetValue<string>()!=user)throw new Exception("Qualifying offer not saved");
            Confirm("OffseasonLetGo_"+second,"без сохранения прав");while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            off=_careers.Load(off.Id);if(off.State["players"]![second]!["teamId"]!=null||off.State["players"]![second]!["rightsTeamId"]!=null)throw new Exception("Release not saved");
            if(_saveView?.FindChild("OffseasonDraftPick",true,false) is not Godot.Button draftPick)throw new Exception("Draft choice missing");draftPick.EmitSignal(Godot.Button.SignalName.Pressed);while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            off=_careers.Load(off.Id);if(off.State["offseason"]!["draft"]!["picks"]!.AsArray().Count!=1)throw new Exception("Draft choice not saved");
            Confirm("HallJersey_legend-smoke","статус номера");while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            off=_careers.Load(off.Id);if(!off.State["hallOfFame"]![0]!["jerseyRetired"]!.GetValue<bool>())throw new Exception("Jersey decision not saved");
            Confirm("OffseasonNextSeason","Оставшийся драфт");while(_careerBusy)await ToSignal(GetTree().CreateTimer(.1),SceneTreeTimer.SignalName.Timeout);
            off=_careers.Load(off.Id);if(off.State["phase"]!.GetValue<string>()!="season"||off.State["offseason"]!=null)throw new Exception("Next season not saved");CloseSaveView();
            GD.Print("Career offseason UI, decisions, draft and next season passed");
            GD.Print("Career coaching match UI and reload passed");
            GD.Print("Career UI match-day, decisions and lineup smoke passed");
        }
        finally { _careers = previous; if (Directory.Exists(temp)) Directory.Delete(temp, true); RefreshCareers(); }
    }
    internal void Smoke()
    {
        if (_teams.Count != 24 || _teams.Sum(t => t.Players.Count) != 648 || _teams[0].Id != "vyuga" || _teams[0].Strength != 81 || _teams[0].Players.Count(p => p.InFarm) != 3) throw new Exception("Built-in league is missing or incorrect");
        using var expected = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/club-ratings.json"));
        foreach (var club in _teams)
        {
            var reference = expected.RootElement.GetProperty(club.Id);
            if (club.Strength != reference.GetProperty("strength").GetInt32()) throw new Exception("Club strength differs from original: " + club.Id);
            var originalCandidates = reference.GetProperty("candidates").EnumerateArray().Select(x => x.GetString()).ToArray();
            if (!QuickLineup.Candidates(club).Select(p => p.Id).SequenceEqual(originalCandidates)) throw new Exception("Shootout candidate order differs from original: " + club.Id);
            foreach (var player in club.Players)
                if (player.Overall != reference.GetProperty("players").GetProperty(player.Id).GetInt32()) throw new Exception("Player rating differs from original: " + player.Id);
            if (GD.Load<Texture2D>(LeagueCatalog.Base + club.Logo) == null) throw new Exception("Club logo missing: " + club.Id);
            if (!_uniforms.TryGetValue(club.Id, out var kits) || kits.Count != 4 || kits[0].Id != "home" || kits[1].Id != "away") throw new Exception("Club uniforms missing: " + club.Id);
        }
        var startName = _kind == ScreenKind.Career ? "StartCareer" : "StartMatch";
        if (FindChild(startName, true, false) is not Button start || !start.Disabled) throw new Exception("Unported start must be disabled");
        var team = _grid.FindChild("Team_vyuga", true, false) as Button;
        if (team == null) throw new Exception("Team tile missing"); team.EmitSignal(Godot.Button.SignalName.Pressed);
        if (_mine?.Id != "vyuga") throw new Exception("Team selection failed");
        if (_kind == ScreenKind.Career)
        {
            if (_generateSchedule == null || _generateSchedule.Disabled) throw new Exception("Generated calendar button unavailable");
            if (_createCareer == null || _createCareer.Disabled) throw new Exception("Career draft button unavailable");
            string tempCareers = Path.Combine(OS.GetUserDataDir(), "smoke-careers-" + Guid.NewGuid().ToString("N")); var previousCareers = _careers;
            try
            {
                _careers = new CareerSaveRepository(tempCareers); _createCareer.EmitSignal(Godot.Button.SignalName.Pressed); _createCareerConfirm.EmitSignal(AcceptDialog.SignalName.Confirmed); _createCareerConfirm.Hide();
                if (_careers.List().Count != 1 || _saveView == null) throw new Exception("Career draft creation failed: " + _hint.Text);
                CloseSaveView(); var created = _careers.List()[0];
                var active = _careers.Load(created.Id); active.State["preseason"]!["done"] = true; active = _careers.Save(active.Id, active.Revision, active.State);
                string code = Godot.FileAccess.GetFileAsString("res://assets/runtime/career-kernel.js");
                var service = new CareerSimulationService(_careers, new CareerSimulationKernel(code));
                var advanced = service.Advance(active.Id, active.Revision, "day", 1700000000000);
                if (advanced.Slot.State["day"]!.GetValue<int>() != 1 || _careers.Load(created.Id).Revision != advanced.Slot.Revision) throw new Exception("Career day did not persist");
                RefreshCareers(); OpenCareer(created.Id); if (_saveView == null || _saveView.FindChild("SimulateCareerDay", true, false) is not Godot.Button) throw new Exception("Career simulation view failed"); CloseSaveView();
                if (_careerSlots.FindChild("CareerDelete_" + created.Id, true, false) is not Button deleteCareer) throw new Exception("Career delete missing");
                deleteCareer.EmitSignal(Godot.Button.SignalName.Pressed); _deleteCareerConfirm.EmitSignal(AcceptDialog.SignalName.Confirmed); _deleteCareerConfirm.Hide();
                if (_careers.List().Count != 0) throw new Exception("Career delete failed");
            }
            finally { _careers = previousCareers; if (Directory.Exists(tempCareers)) Directory.Delete(tempCareers, true); RefreshCareers(); }
            var generated = BuiltInSeason.Generate(_teams);
            using (var reference = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/builtin-schedule-smoke.json")))
            {
                var expectedSchedule = reference.RootElement;
                if (generated.NextId != expectedSchedule.GetProperty("nextId").GetInt32() || generated.Days.Count != expectedSchedule.GetProperty("days").GetArrayLength()) throw new Exception("Built-in schedule length differs");
                int d = 0;
                foreach (var day in expectedSchedule.GetProperty("days").EnumerateArray())
                {
                    if (generated.Days[d].Count != day.GetArrayLength()) throw new Exception("Built-in schedule games differ at day " + d);
                    int i = 0; foreach (var original in day.EnumerateArray())
                    {
                        var game = generated.Days[d][i++];
                        if (game.Id != original.GetProperty("id").GetInt32() || game.Day != original.GetProperty("day").GetInt32() || game.Home != original.GetProperty("home").GetString() || game.Away != original.GetProperty("away").GetString()) throw new Exception("Built-in schedule game differs at day " + d);
                    }
                    d++;
                }
            }
            _generateSchedule.EmitSignal(Godot.Button.SignalName.Pressed);
            if (_generatedSchedule == null || _scroll.Visible) throw new Exception("Generated calendar navigation failed");
            _generatedSchedule.Smoke();
            if (_generatedSchedule.FindChild("GeneratedBack", true, false) is not Button generatedBack) throw new Exception("Generated calendar back missing");
            generatedBack.EmitSignal(Godot.Button.SignalName.Pressed);
            if (_generatedSchedule != null || !_scroll.Visible) throw new Exception("Generated calendar back failed");
            var search = FindChild("TeamSearch", true, false) as LineEdit;
            if (search == null) throw new Exception("Search missing"); search.Text = "не найдено"; _query = search.Text; RefreshGrid();
            if (_grid.GetChildCount() != 0) throw new Exception("Team search failed");
            if (InspectText("{}")) throw new Exception("Invalid save accepted");
            if (InspectText(SmokeSave.Replace("\"gp\":2", "\"broken\":2"))) throw new Exception("Incomplete stats accepted");
            if (!InspectText(SmokeSave) || _saveView == null || _scroll.Visible) throw new Exception("Read-only save view failed");
            _saveView.Smoke(); CloseSaveView();
            if (_saveView != null || !_scroll.Visible) throw new Exception("Save view back navigation failed");
            foreach (string name in new[] { "standings-smoke.json", "standings-played-smoke.json" })
            {
                string fixture = Godot.FileAccess.GetFileAsString("res://assets/reference/" + name);
                using var expectedStandings = JsonDocument.Parse(fixture);
                if (!InspectText(fixture) || _saveView == null) throw new Exception("Standings reference fixture failed to open: " + name);
                _saveView.VerifyReference(expectedStandings.RootElement.GetProperty("expected")); CloseSaveView();
            }
            string careerFixture = Godot.FileAccess.GetFileAsString("res://assets/reference/career-views-smoke.json");
            using var expectedCareer = JsonDocument.Parse(careerFixture);
            if (!InspectText(careerFixture) || _saveView == null) throw new Exception("Career views fixture failed to open");
            _saveView.VerifyCareerFixture(expectedCareer.RootElement.GetProperty("expected")); CloseSaveView();
            if(!ShowShotMapFixtureForSmoke())throw new Exception("Shot map fixture failed");CloseSaveView();
            string tempCopies = Path.Combine(OS.GetUserDataDir(), "smoke-copies-" + Guid.NewGuid().ToString("N"));
            var previousCopies = _copies;
            try
            {
                _copies = new PreviewCopyRepository(tempCopies);
                CopyFile("res://assets/reference/career-views-smoke.json");
                if (_copies.List().Count != 1) throw new Exception("Copy import failed: " + _saveStatus.Text);
                var copy = _copies.List()[0];
                if (_copyList.FindChild("CopyOpen_" + copy.Id, true, false) is not Button openCopy) throw new Exception("Copy list missing");
                openCopy.EmitSignal(Godot.Button.SignalName.Pressed);
                if (_saveView == null) throw new Exception("Copy open failed"); CloseSaveView();
                if (_copyList.FindChild("CopyRename_" + copy.Id, true, false) is not Button renameCopy) throw new Exception("Copy rename missing");
                renameCopy.EmitSignal(Godot.Button.SignalName.Pressed); _renameText.Text = "Переименовано"; _renameCopy.EmitSignal(AcceptDialog.SignalName.Confirmed); _renameCopy.Hide();
                if (_copies.List()[0].Name != "Переименовано") throw new Exception("Copy rename failed");
                if (_copyList.FindChild("CopyDelete_" + copy.Id, true, false) is not Button deleteCopy) throw new Exception("Copy delete missing");
                deleteCopy.EmitSignal(Godot.Button.SignalName.Pressed); _deleteCopy.EmitSignal(AcceptDialog.SignalName.Confirmed); _deleteCopy.Hide();
                if (_copies.List().Count != 0) throw new Exception("Copy delete failed");
            }
            finally { _copies = previousCopies; if (Directory.Exists(tempCopies)) Directory.Delete(tempCopies, true); RefreshCopies(); }
        }
        else
        {
            var other = _grid.FindChild("Team_vyuga", true, false) as Button;
            if (other == null || !_opponentTab) throw new Exception("Opponent selection failed"); other.EmitSignal(Godot.Button.SignalName.Pressed);
            if (_opponent?.Id != "vyuga") throw new Exception("Opponent selection failed");
            if (_kind == ScreenKind.Shootout)
            {
                var select = FindChild("Shooter0", true, false) as OptionButton;
                if (select == null || _shooters.Count != 3 || _shooters.Distinct().Count() != 3) throw new Exception("Shooter picker missing");
                string first = _shooters[0], second = _shooters[1];
                select.Select(1); select.EmitSignal(OptionButton.SignalName.ItemSelected, 1L);
                if (_shooters[0] != second || _shooters[1] != first || _shooters.Distinct().Count() != 3) throw new Exception("Shooter swap failed");
            }
            var home = FindChild("HomeUniform", true, false) as OptionButton;
            var away = FindChild("AwayUniform", true, false) as OptionButton;
            if (home == null || away == null || home.ItemCount != 4 || away.ItemCount != 4) throw new Exception("Uniform picker missing");
            home.Select(2); home.EmitSignal(OptionButton.SignalName.ItemSelected, 2L);
            if (_homeKit != "home-alt") throw new Exception("Uniform selection failed");
            ResetKits(); RefreshKits();
            if (_homeKit != "home" || _awayKit != "away") throw new Exception("Uniform reset failed");
        }
    }
    internal bool LayoutIsVisible() => _scroll.Position.X >= 0 && _scroll.Size.X > 0 && _scroll.Size.Y > 0 && _scroll.Position.X + _scroll.Size.X <= Size.X + 1 && (_grid == null || _grid.Size.X <= _scroll.Size.X + 1);
}
