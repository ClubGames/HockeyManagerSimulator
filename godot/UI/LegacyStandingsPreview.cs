using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

// Read-only view of an explicitly selected original career export. Never saves or migrates it.
public partial class LegacyStandingsPreview : Control
{
    private sealed record Row(string Id, string Name, string Conference, int Games, int W, int Otw, int Sow, int L, int Otl, int Sol, int Gf, int Ga, int Points, string Last);
    private readonly List<Row> _teams = new();
    private readonly string _userId, _season;
    private readonly bool _careerSlot, _matchInProgress;
    private Button? _stepButton, _backButton;
    private Label? _stepStatus;
    public event Action<string, JsonObject>? CareerAction;
    private CareerManagementPanel? _management;
    private CareerInboxPanel? _inbox;
    private CareerOffseasonPanel? _offseason;
    private CareerOverviewPanel? _overview;
    private VBoxContainer? _sim;
    private CareerLeadersPanel _leaders = null!;
    internal CareerLeadersPanel.View? LeadersView => _leaders?.Capture();
    private readonly List<Button> _advanceButtons = new();
    internal string CurrentPage => _page;
    internal string SelectedPlayer => _management?.SelectedPlayer ?? "";
    internal int SelectedLineupSlot => _lineup?.SelectedSlot ?? 0;
    internal int ScrollOffset => _scroll.ScrollVertical;
    /// <summary>Layout capture: the page scrolled so the named control sits at the top.</summary>
    internal void ScrollToForSmoke(string name)
    {
        if (FindChild(name, true, false) is Control c) _scroll.ScrollVertical = Math.Max(0, (int)(c.GlobalPosition.Y - _scroll.GlobalPosition.Y) + _scroll.ScrollVertical - 8);
    }
    internal CareerManagementPanel.Form? ManagementForm => _management?.Capture();
    private readonly JsonElement _state;
    private readonly Dictionary<string, Button> _pages = new();
    private VBoxContainer _standings = null!;
    private LegacyRosterPanel _roster = null!;
    private LegacySchedulePanel _calendar = null!;
    private LegacyClubPanel _club = null!;
    private LegacyLineupPanel _lineup = null!;
    private string _page = "standings";
    private string _mode = "both", _confPick = "both";
    private PanelContainer _confBox = null!;
    private bool _full;
    private readonly Dictionary<string, Button> _modeButtons = new();
    private Button _columns = null!;
    private Label _title = null!;
    private readonly HashSet<Button> _navButtons = new();
    private Button? _moreButton;
    private PanelContainer? _navBar, _moreSheet;
    private ColorRect? _moreScrim;
    private ScrollContainer? _sheetScroll, _topNavScroll;
    private readonly Dictionary<string, Godot.Button> _topNavButtons = new();
    private readonly Dictionary<string, Godot.Button> _sheetButtons = new();
    private readonly HashSet<Godot.Button> _sheetMembers = new();
    private BoxContainer? _navBox;
    private static readonly HashSet<string> MorePages = new() { "inbox", "manage", "schedule", "leaders", "club", "offseason", "trades", "market", "contracts" };
    private ScrollContainer _scroll = null!;
    private VBoxContainer _table = null!;
    public event Action? Closed;
    /// <summary>«Сохранения» in «Все разделы»; the league screen owns the slots and opens the sheet.</summary>
    public event Action? SavesRequested;
    /// <summary>External read-only legacy preview: promote this save into a playable Godot career slot.</summary>
    public event Action? ImportRequested;

    private static string Str(JsonElement obj, string key, string fallback = "") => obj.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? fallback : fallback;
    private static int Num(JsonElement obj, string key)
    {
        if (!obj.TryGetProperty(key, out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetInt32(out var n))
            throw new FormatException("Нет числового поля статистики: " + key);
        return n;
    }
    public LegacyStandingsPreview(LegacySaveEnvelope.ReadResult save, bool careerSlot = false)
    {
        _careerSlot = careerSlot;
        var state = save.State; _state = state; _matchInProgress=careerSlot && state.TryGetProperty("godotMatch",out var activeMatch) && activeMatch.ValueKind==JsonValueKind.Object;
        _userId = Str(state, "userTeamId");
        _season = Str(state.GetProperty("league"), "season", "—");
        var teams = state.GetProperty("teams");
        var seen = new HashSet<string>();
        foreach (var item in state.GetProperty("teamOrder").EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String) throw new FormatException("Некорректный порядок команд");
            string id = item.GetString() ?? "";
            if (!seen.Add(id) || !teams.TryGetProperty(id, out var t) || t.ValueKind != JsonValueKind.Object || !t.TryGetProperty("record", out var r) || r.ValueKind != JsonValueKind.Object)
                throw new FormatException("В файле отсутствуют данные одной из команд");
            if (_teams.Count >= 500) throw new FormatException("Слишком много команд");
            string conference = Str(t, "conference");
            if (conference is not ("Запад" or "Восток")) throw new FormatException("Неизвестная конференция клуба: " + id);
            _teams.Add(new Row(id, Str(t, "name", id), conference, Num(r,"gp"), Num(r,"w"), Num(r,"otw"), Num(r,"sow"), Num(r,"l"), Num(r,"otl"), Num(r,"sol"), Num(r,"gf"), Num(r,"ga"), Num(r,"points"), r.TryGetProperty("last", out var last) && last.ValueKind == JsonValueKind.Array ? string.Join(" ", last.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()).TakeLast(5)) : ""));
        }
        if (_teams.Count == 0 || !_teams.Any(t => t.Id == _userId)) throw new FormatException("В файле нет команды игрока в списке лиги");
    }
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg = Background(); AddChild(bg); bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; AddChild(_scroll);
        var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; page.AddThemeConstantOverride("separation", 12); _scroll.AddChild(page);
        var header = new HBoxContainer(); page.AddChild(header);
        header.AddThemeConstantOverride("separation", 10); var back = IconButton("back", "Назад"); back.SizeFlagsVertical = SizeFlags.ShrinkCenter; _backButton = back; back.Name = "StandingsBack"; back.Pressed += () => Closed?.Invoke(); header.AddChild(back);
        var head = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; header.AddChild(head);
        head.AddChild(Label(_careerSlot ? "КАРЬЕРА" : "СОХРАНЕНИЕ ВЕБ-ВЕРСИИ", 11, Ice, true)); _title = Label("ТАБЛИЦА", 27, Text, true); head.AddChild(_title);
        if (!_careerSlot)
        {
            var importBtn = PrimaryButton("Импортировать в карьеру", Accent); importBtn.Name = "ImportLegacyToCareer"; importBtn.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            importBtn.Pressed += () => ImportRequested?.Invoke();
            header.AddChild(importBtn);
        }
        if (_careerSlot)
        {
            header.Visible = false; head.RemoveChild(_title); page.AddChild(_title); _title.AddThemeFontSizeOverride("font_size", 20);
            CareerChrome.TopBar(page, _state, back, SetPage, () => SavesRequested?.Invoke()); var top = page.GetNode<Control>("CareerTopBar"); page.MoveChild(top, 0); page.MoveChild(_title, 1); _title.Visible = false; // as in App.tsx: each section names itself, the header has no page title
            string phase = Str(_state, "phase"); int day = _state.TryGetProperty("day", out var d) && d.TryGetInt32(out int n) ? n : 0;
            _sim = new VBoxContainer { Name = "CareerActions", SizeFlagsHorizontal = SizeFlags.ExpandFill }; _sim.AddThemeConstantOverride("separation", 10); page.AddChild(_sim); var sim = _sim;
            _stepStatus = Label("", 12, Muted); _stepStatus.Name = "CareerStepStatus"; sim.AddChild(_stepStatus);
            _stepButton = Button(phase == "offseason" ? "Начать следующий сезон" : "Симулировать день"); _stepButton.Name = "SimulateCareerDay"; MakePrimary(_stepButton); _stepButton.CustomMinimumSize = new Vector2(0, 46); sim.AddChild(_stepButton); _advanceButtons.Add(_stepButton);
            if (phase == "offseason")
            {
                var confirm = new ConfirmationDialog { Title = "Автоматическое межсезонье", DialogText = "Драфт завершится автоматически, неподписанные истекающие контракты будут отпущены, а ожидающие оффершиты очищены. Проверьте входящие, переговоры и драфт до перехода. Начать сезон?" }; AddChild(confirm);
                confirm.Confirmed += () => CareerAction?.Invoke("nextSeason", new JsonObject()); _stepButton.Pressed += () => PopupSized(confirm, this);
            }
            else
            {
                bool pendingPress = _state.TryGetProperty("press",out var press) && press.ValueKind==JsonValueKind.Object;
                bool preseasonOpen = day==0 && _state.TryGetProperty("preseason",out var pre) && pre.ValueKind==JsonValueKind.Object && (!pre.TryGetProperty("done",out var done) || done.ValueKind!=JsonValueKind.True);
                // «Подтверждать быструю симуляцию» (simConfirm, Dashboard.tsx guarded/simGame): with it on, open inbox
                // tasks are named before a fast simulation and a match day asks before playing the match unseen;
                // with it off, the simulation starts at once.
                bool confirmSim = PreviewSettingsStore.Open().Get("simConfirm") == "true";
                int open=0; foreach(string key in new[]{"roomEvents","offers","rfaOffers"}) if(_state.TryGetProperty(key,out var tasks) && tasks.ValueKind==JsonValueKind.Array)open+=tasks.GetArrayLength();
                if(pendingPress)open++;
                bool userGameToday = _state.TryGetProperty("schedule",out var sched)&&sched.ValueKind==JsonValueKind.Array&&day>=0&&day<sched.GetArrayLength()&&sched[day].ValueKind==JsonValueKind.Array&&sched[day].EnumerateArray().Any(g=>(Str(g,"home")==_userId||Str(g,"away")==_userId)&&!(g.TryGetProperty("played",out var pl)&&pl.ValueKind==JsonValueKind.True));
                void BindAdvance(Button b,string command)
                {
                    string label = command switch { "toGame" => "Симулировать до следующего матча", "days" => "Симулировать 5 дней", _ => userGameToday ? "Симулировать матч по текущим звеньям" : "Симулировать день" };
                    string warning = confirmSim && open>0 ? $"Во входящих нерешённых задач: {open}. {label}?" : "";
                    // Press and preseason notes protect data a fast simulation can replace, so they stay regardless of simConfirm.
                    if(pendingPress) warning += (warning.Length>0?" ":"")+"Пресс-конференция ещё не завершена: при следующем матче она может быть заменена.";
                    if(command=="toGame" && preseasonOpen) warning += " Переход к матчу может пропустить предсезонный турнир. Его можно сыграть на вкладке «Входящие».";
                    string title = warning.Length>0 ? (confirmSim && open>0 ? "Есть нерешённые задачи" : "Продолжить симуляцию?") : "Симулировать матч?";
                    if(confirmSim && warning.Length==0 && command=="day" && userGameToday) warning = "Результат будет рассчитан по текущим звеньям без просмотра матча.";
                    if(warning.Length==0) b.Pressed += () => CareerAction?.Invoke(command,new JsonObject());
                    else { var confirm=new ConfirmationDialog{Name="SimConfirm_"+command,Title=title,DialogText=warning.Trim(),OkButtonText=open>0?"Всё равно продолжить":"Симулировать",CancelButtonText="Отмена"};AddChild(confirm);confirm.Confirmed += () => CareerAction?.Invoke(command,new JsonObject());b.Pressed += () => PopupSized(confirm,this); }
                }
                BindAdvance(_stepButton,"day");
                // The main step full width, the two faster jumps as an even pair under it.
                var fast = new HBoxContainer { Name = "CareerAdvanceRow" }; fast.AddThemeConstantOverride("separation", 8); sim.AddChild(fast);
                foreach (var (title, action) in new[] { ("До матча", "toGame"), ("5 дней", "days") }) { string cmd=action; var b=Button(title); b.CustomMinimumSize = new Vector2(0, 42); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.ClipText = true; b.TooltipText = action == "toGame" ? "Симулировать до следующего матча" : "Симулировать 5 дней"; fast.AddChild(b); _advanceButtons.Add(b); BindAdvance(b,cmd); }
                sim.AddChild(Label("Симуляция остановится, если появится важная задача.", 11, Muted));
            }
            if (_matchInProgress) foreach(var advance in _advanceButtons) advance.Disabled=true;
            // The match bench belongs to the overview's action column, not to the page root. In particular,
            // an in-progress match must disappear with the other sections when the user changes page.
            var matchPanel = new CareerMatchPanel(_state); sim.AddChild(matchPanel); matchPanel.ActionRequested += (action,args) => CareerAction?.Invoke(action,args);
            int pending=0; foreach(string key in new[]{"roomEvents","offers","rfaOffers"}) if(_state.TryGetProperty(key,out var list) && list.ValueKind==JsonValueKind.Array)pending+=list.GetArrayLength();
            if(_state.TryGetProperty("press",out var currentPress)&&currentPress.ValueKind==JsonValueKind.Object)pending++;
            if(pending>0)sim.AddChild(Label($"Ожидают решения: {pending} · откройте вкладку «Входящие».",13,Accent,true));
            if (_state.TryGetProperty("news", out var news) && news.ValueKind == JsonValueKind.Array)
            {
                var latest = news.EnumerateArray().Take(3).Where(x => x.ValueKind == JsonValueKind.Object).Select(x => Str(x, "text")).Where(x => x.Length > 0).ToArray();
                if (latest.Length > 0) { var box = PanelBox(sim, "Последние новости"); foreach (string text in latest) box.AddChild(Label(text, 12, Muted)); }
            }
        }
        else page.AddChild(Label($"Сезон {_season} · {_teams.First(t => t.Id == _userId).Name} · только просмотр", 12, Muted));
        if (_careerSlot) BuildCareerNav(page);
        else
        {
            // Section tabs right under the header: one row of pills that scrolls sideways on a phone.
            var navigationStrip = new ScrollContainer { Name = "CareerTabs", HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            page.AddChild(navigationStrip); page.MoveChild(navigationStrip, header.GetIndex() + 1);
            var navigation = new HBoxContainer(); navigation.AddThemeConstantOverride("separation", 6); navigationStrip.AddChild(navigation);
            if (_careerSlot) { var b=Button("Обзор");b.Name="CareerPage_overview";navigation.AddChild(b);_pages["overview"]=b;b.Pressed+=()=>SetPage("overview"); }
            foreach (var (id, label) in new[] { ("standings", "Таблица"), ("roster", "Состав"), ("lineup", "Звенья"), ("schedule", "Календарь"), ("club", "Клуб") })
            {
                var button = Button(label); button.Name = "CareerPage_" + id; navigation.AddChild(button); _pages[id] = button;
                button.Pressed += () => SetPage(id);
            }
            var leadersButton=Button("Лидеры");leadersButton.Name="CareerPage_leaders";navigation.AddChild(leadersButton);_pages["leaders"]=leadersButton;leadersButton.Pressed+=()=>SetPage("leaders");
            if (_careerSlot) { var inboxButton=Button("Входящие"); inboxButton.Name="CareerPage_inbox"; navigation.AddChild(inboxButton); _pages["inbox"]=inboxButton; inboxButton.Pressed += () => SetPage("inbox"); }
            if (_careerSlot) { var button=Button("Сезон и межсезонье");button.Name="CareerPage_offseason";navigation.AddChild(button);_pages["offseason"]=button;button.Pressed+=()=>SetPage("offseason"); }
            if (_careerSlot) { var button = Button("Управление"); button.Name = "CareerPage_manage"; navigation.AddChild(button); _pages["manage"] = button; button.Pressed += () => SetPage("manage"); }
        }
        _standings = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _standings.AddThemeConstantOverride("separation", 10); page.AddChild(_standings);
        // Standings.tsx: «По конференциям» / «Общая таблица» (red when on), the conference pick (ice) and «Все колонки»
        var modes = new HFlowContainer(); modes.AddThemeConstantOverride("h_separation", 6); modes.AddThemeConstantOverride("v_separation", 6); _standings.AddChild(modes);
        foreach (var (id, title) in new[] { ("conf", "По конференциям"), ("all", "Общая таблица") })
        {
            var b = Button(title); b.Name = "Standings_" + id; b.CustomMinimumSize = new Vector2(0, 32); modes.AddChild(b); _modeButtons[id] = b;
            b.Pressed += () => { _mode = id == "all" ? "all" : _confPick; DrawTables(); };
        }
        _confBox = new PanelContainer { Name = "StandingsConference" }; _confBox.AddThemeStyleboxOverride("panel", UiTheme.Flat(PreviewUi.Panel, UiTheme.RadiusSmall, 2, 2, Line, 1)); modes.AddChild(_confBox);
        var confRow = new HBoxContainer(); confRow.AddThemeConstantOverride("separation", 2); _confBox.AddChild(confRow);
        foreach (var (id, title) in new[] { ("both", "Обе"), ("Запад", "Запад"), ("Восток", "Восток") })
        {
            var b = new Godot.Button { Name = "Standings_" + id, Text = title, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 28) }; b.AddThemeFontSizeOverride("font_size", 11); confRow.AddChild(b); _modeButtons[id] = b;
            b.Pressed += () => { _confPick = id; _mode = id; DrawTables(); };
        }
        _columns = Button("Все колонки"); _columns.Name = "StandingsColumns"; _columns.CustomMinimumSize = new Vector2(0, 32); modes.AddChild(_columns);
        _columns.Pressed += () => { _full = !_full; DrawTables(); };
        _standings.AddChild(Label("Очки: любая победа — 2, поражение в овертайме или по буллитам — 1. При равенстве очков выше команда с большим числом побед в основное время.", 12, Muted));
        _table = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _standings.AddChild(_table);
        _roster = new LegacyRosterPanel(_state, _careerSlot); page.AddChild(_roster); _roster.ActionRequested += (action, args) => CareerAction?.Invoke(action, args); _roster.TeamRequested += id => OpenTeam(id); _roster.PlayerRequested += id => OpenPlayer(id);
        _calendar = new LegacySchedulePanel(_state); _calendar.TeamRequested += id => OpenTeam(id); _calendar.SurfaceRequested += w => AddChild(w); page.AddChild(_calendar);
        _club = new LegacyClubPanel(_state); _club.PlayerRequested += id => OpenPlayer(id); page.AddChild(_club);
        _lineup = new LegacyLineupPanel(_state, _careerSlot); page.AddChild(_lineup); _lineup.ActionRequested += (action,args) => CareerAction?.Invoke(action,args);
        _lineup.SurfaceRequested += w => AddChild(w);
        if (_careerSlot) { _inbox = new CareerInboxPanel(_state); page.AddChild(_inbox); _inbox.ActionRequested += (action,args) => CareerAction?.Invoke(action,args); _inbox.SurfaceRequested += w => AddChild(w); _inbox.NavigateRequested+=(view,player)=>{string target=view switch {"lines"=>"lineup","trades" or "tradeCounter"=>"trades","market"=>"market","contracts"=>"contracts","management"=>"manage","dashboard"=>"overview","roster"=>"roster","club"=>"club",_=>"inbox"};SetPage(target);if(view=="decision"&&_inbox.FindChild("InboxDecision_"+player,true,false) is Control decision)Callable.From(()=>_scroll.EnsureControlVisible(decision)).CallDeferred();if(view=="tradeCounter"){_management?.SelectTradeOffer(player);if(_management?.TradeControl is Control tradeTarget)Callable.From(()=>_scroll.EnsureControlVisible(tradeTarget)).CallDeferred();}else if(target is "manage" or "trades" or "market" or "contracts" && player.Length>0){_management?.RestorePlayer(player);if(view is "contracts" or "market")_management?.SelectContract(player);}}; }
        if (_careerSlot) { _management = new CareerManagementPanel(_state); page.AddChild(_management); _management.ActionRequested += (action, args) => CareerAction?.Invoke(action, args); _management.PlayerRequested += id => OpenPlayer(id); _management.SurfaceRequested += w => AddChild(w); }
        _leaders=new CareerLeadersPanel(_state); _leaders.PlayerRequested += id => OpenPlayer(id); page.AddChild(_leaders);
        if(_careerSlot){_overview=new CareerOverviewPanel(_state);page.AddChild(_overview);_overview.Navigate+=SetPage;if(_sim!=null){page.RemoveChild(_sim);_overview.Actions.AddChild(_sim);}}
        if (_careerSlot) { _offseason=new CareerOffseasonPanel(_state);page.AddChild(_offseason);_offseason.ActionRequested+=(action,args)=>CareerAction?.Invoke(action,args);_offseason.NegotiateRequested+=id=>{SetPage("contracts");_management?.SelectContract(id);if(_management?.ContractControl is Control target)Callable.From(()=>_scroll.EnsureControlVisible(target)).CallDeferred();}; }
        SetPage(_careerSlot?"overview":"standings"); DrawTables(); Resized += LayoutPage; LayoutPage(); back.GrabFocus();
    }
    /// <summary>
    /// The original's mobile bar (App.tsx): Обзор · Состав · Звенья · Таблица · Ещё; «Ещё» opens a sheet with the
    /// other sections (Входящие, Управление, Календарь, Статистика, Клуб, Межсезонье).
    /// </summary>
    private void BuildCareerNav(VBoxContainer page)
    {
        var badges = CareerChrome.SectionBadges(_state);
        int pending = CareerChrome.Pending(_state);
        bool offseason = Str(_state, "phase") == "offseason";
        var team = LegacyViewData.Member(LegacyViewData.Member(_state, "teams"), _userId);
        var clubTone = Color.FromString(LegacyViewData.GetText(team, "primaryColor", ""), Ice);
        if (clubTone.Luminance < 0.08f) clubTone = Ice;

        // NHL 27 broadcast top section strip: EVERY career section directly accessible in 1 click / swipe (never buried in «Ещё»)
        var topNavPanel = new PanelContainer { Name = "CareerTopNav", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var topNavStyle = UiTheme.Flat(new Color(Color.FromHtml("#0d1a2c"), .86f), 8, 6, 0, new Color(1, 1, 1, .12f), 1);
        topNavPanel.AddThemeStyleboxOverride("panel", topNavStyle);
        _topNavScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        topNavPanel.AddChild(_topNavScroll);
        var topRow = new HBoxContainer(); topRow.AddThemeConstantOverride("separation", 2); _topNavScroll.AddChild(topRow);
        var directSections = new (string Id, string Label, int Badge)[]
        {
            ("overview", "Обзор", 0),
            ("inbox", "Входящие", pending),
            ("roster", "Состав", 0),
            ("lineup", "Звенья", 0),
            ("schedule", "Календарь", 0),
            ("standings", "Таблица", 0),
            ("leaders", "Лидеры", 0),
            ("manage", "Управление", 0),
            ("trades", "Обмены", badges.Offers),
            ("market", "Рынок", 0),
            ("contracts", "Контракты", badges.Rfa),
            ("club", "Клуб", badges.Ltir),
            ("offseason", offseason ? "Межсезонье" : "Сезон", 0),
        };
        foreach (var (id, label, badge) in directSections)
        {
            var tb = new Godot.Button { Name = "CareerTopNav_" + id, Text = badge > 0 ? $"{label} ({badge})" : label, FocusMode = FocusModeEnum.All, CustomMinimumSize = new Vector2(0, 42) };
            tb.AddThemeFontSizeOverride("font_size", 12); if (UiTheme.Semibold != null) tb.AddThemeFontOverride("font", UiTheme.Semibold);
            string target = id; tb.Pressed += () => SetPage(target);
            topRow.AddChild(tb); _topNavButtons[id] = tb;
        }
        page.AddChild(topNavPanel);
        if (page.GetNodeOrNull<Control>("CareerTopBar") is { } topBar) page.MoveChild(topNavPanel, topBar.GetIndex() + 1);

        // Mobile bottom bar (portrait phones) / slim rail (landscape phones). Auto-hidden on wide desktop where CareerTopNav shows all sections.
        _navBar = new PanelContainer { Name = "CareerNav" };
        var barStyle = new StyleBoxFlat { BgColor = new Color(Color.FromHtml("#080c14"), .98f), BorderColor = new Color(1, 1, 1, .11f), BorderWidthTop = 1 };
        _navBar.AddThemeStyleboxOverride("panel", barStyle); AddChild(_navBar);
        _navBox = new BoxContainer(); _navBox.AddThemeConstantOverride("separation", 0); _navBar.AddChild(_navBox);
        foreach (var (id, icon, label) in new[] { ("overview", "nav-dashboard", "Обзор"), ("roster", "nav-roster", "Состав"), ("lineup", "nav-lines", "Звенья"), ("standings", "nav-table", "Таблица") })
        {
            var b = CareerChrome.NavButton(id, icon, label); _navBox.AddChild(b); _pages[id] = b; _navButtons.Add(b);
            string target = id; b.Pressed += () => SetPage(target);
        }
        _moreButton = CareerChrome.NavButton("more", "nav-more", "Ещё"); _moreButton.Name = "CareerMore"; _navBox.AddChild(_moreButton);
        if (pending > 0) _moreButton.TooltipText = $"Ещё · входящих: {pending}";
        CareerChrome.NavBadge(_moreButton, badges.Offers + badges.Rfa + badges.Ltir);

        // Click-outside dark scrim for mobile «Ещё» sheet
        _moreScrim = new ColorRect { Name = "CareerMoreScrim", Color = new Color(0, 0, 0, .58f), Visible = false, MouseFilter = MouseFilterEnum.Stop };
        _moreScrim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); AddChild(_moreScrim);
        _moreScrim.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) { if (_moreSheet != null) _moreSheet.Visible = false; _moreScrim.Visible = false; LayoutPage(); } };

        _moreSheet = new PanelContainer { Name = "CareerMoreSheet", Visible = false };
        var sheetStyle = UiTheme.Flat(new Color(Color.FromHtml("#0c1828"), .97f), 12, 14, 12, new Color(1, 1, 1, .15f), 1); sheetStyle.BorderColor = clubTone; sheetStyle.BorderWidthTop = 3; _moreSheet.AddThemeStyleboxOverride("panel", sheetStyle); AddChild(_moreSheet);
        // App.tsx «Все разделы»: the club card, the sections under group headings in two columns, then settings and the menu.
        _sheetScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; _moreSheet.AddChild(_sheetScroll);
        var sheet = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; sheet.AddThemeConstantOverride("separation", 8); _sheetScroll.AddChild(sheet);
        var sheetHead = new HBoxContainer(); sheetHead.AddThemeConstantOverride("separation", 8); sheet.AddChild(sheetHead);
        var sheetTitle = PreviewUi.Label("ВСЕ РАЗДЕЛЫ", 15, Text, true); sheetTitle.AutowrapMode = TextServer.AutowrapMode.Off; sheetTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill; sheetTitle.SizeFlagsVertical = SizeFlags.ShrinkCenter; sheetHead.AddChild(sheetTitle);
        var closeSheet = IconButton("close", "Закрыть"); closeSheet.Name = "CareerMoreClose"; closeSheet.CustomMinimumSize = new Vector2(40, 36); MakeGhost(closeSheet); sheetHead.AddChild(closeSheet);
        closeSheet.Pressed += () => { _moreSheet.Visible = false; if (_moreScrim != null) _moreScrim.Visible = false; LayoutPage(); _moreButton?.GrabFocus(); };
        sheet.AddChild(ClubCard());
        int offers = LegacyViewData.Member(_state, "offers").ValueKind == JsonValueKind.Array ? LegacyViewData.Member(_state, "offers").GetArrayLength() : 0;
        var groups = new (string Title, (string Id, string Icon, string Label, int Badge)[] Items)[]
        {
            ("Главное", new[] { ("overview", "nav-dashboard", "Обзор", 0), ("offseason", "trophy", offseason ? "Межсезонье" : "Сезон и межсезонье", 0), ("inbox", "nav-bell", "Входящие", pending) }),
            ("Команда", new[] { ("roster", "nav-roster", "Состав", 0), ("lineup", "nav-lines", "Звенья", 0), ("manage", "nav-roster", "Управление командой", 0) }),
            ("Сезон", new[] { ("schedule", "nav-calendar", "Календарь", 0), ("standings", "nav-table", "Таблица", 0), ("leaders", "nav-chart", "Статистика", 0) }),
            ("Трансферы", new[] { ("trades", "nav-trade", "Обмены", offers), ("market", "nav-market", "Рынок", 0), ("contracts", "nav-contract", "Контракты", badges.Rfa) }),
            ("Клуб", new[] { ("club", "trophy", "Инфраструктура", badges.Ltir) }),
        };
        foreach (var (title, items) in groups)
        {
            var caption = PreviewUi.Label(title.ToUpperInvariant(), 10, Muted, true); caption.AddThemeConstantOverride("outline_size", 0); sheet.AddChild(caption);
            var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddThemeConstantOverride("h_separation", 8); grid.AddThemeConstantOverride("v_separation", 8); sheet.AddChild(grid);
            foreach (var (id, icon, label, badge) in items)
            {
                var b = SheetButton(label, icon, badge); grid.AddChild(b); _sheetMembers.Add(b); string target = id; b.Pressed += () => SetPage(target);
                if (_pages.ContainsKey(id)) { b.Name = "CareerMore_" + id; _sheetButtons[id] = b; }
                else { b.Name = "CareerPage_" + id; _pages[id] = b; }
            }
        }
        var tools = new GridContainer { Columns = _careerSlot ? 3 : 2, SizeFlagsHorizontal = SizeFlags.ExpandFill }; tools.AddThemeConstantOverride("h_separation", 8); tools.AddThemeConstantOverride("v_separation", 8); sheet.AddChild(new HSeparator()); sheet.AddChild(tools);
        if (_careerSlot)
        {
            var saves = SheetButton("Сохранения", "nav-save", 0); saves.Name = "CareerMoreSaves"; tools.AddChild(saves);
            saves.Pressed += () => { _moreSheet.Visible = false; if (_moreScrim != null) _moreScrim.Visible = false; LayoutPage(); SavesRequested?.Invoke(); };
        }
        var settings = SheetButton("Настройки", "settings", 0); settings.Name = "CareerMoreSettings"; tools.AddChild(settings);
        settings.Pressed += () => { _moreSheet.Visible = false; if (_moreScrim != null) _moreScrim.Visible = false; LayoutPage(); CareerChrome.OpenSettings(_moreButton ?? settings); };
        var menu = SheetButton(_careerSlot ? "Меню" : "Главное меню", "back", 0); menu.TooltipText = "Главное меню"; menu.Name = "CareerMoreMenu"; tools.AddChild(menu);
        menu.Pressed += () => { _moreSheet.Visible = false; if (_moreScrim != null) _moreScrim.Visible = false; _backButton?.EmitSignal(Godot.Button.SignalName.Pressed); };
        // three across on a phone: centred, tighter, so «Сохранения» / «Настройки» / «Главное меню» fit
        foreach (var child in tools.GetChildren())
            if (child is Godot.Button tool)
            {
                tool.Alignment = HorizontalAlignment.Center; tool.AutowrapMode = TextServer.AutowrapMode.Off; tool.AddThemeConstantOverride("h_separation", 6); tool.AddThemeFontSizeOverride("font_size", 12);
                foreach (string look in new[] { "normal", "hover", "pressed" })
                    if (tool.GetThemeStylebox(look) is StyleBoxFlat box) { var tight = (StyleBoxFlat)box.Duplicate(); tight.ContentMarginLeft = tight.ContentMarginRight = 6; tool.AddThemeStyleboxOverride(look, tight); }
            }
        _moreButton.Pressed += () => { bool open = !_moreSheet.Visible; _moreSheet.Visible = open; if (_moreScrim != null) _moreScrim.Visible = open; LayoutPage(); if (open && _pages.TryGetValue("inbox", out var first)) first.GrabFocus(); };
    }
    private Godot.Button SheetButton(string label, string icon, int badge)
    {
        var b = new Godot.Button { Text = label, Icon = Icon(icon), ExpandIcon = false, FocusMode = FocusModeEnum.All, Alignment = HorizontalAlignment.Left, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(0, 48) };
        b.AddThemeConstantOverride("icon_max_width", 18); b.AddThemeConstantOverride("h_separation", 10); b.AddThemeFontSizeOverride("font_size", 13);
        b.AddThemeColorOverride("icon_normal_color", Muted); b.AddThemeColorOverride("icon_hover_color", Text);
        StyleSheetButton(b, false);
        if (badge > 0)
        {
            var chip = Chip(badge.ToString(), Gold, 10); chip.MouseFilter = MouseFilterEnum.Ignore; chip.AddThemeStyleboxOverride("normal", UiTheme.Flat(Gold, 4, 4, 0)); chip.AddThemeColorOverride("font_color", Bg);
            b.AddChild(chip); chip.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterRight); chip.OffsetLeft = -30; chip.OffsetRight = -8; chip.OffsetTop = -9; chip.OffsetBottom = 9;
        }
        return b;
    }
    private static void StyleSheetButton(Godot.Button b, bool on)
    {
        b.AddThemeStyleboxOverride("normal", UiTheme.Flat(on ? new Color(Accent, .15f) : Panel2, UiTheme.RadiusSmall - 2, 12, 6, on ? Accent : Line, 1));
        b.AddThemeStyleboxOverride("hover", UiTheme.Flat(on ? new Color(Accent, .22f) : UiTheme.Raised, UiTheme.RadiusSmall - 2, 12, 6, on ? Accent : Muted, 1));
        b.AddThemeStyleboxOverride("pressed", UiTheme.Flat(new Color(Accent, .25f), UiTheme.RadiusSmall - 2, 12, 6, Accent, 1));
        b.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), UiTheme.RadiusSmall - 2, 12, 6, Ice, 2));
        foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color" }) b.AddThemeColorOverride(k, on || k == "font_hover_color" ? Text : new Color(Text, .85f));
    }
    /// <summary>The club card of «Все разделы»: emblem, name, season · points · budget, payroll · legionnaires.</summary>
    internal bool OpenMoreSheetForSmoke() { if (_moreButton == null || _moreSheet == null) return false; if (!_moreSheet.Visible) _moreButton.EmitSignal(Godot.Button.SignalName.Pressed); return _moreSheet.Visible; }
    private static Label OneLine(string text) { var l = PreviewUi.Label(text, 11, Muted); l.AutowrapMode = TextServer.AutowrapMode.Off; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; return l; }
    private Control ClubCard()
    {
        var team = LegacyViewData.Member(LegacyViewData.Member(_state, "teams"), _userId);
        var card = new PanelContainer { Name = "CareerMoreClub" }; card.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Bg, .6f), UiTheme.RadiusSmall - 2, 10, 8, Line, 1));
        var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); card.AddChild(row);
        var logo = CareerChrome.TeamLogo(team, 36); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; row.AddChild(logo);
        var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; info.AddThemeConstantOverride("separation", 0); row.AddChild(info);
        var name = PreviewUi.Label(LegacyViewData.GetText(team, "name", _userId), 14, Text); name.AutowrapMode = TextServer.AutowrapMode.Off; name.ClipText = true; name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; info.AddChild(name);
        double budget = LegacyViewData.Member(team, "budget").ValueKind == JsonValueKind.Number ? LegacyViewData.Member(team, "budget").GetDouble() : 0;
        info.AddChild(OneLine($"{_season} · {LegacyViewData.Int(LegacyViewData.Member(team, "record"), "points") ?? 0} очк. · Бюджет {CareerChrome.Money(budget)}"));
        var players = LegacyViewData.Member(_state, "players"); var ids = LegacyViewData.Member(team, "players"); int legs = 0;
        if (ids.ValueKind == JsonValueKind.Array) foreach (var id in ids.EnumerateArray()) { var p = LegacyViewData.Member(players, id.ValueKind == JsonValueKind.String ? id.GetString() ?? "" : ""); if (p.ValueKind == JsonValueKind.Object && !LegacyViewData.Bool(p, "inVhl") && !LegacyViewData.Bool(p, "inLtir") && NationalityRules.IsLegionnaire(LegacyViewData.GetText(p, "country", ""))) legs++; }
        int? limit = NationalityRules.TeamForeignLimit(_userId, LegacyViewData.GetText(team, "city", ""), LegacyViewData.GetText(team, "name", ""), LegacyViewData.Int(LegacyViewData.Member(_state, "league"), "foreignLimit") ?? NationalityRules.DefaultForeignLimit);
        string payroll = LegacyCapData.Read(_state) is { } cap ? CareerChrome.Money(cap.TotalPayroll) : "—";
        info.AddChild(OneLine($"ФОТ {payroll} · Лег. {(limit is int l ? $"{legs}/{l}" : legs.ToString())}"));
        return card;
    }
    internal void SetCareerBusy(bool busy, string message)
    {
        foreach(var button in _advanceButtons) button.Disabled = busy || _matchInProgress;
        if (_backButton != null) _backButton.Disabled = busy;
        if (_stepStatus != null) _stepStatus.Text = message; _management?.SetStatus(message); _lineup?.SetStatus(message); _inbox?.SetStatus(message); _offseason?.SetStatus(message);
    }
    internal void RestoreCareerView(string page, string player, int lineupSlot, int scroll, CareerManagementPanel.Form? form, CareerLeadersPanel.View? leaderView, string message, bool showResult)
    {
        SetPage(page); _leaders.Restore(leaderView); _management?.RestorePlayer(player); _management?.RestoreForm(form); _lineup.RestoreSlot(lineupSlot); _management?.SetStatus(message); _lineup.SetStatus(message); _inbox?.SetStatus(message); _offseason?.SetStatus(message); if (_stepStatus != null) _stepStatus.Text = message;
        _scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical,scroll);
        if(showResult && message.Length>0)
        {
            string dialogTitle = message.StartsWith("✓ ПРИНЯТО", StringComparison.Ordinal) ? "Контракт подписан"
                : message.StartsWith("≈ ПОЧТИ", StringComparison.Ordinal) ? "Почти договорились"
                : message.StartsWith("✕ ОТКАЗ", StringComparison.Ordinal) ? "Отказ — причина"
                : "Результат решения";
            ActionModal.Notice(this, dialogTitle, message, danger: dialogTitle.Contains("ОТКАЗ", StringComparison.OrdinalIgnoreCase) || dialogTitle.Contains("Ошиб", StringComparison.OrdinalIgnoreCase));
        }
    }
    internal void SetPage(string page)
    {
        // Navigating away closes every open modal window (a page is the surface, not a modal).
        if (page != _page && page != "") foreach (var w in FindChildren("*", "CareerSurfaceWindow", true, false).OfType<CareerSurfaceWindow>().ToArray()) w.Close();
        if(page=="inbox"&&_inbox!=null)_=_inbox.TasksReady();
        _page = page; _title.Text = page switch { "overview" => "ОБЗОР", "leaders" => "ЛИДЕРЫ", "roster" => "СОСТАВ", "lineup" => "ЗВЕНЬЯ", "schedule" => "КАЛЕНДАРЬ", "club" => "КЛУБ", "manage" => "УПРАВЛЕНИЕ", "trades" => "ОБМЕНЫ", "market" => "РЫНОК", "contracts" => "КОНТРАКТЫ", "inbox" => "ВХОДЯЩИЕ", "offseason" => "СЕЗОН И МЕЖСЕЗОНЬЕ", _ => "ТАБЛИЦА" }; _standings.Visible = page == "standings"; _roster.Visible = page == "roster"; _calendar.Visible = page == "schedule"; _club.Visible = page == "club"; _lineup.Visible = page == "lineup"; if (_management != null) { _management.Visible = page is "manage" or "trades" or "market" or "contracts" or "club"; _management.ShowGroup(page); } if (_inbox != null) _inbox.Visible = page == "inbox"; if(_offseason != null) _offseason.Visible=page=="offseason"; if(_overview != null) _overview.Visible=page=="overview"; _leaders.Visible=page=="leaders";if(page is "manage" or "trades")_management?.EnsureTradePreview();
        if (_moreSheet != null) _moreSheet.Visible = false;
        if (_moreScrim != null) _moreScrim.Visible = false;
        if (_moreButton != null) CareerChrome.SetNavActive(_moreButton, MorePages.Contains(page));
        foreach (var (id, tb) in _topNavButtons)
        {
            bool on = id == page;
            var n = UiTheme.Flat(on ? new Color(Ice, .15f) : new Color(0, 0, 0, 0), 0, 10, 8, on ? Ice : new Color(0, 0, 0, 0), 0); n.BorderWidthBottom = on ? 3 : 0;
            var h = UiTheme.Flat(on ? new Color(Ice, .22f) : new Color(1, 1, 1, .06f), 0, 10, 8, on ? Ice : new Color(1, 1, 1, .26f), 0); h.BorderWidthBottom = on ? 3 : 2;
            tb.AddThemeStyleboxOverride("normal", n); tb.AddThemeStyleboxOverride("hover", h); tb.AddThemeStyleboxOverride("pressed", h);
            tb.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(Ice, .14f), 0, 10, 8, Ice, 1));
            foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color" }) tb.AddThemeColorOverride(k, on ? Colors.White : k == "font_hover_color" ? Colors.White : Muted);
            if (on && _topNavScroll != null) Callable.From(() => { if (IsInstanceValid(_topNavScroll) && IsInstanceValid(tb)) _topNavScroll.EnsureControlVisible(tb); }).CallDeferred();
        }
        foreach (var (id, button) in _sheetButtons) StyleSheetButton(button, id == page);
        foreach (var (id, button) in _pages)
        {
            bool on = id == page;
            if (_navButtons.Contains(button)) { CareerChrome.SetNavActive(button, on); continue; }
            if (_sheetMembers.Contains(button)) { StyleSheetButton(button, on); continue; }
            var flat = new StyleBoxFlat { BgColor = on ? new Color(Ice, .12f) : new Color(0, 0, 0, 0), BorderColor = on ? Ice : new Color(0, 0, 0, 0), BorderWidthBottom = on ? 3 : 0, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 7, ContentMarginBottom = 7 };
            var hov = new StyleBoxFlat { BgColor = on ? new Color(Ice, .18f) : new Color(1, 1, 1, .05f), BorderColor = on ? Ice : new Color(1, 1, 1, .25f), BorderWidthBottom = on ? 3 : 2, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 7, ContentMarginBottom = 7 };
            var foc = new StyleBoxFlat { BgColor = on ? new Color(Ice, .14f) : new Color(1, 1, 1, .04f), BorderColor = Ice, BorderWidthBottom = 3, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 7, ContentMarginBottom = 7 };
            button.AddThemeStyleboxOverride("normal", flat);
            button.AddThemeStyleboxOverride("hover", hov);
            button.AddThemeStyleboxOverride("pressed", hov);
            button.AddThemeStyleboxOverride("focus", foc);
            foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color" }) button.AddThemeColorOverride(k, on ? Colors.White : k == "font_hover_color" ? Colors.White : Muted);
        }
        _scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, 0);
    }
    private void LayoutPage()
    {
        float left = 0, bottom = 0;
        if (_navBar != null && _navBox != null)
        {
            // Phones upright: clean bottom bar; landscape phones: slim rail on the left; wide desktop: CareerTopNav shows all sections directly (no awkward mobile bar).
            bool rail = Size.X > Size.Y * 1.25f && Size.Y < 620;
            bool desktop = Size.X >= 920 && Size.Y >= 620 && !rail;
            _navBar.Visible = !desktop;
            _navBox.Vertical = rail;
            foreach (Node child in _navBox.GetChildren()) if (child is Control c) { c.SizeFlagsHorizontal = SizeFlags.ExpandFill; c.SizeFlagsVertical = rail ? SizeFlags.ShrinkBegin : SizeFlags.Fill; c.CustomMinimumSize = new Vector2(rail ? 72 : 0, rail ? 52 : 60); }
            if (rail) { left = 76; _navBar.Position = Vector2.Zero; _navBar.Size = new Vector2(left, Size.Y); }
            else if (!desktop) { bottom = 62; _navBar.Position = new Vector2(0, Size.Y - bottom); _navBar.Size = new Vector2(Size.X, bottom); }
            if (_moreSheet != null)
            {
                float sheetW = rail ? Math.Min(420, Size.X - left - 16) : Math.Min(480, Size.X - 16);
                if (_sheetScroll?.GetChild(0) is Control content)
                {
                    float avail = rail ? Size.Y - 16 : Size.Y - bottom - 22;
                    _sheetScroll.CustomMinimumSize = new Vector2(0, Math.Max(80, Math.Min(content.GetCombinedMinimumSize().Y, avail - 24)));
                }
                _moreSheet.Size = new Vector2(sheetW, 0); _moreSheet.ResetSize(); _moreSheet.Size = new Vector2(sheetW, _moreSheet.GetCombinedMinimumSize().Y);
                _moreSheet.Position = rail ? new Vector2(left + 8, Math.Max(8, Size.Y - _moreSheet.Size.Y - 8)) : new Vector2((Size.X - sheetW) / 2, desktop ? Math.Max(12, (Size.Y - _moreSheet.Size.Y) / 2) : Size.Y - bottom - _moreSheet.Size.Y - 6);
            }
            if (_moreScrim != null) _moreScrim.Visible = _moreSheet?.Visible == true;
        }
        float width = Math.Max(1, Math.Min(1120, Size.X - left - 20));
        float topPad = _careerSlot ? 6 : 16;
        _scroll.Position = new Vector2(left + (Size.X - left - width) / 2, topPad); _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - bottom - topPad - (_careerSlot ? 6 : 16)));
    }
    private void DrawTables()
    {
        bool all = _mode == "all";
        foreach (var (id, button) in _modeButtons)
        {
            bool main = id is "conf" or "all", on = main ? (id == "all") == all : !all && id == _mode;
            var fill = on ? (main ? Accent : Ice) : main ? Panel2 : new Color(0, 0, 0, 0);
            var edge = on ? fill : main ? new Color(1, 1, 1, .09f) : new Color(0, 0, 0, 0);
            button.AddThemeStyleboxOverride("normal", UiTheme.Flat(fill, UiTheme.RadiusSmall, main ? 12 : 10, main ? 5 : 3, edge, main || on ? 1 : 0));
            button.AddThemeStyleboxOverride("hover", UiTheme.Flat(on ? fill.Lightened(.08f) : UiTheme.Raised, UiTheme.RadiusSmall, main ? 12 : 10, main ? 5 : 3, on ? fill : Ice, 1));
            var fg = on ? (main ? Colors.White : Bg) : Muted;
            foreach (string k in new[] { "font_color", "font_focus_color", "font_hover_color" }) button.AddThemeColorOverride(k, k == "font_hover_color" && !on ? Colors.White : fg);
        }
        _confBox.Visible = !all;
        _columns.Text = _full ? "Компактно" : "Все колонки";
        foreach (Node child in _table.GetChildren()) { _table.RemoveChild(child); child.QueueFree(); }
        if (_mode == "both") { AddTable("Конференция «Запад»", "Запад"); AddTable("Конференция «Восток»", "Восток"); }
        else if (_mode == "all") AddTable("Общая таблица · Кубок Контина", null);
        else AddTable($"Конференция «{_mode}»", _mode);
    }
    private List<Standings.Team> Ranked(string? conference)
    {
        var ordered = _teams.Select(t => new Standings.Team(t.Id, t.Conference, new Standings.Record(t.Points,t.W,t.Otw,t.Gf,t.Ga))).ToDictionary(t => t.Id);
        return Standings.Rank(_teams.Select(t => t.Id).ToList(), ordered, conference);
    }
    private void AddTable(string title, string? conference)
    {
        var body = PanelBox(_table, title);
        var rows = Ranked(conference);
        var byId = _teams.ToDictionary(t => t.Id);
        var teamsJson = LegacyViewData.Member(_state, "teams");
        var horizontal = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Auto, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddChild(horizontal);
        var tableWrap = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; tableWrap.AddThemeConstantOverride("separation", 2); horizontal.AddChild(tableWrap);
        int cols = _full ? 13 : 7;
        float[] widths = _full
            ? new float[] { 26, 0, 28, 28, 34, 28, 34, 28, 28, 48, 34, 34, 72 }
            : new float[] { 26, 0, 28, 28, 28, 36, 36 };
        HBoxContainer MakeRow(StyleBoxFlat bg)
        {
            var p = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; p.AddThemeStyleboxOverride("panel", bg); tableWrap.AddChild(p);
            var h = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; h.AddThemeConstantOverride("separation", 6); p.AddChild(h); return h;
        }
        void Put(HBoxContainer h, string text, int idx, Color color, bool right = true, bool bold = false)
        {
            var l = Label(text, 12, color, bold); l.AutowrapMode = TextServer.AutowrapMode.Off; l.VerticalAlignment = VerticalAlignment.Center;
            if (widths[idx] > 0) { l.CustomMinimumSize = new Vector2(widths[idx], 0); l.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; l.HorizontalAlignment = right ? HorizontalAlignment.Right : HorizontalAlignment.Left; }
            else { l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; }
            h.AddChild(l);
        }
        // Header strip
        var hBg = UiTheme.Flat(new Color(1, 1, 1, .05f), 2, 8, 6, new Color(Ice, .35f), 0); hBg.BorderWidthBottom = 1;
        var head = MakeRow(hBg);
        Put(head, "#", 0, Muted, true);
        Put(head, "КОМАНДА", 1, Muted, false);
        string[] hNames = _full ? new[] { "И", "В", "ВОТ", "ВБ", "ПОТ", "ПБ", "П", "Ш", "±", "О", "ФОРМА" } : new[] { "И", "В", "П", "±", "О" };
        for (int c = 0; c < hNames.Length; c++) Put(head, hNames[c], c + 2, c == hNames.Length - (_full ? 2 : 1) ? Ice : Muted, true);

        for (int i = 0; i < rows.Count; i++)
        {
            var t = byId[rows[i].Id]; bool mine = t.Id == _userId; var color = mine ? Colors.White : Text;
            var rBg = UiTheme.Flat(mine ? new Color(Ice, .13f) : i % 2 == 0 ? new Color(1, 1, 1, .022f) : new Color(0, 0, 0, .06f), 2, 8, 6, mine ? Ice : new Color(0, 0, 0, 0), 0);
            if (mine) rBg.BorderWidthLeft = 3;
            var row = MakeRow(rBg);
            Put(row, (i + 1).ToString(), 0, i < 8 && conference != null ? Ice : Muted, true, i < 8 && conference != null);
            var clubCell = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(140, 22) }; clubCell.AddThemeConstantOverride("separation", 7); row.AddChild(clubCell);
            if (teamsJson.ValueKind == JsonValueKind.Object && teamsJson.TryGetProperty(t.Id, out var tj))
            {
                var logo = CareerChrome.TeamLogo(tj, 18); logo.SizeFlagsVertical = SizeFlags.ShrinkCenter; clubCell.AddChild(logo);
            }
            var link = new Godot.Button { Name = "StandingsTeam_" + t.Id, Text = t.Name + (mine ? " · вы" : ""), Flat = true, Alignment = HorizontalAlignment.Left, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.All, TooltipText = $"О клубе «{t.Name}»", MouseDefaultCursorShape = CursorShape.PointingHand };
            link.AddThemeFontSizeOverride("font_size", 12); link.AddThemeColorOverride("font_color", color); link.AddThemeColorOverride("font_hover_color", Ice); link.AddThemeColorOverride("font_focus_color", Ice);
            if (mine && UiTheme.Semibold != null) link.AddThemeFontOverride("font", UiTheme.Semibold);
            foreach (string sb in new[] { "normal", "hover", "pressed", "focus" }) link.AddThemeStyleboxOverride(sb, sb == "focus" ? UiTheme.Flat(new Color(0, 0, 0, 0), 2, 0, 0, Ice, 1) : new StyleBoxEmpty());
            string teamId = t.Id; link.Pressed += () => OpenTeam(teamId); clubCell.AddChild(link);
            int ci = 2;
            Put(row, t.Games.ToString(), ci++, color);
            Put(row, (_full ? t.W : t.W + t.Otw + t.Sow).ToString(), ci++, color);
            if (_full) { Put(row, t.Otw.ToString(), ci++, Muted); Put(row, t.Sow.ToString(), ci++, Muted); Put(row, t.Otl.ToString(), ci++, Muted); Put(row, t.Sol.ToString(), ci++, Muted); }
            Put(row, (_full ? t.L : t.L + t.Otl + t.Sol).ToString(), ci++, color);
            if (_full) Put(row, $"{t.Gf}:{t.Ga}", ci++, Muted);
            var diff = t.Gf - t.Ga; Put(row, diff > 0 ? "+" + diff : diff.ToString(), ci++, diff > 0 ? CareerChrome.StatGood : diff < 0 ? Accent : Muted);
            Put(row, t.Points.ToString(), ci++, Ice, true, true);
            if (_full) Put(row, t.Last, ci++, Muted, true);
            // Playoff cutoff divider line after 8th place in conference tables
            if (conference != null && i == 7 && rows.Count > 8)
            {
                var cut = new Panel { CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
                cut.AddThemeStyleboxOverride("panel", UiTheme.Flat(new Color(Accent, .65f), 0, 0, 0)); tableWrap.AddChild(cut);
            }
        }
        if (rows.Count == 0) body.AddChild(Label("Нет команд в этой конференции", 12, Muted));
    }
    public override void _UnhandledInput(InputEvent e) { if (e.IsActionPressed("ui_cancel")) { GetViewport()?.SetInputAsHandled(); Closed?.Invoke(); } }
    internal string MatchLayoutReport()
    {
        var panel=FindChild("CareerMatchAdvance",true,false) as Control;
        if(panel==null)return "missing match controls";
        var p=panel.GetParent();var parts=new List<string>();
        if(p is Control body){parts.Add($"body={body.Size.X} min={body.GetCombinedMinimumSize().X}");foreach(Node n in body.GetChildren())if(n is Control c)parts.Add($"{c.GetType().Name}:{c.Size.X:0}/{c.GetCombinedMinimumSize().X:0}");}
        parts.Add($"scroll={_scroll.Size.X:0} standings={_standings.Size.X:0} button={panel.Size.X:0}");return string.Join(";",parts);
    }
    /// <summary>After a live coach decision: the rebuilt period continues by itself.</summary>
    internal void ResumeMatchPlayback(){if(FindChild("CareerMatchPanel",true,false) is CareerMatchPanel panel)panel.AutoPlay=true;}
    /// <summary>simOpenReport: the report of a game the fast simulation has just played.</summary>
    internal bool OpenGameReport(long gameId){SetPage("schedule");bool ok=_calendar.OpenReport(gameId);return ok;}
    internal bool GameReportOpenForSmoke(long gameId)=>_page=="schedule"&&_calendar.ReportOf(gameId)!=null;
    internal void OpenCalendarReportForSmoke(){SetPage("schedule");_calendar.ShowFirstPlayedForSmoke();}
    internal void ScrollReportForSmoke(){if(FindChild("CalendarReportDetail",true,false) is not Control)throw new Exception("Report did not open");}
    internal void OpenShotMapForSmoke()
    {
        OpenCalendarReportForSmoke();if(FindChild("ShotMapToggle",true,false) is not Button toggle)throw new Exception("Shot map toggle missing");toggle.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("CareerShotMap",true,false) is not CareerShotMap map||!map.Visible)throw new Exception("Shot map did not open");map.Smoke();
    }
    internal void ShowHeatForSmoke(){if(FindChild("ShotMode_heat",true,false) is not Button b)throw new Exception("Heat button missing");b.EmitSignal(Godot.Button.SignalName.Pressed);}
    internal void ScrollShotMapForSmoke(){if(FindChild("ShotRink",true,false) is not Control)throw new Exception("Shot map missing");}
    internal void ScrollOffseasonForSmoke(bool draft)
    {
        Control? target=draft?FindChild("OffseasonDraftPick",true,false) as Control:FindChildren("OffseasonNegotiate_*","Button",true,false).OfType<Control>().FirstOrDefault();
        if(target==null)throw new InvalidOperationException("Offseason capture target missing");_scroll.EnsureControlVisible(target);
    }
    internal void ShowArchivedReplayForSmoke(){SetPage("schedule");_calendar.ShowArchivedReplayForSmoke();}
    internal void ShowArchivedShootoutReplayForSmoke(){SetPage("schedule");_calendar.ShowArchivedShootoutReplayForSmoke();}
    internal void ScrollControlForSmoke(string name){if(FindChild(name,true,false) is not Control target)throw new Exception("Capture target missing: "+name);_scroll.EnsureControlVisible(target);}
    /// <summary>The season desk opens as a window; the smoke flow presses the prep tab and the launcher, then asserts the window is up.</summary>
    internal bool OpenSeasonDeskForSmoke()
    {
        if (FindChild("ManageTab_preparation", true, false) is not Godot.Button prepTab) return false;
        prepTab.EmitSignal(Godot.Button.SignalName.Pressed);
        if (FindChild("OpenPreparationDesk", true, false) is not Godot.Button openDoor) return false;
        openDoor.EmitSignal(Godot.Button.SignalName.Pressed);
        return FindChild("SeasonDeskWindow", true, false) is CareerSurfaceWindow;
    }
    internal CareerSurfaceWindow? SeasonDeskWindow() => FindChild("SeasonDeskWindow", true, false) as CareerSurfaceWindow;
    internal void ScrollSeasonDeskForSmoke()
    {
        if (FindChild("SeasonDeskWindow", true, false) is CareerSurfaceWindow win && win.FindChild("SurfaceWindowScroll", true, false) is ScrollContainer scroll && win.FindChild("SeasonDesk", true, false) is CareerSeasonDesk desk) scroll.EnsureControlVisible(desk);
    }
    internal void CloseSeasonDeskForSmoke() => SeasonDeskWindow()?.Close();
    internal void ScrollPeriodControlsForSmoke(){if(FindChild("PeriodCoachSwap",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollPeriodForSmoke(){if(FindChild("PeriodRink",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollReplayForSmoke(){if(FindChild("ReplayPicture",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollMatchForSmoke()
    {
        if(FindChild("CareerMatchAdvance",true,false) is Control target)_scroll.EnsureControlVisible(target);
    }
    internal bool LayoutIsVisible()
    {
        // The coaching bench is an overview action, never a second page root. Keep this assertion next
        // to the layout smoke check so a future reparent cannot make it appear over every section.
        if (_sim != null && _overview != null && _sim.GetParent() != _overview.Actions) return false;
        if (_matchInProgress && _page != "overview" && FindChild("CareerMatchPanel", true, false) is Control matchPanel && matchPanel.IsVisibleInTree()) return false;
        if (_page == "schedule") foreach (Node node in _calendar.FindChildren("CalendarGameLine", "Label", true, false))
            if (node is Label line && (line.Size.X < 100 || line.GetVisibleLineCount() < line.GetLineCount())) return false;
        Control visible = _page switch { "roster" => _roster, "lineup" => _lineup, "schedule" => _calendar, "club" => _club, "manage" when _management != null => _management, "inbox" when _inbox != null => _inbox, "offseason" when _offseason != null => _offseason, "overview" when _overview != null => _overview, "leaders" => _leaders, _ => _standings };
        foreach(string name in new[]{"PeriodCoachBench","PeriodCoachPull","PeriodCoachGoalie","PeriodCoachForecheck","PeriodCoachStyle","PeriodCoachLines","PeriodCoachSwap","CareerBreakStats","PeriodLogToggle","MatchLogToggle","PeriodShotMapToggle","MatchShotMapToggle","PeriodLogTeam","MatchLogTeam","MatchLogPeriod","ShotStrength"})if(FindChild(name,true,false) is Control coach&&coach.Size.X>_scroll.Size.X+1)return false;
        foreach(string name in new[]{"BreakStatsValues","PeriodLogText","MatchLogText","PeriodLiveStats","ShotInspector"})if(FindChild(name,true,false) is Label label&&label.IsVisibleInTree()&&label.Size.X>0&&label.GetVisibleLineCount()<label.GetLineCount())return false;
        return (FindChild("CareerMatchAdvance",true,false) is not Control match || match.Size.X <= _scroll.Size.X + 1) && _scroll.Position.X >= 0 && _scroll.Position.Y >= 0 && _scroll.Size.X > 0 && _scroll.Size.Y > 0 && _scroll.Position.X + _scroll.Size.X <= Size.X + 1 && visible.Size.X <= _scroll.Size.X + 1;
    }
    internal void VerifyCareerFixture(JsonElement expected)
    {
        if (!_careerSlot && (_management != null || _inbox != null || _pages.ContainsKey("manage") || _pages.ContainsKey("inbox"))) throw new Exception("Read-only save unexpectedly has management controls");
        if (_roster.PlayerCount != expected.GetProperty("players").GetInt32() || _calendar.Days != expected.GetProperty("days").GetInt32() || _calendar.Games != expected.GetProperty("games").GetInt32()) throw new Exception("Career view data differs from original fixture");
        _pages["roster"].EmitSignal(Godot.Button.SignalName.Pressed); _roster.VerifyReference(expected); _roster.Smoke();
        _pages["schedule"].EmitSignal(Godot.Button.SignalName.Pressed); _calendar.VerifyReference(expected); _calendar.Smoke();
        _calendar.ShowFirstPlayedForSmoke();
        _pages["leaders"].EmitSignal(Godot.Button.SignalName.Pressed); _leaders.Smoke();
        if (_page != "leaders" || !_leaders.Visible || _calendar.Visible) throw new Exception("Leaders navigation failed");
        _pages["club"].EmitSignal(Godot.Button.SignalName.Pressed); _club.VerifyReference(expected);
        if (_page != "club" || !_club.Visible || _calendar.Visible || _title.Text != "КЛУБ") throw new Exception("Club navigation failed");
        _pages["lineup"].EmitSignal(Godot.Button.SignalName.Pressed); _lineup.VerifyReference(expected);
        if (_page != "lineup" || !_lineup.Visible || _club.Visible || _title.Text != "ЗВЕНЬЯ") throw new Exception("Lineup navigation failed");
    }
    internal void VerifyReference(JsonElement expected)
    {
        foreach (var (key, conference) in new (string, string?)[] { ("all", null), ("west", "Запад"), ("east", "Восток") })
        {
            var order = expected.GetProperty(key).EnumerateArray().Select(x => x.GetString()).ToArray();
            if (!Ranked(conference).Select(t => t.Id).SequenceEqual(order)) throw new Exception("Standings UI ranking differs from original: " + key);
        }
    }
    /// <summary>TeamInfo.tsx TeamModal over the standings.</summary>
    internal CareerTeamCard OpenTeam(string id)
    {
        foreach (var old in GetChildren().OfType<CareerTeamCard>()) old.QueueFree();
        var card = new CareerTeamCard(_state, id, _careerSlot ? page => { if (_pages.ContainsKey(page) || page == "standings") SetPage(page); } : null, pid => OpenPlayer(pid));
        AddChild(card); return card;
    }
    /// <summary>Universal modal player card opened from roster, team card, leaders, club medical list, or management.</summary>
    internal CareerPlayerCard OpenPlayer(string id)
    {
        foreach (var old in GetChildren().OfType<CareerPlayerCard>()) old.QueueFree();
        var card = new CareerPlayerCard(_state, id,
            _careerSlot ? (page, pid) =>
            {
                if (_pages.ContainsKey(page)) SetPage(page);
                if (page == "manage") _management?.RestorePlayer(pid);
                else if (page is "contracts" or "market") { _management?.SelectContract(pid); if (_management?.ContractControl is Control target) Callable.From(() => _scroll.EnsureControlVisible(target)).CallDeferred(); }
            } : null,
            tid => OpenTeam(tid));
        AddChild(card); return card;
    }
    internal void Smoke()
    {
        if (FindChild("Standings_all", true, false) is not Button button) throw new Exception("Standings controls missing");
        button.EmitSignal(Godot.Button.SignalName.Pressed);
        if (_mode != "all" || _table.GetChildCount() != 1) throw new Exception("Standings mode failed");
        if (!Ranked(null).Select(t => t.Id).SequenceEqual(new[] { "b", "a" }) || !Ranked("Запад").Select(t => t.Id).SequenceEqual(new[] { "a" })) throw new Exception("Standings ranking failed");
        _columns.EmitSignal(Godot.Button.SignalName.Pressed);
        if (!_full || _columns.Text != "Компактно") throw new Exception("Standings columns toggle failed");
        if (FindChild("StandingsTeam_" + _userId, true, false) is not Godot.Button teamLink) throw new Exception("Standings team link missing");
        teamLink.EmitSignal(Godot.Button.SignalName.Pressed);
        if (GetChildren().OfType<CareerTeamCard>().FirstOrDefault() is not CareerTeamCard card) throw new Exception("Team card did not open");
        card.Smoke(); RemoveChild(card); card.Free();
        _pages["roster"].EmitSignal(Godot.Button.SignalName.Pressed); _roster.Smoke();
        if (_page != "roster" || !_roster.Visible || _standings.Visible) throw new Exception("Roster navigation failed");
        _pages["schedule"].EmitSignal(Godot.Button.SignalName.Pressed); _calendar.Smoke();
        if (_page != "schedule" || !_calendar.Visible || _roster.Visible) throw new Exception("Calendar navigation failed");
        _pages["club"].EmitSignal(Godot.Button.SignalName.Pressed);
        if (_page != "club" || !_club.Visible || _calendar.Visible || _title.Text != "КЛУБ") throw new Exception("Club navigation failed");
        _pages["lineup"].EmitSignal(Godot.Button.SignalName.Pressed);
        if (_page != "lineup" || !_lineup.Visible || _club.Visible || _title.Text != "ЗВЕНЬЯ") throw new Exception("Lineup navigation failed");
    }
}
