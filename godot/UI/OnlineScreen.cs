using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using HockeyManagerSimulator.Game;
using HockeyManagerSimulator.Net;
using static HockeyManagerSimulator.UI.PreviewUi;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The online game over the local network (OnlineScreen.tsx): one player opens a game, the other finds it in the list
/// (or types its address); each picks a club from his own leagues — the club goes to the other device whole, so a mod
/// only one of them has still plays; the host sets the match, both press «ready». The match runs on the host's device
/// (online-match.js HostMatch), the guest's shows it a moment behind and sends its controls (GuestMatch); after the
/// final — the rematch through the lobby. The same protocol as the web app, the Windows app and the Android app.
/// </summary>
public partial class OnlineScreen : Control
{
    public event Action? Closed;
    private enum Page { Menu, Hosting, Joining, Lobby, Match }
    private Page _page = Page.Menu;
    private ScrollContainer _scroll = null!;
    private VBoxContainer _body = null!;
    private Label _headerSub = null!;
    private LanNet? _net;
    private OnlineSession? _session;
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private double Now() => _clock.Elapsed.TotalMilliseconds;
    private string _message = "";
    private bool _messageBad;
    private string _name = "";
    private string _source = "";
    // the menu
    private VBoxContainer? _roomsBox;
    private string _roomsKey = "";
    private double _roomsAt;
    private string _scanError = "";
    // the lobby
    private Label? _peerTitle, _peerClub, _peerHint, _myClubState, _rttLabel, _lobbyNote;
    private VBoxContainer? _settingsBox;
    private Button? _readyButton;
    private OptionButton? _leagueOption, _clubOption;
    private string _lobbyKey = "";
    private bool _packing;
    private readonly Dictionary<string, JsonObject> _rosters = new();
    private List<LeagueCatalog.Choice> _choices = new();
    private List<(string Id, string Name)> _clubs = new();
    private string _clubLeague = "";
    // the match
    private InteractivePeriod? _period;
    private int _periodMatch, _building;
    private readonly Queue<string> _matchLines = new();

    private const string ConfigPath = "user://online.cfg";
    private static readonly int[] PeriodChoices = { 3, 5, 8, 12, 20 };
    private static readonly (string Value, string Label)[] PenaltyChoices = { ("period", "Как период"), ("real", "Реальные 2 мин"), ("2", "2× быстрее"), ("4", "4× быстрее") };

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var bg = Background(); AddChild(bg); bg.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; AddChild(_scroll);
        var page = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; page.AddThemeConstantOverride("separation", 12); _scroll.AddChild(page);
        var header = new HBoxContainer(); header.AddThemeConstantOverride("separation", 10); page.AddChild(header);
        var back = IconButton("back", "Назад"); back.Name = "Back"; back.SizeFlagsVertical = SizeFlags.ShrinkCenter; back.Pressed += GoBack; header.AddChild(back);
        var slash = new Panel { CustomMinimumSize = new Vector2(4, 34), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        slash.AddThemeStyleboxOverride("panel", UiTheme.Flat(Accent, 0, 0, 0)); header.AddChild(slash);
        var title = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; title.AddThemeConstantOverride("separation", -2); header.AddChild(title);
        title.AddChild(Label("ВНЕ КАРЬЕРЫ", 11, Ice, true)); title.AddChild(Label("СЕТЕВАЯ ИГРА", 27, Text, true));
        _headerSub = Label("локальная сеть · " + PlatformLabel(), 11, Muted); title.AddChild(_headerSub);
        _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _body.AddThemeConstantOverride("separation", 12); page.AddChild(_body);
        var cfg = new ConfigFile(); cfg.Load(ConfigPath);
        _name = cfg.GetValue("online", "name", OS.HasFeature("mobile") ? "Игрок с телефона" : "Игрок с ПК").AsString().Trim();
        if (_name.Length > 24) _name = _name[..24];
        try { _source = Godot.FileAccess.GetFileAsString("res://assets/runtime/online-match.js"); } catch (Exception) { _source = ""; }
        try { _choices = LeagueCatalog.Choices(); } catch (Exception) { _choices = new(); }
        Resized += LayoutPage; LayoutPage();
        ShowMenu();
        back.GrabFocus();
        Modulate = new Color(1, 1, 1, 0); CreateTween().TweenProperty(this, "modulate:a", 1.0, .25).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }
    public override void _ExitTree() { Shutdown(); }
    private void LayoutPage() { float width = Math.Max(1, Math.Min(1024, Size.X - 24)); _scroll.Position = new Vector2((Size.X - width) / 2, 16); _scroll.Size = new Vector2(width, Math.Max(1, Size.Y - 32)); }
    public override void _UnhandledInput(InputEvent e)
    {
        if (_page == Page.Match || !e.IsActionPressed("ui_cancel")) return;
        GetViewport()?.SetInputAsHandled(); GoBack();
    }
    private void GoBack()
    {
        if (_page == Page.Menu) { Shutdown(); Closed?.Invoke(); return; }
        if (_session != null && _session.Now != OnlineSession.Stage.Closed) _session.Leave();
        else ToMenu("");
    }

    /* ---------------- who this device is ---------------- */
    private static string PlatformLabel() => OS.GetName() switch { "Windows" => "Windows", "Android" => "Android", "macOS" => "macOS", "Linux" => "Linux", var x => x };
    private static string Platform() => OS.GetName() switch { "Windows" => "windows", "Android" => "android", "macOS" => "mac", "iOS" => "ios", "Linux" or "FreeBSD" => "linux", _ => "web" };
    private static string App()
    {
        var s = UpdateBanner.Current();
        return s is { } stamp ? "Godot " + UpdateBanner.BuildLabel(stamp) : "Godot";
    }
    private List<OnlineSession.ModInfo> Mods() => _choices.Select(c => new OnlineSession.ModInfo(c.Id, c.Name, c.Version)).ToList();
    private void SaveConfig(string key, string value)
    {
        var cfg = new ConfigFile(); cfg.Load(ConfigPath); cfg.SetValue("online", key, value); cfg.Save(ConfigPath);
    }
    private static string PlatformName(string p) => p switch { "windows" => "Windows", "android" => "Android", "linux" => "Linux", "mac" => "macOS", "ios" => "iOS", "web" => "браузер", _ => p };

    /* ---------------- the network ---------------- */
    private static GodotObject? _multicast;
    /// <summary>
    /// Android: phones drop the Wi-Fi's broadcasts unless an app holds a multicast lock (LanNetPlugin.java scan) — taken
    /// through Godot's AndroidRuntime while the screen lists games, let go when it closes.
    /// </summary>
    private static void MulticastLock(bool on)
    {
        if (OS.GetName() != "Android") return;
        try
        {
            if (!on) { _multicast?.Call("release"); _multicast = null; return; }
            if (_multicast != null || !Engine.HasSingleton("AndroidRuntime")) return;
            var context = Engine.GetSingleton("AndroidRuntime").Call("getApplicationContext").AsGodotObject();
            var wifi = context?.Call("getSystemService", "wifi").AsGodotObject();
            var lockObject = wifi?.Call("createMulticastLock", "khl-lan").AsGodotObject();
            if (lockObject == null) return;
            lockObject.Call("setReferenceCounted", false); lockObject.Call("acquire");
            _multicast = lockObject;
        }
        catch (Exception e) { GD.PushWarning("Multicast lock: " + e.Message); }
    }
    private LanNet Net() => _net ??= new LanNet();
    private void Shutdown()
    {
        ClosePeriod();
        if (_session != null) _session.Changed -= SessionChanged;
        if (_session != null && _session.Now != OnlineSession.Stage.Closed) try { _session.Leave(); } catch (Exception) { }
        _session = null;
        try { _net?.Dispose(); } catch (Exception) { }
        _net = null;
        MulticastLock(false);
    }
    private string BeaconText()
    {
        var b = new JsonObject { ["khl"] = "lan", ["port"] = _net is { HostPort: > 0 } n ? n.HostPort : LanNet.Port, ["name"] = _name.Length > 0 ? _name : "Игрок" };
        var team = _session?.MyPack?["team"]?["short"]?.GetValue<string>();
        if (!string.IsNullOrEmpty(team)) b["team"] = team;
        b["app"] = App(); b["v"] = OnlineSession.Proto;
        if (_session != null && _session.Now != OnlineSession.Stage.Closed) b["busy"] = true;
        return b.ToJsonString();
    }
    public override void _Process(double delta)
    {
        var net = _net;
        if (net == null) return;
        while (net.TryNext(out var e))
        {
            switch (e.Type)
            {
                case LanNet.Kind.Peer:
                    if (_page == Page.Hosting && _session == null) StartSession(true);
                    break;
                case LanNet.Kind.Message: _session?.Receive(e.Data); break;
                case LanNet.Kind.Closed: _session?.Lost(e.Data); break;
                case LanNet.Kind.Found: net.Heard(e.Host, e.Data, Now()); break;
            }
            if (_net != net) return; // (the session ended and took the network with it)
        }
        _session?.Tick();
        if (_page == Page.Menu && (_roomsAt += delta) >= .5) { _roomsAt = 0; RefreshRooms(); }
    }
    private void StartSession(bool host)
    {
        var net = Net();
        _session = new OnlineSession(host, _name.Length > 0 ? _name : "Игрок", Platform(), App(), Mods(), net.Send, _ => net.Close(), Now);
        _session.Changed += SessionChanged;
        if (host) net.Beacon(BeaconText());
        _page = Page.Lobby; _message = "";
        SessionChanged();
    }
    private void SessionChanged()
    {
        var s = _session;
        if (s == null) return;
        switch (s.Now)
        {
            case OnlineSession.Stage.Closed:
                ToMenu(s.ClosedReason ?? "игра закончилась", s.ClosedReason != "вы вышли из игры");
                return;
            case OnlineSession.Stage.Hello:
                ShowWaiting(s.IsHost ? "Соперник подключился · знакомимся…" : "Подключились · знакомимся с хозяином игры…");
                return;
            case OnlineSession.Stage.Lobby:
                if (_period != null) ClosePeriod();
                if (_page != Page.Lobby || _peerTitle == null || !IsInstanceValid(_peerTitle)) { _page = Page.Lobby; BuildLobby(); }
                RefreshLobby();
                if (s.IsHost) _net?.Beacon(BeaconText());
                return;
            case OnlineSession.Stage.Match:
                if (_period == null && _building == 0 && _periodMatch != s.MatchNo) StartMatch();
                else if (_period != null) { _period.PeerName = s.Peer?.Name ?? "Соперник"; }
                return;
        }
    }

    /* ---------------- pages ---------------- */
    private void Clear()
    {
        foreach (var child in _body.GetChildren()) { _body.RemoveChild(child); child.QueueFree(); }
        _roomsBox = null; _peerTitle = null; _settingsBox = null; _readyButton = null; _leagueOption = null; _clubOption = null; _lobbyKey = ""; _roomsKey = "";
    }
    private void ToMenu(string message, bool bad = true)
    {
        ClosePeriod();
        if (_session != null) _session.Changed -= SessionChanged;
        _session = null;
        try { _net?.Dispose(); } catch (Exception) { }
        _net = null;
        _message = message; _messageBad = bad && message.Length > 0;
        ShowMenu();
    }
    private void Message(Control parent)
    {
        if (_message.Length == 0) return;
        var n = Notice(_message, 13); n.Name = "OnlineMessage"; parent.AddChild(n);
        if (_messageBad) n.Modulate = new Color(1, .82f, .78f);
    }
    private void ShowMenu()
    {
        _page = Page.Menu; Clear(); Message(_body);
        var me = PanelBox(_body, "Вы");
        me.AddChild(Label("Имя в сети", 12, Muted));
        var name = new LineEdit { Name = "OnlineName", Text = _name, MaxLength = 24, PlaceholderText = "Как вас увидит соперник" }; me.AddChild(name);
        name.TextChanged += t => { _name = t.Trim(); SaveConfig("name", _name); };
        var create = PrimaryButton("＋ Создать игру"); create.Name = "OnlineCreate"; me.AddChild(create); create.Pressed += Host;
        me.AddChild(Label("Матч идёт на устройстве того, кто создал игру; второе показывает его и передаёт управление. Карьера и сохранения не затрагиваются.", 11, Muted));
        var find = PanelBox(_body, "Найти игру");
        _roomsBox = new VBoxContainer { Name = "OnlineRooms" }; _roomsBox.AddThemeConstantOverride("separation", 6); find.AddChild(_roomsBox);
        var connect = new HBoxContainer(); find.AddChild(connect);
        var address = new LineEdit { Name = "OnlineAddress", PlaceholderText = "Адрес вручную: 192.168.1.5", SizeFlagsHorizontal = SizeFlags.ExpandFill }; connect.AddChild(address);
        var go = Button("Подключиться"); go.Name = "OnlineConnect"; connect.AddChild(go);
        void ConnectTyped()
        {
            var a = LanNet.ParseAddress(address.Text);
            if (a == null) { _message = "Адрес не похож на адрес в сети: например, 192.168.1.5 или 192.168.1.5:47810"; _messageBad = true; ShowMenu(); return; }
            Join(a.Value.Host, a.Value.Port, a.Value.Host);
        }
        go.Pressed += ConnectTyped; address.TextSubmitted += _ => ConnectTyped();
        var tips = PanelBox(_body, "Как сыграть по сети: советы");
        tips.AddChild(Label("Оба устройства — в одной сети Wi-Fi (или одно раздаёт точку доступа, а второе к ней подключено). Телефон с компьютером играть могут, и с веб-версией и Windows-версией тоже.", 12, Muted));
        tips.AddChild(Label("Игра не видна в списке? Роутеры с изоляцией клиентов блокируют поиск — введите адрес хозяина вручную (он показан у него на экране). Windows при первом запуске спросит разрешение брандмауэра.", 12, Muted));
        tips.AddChild(Label("Обе копии игры должны быть одной версии сетевого протокола (сейчас — " + OnlineSession.Proto + ").", 12, Muted));
        // listen for the games around
        _scanError = "";
        MulticastLock(true);
        try { Net().Scan(); } catch (Exception e) { _scanError = "Поиск недоступен (" + e.Message + ") — введите адрес вручную."; }
        RefreshRooms();
    }
    private void RefreshRooms()
    {
        if (_roomsBox == null || !IsInstanceValid(_roomsBox)) return;
        var rooms = _net?.Rooms(Now()) ?? new List<LanNet.Room>();
        string key = _scanError + "|" + string.Join(";", rooms.Select(r => $"{r.Host}:{r.Port}:{r.Name}:{r.Team}:{r.Busy}:{r.V}"));
        if (key == _roomsKey) return;
        _roomsKey = key;
        foreach (var c in _roomsBox.GetChildren()) { _roomsBox.RemoveChild(c); c.QueueFree(); }
        if (_scanError.Length > 0) { _roomsBox.AddChild(Label(_scanError, 12, Muted)); return; }
        if (rooms.Count == 0) { _roomsBox.AddChild(Label("Ищем игры в локальной сети…", 13, Muted)); return; }
        foreach (var r in rooms)
        {
            var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8); _roomsBox.AddChild(row);
            var info = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; row.AddChild(info);
            info.AddChild(Label(r.Name + (r.Team != null ? " · " + r.Team : ""), 14, Text, true));
            string note = r.V != OnlineSession.Proto ? (r.V > OnlineSession.Proto ? "у хозяина новее версия игры — обновите свою" : "у хозяина старая версия игры") : r.Busy ? "уже идёт игра" : r.Host + (r.Port != LanNet.Port ? ":" + r.Port : "");
            info.AddChild(Label(note + (r.App.Length > 0 ? " · " + r.App : ""), 11, Muted));
            var join = Button("Войти"); join.Name = "OnlineJoinRoom"; join.Disabled = r.Busy || r.V != OnlineSession.Proto; row.AddChild(join);
            var room = r; join.Pressed += () => Join(room.Host, room.Port, room.Name);
        }
    }
    private void ShowWaiting(string text, bool cancel = true)
    {
        Clear();
        var box = PanelBox(_body, text);
        if (_page == Page.Hosting && _net != null)
        {
            var addrs = LanNet.Addresses();
            string port = _net.HostPort != LanNet.Port ? ":" + _net.HostPort : "";
            box.AddChild(Label(addrs.Count > 0 ? "Адрес этого устройства: " + string.Join("  ·  ", addrs.Select(a => a + port)) : "Адрес этого устройства не найден: проверьте подключение к сети.", 15, Ice, true));
            box.AddChild(Label("Игра видна в списке у соперника в той же сети; если нет — пусть введёт адрес вручную.", 12, Muted));
        }
        if (cancel) { var c = Button("Отмена"); c.Name = "OnlineCancel"; c.Pressed += GoBack; box.AddChild(c); c.GrabFocus(); }
    }
    private void Host()
    {
        var net = Net();
        net.StopScan();
        try { net.Host(BeaconText()); }
        catch (Exception e) { ToMenu("Не удалось создать игру: " + e.Message); return; }
        net.Beacon(BeaconText());
        _page = Page.Hosting; _message = "";
        ShowWaiting("Игра создана · ждём соперника…");
    }
    private async void Join(string host, int port, string label)
    {
        var net = Net();
        net.StopScan();
        _page = Page.Joining; _message = "";
        ShowWaiting($"Подключаемся к «{label}»…", false);
        try { await net.Join(host, port); }
        catch (Exception e)
        {
            if (_net == net) ToMenu($"Не удалось подключиться к {host}:{port}: " + (e is TimeoutException ? "нет ответа за 6 секунд" : e.Message));
            return;
        }
        if (_net != net || !IsInsideTree()) return;
        StartSession(false);
    }

    /* ---------------- the lobby ---------------- */
    private void BuildLobby()
    {
        Clear();
        var s = _session!;
        var top = new HBoxContainer(); top.AddThemeConstantOverride("separation", 8); _body.AddChild(top);
        _peerTitle = Label("", 18, Text, true); _peerTitle.SizeFlagsHorizontal = SizeFlags.ExpandFill; top.AddChild(_peerTitle);
        _rttLabel = Label("", 12, Muted); _rttLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter; top.AddChild(_rttLabel);
        var leave = Button("Выйти"); leave.Name = "OnlineLeave"; leave.Pressed += () => _session?.Leave(); top.AddChild(leave);
        _lobbyNote = Label("", 12, Muted); _body.AddChild(_lobbyNote);
        var grid = new HFlowContainer(); grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12); _body.AddChild(grid);
        // my club
        var mine = new VBoxContainer { CustomMinimumSize = new Vector2(300, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddChild(mine);
        var mineBox = PanelBox(mine, "Ваш клуб");
        _leagueOption = new OptionButton { Name = "OnlineLeague" }; mineBox.AddChild(_leagueOption);
        foreach (var c in _choices) _leagueOption.AddItem(c.Name);
        _clubOption = new OptionButton { Name = "OnlineClub" }; mineBox.AddChild(_clubOption);
        _myClubState = Label("", 12, Muted); mineBox.AddChild(_myClubState);
        _leagueOption.ItemSelected += i => { if (i >= 0 && i < _choices.Count) LoadLeague(_choices[(int)i].Id, null); };
        _clubOption.ItemSelected += i => { if (i >= 0 && i < _clubs.Count) PickClub(_clubLeague, _clubs[(int)i].Id); };
        // the peer's club
        var theirs = new VBoxContainer { CustomMinimumSize = new Vector2(300, 0), SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddChild(theirs);
        var theirBox = PanelBox(theirs, "Клуб соперника");
        _peerClub = Label("", 15, Text, true); theirBox.AddChild(_peerClub);
        _peerHint = Label("", 11, Muted); theirBox.AddChild(_peerHint);
        // settings
        var setBox = PanelBox(_body, s.IsHost ? "Настройки матча" : "Настройки матча · задаёт хозяин игры");
        _settingsBox = new VBoxContainer(); _settingsBox.AddThemeConstantOverride("separation", 6); setBox.AddChild(_settingsBox);
        SeasonalTheme.AddVenuePicker(setBox, "OnlineVenuePicker");
        // mods
        if (s.Mods is { } cmp && !cmp.Same)
        {
            var mods = PanelBox(_body, "Моды");
            string List(IEnumerable<OnlineSession.ModInfo> ms) => string.Join(", ", ms.Select(m => m.Name + (m.Version != null ? " " + m.Version : "")));
            if (cmp.Mine.Count > 0) mods.AddChild(Label("Только у вас: " + List(cmp.Mine), 12, Muted));
            if (cmp.Theirs.Count > 0) mods.AddChild(Label($"Только у {s.Peer?.Name ?? "соперника"}: " + List(cmp.Theirs), 12, Muted));
            if (cmp.Versions.Count > 0) mods.AddChild(Label("Разные версии: " + string.Join(", ", cmp.Versions.Select(v => $"{v.Mine.Name} {v.Mine.Version ?? "—"} / {v.Theirs.Version ?? "—"}")), 12, Muted));
            mods.AddChild(Label("Не беда: клуб передаётся сопернику целиком — составы, рейтинги, цвета.", 11, Muted));
        }
        _readyButton = PrimaryButton("Готов"); _readyButton.Name = "OnlineReady"; _body.AddChild(_readyButton);
        _readyButton.Pressed += () => { if (_session != null) _session.SetReady(!_session.MyReady); };
        // the club remembered from the last game, or the first of the current league
        var cfg = new ConfigFile(); cfg.Load(ConfigPath);
        string league = cfg.GetValue("online", "league", "").AsString(), club = cfg.GetValue("online", "club", "").AsString();
        if (_choices.All(c => c.Id != league)) { league = _choices.Any(c => c.Id == LeagueCatalog.CurrentId) ? LeagueCatalog.CurrentId : _choices.FirstOrDefault()?.Id ?? ""; club = ""; }
        int li = _choices.FindIndex(c => c.Id == league); if (li >= 0) _leagueOption.Select(li);
        if (s.MyPack == null && league.Length > 0) LoadLeague(league, club.Length > 0 ? club : null);
        else if (league.Length > 0) LoadLeague(league, null, pick: false);
        _readyButton.GrabFocus();
    }
    private void RefreshLobby()
    {
        var s = _session;
        if (s == null || _peerTitle == null || !IsInstanceValid(_peerTitle)) return;
        _rttLabel!.Text = s.Rtt is int rtt ? $"пинг {rtt} мс" : "";
        _rttLabel.AddThemeColorOverride("font_color", s.Rtt is int r ? (r < 60 ? Good : r < 150 ? Gold : Accent) : Muted);
        string key = $"{s.Peer?.Name}|{s.MyPack?["hash"]}|{s.PeerPack?["hash"]}|{s.MyReady}|{s.PeerReady}|{s.Match}|{_packing}";
        if (key == _lobbyKey) return;
        _lobbyKey = key;
        string peer = s.Peer?.Name ?? "Соперник";
        _peerTitle.Text = s.Peer != null ? $"{peer} · {PlatformName(s.Peer.Platform)}" : "Соперник";
        _lobbyNote!.Text = s.IsHost ? "Вы хозяин игры: матч идёт на этом устройстве." : $"Хозяин игры — {peer}: матч идёт на его устройстве, ваше показывает его и передаёт управление.";
        if (s.PeerPack is JsonObject pp)
        {
            string modName = pp["mod"]?["name"]?.GetValue<string>() ?? "свой ростер";
            _peerClub!.Text = $"{pp["team"]?["name"]?.GetValue<string>()} ({pp["team"]?["short"]?.GetValue<string>()}){(s.PeerReady ? "  ✓ готов" : "")}";
            _peerHint!.Text = $"{modName} · сила {OnlineSession.PackStrength(pp)} · {PeerModHint(pp)}";
        }
        else { _peerClub!.Text = $"{peer} выбирает клуб…"; _peerHint!.Text = ""; }
        if (_packing) _myClubState!.Text = "Готовим клуб к передаче…";
        else if (s.MyPack is JsonObject mp) _myClubState!.Text = $"{mp["team"]?["name"]?.GetValue<string>()} · сила {OnlineSession.PackStrength(mp)}{(s.MyReady ? "  ✓ готов" : "")}";
        else _myClubState!.Text = "Выберите клуб";
        BuildSettings();
        bool can = s.MyPack != null && s.PeerPack != null;
        _readyButton!.Disabled = !can && !s.MyReady;
        _readyButton.Text = s.MyReady ? $"Не готов · ждём: {peer}" : s.PeerReady ? "Готов — в матч!" : can ? "Готов" : s.MyPack == null ? "Готов · сначала выберите клуб" : $"Готов · {peer} ещё выбирает клуб";
    }
    private string PeerModHint(JsonObject pack)
    {
        var mod = pack["mod"] as JsonObject;
        if (mod == null) return "свой ростер соперника — клуб передан целиком";
        string id = mod["id"]?.GetValue<string>() ?? "", name = mod["name"]?.GetValue<string>() ?? id, version = mod["version"] is JsonValue v && v.TryGetValue<string>(out var x) ? x : "";
        var mine = _choices.FirstOrDefault(c => c.Id == id);
        if (mine == null) return $"мод «{name}» есть только у соперника — клуб передан целиком";
        if ((mine.Version ?? "") != version) return $"мод «{name}» у вас другой версии — играем составом соперника";
        return $"мод «{name}» есть и у вас";
    }
    private void BuildSettings()
    {
        var s = _session; var box = _settingsBox;
        if (s == null || box == null || !IsInstanceValid(box)) return;
        foreach (var c in box.GetChildren()) { box.RemoveChild(c); c.QueueFree(); }
        var m = s.Match; string peer = s.Peer?.Name ?? "Соперник";
        void Row(string label, string hint, IEnumerable<(string Text, bool On, Func<OnlineSession.Settings> Next)> chips)
        {
            box.AddChild(Label(label + (hint.Length > 0 ? " · " + hint : ""), 12, Muted));
            var row = new HFlowContainer(); row.AddThemeConstantOverride("h_separation", 6); row.AddThemeConstantOverride("v_separation", 6); box.AddChild(row);
            foreach (var (text, on, next) in chips)
            {
                var b = Button(text, on); b.Disabled = !s.IsHost && !on; b.ToggleMode = false; row.AddChild(b);
                if (s.IsHost) b.Pressed += () => { if (_session is { } ss && ss.IsHost) ss.SetSettings(next()); };
            }
        }
        Row("Период", "реальных минут на 20 игровых", PeriodChoices.Select(p => ($"{p} мин", m.PeriodMinutes == p, (Func<OnlineSession.Settings>)(() => _session!.Match with { PeriodMinutes = p }))));
        Row("Штрафное время", "", PenaltyChoices.Select(p => (p.Label, m.PenaltyClock == p.Value, (Func<OnlineSession.Settings>)(() => _session!.Match with { PenaltyClock = p.Value }))));
        Row("Хозяева площадки", "", new[] { (s.IsHost ? "Вы" : peer, m.HostSide == 0, (Func<OnlineSession.Settings>)(() => _session!.Match with { HostSide = 0 })), (s.IsHost ? peer : "Вы", m.HostSide == 1, (Func<OnlineSession.Settings>)(() => _session!.Match with { HostSide = 1 })) });
    }
    private async void LoadLeague(string id, string? club, bool pick = true)
    {
        if (_clubOption == null) return;
        var choice = _choices.FirstOrDefault(c => c.Id == id);
        if (choice == null) return;
        _clubOption.Clear(); _clubOption.AddItem("Загружаем «" + choice.Name + "»…"); _clubOption.Disabled = true;
        JsonObject? roster;
        if (!_rosters.TryGetValue(id, out roster))
        {
            try
            {
                roster = await JsThread.Run(() => choice.BuiltIn
                    ? JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://assets/reference/builtin-career-roster.json"))!.AsObject()
                    : LeagueCatalog.Library.Load(id, (uint)System.Random.Shared.Next(1, int.MaxValue)).Roster);
                _rosters[id] = roster;
            }
            catch (Exception e) { if (_clubOption != null && IsInstanceValid(_clubOption)) { _clubOption.Clear(); _clubOption.AddItem("Не удалось загрузить: " + e.Message); } return; }
        }
        if (_clubOption == null || !IsInstanceValid(_clubOption)) return;
        _clubLeague = id;
        _clubs = (roster["teams"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
            .Select(t => (t["id"]?.GetValue<string>() ?? "", $"{t["name"]?.GetValue<string>()} ({t["short"]?.GetValue<string>()})")).Where(t => t.Item1.Length > 0).ToList();
        _clubOption.Clear(); _clubOption.Disabled = false;
        foreach (var c in _clubs) _clubOption.AddItem(c.Name);
        string? current = _session?.MyPack?["mod"]?["id"]?.GetValue<string>() == id ? _session?.MyPack?["team"]?["id"]?.GetValue<string>() : null;
        string? want = club ?? current;
        int index = want != null ? _clubs.FindIndex(c => c.Id == want) : -1;
        if (index < 0) { _clubOption.Select(-1); _clubOption.Text = "Выберите клуб"; }
        else { _clubOption.Select(index); if (pick && club != null) PickClub(id, _clubs[index].Id); }
    }
    private async void PickClub(string league, string teamId)
    {
        if (_session == null || !_rosters.TryGetValue(league, out var roster)) return;
        var choice = _choices.FirstOrDefault(c => c.Id == league);
        if (choice == null) return;
        _packing = true; RefreshLobby();
        var mod = new JsonObject { ["id"] = choice.Id, ["name"] = choice.Name };
        if (!string.IsNullOrEmpty(choice.Version)) mod["version"] = choice.Version;
        var team = (roster["teams"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(t => t["id"]?.GetValue<string>() == teamId);
        string logo = LogoData(choice, team?["logo"] is JsonValue lv && lv.TryGetValue<string>(out var l) ? l : "");
        string rosterText = roster.ToJsonString(), modText = mod.ToJsonString(), source = _source;
        string? pack = null, error = null;
        try { pack = await JsThread.Run(() => OnlinePacker.Pack(source, rosterText, teamId, modText, logo)); }
        catch (Exception e) { error = e.Message; }
        _packing = false;
        if (_session == null || _session.Now != OnlineSession.Stage.Lobby) return;
        if (pack == null || JsonNode.Parse(pack) is not JsonObject packed) { if (_myClubState != null && IsInstanceValid(_myClubState)) _myClubState.Text = "Клуб не подходит: " + error; _lobbyKey = ""; return; }
        _session.PickTeam(packed);
        SaveConfig("league", league); SaveConfig("club", teamId);
        if (_session.IsHost) _net?.Beacon(BeaconText());
        _lobbyKey = ""; RefreshLobby();
    }
    /// <summary>The club's logo as a picture that needs no file on the other device (≤128 px PNG; a mod's file as it is up to 400 KB).</summary>
    private static string LogoData(LeagueCatalog.Choice league, string url)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(url)) return "";
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return url.Length <= 560_000 ? url : "";
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return url;
            string rel = url;
            string prefix = "./mods/" + league.Id + "/";
            if (rel.StartsWith(prefix, StringComparison.Ordinal)) rel = rel[prefix.Length..];
            else if (rel.StartsWith("./mods/", StringComparison.Ordinal)) return "";
            if (league.BuiltIn)
            {
                var tex = GD.Load<Texture2D>(LeagueCatalog.Base + rel);
                var img = tex?.GetImage();
                if (img == null || img.IsEmpty()) return "";
                if (img.IsCompressed()) img.Decompress();
                int w = img.GetWidth(), h = img.GetHeight(); float k = Math.Min(1f, 128f / Math.Max(w, h));
                if (k < 1) img.Resize(Math.Max(1, (int)(w * k)), Math.Max(1, (int)(h * k)), Image.Interpolation.Lanczos);
                return "data:image/png;base64," + Convert.ToBase64String(img.SavePngToBuffer());
            }
            var path = LeagueCatalog.Library.FilePath(league.Id, rel);
            if (path == null || !System.IO.File.Exists(path)) return "";
            var bytes = System.IO.File.ReadAllBytes(path);
            if (bytes.Length > 400_000) return "";
            string mime = System.IO.Path.GetExtension(path).ToLowerInvariant() switch { ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", ".webp" => "image/webp", ".svg" => "image/svg+xml", _ => "" };
            return mime.Length == 0 ? "" : $"data:{mime};base64," + Convert.ToBase64String(bytes);
        }
        catch (Exception) { return ""; }
    }

    /* ---------------- the match ---------------- */
    private async void StartMatch()
    {
        var s = _session;
        if (s?.Packs is not { } packs) return;
        int matchNo = s.MatchNo; _building = matchNo;
        _matchLines.Clear();
        s.SetMatchHandler(line => _matchLines.Enqueue(line));
        _page = Page.Match; Clear();
        ShowWaiting("Матч начинается · готовим лёд…", false);
        string packsText = new JsonArray(packs.Host.DeepClone(), packs.Guest.DeepClone()).ToJsonString(), settings = s.Match.ToJson().ToJsonString(), role = s.IsHost ? "host" : "guest", source = _source;
        InteractiveShootoutKernel? kernel = null; JsonObject? metadata = null, initial = null; string? error = null;
        try { await JsThread.Run(() => { kernel = InteractiveShootoutKernel.Online(source, packsText, settings, role); metadata = kernel.Metadata(); initial = kernel.Snapshot(); }); }
        catch (Exception e) { error = e.Message; GD.PrintErr("Online match failed: " + e); }
        _building = 0;
        if (!IsInsideTree() || _session != s || s.Now != OnlineSession.Stage.Match || s.MatchNo != matchNo) return;
        if (kernel == null || metadata == null || initial == null) { s.Changed -= SessionChanged; s.Leave("не удалось начать матч"); ToMenu("Не удалось начать матч: " + error); return; }
        _periodMatch = matchNo;
        var period = new InteractivePeriod(kernel, metadata, initial, match: true)
        {
            PeerName = s.Peer?.Name ?? "Соперник",
            NetTake = TakeLines,
            NetSend = line => { if (_session is { } ss && ss.Now != OnlineSession.Stage.Closed) _net?.Send(line); },
        };
        period.Closed += () => { if (_session is { } ss) ss.Leave(); else ToMenu(""); };
        period.RematchRequested += () => _session?.BackToLobby();
        _period = period;
        _scroll.Hide(); AddChild(period);
    }
    private string TakeLines()
    {
        if (_matchLines.Count == 0) return "";
        var sb = new StringBuilder();
        while (_matchLines.Count > 0) { if (sb.Length > 0) sb.Append('\n'); sb.Append(_matchLines.Dequeue()); }
        return sb.ToString();
    }
    private void ClosePeriod()
    {
        _session?.SetMatchHandler(null);
        _matchLines.Clear();
        if (_period == null) { _scroll?.Show(); return; }
        if (IsInstanceValid(_period)) { RemoveChild(_period); _period.QueueFree(); }
        _period = null; _scroll.Show();
    }

    /* ---------------- CI ---------------- */
    /// <summary>
    /// The menu smoke's real game: two screens in this process, one hosts on this machine, the other joins it by address;
    /// both pick a club, the host sets one-minute periods, both press «ready», both match screens run the online match
    /// until the guest steers his skater; the guest leaves and the host is told.
    /// </summary>
    internal static async Task PairSmoke(Control parent)
    {
        var a = new OnlineScreen { Name = "OnlineSmokeHost" }; var b = new OnlineScreen { Name = "OnlineSmokeGuest" };
        parent.AddChild(a); parent.AddChild(b);
        // (by the clock: a headless run's frames come as fast as they can)
        async Task Until(Func<bool> done, string what, double seconds = 15)
        {
            var t = System.Diagnostics.Stopwatch.StartNew();
            while (!done())
            {
                if (t.Elapsed.TotalSeconds > seconds) throw new Exception($"Online smoke: {what} (host {a._page} {a._session?.Now} {a._session?.ClosedReason} {a._message}; guest {b._page} {b._session?.Now} {b._session?.ClosedReason} {b._message})");
                await parent.ToSignal(parent.GetTree(), SceneTree.SignalName.ProcessFrame);
            }
        }
        try
        {
            a.Host();
            if (a._page != Page.Hosting || a._net is not { HostPort: > 0 } hostNet) throw new Exception("Online smoke: the game did not open: " + a._message);
            b.Join("127.0.0.1", hostNet.HostPort, "smoke");
            await Until(() => a._session?.Now == OnlineSession.Stage.Lobby && b._session?.Now == OnlineSession.Stage.Lobby, "the lobby");
            if (a._session!.Peer?.Platform != Platform() || a.FindChild("OnlineReady", true, false) is not Godot.Button) throw new Exception("Online smoke: the lobby screen");
            await Until(() => a._clubs.Count > 1 && b._clubs.Count > 1 && !a._packing && !b._packing, "the club lists");
            a.PickClub(a._clubLeague, a._clubs[0].Id); b.PickClub(b._clubLeague, b._clubs[1].Id);
            await Until(() => a._session?.PeerPack != null && b._session?.PeerPack != null, "the clubs crossed");
            a._session!.SetSettings(a._session.Match with { PeriodMinutes = 1 });
            await Until(() => b._session?.Match.PeriodMinutes == 1, "the settings");
            b._readyButton!.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(() => a._session?.PeerReady == true, "the guest ready");
            a._readyButton!.EmitSignal(BaseButton.SignalName.Pressed);
            await Until(() => a._period != null && b._period != null, "the match screens", 45);
            static bool Live(InteractivePeriod p, bool steer) { var x = p.OnlineSmoke(); return x.Phase == "playing" && !x.Waiting && !x.Failed && (!steer || x.Steering); }
            await Until(() => Live(a._period!, false) && Live(b._period!, true), "the online match on both screens", 60);
            var hold = System.Diagnostics.Stopwatch.StartNew();
            while (hold.Elapsed.TotalSeconds < 1.5) await parent.ToSignal(parent.GetTree(), SceneTree.SignalName.ProcessFrame);
            var (hp, gp) = (a._period!.OnlineSmoke(), b._period!.OnlineSmoke());
            if (hp.Failed || gp.Failed) throw new Exception($"Online smoke: the match failed: {hp.Status} / {gp.Status}");
            b._session!.Leave();
            await Until(() => a._page == Page.Menu && b._page == Page.Menu && a._period == null, "the guest left");
            if (!a._message.Contains("соперник вышел")) throw new Exception("Online smoke: the host was told " + a._message);
        }
        finally
        {
            a.Shutdown(); b.Shutdown();
            if (IsInstanceValid(a)) { parent.RemoveChild(a); a.QueueFree(); }
            if (IsInstanceValid(b)) { parent.RemoveChild(b); b.QueueFree(); }
        }
    }
    /// <summary>The main menu's smoke: the screen opens with its menu, its name field and the search list.</summary>
    internal bool SmokeMenu() => _page == Page.Menu && FindChild("OnlineCreate", true, false) is Godot.Button && FindChild("OnlineRooms", true, false) is VBoxContainer && FindChild("OnlineAddress", true, false) is LineEdit;
}
