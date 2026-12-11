using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Godot;
using static HockeyManagerSimulator.UI.PreviewUi;
using static HockeyManagerSimulator.UI.LegacyViewData;

namespace HockeyManagerSimulator.UI;

// Read-only subset of Schedule: monthly calendar and filtered game list.
internal partial class LegacySchedulePanel : VBoxContainer
{
    private sealed record Game(int Day, int? Id, string Home, string Away, string Kind, bool Played, int? HomeScore, int? AwayScore, bool Ot, bool So, JsonElement Result, JsonElement Replays, JsonElement ShootoutReplays, bool RinkRecorded = false);
    private readonly JsonElement _players;
    private readonly List<List<Game>> _days = new();
    private readonly Dictionary<string, string> _names = new(), _short = new();
    private readonly Dictionary<string, (string? Primary, string? Secondary)> _colors = new();
    private RinkPainter.Kit[] Kits(Game g)
    {
        RinkPainter.Kit Kit(string id, int side) => _colors.TryGetValue(id, out var c) ? RinkPainter.ClubKit(c.Primary, c.Secondary, side) : side == 0 ? RinkPainter.DefaultHome : RinkPainter.DefaultAway;
        return new[] { Kit(g.Home, 0), Kit(g.Away, 1) };
    }
    private string? ShirtNumber(string id) => _players.ValueKind == JsonValueKind.Object && _players.TryGetProperty(id, out var p) && p.ValueKind == JsonValueKind.Object && p.TryGetProperty("number", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetRawText() : null;
    private readonly List<DateTime> _months = new();
    private readonly string _userId;
    private readonly bool _generated;
    private readonly int _today, _regular, _year;
    private int _month, _selected, _listPage;
    private string _view = "grid", _filter = "all";
    private VBoxContainer _body = null!;
    internal LegacySchedulePanel(JsonElement state, bool generated = false)
    {
        _generated = generated; _players=Member(state,"players");
        _userId = GetText(state, "userTeamId", ""); _today = Math.Max(0, Int(state, "day") ?? 0);
        string season = GetText(Member(state, "league"), "season", "2025/26");
        _year = season.Length >= 4 && int.TryParse(season[..4], out int year) && year >= 1 && year <= 9900 ? year : 2025;
        var teams = Member(state, "teams");
        if (teams.ValueKind == JsonValueKind.Object) foreach (var entry in teams.EnumerateObject())
        { _names[entry.Name] = GetText(entry.Value, "name", entry.Name); _short[entry.Name] = GetText(entry.Value, "short", _names[entry.Name]);
          string primary = GetText(entry.Value, "primaryColor", ""), secondary = GetText(entry.Value, "secondaryColor", ""); _colors[entry.Name] = (primary.Length > 0 ? primary : null, secondary.Length > 0 ? secondary : null); }
        var schedule = Member(state, "schedule");
        int firstPlayoff = -1;
        if (schedule.ValueKind == JsonValueKind.Array)
        {
            foreach (var day in schedule.EnumerateArray())
            {
                if (_days.Count >= 5000) break;
                var games = new List<Game>();
                if (day.ValueKind == JsonValueKind.Array) foreach (var game in day.EnumerateArray())
                {
                    if (game.ValueKind != JsonValueKind.Object || games.Count >= 500) continue;
                    var result = Member(game, "result"); string kind = GetText(game, "kind", "regular");
                    if (kind == "playoff" && firstPlayoff < 0) firstPlayoff = _days.Count;
                    games.Add(new Game(_days.Count, Int(game,"id"), GetText(game, "home", ""), GetText(game, "away", ""), kind, Bool(game, "played"), Int(result, "homeScore"), Int(result, "awayScore"), Bool(result, "ot"), Bool(result, "so"),result,Member(game,"godotGoalReplays"),Member(game,"godotShootoutReplays"),GetText(game,"godotGoalReplaySource","")=="rink"));
                }
                _days.Add(games);
            }
        }
        _regular = firstPlayoff < 0 ? _days.Count : firstPlayoff;
        for (int day = 0; day < _days.Count; day++)
        {
            var d = Date(day); var m = new DateTime(d.Year, d.Month, 1);
            if (_months.Count == 0 || _months[^1] != m) _months.Add(m);
        }
        _selected = Math.Min(_today, Math.Max(0, _days.Count - 1));
        if (_days.Count > 0) { var d = Date(_selected); _month = Math.Max(0, _months.FindIndex(m => m.Year == d.Year && m.Month == d.Month)); }
    }
    private DateTime Date(int day) => SeasonDate(day, _regular, _year);
    private static DateTime SeasonDate(int day, int regular, int year)
    {
        // schedule.ts seasonDateObj: playoffs advance every two days.
        int count = Math.Max(1, regular), safe = Math.Max(0, day);
        int offset = safe < count ? safe : count + 1 + (safe - count) * 2;
        return new DateTime(year, 9, 1).AddDays(offset);
    }
    private string DateText(int day) => Date(day).ToString("d MMMM, ddd", CultureInfo.GetCultureInfo("ru-RU"));
    private string NameOf(string id) => _names.TryGetValue(id, out var s) ? s : id.Length > 0 ? id : "—";
    private string ShortOf(string id) => _short.TryGetValue(id, out var s) ? s : NameOf(id);
    private bool IsMine(Game g) => g.Home == _userId || g.Away == _userId;
    private string Score(Game g) => g.HomeScore.HasValue && g.AwayScore.HasValue ? $"{g.AwayScore}:{g.HomeScore}{(g.So ? " Б" : g.Ot ? " ОТ" : "")}" : g.Played ? "счёт недоступен" : "VS";
    public override void _Ready()
    {
        Name = "ScheduleView"; SizeFlagsHorizontal = SizeFlags.ExpandFill; AddThemeConstantOverride("separation", 10);
        AddChild(Label("КАЛЕНДАРЬ", 20, Text, true));
        AddChild(Label(_generated ? "Предварительный календарь · только просмотр. Матчи пока не запускаются." : "Календарь и сохранённые результаты. Протокол содержит только данные, оставшиеся в слоте.", 12, Ice));
        _body = new VBoxContainer { Name = "CalendarBody", SizeFlagsHorizontal = SizeFlags.ExpandFill }; AddChild(_body); Refresh();
    }
    private void Refresh()
    {
        foreach (Node child in _body.GetChildren()) { _body.RemoveChild(child); child.QueueFree(); }
        _reports.Clear();
        if (_days.Count == 0) { _body.AddChild(Label("В сохранении нет календаря", 13, Muted)); return; }
        var views = new HFlowContainer(); _body.AddChild(views);
        foreach (var (id, text) in new[] { ("grid", "Календарь по дням недели"), ("list", "Список матчей") })
        {
            var b = Button(text, _view == id); b.Name = "CalendarView_" + id; views.AddChild(b);
            b.Pressed += () => { _view = id; _listPage = 0; Refresh(); };
        }
        if (_view == "grid") DrawMonth(); else DrawList();
    }
    private void DrawMonth()
    {
        var nav = new HBoxContainer(); _body.AddChild(nav);
        var prev = Button("‹"); prev.Name = "CalendarPrev"; prev.Disabled = _month <= 0; nav.AddChild(prev);
        prev.Pressed += () => { _month--; Refresh(); };
        var title = Label(_months[_month].ToString("MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU")).ToUpperInvariant(), 17, Text, true); title.HorizontalAlignment = HorizontalAlignment.Center; nav.AddChild(title);
        var next = Button("›"); next.Name = "CalendarNext"; next.Disabled = _month >= _months.Count - 1; nav.AddChild(next);
        next.Pressed += () => { _month++; Refresh(); };
        var grid = new GridContainer { Name = "CalendarGrid", Columns = 7, SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddThemeConstantOverride("h_separation", 3); grid.AddThemeConstantOverride("v_separation", 3); _body.AddChild(grid);
        foreach (string wd in new[] { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" }) { var label = Label(wd, 11, Muted); label.HorizontalAlignment = HorizontalAlignment.Center; grid.AddChild(label); }
        var month = _months[_month]; int lead = ((int)month.DayOfWeek + 6) % 7;
        for (int i = 0; i < lead; i++) grid.AddChild(new Control());
        var dayMap = new Dictionary<int, int>();
        for (int d = 0; d < _days.Count; d++) { var dt = Date(d); if (dt.Year == month.Year && dt.Month == month.Month) dayMap[dt.Day] = d; }
        for (int dom = 1; dom <= DateTime.DaysInMonth(month.Year, month.Month); dom++)
        {
            bool exists = dayMap.TryGetValue(dom, out int index); Game? own = exists ? _days[index].FirstOrDefault(IsMine) : null;
            string text = dom.ToString();
            if (own != null)
            {
                bool home = own.Home == _userId; string opponent = home ? own.Away : own.Home;
                string score = own.HomeScore.HasValue && own.AwayScore.HasValue ? home ? $"{own.HomeScore}:{own.AwayScore}" : $"{own.AwayScore}:{own.HomeScore}" : home ? "дом" : "выезд";
                text += $"\n{ShortOf(opponent)}\n{score}";
            }
            var b = Button(text, exists && index == _selected); b.Name = exists ? "CalendarDay_" + index : "CalendarEmpty_" + dom;
            b.AddThemeFontSizeOverride("font_size", 10); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.CustomMinimumSize = new Vector2(0, 52); b.ClipText = true; b.Disabled = !exists;
            if (exists && index == _today) b.AddThemeStyleboxOverride("normal", Box(new Color(Accent.R, Accent.G, Accent.B, .16f), Accent));
            if (exists) b.Pressed += () => { _selected = index; Refresh(); }; grid.AddChild(b);
        }
        AddDayGames(_selected);
    }
    private void AddDayGames(int day)
    {
        var body = PanelBox(_body, $"Матчи дня: {DateText(day)}" + (day == _today ? " · сегодня" : ""));
        if (_days[day].Count == 0) { body.AddChild(Label("Матчей нет", 12, Muted)); return; }
        foreach (var g in _days[day]) AddGame(body, g);
    }
    private void AddGame(VBoxContainer parent, Game g)
    {
        // A single wrapping label keeps both club names visible on narrow screens.
        // Separate expanding Labels collapse to zero width in a compact HBox in Godot.
        var row=Label($"{NameOf(g.Away)}  {Score(g)}  {NameOf(g.Home)}",12,IsMine(g)?Ice:Text);
        row.Name="CalendarGameLine";row.HorizontalAlignment=HorizontalAlignment.Center;parent.AddChild(row);
        if(g.Played && g.Result.ValueKind==JsonValueKind.Object)
        {
            var report=new VBoxContainer { Name="CalendarReportDetail",SizeFlagsHorizontal=SizeFlags.ExpandFill,Visible=false };parent.AddChild(report);
            if(g.Id is int reportId)_reports[reportId]=report;
            var open=Button("Протокол");open.Name="CalendarReport_"+(g.Id?.ToString()??$"{g.Day}_{g.Home}_{g.Away}");parent.AddChild(open);
            open.Pressed+=()=>{if(report.Visible){report.Visible=false;return;}foreach(Node child in report.GetChildren()){report.RemoveChild(child);child.QueueFree();}DrawReport(report,g);report.Visible=true;};
        }
    }
    private void DrawReport(Control parent,Game g)
    {
        var box=PanelBox(parent,"Протокол · гости — хозяева");box.AddChild(Label($"{NameOf(g.Away)}  {Score(g)}  {NameOf(g.Home)}",14,Ice,true));
        var periods=Member(g.Result,"periodScores");if(periods.ValueKind==JsonValueKind.Array&&periods.GetArrayLength()>0)
        {
            var scores=new List<string>();foreach(var p in periods.EnumerateArray())if(p.ValueKind==JsonValueKind.Array&&p.GetArrayLength()==2)scores.Add($"{p[1]}:{p[0]}");
            if(scores.Count>0)box.AddChild(Label("По периодам: "+string.Join(" · ",scores),12,Muted));
        }
        var away=Member(g.Result,"awayStats");var home=Member(g.Result,"homeStats");
        if(away.ValueKind==JsonValueKind.Object&&home.ValueKind==JsonValueKind.Object)
        {
            string V(JsonElement o,string k)=>Val(Int(o,k));
            box.AddChild(Label($"Броски {V(away,"shots")}:{V(home,"shots")} · большинство {V(away,"ppGoals")}/{V(away,"ppChances")} : {V(home,"ppGoals")}/{V(home,"ppChances")}",12));
            box.AddChild(Label($"Штраф {V(away,"pim")}:{V(home,"pim")} мин · силовые {V(away,"hits")}:{V(home,"hits")}",12,Muted));
        }
        else box.AddChild(Label("Командная статистика в этом сохранении отсутствует.",12,Muted));
        string Player(string id)=>GetText(Member(_players,id),"name",id.Length>0?id:"—");
        box.AddChild(Label($"Вратари: {Player(GetText(g.Result,"awayGoalie",""))} — {Player(GetText(g.Result,"homeGoalie",""))}",12,Muted));
        var scorers=Member(g.Result,"scorers");if(scorers.ValueKind==JsonValueKind.Array&&scorers.GetArrayLength()>0)
        {
            box.AddChild(Label("Голы",13,Ice,true));foreach(var sc in scorers.EnumerateArray())
            {
                var assists=Member(sc,"assists");string names=assists.ValueKind==JsonValueKind.Array?string.Join(", ",assists.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>Player(x.GetString()??""))):"";
                box.AddChild(Label($"{Val(Int(sc,"period"))} · {GetText(sc,"time","")} · {ShortOf(GetText(sc,"team",""))} · {Player(GetText(sc,"scorer",""))}"+(names.Length>0?$" ({names})":"")+$" · {GetText(sc,"strength","")}",12));
            }
        }
        else box.AddChild(Label("Информация об авторах голов недоступна или голов в основное время не было.",12,Muted));
        var stars=Member(g.Result,"stars");if(stars.ValueKind==JsonValueKind.Array&&stars.GetArrayLength()>0)box.AddChild(Label("Звёзды: "+string.Join(", ",stars.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>Player(x.GetString()??""))),12,Muted));
        if(g.Replays.ValueKind==JsonValueKind.Array&&g.Replays.GetArrayLength()>0)
        {
            var archive=PanelBox(box,g.RinkRecorded?"Записи голов с площадки":"Сохранённые повторы голов");archive.AddChild(Label(g.RinkRecorded?"Реальные кадры PlayRink матча, сыгранного вами на льду (прорежены для сохранения, между кадрами интерполяция). Хранятся для четырёх последних таких матчей.":"Схематическая реконструкция, сохранённая при подтверждении тренерского матча. Старые и быстро симулированные матчи могут не содержать повторы.",11,Muted));
            var host=new VBoxContainer{Name="ArchivedReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};
            foreach(var item in g.Replays.EnumerateArray().Take(30))
            {
                var ev=Member(item,"event");var clip=Member(item,"clip");if(ev.ValueKind!=JsonValueKind.Object||clip.ValueKind!=JsonValueKind.Object)continue;
                var button=Button($"▶ {GetText(ev,"time","")} · {GetText(ev,"text","Гол")}");button.Name="ArchivedReplayButton";button.AutowrapMode=TextServer.AutowrapMode.WordSmart;button.SizeFlagsHorizontal=SizeFlags.ExpandFill;archive.AddChild(button);
                button.Pressed+=()=>{
                    foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}
                    try{var replay=new CareerGoalReplay(clip.Clone(),$"{GetText(ev,"time","")} · {GetText(ev,"text","Гол")}",true,recorded:g.RinkRecorded,kits:Kits(g),number:ShirtNumber);host.AddChild(replay);var close=Button("Закрыть повтор");host.AddChild(close);close.Pressed+=()=>{foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}};}
                    catch(Exception){host.AddChild(Label("Данные повтора повреждены или недоступны.",12,Accent));}
                };
            }
            archive.AddChild(host);
        }
        if(g.ShootoutReplays.ValueKind==JsonValueKind.Array&&g.ShootoutReplays.GetArrayLength()>0)
        {
            var archive=PanelBox(box,"Сохранённые повторы буллитов");archive.AddChild(Label("До 30 попыток тренерского матча: при длинной серии первые 29 и последняя. Траектория условна и не показывает причину незабитого броска. Старые матчи могут не содержать повторов.",11,Muted));
            var host=new VBoxContainer{Name="ArchivedShootoutReplayHost",SizeFlagsHorizontal=SizeFlags.ExpandFill};
            foreach(var item in g.ShootoutReplays.EnumerateArray().Take(30))
            {
                var ev=Member(item,"event");var clip=Member(item,"clip");if(ev.ValueKind!=JsonValueKind.Object||clip.ValueKind!=JsonValueKind.Object)continue;
                var button=Button($"▶ {GetText(ev,"time","")} · {GetText(ev,"text","Буллит")}");button.Name="ArchivedShootoutReplayButton";button.AutowrapMode=TextServer.AutowrapMode.WordSmart;button.SizeFlagsHorizontal=SizeFlags.ExpandFill;archive.AddChild(button);
                button.Pressed+=()=>{
                    foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}
                    try{var replay=new CareerGoalReplay(clip.Clone(),$"{GetText(ev,"time","")} · {GetText(ev,"text","Буллит")}",true,shootout:true,kits:Kits(g),number:ShirtNumber);host.AddChild(replay);var close=Button("Закрыть повтор");close.Name="ArchivedShootoutReplayClose";host.AddChild(close);close.Pressed+=()=>{foreach(Node child in host.GetChildren()){host.RemoveChild(child);child.QueueFree();}};}
                    catch(Exception){host.AddChild(Label("Данные повтора повреждены или недоступны.",12,Accent));}
                };
            }
            archive.AddChild(host);
        }
        var shots=Member(g.Result,"shotMap");
        if(shots.ValueKind==JsonValueKind.Array && shots.GetArrayLength()>0){var toggle=Button("Карта бросков · xG");toggle.Name="ShotMapToggle";box.AddChild(toggle);var map=new VBoxContainer{Name="ShotMapContainer",SizeFlagsHorizontal=SizeFlags.ExpandFill,Visible=false};box.AddChild(map);toggle.Pressed+=()=>{if(map.Visible){map.Visible=false;return;}if(map.GetChildCount()==0)map.AddChild(new CareerShotMap(shots,_players,ShortOf(g.Home),ShortOf(g.Away)));map.Visible=true;};}
        else box.AddChild(Label("Карта бросков не сохранена; подробные события могли быть сокращены при сохранении.",11,Muted));
    }
    internal void ShowFirstPlayedForSmoke()
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Result.ValueKind==JsonValueKind.Object&&g.Id.HasValue);if(game==null)throw new Exception("No report fixture");
        ShowGameForSmoke(game);
        if(FindChild("CalendarReport_"+game.Id,true,false) is not Button button)throw new Exception("Report button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("CalendarReportDetail",true,false) is not Control report||!report.Visible)throw new Exception("Report did not open");
        var texts=report.FindChildren("*","Label",true,false).OfType<Label>().Select(x=>x.Text).ToArray();
        if(!texts.Any(x=>x.Contains(Score(game))&&x.Contains(NameOf(game.Home))&&x.Contains(NameOf(game.Away))))throw new Exception("Report score or teams differ");
        var home=Member(game.Result,"homeStats");var away=Member(game.Result,"awayStats");
        if(home.ValueKind==JsonValueKind.Object&&away.ValueKind==JsonValueKind.Object&&!texts.Any(x=>x.Contains($"Броски {Val(Int(away,"shots"))}:{Val(Int(home,"shots"))}")))throw new Exception("Report shots differ");
        var scorers=Member(game.Result,"scorers");
        if(scorers.ValueKind==JsonValueKind.Array&&scorers.GetArrayLength()>0){var scorer=scorers[0];string id=GetText(scorer,"scorer","");string name=GetText(Member(_players,id),"name",id.Length>0?id:"—");if(!texts.Any(x=>x.Contains(name)&&x.Contains(GetText(scorer,"time",""))))throw new Exception("Report scoring play differs");}
    }
    // Every played game of the shown day has its own detail box (Godot renames same-named siblings), so they are kept by game id.
    private readonly Dictionary<long,Control> _reports=new();
    /// <summary>The opened report box of a game, or null.</summary>
    internal Control? ReportOf(long gameId)=>_reports.TryGetValue(gameId,out var r)&&GodotObject.IsInstanceValid(r)&&r.IsInsideTree()&&r.Visible?r:null;
    internal bool OpenReport(long gameId)
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Result.ValueKind==JsonValueKind.Object&&g.Id==gameId);if(game==null)return false;
        ShowGameForSmoke(game);
        if(FindChild("CalendarReport_"+game.Id,true,false) is not Button button)return false;
        if(ReportOf(gameId)==null)button.EmitSignal(Godot.Button.SignalName.Pressed);
        return ReportOf(gameId)!=null;
    }
    private void ShowGameForSmoke(Game game)
    {
        _view="grid";_selected=game.Day;var date=Date(game.Day);_month=Math.Max(0,_months.FindIndex(m=>m.Year==date.Year&&m.Month==date.Month));Refresh();
    }
    internal void ShowArchivedReplayForSmoke()
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Id.HasValue&&g.Replays.ValueKind==JsonValueKind.Array&&g.Replays.GetArrayLength()>0)??throw new Exception("No saved goal replay");
        ShowGameForSmoke(game);if(FindChild("CalendarReport_"+game.Id,true,false) is not Button report)throw new Exception("Archived report missing");report.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("ArchivedReplayButton",true,false) is not Button button)throw new Exception("Archived replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Archived replay failed to open");replay.Smoke();
    }
    internal void ShowArchivedShootoutReplayForSmoke()
    {
        var game=_days.SelectMany(d=>d).FirstOrDefault(g=>g.Played&&g.Id.HasValue&&g.ShootoutReplays.ValueKind==JsonValueKind.Array&&g.ShootoutReplays.GetArrayLength()>0)??throw new Exception("No saved shootout replay");
        ShowGameForSmoke(game);if(FindChild("CalendarReport_"+game.Id,true,false) is not Button report)throw new Exception("Archived shootout report missing");report.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("ArchivedShootoutReplayButton",true,false) is not Button button)throw new Exception("Archived shootout replay button missing");button.EmitSignal(Godot.Button.SignalName.Pressed);
        if(FindChild("ArchivedShootoutReplayHost",true,false) is not VBoxContainer host||host.FindChild("CareerGoalReplay",true,false) is not CareerGoalReplay replay)throw new Exception("Archived shootout replay failed to open");replay.Smoke();
        if(host.FindChild("ArchivedShootoutReplayClose",true,false) is not Button close)throw new Exception("Archived shootout close missing");close.EmitSignal(Godot.Button.SignalName.Pressed);if(host.GetChildCount()!=0)throw new Exception("Archived shootout replay did not close");
    }
    private void DrawList()
    {
        var filters = new HFlowContainer(); _body.AddChild(filters);
        foreach (var (id, text) in new[] { ("all", "Все матчи"), ("mine", "Моя команда"), ("po", "Плей-офф") })
        {
            var b = Button(text, _filter == id); b.Name = "CalendarFilter_" + id; filters.AddChild(b);
            b.Pressed += () => { _filter = id; _listPage = 0; Refresh(); };
        }
        var games = _days.SelectMany(x => x).Where(g => _filter == "all" || (_filter == "mine" ? IsMine(g) : g.Kind == "playoff")).ToList();
        const int pageSize = 60; int pages = Math.Max(1, (games.Count + pageSize - 1) / pageSize); _listPage = Math.Clamp(_listPage, 0, pages - 1);
        var nav = new HBoxContainer(); _body.AddChild(nav);
        var prev = Button("←"); prev.Name = "ListPrev"; prev.Disabled = _listPage == 0; nav.AddChild(prev); prev.Pressed += () => { _listPage--; Refresh(); };
        var count = Label($"Матчи: {games.Count} · страница {_listPage + 1}/{pages}", 12, Muted); nav.AddChild(count);
        var next = Button("→"); next.Name = "ListNext"; next.Disabled = _listPage + 1 >= pages; nav.AddChild(next); next.Pressed += () => { _listPage++; Refresh(); };
        int lastDay = -1; VBoxContainer? panel = null;
        foreach (var g in games.Skip(_listPage * pageSize).Take(pageSize))
        {
            if (lastDay != g.Day) { lastDay = g.Day; panel = PanelBox(_body, DateText(g.Day)); }
            AddGame(panel!, g);
        }
        if (games.Count == 0) _body.AddChild(Label("Матчи не найдены", 12, Muted));
    }
    internal int Days => _days.Count;
    internal int Games => _days.Sum(d => d.Count);
    internal void VerifyReference(JsonElement expected)
    {
        foreach (var entry in expected.GetProperty("dates").EnumerateArray())
        {
            var values = entry.EnumerateArray().Select(x => x.GetInt32()).ToArray(); var d = Date(values[0]);
            if (d.Year != values[1] || d.Month != values[2] || d.Day != values[3]) throw new Exception("Calendar date differs from original");
        }
        foreach (var entry in expected.GetProperty("playoffDates").EnumerateArray())
        {
            var values = entry.EnumerateArray().Select(x => x.GetInt32()).ToArray(); var d = SeasonDate(values[0], 2, _year);
            if (d.Year != values[1] || d.Month != values[2] || d.Day != values[3]) throw new Exception("Playoff calendar date differs from original");
        }
        var played = _days.SelectMany(x => x).FirstOrDefault(g => g.Played && g.HomeScore.HasValue && g.AwayScore.HasValue);
        var reference = expected.GetProperty("firstPlayed");
        if (played == null || played.Day != reference.GetProperty("day").GetInt32() || played.Home != reference.GetProperty("home").GetString() || played.Away != reference.GetProperty("away").GetString() || played.HomeScore != reference.GetProperty("homeScore").GetInt32() || played.AwayScore != reference.GetProperty("awayScore").GetInt32()) throw new Exception("Calendar result differs from original");
    }
    internal void Smoke()
    {
        if (_days.Count == 0) return;
        if (FindChild("CalendarView_list", true, false) is not Button list) throw new Exception("Calendar view control missing");
        list.EmitSignal(Godot.Button.SignalName.Pressed);
        if (FindChild("CalendarFilter_mine", true, false) is not Button mine) throw new Exception("Calendar filters missing");
        mine.EmitSignal(Godot.Button.SignalName.Pressed);
        if (_view != "list" || _filter != "mine") throw new Exception("Calendar filter navigation failed");
        if (FindChild("CalendarView_grid", true, false) is not Button grid) throw new Exception("Calendar back control missing");
        grid.EmitSignal(Godot.Button.SignalName.Pressed);
        if (FindChild("CalendarGrid", true, false) == null) throw new Exception("Calendar grid missing");
    }
}
