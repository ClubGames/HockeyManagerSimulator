using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;

namespace HockeyManagerSimulator.UI;

// Read-only reference roster shipped with the original game. It is not a mod loader.
internal static class LeagueCatalog
{
    internal const string Base = "res://assets/reference/mods/HL_2627/";
    internal sealed record Player(string Name, string Position, int Overall, int Number);
    internal sealed record Team(string Id, string Name, string Short, string City, string Conference,
        string Division, string Logo, long Budget, string PrimaryColor, IReadOnlyList<Player> Players)
    {
        internal int Strength
        {
            get
            {
                var skaters = Players.Where(p => p.Position is not ("В" or "G")).OrderByDescending(p => p.Overall).Take(12);
                var goalie = Players.Where(p => p.Position is "В" or "G").OrderByDescending(p => p.Overall).Take(1);
                var players = skaters.Concat(goalie).ToArray();
                return players.Length == 0 ? 0 : (int)Math.Floor(players.Average(p => p.Overall) + .5);
            }
        }
    }
    internal static List<Team> Load()
    {
        string text = FileAccess.GetFileAsString(Base + "roster.json");
        if (string.IsNullOrEmpty(text)) throw new InvalidOperationException("Не удалось загрузить встроенную лигу");
        using var doc = JsonDocument.Parse(text);
        var result = new List<Team>();
        foreach (var t in doc.RootElement.GetProperty("teams").EnumerateArray())
        {
            string S(string key) => t.GetProperty(key).GetString() ?? "";
            var players = new List<Player>();
            foreach (var p in t.GetProperty("players").EnumerateArray())
                players.Add(new Player(p.GetProperty("name").GetString() ?? "", p.GetProperty("position").GetString() ?? "", p.GetProperty("overall").GetInt32(), p.GetProperty("number").GetInt32()));
            result.Add(new Team(S("id"), S("name"), S("short"), S("city"), S("conference"), S("division"), S("logo"), t.GetProperty("budget").GetInt64(), S("primaryColor"), players));
        }
        return result;
    }
}
