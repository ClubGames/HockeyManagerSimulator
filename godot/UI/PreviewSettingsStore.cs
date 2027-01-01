using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace HockeyManagerSimulator.UI;

// A separate preview-only file. Only explicitly connected preview features consume these values.
internal sealed class PreviewSettingsStore
{
    internal sealed record Spec(string Default, (string Value, string Label)[] Options, bool Slider = false);
    private static (string, string)[] Choices(params string[] values) =>
        values.Select(x => { var parts = x.Split('|', 2); return (parts[0], parts.Length == 2 ? parts[1] : parts[0]); }).ToArray();
    private static Spec Choice(string value, params string[] options) => new(value, Choices(options));
    private static Spec Toggle(bool value) => Choice(value ? "true" : "false", "false|Выкл", "true|Вкл");
    private static Spec Volume(string value) => new(value, Enumerable.Range(0, 21).Select(x => ((x * 5).ToString(), $"{x * 5}%")).ToArray(), true);
    internal static readonly IReadOnlyDictionary<string, Spec> Specs = new Dictionary<string, Spec>
    {
        ["showFps"] = Toggle(false), ["showPerf"] = Toggle(false), ["matchView"] = Choice("3d", "3d|3D", "2d|2D"),
        ["broadcastStyle"] = Choice("khl", "khl|КХЛ", "nhl|НХЛ", "classic|Классика"),
        ["matchCamera"] = Choice("broadcast", "broadcast|ТВ", "dynamic|Динамичная", "high|Высокая", "zone|Зона", "overhead|Сверху", "vertical|Вертикальная", "ice|Со льда", "end|Из-за ворот"),
        ["matchZoom"] = Choice("1", ".7|Крупно", ".85|Ближе", "1|Обычно", "1.2|Дальше", "1.45|Общий план"),
        ["matchResolution"] = Choice("auto", "auto|Авто", "low|Экономно", "medium|Средне", "high|Чётко", "native|Как экран"),
        ["matchFps"] = Choice("auto", "auto|Авто", "30|30", "60|60", "90|90", "120|120", "0|Без ограничения"),
        ["matchMinimap"] = Toggle(true), ["matchIntro"] = Toggle(true), ["matchReplays"] = Toggle(true), ["matchOutro"] = Toggle(true),
        ["matchSpeed"] = Choice("2", "1|×1", "2|×2", "4|×4"), ["matchRink2d"] = Toggle(true), ["matchAdvice"] = Toggle(true),
        ["playPeriod"] = Choice("5", "3|3 мин", "5|5 мин", "8|8 мин", "12|12 мин", "20|20 мин"),
        ["playDifficulty"] = Choice("pro", "rookie|Новичок", "pro|Профи", "star|Звезда"),
        ["playPenaltyClock"] = Choice("period", "period|Как период", "real|Реальное", "2|×2", "4|×4"),
        ["playAutoSwitch"] = Toggle(true), ["playTouch"] = Choice("auto", "auto|Авто", "on|Вкл", "off|Выкл"),
        ["replay3d"] = Toggle(true), ["autoReplay"] = Choice("all", "all|Все голы", "mine|Только мои", "off|Выкл."),
        ["replayQuality"] = Choice("auto", "auto|Авто", "standard|Стандарт", "high|Высокое", "ultra|Ультра"),
        ["replayCamera"] = Choice("auto", "auto|Авто", "finish|Бросок и гол", "broadcast|ТВ", "ice|Со льда", "net|У ворот", "goal|Из ворот", "chase|За автором", "end|Из-за ворот", "sky|Сверху", "stands|Трибуна", "corner|Угол", "overhead|Над зоной", "blue|С синей линии", "rail|Рельсовая", "puck|За шайбой"),
        ["replaySpeed"] = Choice("1", ".25|×0.25", ".5|×0.5", ".75|×0.75", "1|×1", "1.5|×1.5", "2|×2"),
        ["replayPrewarm"] = Toggle(true), ["videoHeight"] = Choice("1080", "720|720p", "1080|1080p"),
        ["videoFps"] = Choice("30", "30", "60"), ["videoQuality"] = Choice("view", "fast|Быстро", "view|Как в повторе"),
        ["videoSlowmo"] = Toggle(true), ["videoGraphics"] = Toggle(true),
        ["sound"] = Toggle(true), ["soundVolume"] = Volume("80"), ["soundCrowd"] = Choice("normal", "off|Выкл", "quiet|Тихо", "normal|Обычно", "loud|Громко"),
        ["musicVolume"] = Volume("60"), ["uiSounds"] = Toggle(true), ["soundOrgan"] = Toggle(true),
        ["touchSize"] = Choice("1", ".8|80%", "1|100%", "1.2|120%", "1.4|140%"),
        ["touchAlpha"] = Choice("normal", "faint|Еле видно", "normal|Обычно", "solid|Плотно"),
        ["touchLefty"] = Choice("false", "false|Правша", "true|Левша"), ["touchStick"] = Choice("float", "float|Плавающий", "fixed|Закреплённый"),
        ["touchSkill"] = Toggle(true), ["touchHaptics"] = Toggle(true), ["touchSimple"] = Toggle(false),
        ["touchShiftX"] = new("0", Enumerable.Range(0, 161).Select(i => (i.ToString(), i.ToString())).ToArray()),
        ["touchShiftY"] = new("0", Enumerable.Range(0, 141).Select(i => (i.ToString(), i.ToString())).ToArray()),
        ["simOpenReport"] = Toggle(true), ["simConfirm"] = Toggle(true),
        ["uiTheme"] = Choice("auto", "auto|Авто (сезонная)", "newyear_light|Новогодняя светлая", "newyear_dark|Новогодняя тёмная", "light|Светлая", "dark|Тёмная"),
        ["arenaVenue"] = Choice("indoor", "indoor|Закрытая арена", "outdoor|Открытый лёд"),
        ["newYearMusic"] = Toggle(true),
    };
    internal const string DefaultPath = "user://preview-settings.cfg";
    /// <summary>Raised after the player's own settings file changed (not for the smoke tests' files).</summary>
    internal static event Action? SettingsChanged;
    private readonly string _path;
    private readonly bool _mobile;
    private readonly Dictionary<string, string> _values = new();
    internal PreviewSettingsStore(string path, bool mobile)
    {
        _path = path; _mobile = mobile;
        var config = new ConfigFile();
        if (config.Load(path) != Error.Ok) return;
        foreach (var (key, spec) in Specs)
        {
            var raw = config.GetValue("settings", key, "");
            if (raw.VariantType != Variant.Type.String) continue;
            var value = raw.AsString();
            if (spec.Options.Any(x => x.Value == value)) _values[key] = value;
        }
    }
    internal string Default(string key) => key == "videoHeight" && _mobile ? "720"
        // The 3D arena is the expensive view (a SubViewport of 3D + many swept meshes, canvas/mipmap textures):
        // the phone-start crash report puts 3D match start on the table first, so phones default to 2D.
        // A saved setting (explicitly chosen 3D) still wins.
        : key == "matchView" && _mobile ? "2d" : Specs[key].Default;
    internal string Get(string key) => _values.TryGetValue(key, out var value) ? value : Default(key);
    internal static PreviewSettingsStore Open() => new(DefaultPath, OS.HasFeature("mobile"));
    internal bool Is(string key, string value) => Get(key) == value;
    internal double Number(string key) => double.Parse(Get(key), System.Globalization.CultureInfo.InvariantCulture);
    internal double PlaybackSpeed(string key) => key is "matchSpeed" or "replaySpeed" ? double.Parse(Get(key), System.Globalization.CultureInfo.InvariantCulture) : throw new ArgumentException("Not a playback speed");
    internal bool Changed(string key) => Get(key) != Default(key);
    internal void Set(string key, string value)
    {
        if (!Specs.TryGetValue(key, out var spec) || !spec.Options.Any(x => x.Value == value)) throw new ArgumentException("Invalid setting value");
        _values[key] = value; Save();
    }
    internal void SetMany(IReadOnlyDictionary<string, string> patch)
    {
        foreach (var (key, value) in patch)
            if (!Specs.TryGetValue(key, out var spec) || !spec.Options.Any(x => x.Value == value)) throw new ArgumentException("Invalid profile value");
        foreach (var (key, value) in patch) _values[key] = value;
        Save();
    }
    internal void Reset() { _values.Clear(); Save(); }
    private void Save()
    {
        var config = new ConfigFile();
        foreach (var (key, value) in _values) config.SetValue("settings", key, value);
        var error = config.Save(_path);
        if (error != Error.Ok) GD.PushWarning($"Preview settings could not be saved: {error}");
        if (_path == DefaultPath) SettingsChanged?.Invoke();
    }
}
