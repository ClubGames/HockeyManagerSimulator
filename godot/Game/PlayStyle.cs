using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>Player archetypes from src/game/playStyle.ts; names and selection order are preserved.</summary>
public static class PlayStyle
{
    public sealed record Player(string Position, IReadOnlyDictionary<string, double?>? Skills = null,
        double? Height = null, double? Weight = null, double? Overall = null);
    private static double Value(Player p, string name, double fallback = 62) =>
        p.Skills != null && p.Skills.TryGetValue(name, out var x) ? x ?? fallback : fallback;
    public static string Archetype(Player? p) {
        if (p == null || p.Position == "G") return "twoWay";
        double skate = Value(p, "skating"), shoot = Value(p, "shooting"), hands = Value(p, "puckControl", Value(p, "puckHandling"));
        double check = Value(p, "checking"), def = Value(p, "defense"), pass = Value(p, "passing");
        double size = Math.Max(0, Math.Min(4, ((p.Height ?? 185) - 185) * .2 + ((p.Weight ?? 88) - 88) * .12));
        if (p.Position == "D") {
            double lean = (skate + hands + shoot + pass) / 4 - (def + check + size) / 2 + 8;
            return lean > 3.5 ? "offD" : lean < -2.5 ? "stayHome" : "twoWay";
        }
        double mean = (skate + shoot + hands + check + def + pass) / 6;
        var best = (name: "sniper", score: shoot - mean - 3);
        var candidates = new[] { (name: "dangler", score: hands - mean - .5), (name: "speed", score: skate - mean - .5), (name: "power", score: check + size - mean + 3.5) };
        foreach (var candidate in candidates) if (candidate.score > best.score) best = candidate;
        return best.score > 2 ? best.name : "twoWay";
    }
    public static double Star(Player? p) => Math.Max(0, Math.Min(1, ((p?.Overall ?? 70) - 72) / 13));
    public static string Name(string archetype) => archetype switch {
        "sniper" => "Снайпер", "dangler" => "Технарь", "power" => "Силовой форвард", "speed" => "Скоростной",
        "twoWay" => "Универсал", "stayHome" => "Защитник-домосед", "offD" => "Атакующий защитник",
        _ => throw new ArgumentException("Unknown archetype", nameof(archetype))
    };
}
