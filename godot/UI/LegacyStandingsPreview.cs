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
    private CareerLeadersPanel _leaders = null!;
    internal CareerLeadersPanel.View? LeadersView => _leaders?.Capture();
    private readonly List<Button> _advanceButtons = new();
    internal string CurrentPage => _page;
    internal string SelectedPlayer => _management?.SelectedPlayer ?? "";
    internal int SelectedLineupSlot => _lineup?.SelectedSlot ?? 0;
    internal int ScrollOffset => _scroll.ScrollVertical;
    internal CareerManagementPanel.Form? ManagementForm => _management?.Capture();
    private readonly JsonElement _state;
    private readonly Dictionary<string, Button> _pages = new();
    private VBoxContainer _standings = null!;
    private LegacyRosterPanel _roster = null!;
    private LegacySchedulePanel _calendar = null!;
    private LegacyClubPanel _club = null!;
    private LegacyLineupPanel _lineup = null!;
    private string _page = "standings";
    private string _mode = "both";
    private bool _full;
    private readonly Dictionary<string, Button> _modeButtons = new();
    private Button _columns = null!;
    private Label _title = null!;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _table = null!;
    public event Action? Closed;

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
        head.AddChild(Label(_careerSlot ? "КАРЬЕРА GODOT · РАННИЙ ПРОТОТИП" : "СОХРАНЕНИЕ · ТОЛЬКО ПРОСМОТР", 11, Ice, true)); _title = Label("ТАБЛИЦА", 27, Text, true); head.AddChild(_title);
        if (_careerSlot)
        {
            string phase = Str(_state, "phase"); int day = _state.TryGetProperty("day", out var d) && d.TryGetInt32(out int n) ? n : 0;
            page.AddChild(Label($"Сезон {_season} · {_teams.First(t => t.Id == _userId).Name} · день {day}. Матчи и дни считаются по правилам оригинала. Часть управления клубом доступна на вкладке «Управление».", 12, Muted));
            _stepStatus = Label("", 12, Muted); _stepStatus.Name = "CareerStepStatus"; page.AddChild(_stepStatus);
            _stepButton = Button(phase == "offseason" ? "Начать следующий сезон" : "Симулировать день"); _stepButton.Name = "SimulateCareerDay"; MakePrimary(_stepButton); _stepButton.CustomMinimumSize = new Vector2(0, 46); page.AddChild(_stepButton); _advanceButtons.Add(_stepButton);
            if (phase == "offseason")
            {
                var confirm = new ConfirmationDialog { Title = "Автоматическое межсезонье", DialogText = "Драфт завершится автоматически, неподписанные истекающие контракты будут отпущены, а ожидающие оффершиты очищены. Проверьте входящие, переговоры и драфт до перехода. Начать сезон?" }; AddChild(confirm);
                confirm.Confirmed += () => CareerAction?.Invoke("nextSeason", new JsonObject()); _stepButton.Pressed += () => confirm.PopupCentered();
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
                    else { var confirm=new ConfirmationDialog{Name="SimConfirm_"+command,Title=title,DialogText=warning.Trim(),OkButtonText=open>0?"Всё равно продолжить":"Симулировать",CancelButtonText="Отмена"};AddChild(confirm);confirm.Confirmed += () => CareerAction?.Invoke(command,new JsonObject());b.Pressed += () => confirm.PopupCentered(); }
                }
                BindAdvance(_stepButton,"day");
                var fast = new HFlowContainer(); page.AddChild(fast);
                foreach (var (title, action) in new[] { ("До следующего матча", "toGame"), ("5 дней", "days") }) { string cmd=action; var b=Button(title); fast.AddChild(b); _advanceButtons.Add(b); BindAdvance(b,cmd); }
                page.AddChild(Label("Быстрая симуляция остановится при новой важной задаче; уже ожидающие решения проверьте во входящих заранее.", 11, Muted));
            }
            if (_matchInProgress) foreach(var advance in _advanceButtons) advance.Disabled=true;
            var matchPanel = new CareerMatchPanel(_state); page.AddChild(matchPanel); matchPanel.ActionRequested += (action,args) => CareerAction?.Invoke(action,args);
            int pending=0; foreach(string key in new[]{"roomEvents","offers","rfaOffers"}) if(_state.TryGetProperty(key,out var list) && list.ValueKind==JsonValueKind.Array)pending+=list.GetArrayLength();
            if(_state.TryGetProperty("press",out var currentPress)&&currentPress.ValueKind==JsonValueKind.Object)pending++;
            if(pending>0)page.AddChild(Label($"Ожидают решения: {pending} · откройте вкладку «Входящие».",13,Accent,true));
            if (_state.TryGetProperty("news", out var news) && news.ValueKind == JsonValueKind.Array)
            {
                var latest = news.EnumerateArray().Take(3).Where(x => x.ValueKind == JsonValueKind.Object).Select(x => Str(x, "text")).Where(x => x.Length > 0).ToArray();
                if (latest.Length > 0) { var box = PanelBox(page, "Последние новости"); foreach (string text in latest) box.AddChild(Label(text, 12, Muted)); }
            }
        }
        else page.AddChild(Label($"Сезон {_season} · {_teams.First(t => t.Id == _userId).Name}. Файл не изменён. Это не загрузка или продолжение карьеры.", 12, Ice));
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
        _standings = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _standings.AddThemeConstantOverride("separation", 10); page.AddChild(_standings);
        var modes = new HFlowContainer(); _standings.AddChild(modes);
        foreach (var (id, title) in new[] { ("both", "Обе конференции"), ("Запад", "Запад"), ("Восток", "Восток"), ("all", "Общая таблица") })
        {
            var b = Button(title); b.Name = "Standings_" + id; modes.AddChild(b); _modeButtons[id] = b;
            b.Pressed += () => { _mode = id; DrawTables(); };
        }
        _columns = Button("Все колонки"); _columns.Name = "StandingsColumns"; modes.AddChild(_columns);
        _columns.Pressed += () => { _full = !_full; DrawTables(); };
        _standings.AddChild(Label("Очки: любая победа — 2, поражение в овертайме или по буллитам — 1. При равенстве очков выше команда с большим числом побед в основное время.", 12, Muted));
        _table = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _standings.AddChild(_table);
        _roster = new LegacyRosterPanel(_state, _careerSlot); page.AddChild(_roster);
        _calendar = new LegacySchedulePanel(_state); page.AddChild(_calendar);
        _club = new LegacyClubPanel(_state); page.AddChild(_club);
        _lineup = new LegacyLineupPanel(_state, _careerSlot); page.AddChild(_lineup); _lineup.ActionRequested += (action,args) => CareerAction?.Invoke(action,args);
        if (_careerSlot) { _inbox = new CareerInboxPanel(_state); page.AddChild(_inbox); _inbox.ActionRequested += (action,args) => CareerAction?.Invoke(action,args); _inbox.NavigateRequested+=(view,player)=>{string target=view switch {"lines"=>"lineup","trades" or "contracts" or "management" or "market" or "tradeCounter"=>"manage","dashboard"=>"overview", "roster"=>"roster","club"=>"club",_=>"inbox"};SetPage(target);if(view=="decision"&&_inbox.FindChild("InboxDecision_"+player,true,false) is Control decision)Callable.From(()=>_scroll.EnsureControlVisible(decision)).CallDeferred();if(view=="tradeCounter"){_management?.SelectTradeOffer(player);if(_management?.TradeControl is Control tradeTarget)Callable.From(()=>_scroll.EnsureControlVisible(tradeTarget)).CallDeferred();}else if(target=="manage"&&player.Length>0){_management?.RestorePlayer(player);if(view is "contracts" or "market")_management?.SelectContract(player);}}; }
        if (_careerSlot) { _management = new CareerManagementPanel(_state); page.AddChild(_management); _management.ActionRequested += (action, args) => CareerAction?.Invoke(action, args); }
        _leaders=new CareerLeadersPanel(_state);page.AddChild(_leaders);
        if(_careerSlot){_overview=new CareerOverviewPanel(_state);page.AddChild(_overview);_overview.Navigate+=SetPage;}
        if (_careerSlot) { _offseason=new CareerOffseasonPanel(_state);page.AddChild(_offseason);_offseason.ActionRequested+=(action,args)=>CareerAction?.Invoke(action,args);_offseason.NegotiateRequested+=id=>{SetPage("manage");_management?.SelectContract(id);if(_management?.ContractControl is Control target)Callable.From(()=>_scroll.EnsureControlVisible(target)).CallDeferred();}; }
        SetPage(_careerSlot?"overview":"standings"); DrawTables(); Resized += LayoutPage; LayoutPage(); back.GrabFocus();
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
        if(showResult && message.Length>0) { var notice=new AcceptDialog { Title="Результат решения", DialogText=message }; AddChild(notice); notice.Confirmed += notice.QueueFree; notice.PopupCentered(); }
    }
    internal void SetPage(string page)
    {
        if(page=="inbox"&&_inbox!=null)_=_inbox.TasksReady();
        _page = page; _title.Text = page switch { "overview" => "ОБЗОР", "leaders" => "ЛИДЕРЫ", "roster" => "СОСТАВ", "lineup" => "ЗВЕНЬЯ", "schedule" => "КАЛЕНДАРЬ", "club" => "КЛУБ", "manage" => "УПРАВЛЕНИЕ", "inbox" => "ВХОДЯЩИЕ", "offseason" => "СЕЗОН И МЕЖСЕЗОНЬЕ", _ => "ТАБЛИЦА" }; _standings.Visible = page == "standings"; _roster.Visible = page == "roster"; _calendar.Visible = page == "schedule"; _club.Visible = page == "club"; _lineup.Visible = page == "lineup"; if (_management != null) _management.Visible = page == "manage"; if (_inbox != null) _inbox.Visible = page == "inbox"; if(_offseason != null) _offseason.Visible=page=="offseason"; if(_overview != null) _overview.Visible=page=="overview"; _leaders.Visible=page=="leaders";if(page=="manage")_management?.EnsureTradePreview();
        foreach (var (id, button) in _pages)
        {
            bool on = id == page;
            button.AddThemeStyleboxOverride("normal", UiTheme.Flat(on ? Ice : Panel2, 99, 14, 6, on ? Ice : new Color(1, 1, 1, .06f), 1));
            button.AddThemeStyleboxOverride("hover", UiTheme.Flat(on ? Ice.Lightened(.1f) : UiTheme.Raised, 99, 14, 6, Ice, 1));
            button.AddThemeStyleboxOverride("focus", UiTheme.Flat(new Color(0, 0, 0, 0), 99, 14, 6, on ? Colors.White : Ice, 2));
            foreach (string k in new[] { "font_color", "font_hover_color", "font_focus_color" }) button.AddThemeColorOverride(k, on ? UiTheme.OnPrimary : k == "font_hover_color" ? Colors.White : Text);
        }
        _scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, 0);
    }
    private void LayoutPage()
    {
        float width = Math.Max(1, Math.Min(1024, Size.X - 24));
        _scroll.Position = new Vector2((Size.X - width) / 2, 16); _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - 32));
    }
    private void DrawTables()
    {
        foreach (var (id, button) in _modeButtons)
            button.AddThemeStyleboxOverride("normal", Box(id == _mode ? new Color(Ice.R, Ice.G, Ice.B, .15f) : Panel2, id == _mode ? Ice : Line));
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
        var horizontal = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Auto, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        body.AddChild(horizontal);
        var grid = new GridContainer { Columns = _full ? 13 : 7, SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddThemeConstantOverride("h_separation", 6); grid.AddThemeConstantOverride("v_separation", 5); horizontal.AddChild(grid);
        void Cell(string text, Color color, bool expand = false)
        {
            var label = Label(text, 12, color); label.AutowrapMode = TextServer.AutowrapMode.Off; label.ClipText = expand;
            label.SizeFlagsHorizontal = expand ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd; grid.AddChild(label);
        }
        Cell("#", Muted); Cell("Команда", Muted, true);
        foreach (var text in (_full ? new[] { "И", "В", "ВОТ", "ВБ", "ПОТ", "ПБ", "П", "Ш", "±", "О", "Форма" } : new[] { "И", "В", "П", "±", "О" })) Cell(text, Muted);
        for (int i = 0; i < rows.Count; i++)
        {
            var t = byId[rows[i].Id]; var color = t.Id == _userId ? Ice : Text;
            Cell((i + 1).ToString(), Muted); Cell(t.Name + (t.Id == _userId ? " · вы" : ""), color, true);
            Cell(t.Games.ToString(), color); Cell((_full ? t.W : t.W + t.Otw + t.Sow).ToString(), color);
            if (_full) { Cell(t.Otw.ToString(), Muted); Cell(t.Sow.ToString(), Muted); Cell(t.Otl.ToString(), Muted); Cell(t.Sol.ToString(), Muted); }
            Cell((_full ? t.L : t.L + t.Otl + t.Sol).ToString(), color);
            if (_full) Cell($"{t.Gf}:{t.Ga}", Muted);
            var diff = t.Gf - t.Ga; Cell(diff > 0 ? "+" + diff : diff.ToString(), color); Cell(t.Points.ToString(), Ice);
            if (_full) Cell(t.Last, Muted);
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
    internal bool OpenGameReport(long gameId){SetPage("schedule");bool ok=_calendar.OpenReport(gameId);if(ok&&_calendar.ReportOf(gameId) is Control target)_scroll.EnsureControlVisible(target);return ok;}
    internal bool GameReportOpenForSmoke(long gameId)=>_page=="schedule"&&_calendar.ReportOf(gameId)!=null;
    internal void OpenCalendarReportForSmoke(){SetPage("schedule");_calendar.ShowFirstPlayedForSmoke();}
    internal void ScrollReportForSmoke(){if(_calendar.FindChild("CalendarReportDetail",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void OpenShotMapForSmoke()
    {
        OpenCalendarReportForSmoke();if(_calendar.FindChild("ShotMapToggle",true,false) is not Button toggle)throw new Exception("Shot map toggle missing");toggle.EmitSignal(Godot.Button.SignalName.Pressed);
        if(_calendar.FindChild("CareerShotMap",true,false) is not CareerShotMap map||!map.Visible)throw new Exception("Shot map did not open");map.Smoke();
    }
    internal void ShowHeatForSmoke(){if(_calendar.FindChild("ShotMode_heat",true,false) is not Button b)throw new Exception("Heat button missing");b.EmitSignal(Godot.Button.SignalName.Pressed);}
    internal void ScrollShotMapForSmoke(){if(_calendar.FindChild("ShotRink",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollOffseasonForSmoke(bool draft)
    {
        Control? target=draft?FindChild("OffseasonDraftPick",true,false) as Control:FindChildren("OffseasonNegotiate_*","Button",true,false).OfType<Control>().FirstOrDefault();
        if(target==null)throw new InvalidOperationException("Offseason capture target missing");_scroll.EnsureControlVisible(target);
    }
    internal void ShowArchivedReplayForSmoke(){SetPage("schedule");_calendar.ShowArchivedReplayForSmoke();}
    internal void ShowArchivedShootoutReplayForSmoke(){SetPage("schedule");_calendar.ShowArchivedShootoutReplayForSmoke();}
    internal void ScrollControlForSmoke(string name){if(FindChild(name,true,false) is not Control target)throw new Exception("Capture target missing: "+name);_scroll.EnsureControlVisible(target);}
    internal void ScrollPeriodControlsForSmoke(){if(FindChild("PeriodCoachSwap",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollPeriodForSmoke(){if(FindChild("PeriodRink",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollReplayForSmoke(){if(FindChild("ReplayRink",true,false) is Control target)_scroll.EnsureControlVisible(target);}
    internal void ScrollMatchForSmoke()
    {
        if(FindChild("CareerMatchAdvance",true,false) is Control target)_scroll.EnsureControlVisible(target);
    }
    internal bool LayoutIsVisible()
    {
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
    internal void Smoke()
    {
        if (FindChild("Standings_all", true, false) is not Button button) throw new Exception("Standings controls missing");
        button.EmitSignal(Godot.Button.SignalName.Pressed);
        if (_mode != "all" || _table.GetChildCount() != 1) throw new Exception("Standings mode failed");
        if (!Ranked(null).Select(t => t.Id).SequenceEqual(new[] { "b", "a" }) || !Ranked("Запад").Select(t => t.Id).SequenceEqual(new[] { "a" })) throw new Exception("Standings ranking failed");
        _columns.EmitSignal(Godot.Button.SignalName.Pressed);
        if (!_full || _columns.Text != "Компактно") throw new Exception("Standings columns toggle failed");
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
