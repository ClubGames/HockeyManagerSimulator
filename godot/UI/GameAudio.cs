using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The game's sound in Godot: the original's buses (effects, crowd, organ, menu music, interface) under a
/// master volume, all driven by the sound settings. Every sound is synthesized (SoundBank), rendered once
/// on a worker thread; the recordings of the original (src/assets/sounds) are not used — their licence is unknown.
/// One instance lives under the main menu (the only scene); everything else reaches it through Instance.
/// </summary>
internal partial class GameAudio : Node
{
    internal static GameAudio? Instance { get; private set; }
    internal static readonly string[] Buses = { "Sfx", "Crowd", "Organ", "Menu", "Ui" };
    private readonly ConcurrentDictionary<string, float[]> _rendered = new();
    private readonly Dictionary<string, AudioStreamWav> _streams = new();
    private readonly List<AudioStreamPlayer> _pool = new();
    private readonly HashSet<ulong> _silencers = new(), _arenas = new();
    private AudioStreamPlayer _music = null!, _crowd = null!;
    private PreviewSettingsStore _settings = null!;
    private Tween? _musicFade;
    private float[]? _musicSamples; private int _musicLoop;
    private float[]? _nySamples; private int _nyLoop;
    private bool _musicIsNewYear;
    private ulong _lastClick;
    private readonly Dictionary<string, ulong> _lastPlayed = new();
    private int _organQueued = -1; private double _organAt; private string _organRiff = "";
    /// <summary>For the smoke test: what has been asked to play, newest last.</summary>
    internal readonly List<string> Played = new();

    public override void _EnterTree()
    {
        Instance = this; ProcessMode = ProcessModeEnum.Always;
        EnsureBuses();
        _settings = PreviewSettingsStore.Open(); Apply();
        PreviewSettingsStore.SettingsChanged += Reload;
        GetTree().NodeAdded += OnNodeAdded;
    }
    public override void _ExitTree()
    {
        PreviewSettingsStore.SettingsChanged -= Reload;
        if (GetTree() is SceneTree tree) tree.NodeAdded -= OnNodeAdded;
        if (Instance == this) Instance = null;
    }
    public override void _Ready()
    {
        _music = new AudioStreamPlayer { Name = "MenuMusic", Bus = "Menu" }; AddChild(_music);
        _crowd = new AudioStreamPlayer { Name = "CrowdBed", Bus = "Crowd", VolumeDb = -4 }; AddChild(_crowd);
        for (int i = 0; i < 14; i++) { var p = new AudioStreamPlayer { Name = "Voice" + i }; AddChild(p); _pool.Add(p); }
        // Render on a worker: the effects first (tens of milliseconds), the menu music last (it starts when ready).
        if (Array.Exists(OS.GetCmdlineUserArgs(), x => x == "--no-sound-render")) { GD.Print("GameAudio: rendering skipped"); return; }
        Task.Run(() =>
        {
            foreach (var name in SoundBank.Names) _rendered.TryAdd(name, SoundBank.Render(name));
            var (samples, loop) = SoundBank.MenuMusic();
            _musicLoop = loop; _musicSamples = samples;
            var (ny, nyLoop) = SoundBank.NewYearMusic();
            _nyLoop = nyLoop; _nySamples = ny;
            CallDeferred(MethodName.MusicReady);
        });
    }
    private void MusicReady() => UpdateMusic();

    private static void EnsureBuses()
    {
        foreach (var name in Buses)
        {
            if (AudioServer.GetBusIndex(name) >= 0) continue;
            AudioServer.AddBus(); int i = AudioServer.BusCount - 1;
            AudioServer.SetBusName(i, name); AudioServer.SetBusSend(i, "Master");
            // The arena's echo (the original's convolution reverb sends): crowd .3, organ .45, effects .16, menu .18.
            float wet = name switch { "Crowd" => .3f, "Organ" => .45f, "Sfx" => .16f, "Menu" => .18f, _ => 0 };
            if (wet > 0) AudioServer.AddBusEffect(i, new AudioEffectReverb { RoomSize = .75f, Damping = .55f, Wet = wet * .5f, Dry = 1 });
        }
        int master = AudioServer.GetBusIndex("Master");
        bool hasLimiter = false;
        for (int e = 0; e < AudioServer.GetBusEffectCount(master); e++) hasLimiter |= AudioServer.GetBusEffect(master, e) is AudioEffectHardLimiter;
        if (!hasLimiter) AudioServer.AddBusEffect(master, new AudioEffectHardLimiter { CeilingDb = -.3f });
    }

    private void Reload() { _settings = PreviewSettingsStore.Open(); Apply(); UpdateMusic(); UpdateCrowd(); }

    /* ---- the original's mixer (engine.ts applySettings) ---- */
    internal static double MasterGain(double v) => .9 * Math.Pow(Math.Clamp(v, 0, 1), 1.6);
    internal static double MenuGain(double v) => v <= 0 ? 0 : 1.36 * Math.Pow(Math.Min(1, v), 1.6);
    internal static double CrowdGain(string level) => level switch { "off" => 0, "quiet" => .45, "loud" => 1.15, _ => .8 };
    internal static IReadOnlyDictionary<string, double> Mix(PreviewSettingsStore s) => new Dictionary<string, double>
    {
        ["Master"] = s.Get("sound") == "true" ? MasterGain(s.Number("soundVolume") / 100) : 0,
        ["Sfx"] = 1, ["Crowd"] = CrowdGain(s.Get("soundCrowd")), ["Organ"] = s.Get("soundOrgan") == "true" ? .38 : 0,
        ["Menu"] = MenuGain(s.Number("musicVolume") / 100), ["Ui"] = s.Get("uiSounds") == "true" ? .55 : 0,
    };
    private void Apply()
    {
        foreach (var (bus, gain) in Mix(_settings))
        {
            int i = AudioServer.GetBusIndex(bus); if (i < 0) continue;
            AudioServer.SetBusMute(i, gain <= 0);
            AudioServer.SetBusVolumeDb(i, gain <= 0 ? -80 : (float)Mathf.LinearToDb(gain));
        }
    }
    internal bool SoundOn => _settings.Get("sound") == "true";

    private AudioStreamWav? Stream(string name)
    {
        if (_streams.TryGetValue(name, out var s)) return s;
        if (!_rendered.TryGetValue(name, out var samples))
        {
            try { samples = SoundBank.Render(name); _rendered.TryAdd(name, samples); }
            catch (ArgumentException) { return null; }
        }
        s = Wav(samples, SoundBank.Rate);
        if (name == "crowd.bed") { s.LoopMode = AudioStreamWav.LoopModeEnum.Forward; s.LoopBegin = 0; s.LoopEnd = samples.Length; }
        _streams[name] = s; return s;
    }
    internal static AudioStreamWav Wav(float[] samples, int rate) => new()
    {
        Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Stereo = false, Data = SoundSynth.Pcm16(samples),
    };

    /// <summary>Plays one rendered sound on a bus. Repeats of the same sound closer than minGap seconds are dropped.</summary>
    internal bool Play(string name, string bus = "Sfx", float db = 0, double minGap = .04, float pitch = 1)
    {
        if (!SoundOn) return false;
        ulong now = Time.GetTicksMsec();
        if (_lastPlayed.TryGetValue(name, out var last) && now - last < minGap * 1000) return false;
        var stream = Stream(name); if (stream == null) return false;
        _lastPlayed[name] = now;
        var player = _pool.FirstOrDefault(p => !p.Playing) ?? _pool.OrderBy(p => p.GetPlaybackPosition()).Last();
        player.Stop(); player.Bus = bus; player.Stream = stream; player.VolumeDb = db; player.PitchScale = pitch; player.Play();
        Played.Add(name); if (Played.Count > 64) Played.RemoveAt(0);
        return true;
    }

    /* ---- the interface clicks (uiClicks.ts): buttons of the menus and the windows; the match controls stay silent ---- */
    private void OnNodeAdded(Node node)
    {
        if (node is BaseButton b && !b.HasMeta("no_click_sound")) b.Pressed += () => Click(b);
    }
    internal static bool ClickSilent(Node node)
    {
        for (Node? n = node; n != null; n = n.GetParent())
        {
            if (n.HasMeta("no_click_sound")) return true;
            if (n is Window w && w != node.GetTree()?.Root) return false;
            if (n.HasMeta(MatchScope)) return true;
        }
        return false;
    }
    /// <summary>The meta of a played match's screen: its controls do not click (only its windows do).</summary>
    internal const string MatchScope = "match_scope";
    internal static string ClickKind(BaseButton b) => b switch
    {
        SettingsSwitch s => s.Value ? "off" : "on",
        _ when b.ToggleMode => b.ButtonPressed ? "on" : "off",
        _ when b.HasMeta("click_tab") => "tab",
        _ => "click",
    };
    private void Click(BaseButton b)
    {
        if (!IsInstanceValid(b) || b.Disabled || ClickSilent(b)) return;
        ulong now = Time.GetTicksMsec(); if (now - _lastClick < 35) return; _lastClick = now;
        Play("ui." + ClickKind(b), "Ui", 0, 0);
    }

    /* ---- the menu music: everywhere but the matches ---- */
    /// <summary>A match screen silences the menu music while it is in the tree, and brings the arena crowd.</summary>
    internal static void EnterMatch(Node owner, bool arena = true)
    {
        var a = Instance; if (a == null) return;
        ulong id = owner.GetInstanceId(); a._silencers.Add(id); if (arena) a._arenas.Add(id);
        owner.TreeExiting += () => { if (Instance is { } x) { x._silencers.Remove(id); x._arenas.Remove(id); x.UpdateMusic(); x.UpdateCrowd(); } };
        a.UpdateMusic(); a.UpdateCrowd();
    }
    internal bool MusicPlaying => _music != null && _music.Playing && !_music.StreamPaused;
    internal bool CrowdPlaying => _crowd != null && _crowd.Playing;
    private void UpdateMusic()
    {
        if (_music == null) return;
        bool want = SoundOn && _silencers.Count == 0 && MenuGain(_settings.Number("musicVolume") / 100) > 0;
        bool wantNy = SeasonalTheme.UseNewYearMusic(_settings) && _nySamples != null;
        var targetSamples = wantNy ? _nySamples : _musicSamples;
        int targetLoop = wantNy ? _nyLoop : _musicLoop;
        if (want && targetSamples != null && (_music.Stream == null || _musicIsNewYear != wantNy))
        {
            var s = Wav(targetSamples, 24000); s.LoopMode = AudioStreamWav.LoopModeEnum.Forward; s.LoopBegin = targetLoop; s.LoopEnd = targetSamples.Length;
            _music.Stream = s; _musicIsNewYear = wantNy;
            if (_music.Playing) _music.Play();
        }
        if (_music.Stream == null) return;
        _musicFade?.Kill();
        if (want)
        {
            if (!_music.Playing) { _music.VolumeDb = -30; _music.Play(); }
            _music.StreamPaused = false;
            _musicFade = CreateTween(); _musicFade.TweenProperty(_music, "volume_db", 0f, .8);
        }
        else if (_music.Playing && !_music.StreamPaused)
        {
            _musicFade = CreateTween(); _musicFade.TweenProperty(_music, "volume_db", -40f, .5);
            _musicFade.TweenCallback(Callable.From(() => _music.StreamPaused = true));
        }
    }
    private void UpdateCrowd()
    {
        if (_crowd == null) return;
        bool want = SoundOn && _arenas.Count > 0 && CrowdGain(_settings.Get("soundCrowd")) > 0;
        if (want && !_crowd.Playing) { _crowd.Stream = Stream("crowd.bed"); _crowd.Play(); }
        else if (!want && _crowd.Playing) _crowd.Stop();
    }

    /* ---- the match: the events of each step of the rink (PlayOut) ---- */
    /// <summary>Sounds for the events of one rink step (the snapshot's "events"); userSide picks the organ's mood.</summary>
    internal void MatchEvents(JsonObject? state, int userSide = 0)
    {
        using var _prof = PerfMeter.Scope("звук"); 
        if (state?["events"] is not JsonArray events || events.Count == 0) return;
        foreach (var e in events) if (e is JsonObject o) MatchEvent(o, userSide);
    }
    internal static IReadOnlyList<(string Sound, string Bus)> SoundsFor(JsonObject e, bool organ = true)
    {
        string type = e["type"]?.GetValue<string>() ?? "";
        var o = new List<(string, string)>();
        bool goal = false;
        switch (type)
        {
            case "shot":
            {
                string outcome = e["outcome"]?.GetValue<string>() ?? "", shot = e["shotType"]?.GetValue<string>() ?? "";
                o.Add((shot is "slap" or "one-timer" or "onetimer" ? "stick.slap" : "stick.shot", "Sfx"));
                if (outcome == "goal") goal = true;
                else if (outcome == "save") o.Add(("save.pad", "Sfx"));
                else if (outcome == "block") o.Add(("block", "Sfx"));
                else if (e["post"]?.GetValue<bool>() == true) { o.Add(("post", "Sfx")); o.Add(("crowd.groan", "Crowd")); }
                else o.Add(("boards", "Sfx"));
                break;
            }
            case "penaltyShot": case "soAttempt":
                if (e["goal"]?.GetValue<bool>() == true) goal = true; else o.Add(("save.glove", "Sfx"));
                break;
            case "penalty": o.Add(("whistle.long", "Sfx")); break;
            case "hit": o.Add(("check.wall", "Sfx")); break;
            case "faceoff": o.Add(("faceoff", "Sfx")); break;
            case "icing": case "offside": o.Add(("whistle.double", "Sfx")); break;
            case "timeout": o.Add(("whistle", "Sfx")); break;
            case "end": o.Add(("siren", "Sfx")); break;
        }
        if (goal) { o.Add(("net", "Sfx")); o.Add(("horn", "Sfx")); o.Add(("crowd.roar", "Crowd")); if (organ) o.Add(("organ.goal", "Organ")); }
        return o;
    }
    private void MatchEvent(JsonObject e, int userSide)
    {
        foreach (var (sound, bus) in SoundsFor(e))
        {
            if (bus == "Organ") { QueueOrgan(sound, 3.4); continue; }
            Play(sound, bus, sound == "horn" ? -2 : 0, sound.StartsWith("crowd", StringComparison.Ordinal) ? .8 : .04);
        }
        string type = e["type"]?.GetValue<string>() ?? "";
        // A whistle is a stoppage: the organ answers one of them now and then (organ.ts stoppageRiff).
        if (type is "icing" or "offside" or "penalty" && _organQueued < 0 && GD.Randf() < .35f)
            QueueOrgan("organ." + new[] { "climb", "call", "stomp", "fanfare" }[GD.RandRange(0, 3)], 1.2);
    }
    /// <summary>The watched (simulated) period: its log's event types, mapped onto the rink's events.</summary>
    internal static JsonObject? FromSimulated(string type) => type switch
    {
        "goal" or "so_goal" => new JsonObject { ["type"] = "shot", ["outcome"] = "goal" },
        "shot" => new JsonObject { ["type"] = "shot", ["outcome"] = "save" },
        "miss" => new JsonObject { ["type"] = "shot", ["outcome"] = "miss" },
        "so_miss" => new JsonObject { ["type"] = "soAttempt", ["goal"] = false },
        "penalty" => new JsonObject { ["type"] = "penalty" },
        "period_start" => new JsonObject { ["type"] = "faceoff" },
        "period_end" => new JsonObject { ["type"] = "end" },
        _ => null,
    };
    internal void SimulatedEvent(string type) { if (FromSimulated(type) is { } e) MatchEvent(e, 0); }
    private void QueueOrgan(string riff, double delay) { _organRiff = riff; _organAt = delay; _organQueued = 1; }
    public override void _Process(double delta)
    {
        if (_organQueued < 0) return;
        _organAt -= delta; if (_organAt > 0) return;
        _organQueued = -1; if (_arenas.Count > 0) Play(_organRiff, "Organ", -3, 2);
    }

    /// <summary>A short vibration for a touch control (touchHaptics; touchLayout.ts touchBuzz: 12 ms).</summary>
    internal static void Buzz()
    {
        if (!OS.HasFeature("mobile") || PreviewSettingsStore.Open().Get("touchHaptics") != "true") return;
        Input.VibrateHandheld(12);
    }

    /* ---- smoke ---- */
    internal static void Smoke(Node parent)
    {
        var a = Instance ?? throw new Exception("Audio hub missing");
        foreach (var bus in Buses) if (AudioServer.GetBusIndex(bus) < 0) throw new Exception("Audio bus missing: " + bus);
        const string path = "user://audio-smoke.cfg"; var s = new PreviewSettingsStore(path, false); s.Reset();
        var mix = Mix(s);
        if (Math.Abs(mix["Master"] - MasterGain(.8)) > 1e-9 || Math.Abs(mix["Menu"] - MenuGain(.6)) > 1e-9 || mix["Ui"] != .55 || mix["Crowd"] != .8) throw new Exception("Default mix differs from the original");
        s.Set("sound", "false"); s.Set("soundCrowd", "loud"); s.Set("uiSounds", "false"); s.Set("soundOrgan", "false"); s.Set("musicVolume", "0");
        mix = Mix(s);
        if (mix["Master"] != 0 || mix["Crowd"] != 1.15 || mix["Ui"] != 0 || mix["Organ"] != 0 || mix["Menu"] != 0) throw new Exception("Sound settings not applied to the mix");
        var goal = SoundsFor(new JsonObject { ["type"] = "shot", ["outcome"] = "goal", ["shotType"] = "wrist" });
        if (!goal.Any(x => x.Sound == "horn") || !goal.Any(x => x.Sound == "organ.goal") || SoundsFor(new JsonObject { ["type"] = "shot", ["outcome"] = "goal" }, false).Any(x => x.Bus == "Organ"))
            throw new Exception("Goal sounds wrong");
        if (SoundsFor(new JsonObject { ["type"] = "shot", ["outcome"] = "miss", ["post"] = true }).All(x => x.Sound != "post")) throw new Exception("Post sound missing");
        if (SoundsFor(new JsonObject { ["type"] = "icing", ["side"] = 0 }).Single().Sound != "whistle.double") throw new Exception("Icing whistle missing");
        // Clicks: menu buttons click, match controls stay silent, switches click on/off.
        var menuButton = new Godot.Button(); parent.AddChild(menuButton);
        var period = new Control(); period.SetMeta(MatchScope, true); parent.AddChild(period); var inMatch = new Godot.Button(); period.AddChild(inMatch);
        if (ClickSilent(menuButton) || !ClickSilent(inMatch)) throw new Exception("Click scope wrong");
        var dialog = new AcceptDialog(); period.AddChild(dialog); var dialogButton = new Godot.Button(); dialog.AddChild(dialogButton);
        if (ClickSilent(dialogButton)) throw new Exception("Match menus must click");
        period.Free(); menuButton.QueueFree();
        var toggle = new Godot.Button { ToggleMode = true, ButtonPressed = true }; if (ClickKind(toggle) != "on") throw new Exception("Toggle click kind"); toggle.Free();
        // Real playback through the hub (the dummy driver in headless runs still advances players).
        bool soundWas = a.SoundOn;
        if (soundWas)
        {
            a.Played.Clear();
            a.MatchEvents(new JsonObject { ["events"] = new JsonArray(new JsonObject { ["type"] = "faceoff", ["side"] = 0 }, new JsonObject { ["type"] = "shot", ["outcome"] = "save", ["shotType"] = "wrist" }) });
            if (!a.Played.Contains("faceoff") || !a.Played.Contains("save.pad")) throw new Exception("Match events not played: " + string.Join(",", a.Played));
        }
        GD.Print($"Audio smoke passed: {Buses.Length} buses, {SoundBank.Names.Count()} synthesized sounds, mix follows settings{(soundWas ? ", events play" : "")}.");
    }
}
