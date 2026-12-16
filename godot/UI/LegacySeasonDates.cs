using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

/// <summary>
/// The season's dates for the calendar screen, read-only from a save: the league calendar's events (schedule.ts
/// seasonEvents), the trade deadline and moratorium (ai.ts tradeDeadline / novemberTradeFreeze), the All-Star day
/// (medical.ts allStarDay) and the trade windows strip (ai.ts getTradeWindowsSchedule).
/// </summary>
internal sealed class LegacySeasonDates
{
    internal sealed record Window(string Id, string Title, bool Open, int StartDay, int EndDay, string Status, string Note);
    internal List<CalendarFiles.SeasonEvent>? Events { get; }
    internal int Deadline { get; }
    internal (int From, int To)? Freeze { get; }
    internal int AllStar { get; }
    internal int DeadlineMark { get; }
    internal IReadOnlyList<Window> Windows { get; }

    private static JsonElement Get(JsonElement o, string k) => o.ValueKind == JsonValueKind.Object && o.TryGetProperty(k, out var v) ? v : default;
    private static string? Str(JsonElement o, string k) { var v = Get(o, k); return v.ValueKind == JsonValueKind.String ? v.GetString() : null; }

    internal LegacySeasonDates(JsonElement state, int regular, int scheduleLength)
    {
        string season = Str(Get(state, "league"), "season") ?? "2025/26";
        var raw = Get(state, "calendarEvents");
        if (raw.ValueKind == JsonValueKind.Array)
        {
            var list = new List<CalendarFiles.CalendarEvent>();
            foreach (var e in raw.EnumerateArray())
            {
                string? from = Str(e, "from"), to = Str(e, "to"), date = Str(e, "date"), type = Str(e, "type");
                if (from == null || to == null || date == null || type == null) continue;
                list.Add(new CalendarFiles.CalendarEvent(type, Str(e, "title") ?? type, Str(e, "note"), from, to, date));
            }
            try { Events = CalendarFiles.EventsForSeason(list, Str(state, "calendarEventsSeason") ?? season, season); }
            catch (Exception) { Events = null; }
        }
        var deadlineEvent = Events?.FirstOrDefault(e => e.Type == "deadline");
        Deadline = deadlineEvent != null ? Math.Max(1, Math.Min(regular, deadlineEvent.Day + 1)) : (int)Math.Floor(regular * 0.66);
        if (Events != null)
        {
            var ev = Events.FirstOrDefault(e => e.Type == "freeze");
            if (ev != null) { int a = Math.Max(1, ev.From), b = Math.Min(ev.To + 1, Deadline); if (b > a) Freeze = (a, b); }
        }
        else if (regular >= 80)
        {
            int start = (int)Math.Floor(regular * 0.39); Freeze = (start, Math.Min(start + 5, Deadline - 10));
        }
        AllStar = MedicalRules.AllStarDay(Events, regular);
        DeadlineMark = deadlineEvent?.Day ?? Deadline;

        string phase = Str(state, "phase") ?? "season"; int d = Get(state, "day").ValueKind == JsonValueKind.Number ? Get(state, "day").GetInt32() : 0;
        bool off = phase == "offseason";
        string StatusOf(int s, int e) => off ? "past" : d > e ? "past" : d < s ? "upcoming" : "active";
        var w = new List<Window>();
        int end = Math.Max(regular, scheduleLength);
        if (Freeze is { } f && f.To > f.From)
        {
            w.Add(new("autumn", "Осеннее окно обменов", true, 0, f.From - 1, StatusOf(0, f.From - 1), "Старт регулярного чемпионата — открыты обмены между всеми клубами."));
            var fe = Events?.FirstOrDefault(e => e.Type == "freeze");
            w.Add(new("freeze", fe?.Title ?? "Пауза сборных (мораторий)", false, f.From, f.To - 1, StatusOf(f.From, f.To - 1), fe?.Note ?? "Временный мораторий на обмены на время международного окна сборных."));
            int we = Math.Max(f.To, Deadline - 1);
            w.Add(new("winter", "Зимнее окно («Преддедлайновое»)", true, f.To, we, StatusOf(f.To, we), "Горячий рынок перед дедлайном: претенденты активно ищут усиление."));
        }
        else
        {
            int ae = Math.Max(0, Deadline - 1);
            w.Add(new("autumn", "Регулярное окно обменов", true, 0, ae, StatusOf(0, ae), $"Обмены разрешены до наступления дедлайна {(Str(Get(state, \"league\"), \"name\") is { Length: > 0 } lg ? lg : \"ХЛ\")}."));
        }
        w.Add(new("closed", "Запрет после дедлайна и плей-офф", false, Deadline, Math.Max(Deadline, end - 1), off ? "past" : d >= Deadline || phase == "playoffs" ? "active" : "upcoming", "Обмены закрыты до конца Кубка Гагарина; доступно только подписание свободных агентов."));
        w.Add(new("offseason", "Межсезонное окно обменов", true, end, end, off ? "active" : "upcoming", "После финала Кубка Гагарина все ограничения на переходы снимаются."));
        Windows = w;
    }

    // derbies.ts getDerby: only the title (the 🔥 in a calendar cell)
    private static string Norm(string v) => v.ToLowerInvariant().Replace('ё', 'е');
    private static bool Club(JsonElement t, string[] keys)
    {
        string id = Norm(Str(t, "id") ?? ""), name = Norm(Str(t, "name") ?? ""), city = Norm(Str(t, "city") ?? "");
        return keys.Any(k => id == k || name.Contains(k, StringComparison.Ordinal) || city.Contains(k, StringComparison.Ordinal));
    }
    private static bool Pair(JsonElement a, JsonElement b, string[] k1, string[] k2) => (Club(a, k1) && Club(b, k2)) || (Club(b, k1) && Club(a, k2));
    private static readonly (string Title, Func<JsonElement, JsonElement, bool> Match)[] Derbies =
    {
        ("Зелёное дерби", (a, b) => Pair(a, b, new[] { "akbars", "ак барс", "казань" }, new[] { "salavat", "салават", "уфа" })),
        ("Армейское дерби", (a, b) => Pair(a, b, new[] { "cska", "цска" }, new[] { "ska", "санкт-петербург" }) && !Club(a, new[] { "spartak", "спартак" }) && !Club(b, new[] { "spartak", "спартак" })),
        ("Сибирское дерби", (a, b) => Pair(a, b, new[] { "sibir", "сибирь", "новосибирск" }, new[] { "avangard", "авангард", "омск" })),
        ("Уральское дерби", (a, b) => Pair(a, b, new[] { "metallurg", "металлург", "магнитогорск" }, new[] { "traktor", "трактор", "челябинск" })),
        ("Дальневосточное дерби", (a, b) => Pair(a, b, new[] { "amur", "амур", "хабаровск" }, new[] { "admiral", "адмирал", "владивосток" })),
        ("Столичное дерби", (a, b) => Str(a, "id") != Str(b, "id") && Norm(Str(a, "city") ?? "") == "москва" && Norm(Str(b, "city") ?? "") == "москва"),
        ("Большое уральское дерби", (a, b) => Pair(a, b, new[] { "avtomobilist", "автомобилист", "екатеринбург" }, new[] { "metallurg", "металлург", "трактор", "traktor" })),
        ("Татарстанское дерби", (a, b) => Pair(a, b, new[] { "akbars", "ак барс" }, new[] { "neftekhimik", "нефтехимик", "нижнекамск" })),
        ("Дерби двух столиц", (a, b) => Pair(a, b, new[] { "ska", "санкт-петербург" }, new[] { "spartak", "спартак", "dinamo-msk", "динамо москва" })),
        ("Волжское дерби", (a, b) => Pair(a, b, new[] { "torpedo", "торпедо", "нижний новгород" }, new[] { "lokomotiv", "локомотив", "lada", "лада" }) || Pair(a, b, new[] { "lada", "лада", "тольятти" }, new[] { "akbars", "ак барс" })),
    };
    internal static string? Derby(JsonElement home, JsonElement away)
    {
        if (home.ValueKind != JsonValueKind.Object || away.ValueKind != JsonValueKind.Object || Str(home, "id") == Str(away, "id")) return null;
        foreach (var (title, match) in Derbies) if (match(home, away)) return title;
        return null;
    }

    internal IEnumerable<CalendarFiles.SeasonEvent> OnDay(int day) => Events == null ? Enumerable.Empty<CalendarFiles.SeasonEvent>() : Events.Where(e => day >= e.From && day <= e.To);
}
