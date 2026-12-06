using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>Port of src/game/penalties.ts. Both match engines must share these rules.</summary>
public static class Penalties
{
    public const string GameMisconductShort = "ДдКМ";
    public const double EjectEnd = 1e7;
    public const double PenaltyShotGoal = 0.33;

    public readonly record struct Call(string Kind, string Reason, string? Plus = null, bool Breakaway = false);
    private readonly record struct Option(string Kind, string? Plus, double Weight);
    private sealed record Infraction(string Reason, double Weight, Option[] Options, bool Breakaway = false);
    private static Option O(string kind, double weight, string? plus = null) => new(kind, plus, weight);
    private static Infraction I(string reason, double weight, Option[] options, bool breakaway = false) => new(reason, weight, options, breakaway);

    // The order matters: weighted selection subtracts from the random value in sequence.
    private static readonly Infraction[] Infractions = {
        I("подножка", 14, new[] { O("minor", 1) }, true),
        I("задержка клюшкой", 13, new[] { O("minor", 1) }, true),
        I("задержка соперника", 9, new[] { O("minor", 1) }, true),
        I("удар клюшкой", 8, new[] { O("minor", .93), O("major", .07, "game") }, true),
        I("игра высоко поднятой клюшкой", 8, new[] { O("minor", .8), O("double", .18), O("major", .02, "game") }),
        I("атака игрока, не владеющего шайбой", 7, new[] { O("minor", 1) }),
        I("грубость", 7, new[] { O("minor", .82), O("double", .08), O("minor", .1, "misconduct") }),
        I("толчок клюшкой", 4, new[] { O("minor", .92), O("major", .08, "game") }),
        I("выброс шайбы за пределы площадки", 3, new[] { O("minor", 1) }),
        I("задержка игры", 1.5, new[] { O("minor", 1) }),
        I("помеха вратарю", 2.5, new[] { O("minor", 1) }),
        I("неправильная атака", 2.5, new[] { O("minor", .85), O("major", .15, "game") }),
        I("атака с разбега", 1.2, new[] { O("minor", .8), O("major", .2, "game") }),
        I("толчок на борт", 2.5, new[] { O("minor", .75), O("major", .25, "game") }),
        I("атака сзади", 1.2, new[] { O("minor", .45, "misconduct"), O("major", .5, "game"), O("match", .05) }),
        I("атака в голову или шею", 1.5, new[] { O("minor", .4), O("major", .55, "game"), O("match", .05) }),
        I("удар локтем", 1.2, new[] { O("minor", .8), O("major", .2, "game") }),
        I("удар коленом", .6, new[] { O("minor", .8), O("major", .2, "game") }),
        I("симуляция", 1.2, new[] { O("minor", 1) }),
        I("неспортивное поведение", 1.6, new[] { O("minor", .45), O("misconduct", .45), O("game", .1) }),
        I("оскорбление судей", .4, new[] { O("misconduct", .7), O("game", .3) }),
        I("колющий удар", .2, new[] { O("double", .7, "misconduct"), O("major", .3, "game") }),
        I("удар концом клюшки", .15, new[] { O("double", .7, "misconduct"), O("major", .3, "game") }),
        I("удар головой", .08, new[] { O("double", .6, "misconduct"), O("match", .4) }),
        I("удар ногой", .05, new[] { O("major", .5, "game"), O("match", .5) }),
        I("бросок клюшки", .25, new[] { O("minor", 1) }),
        I("отсечение", .3, new[] { O("minor", .8), O("major", .2, "game") }),
        I("игра сломанной клюшкой", .5, new[] { O("minor", 1) }),
        I("нарушение численного состава", 2.6, new[] { O("bench", 1) }),
        I("задержка игры (скамейка)", .3, new[] { O("bench", 1) }),
        I("неспортивное поведение (скамейка)", .3, new[] { O("bench", 1) }),
    };

    public static string KindLabel(string kind) => kind switch {
        "minor" => "малый штраф", "bench" => "малый скамеечный штраф", "double" => "двойной малый штраф",
        "major" => "большой штраф", "misconduct" => "дисциплинарный штраф",
        "game" => "дисциплинарный штраф до конца матча", "match" => "матч-штраф",
        _ => throw new ArgumentException("Unknown penalty kind", nameof(kind))
    };
    public static int ShortMinutes(string kind) => kind switch {
        "minor" or "bench" => 2, "double" => 4, "major" or "match" => 5,
        "misconduct" or "game" => 0, _ => throw new ArgumentException("Unknown penalty kind", nameof(kind))
    };
    public static int Pim(Call c) => (c.Kind switch {
        "minor" or "bench" => 2, "double" => 4, "major" => 5, "misconduct" => 10,
        "game" => 20, "match" => 25, _ => throw new ArgumentException("Unknown penalty kind", nameof(c))
    }) + (c.Plus == "misconduct" ? 10 : c.Plus == "game" ? 20 : 0);
    public static bool Ejects(Call c) => c.Kind == "game" || c.Kind == "match" || c.Plus == "game";
    public static string Length(Call c) {
        string basis = c.Kind == "double" ? "2+2" : c.Kind == "misconduct" ? "10" : ShortMinutes(c.Kind).ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (c.Kind == "game") return GameMisconductShort;
        if (c.Kind == "match") return "матч-штраф";
        if (c.Plus == "game") return $"{basis} мин + {GameMisconductShort}";
        if (c.Plus == "misconduct") return $"{basis}+10 мин";
        return $"{basis} мин";
    }
    public static string Headline(Call c) {
        string head = c.Kind == "game" || c.Kind == "match" ? KindLabel(c.Kind) : $"{KindLabel(c.Kind)} ({Length(c)})";
        return char.ToUpperInvariant(head[0]) + head.Substring(1);
    }
    /// <summary>Consumes exactly two samples, in the same order as the original.</summary>
    public static Call Draw(Func<double> random) {
        double total = 0;
        foreach (var item in Infractions) total += item.Weight;
        double r = random() * total;
        var chosen = Infractions[0];
        foreach (var item in Infractions) { r -= item.Weight; if (r <= 0) { chosen = item; break; } }
        double q = random();
        var option = chosen.Options[0];
        foreach (var item in chosen.Options) { q -= item.Weight; if (q <= 0) { option = item; break; } }
        return new Call(option.Kind, chosen.Reason, option.Plus, chosen.Breakaway);
    }
}
