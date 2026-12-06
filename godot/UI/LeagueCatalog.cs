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
    internal sealed record Player(string Id, string Name, string Position, int Overall, int Number, int Age, string Country, bool InFarm, double Shooting, double PuckControl, double Skating);
    internal sealed record Coach(string Name, string Role, string Label);
    internal sealed record Uniform(string Id, string Name, string Jersey, string Trim, string Trim2, string NumberFill, string NumberStroke);
    internal sealed record Team(string Id, string Name, string Short, string City, string Conference,
        string Division, string Logo, long Budget, string PrimaryColor, IReadOnlyList<Player> Players, IReadOnlyList<Coach> Coaches)
    {
        internal int Strength
        {
            get
            {
                var skaters = Players.Where(p => !p.InFarm && p.Position is not ("В" or "G")).OrderByDescending(p => p.Overall).Take(12);
                var goalie = Players.Where(p => !p.InFarm && p.Position is ("В" or "G")).OrderByDescending(p => p.Overall).Take(1);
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
            {
                var position = p.GetProperty("position").GetString() ?? "";
                string ratingPosition = position switch { "В" => "G", "З" => "D", "Ц" => "C", "ЛК" => "LW", "ПК" => "RW", _ => position };
                var skills = new Dictionary<string, double?>();
                foreach (var skill in p.GetProperty("skills").EnumerateObject()) if (skill.Value.ValueKind == JsonValueKind.Number) skills[skill.Name] = skill.Value.GetDouble();
                int overall = (int)HockeyManagerSimulator.Game.Ratings.ComputeOverall(new HockeyManagerSimulator.Game.Ratings.Player(ratingPosition, skills));
                double Skill(string key) => skills.TryGetValue(key, out var value) && value.HasValue ? value.Value : 65;
                players.Add(new Player(p.GetProperty("id").GetString() ?? "", p.GetProperty("name").GetString() ?? "", position, overall, p.GetProperty("number").GetInt32(), p.GetProperty("age").GetInt32(), p.GetProperty("country").GetString() ?? "", p.TryGetProperty("inVhl", out var farm) && farm.ValueKind == JsonValueKind.True, Skill("shooting"), Skill("puckControl"), Skill("skating")));
            }
            var coaches = new List<Coach>();
            if (t.TryGetProperty("coaches", out var staff)) foreach (var c in staff.EnumerateArray())
                coaches.Add(new Coach(c.GetProperty("name").GetString() ?? "", c.GetProperty("role").GetString() ?? "", c.TryGetProperty("label", out var label) ? label.GetString() ?? "" : ""));
            result.Add(new Team(S("id"), S("name"), S("short"), S("city"), S("conference"), S("division"), S("logo"), t.GetProperty("budget").GetInt64(), S("primaryColor"), players, coaches));
        }
        return result;
    }
    // The built-in mod provides complete home, away and alternate kits for every team.
    internal static Dictionary<string, List<Uniform>> LoadUniforms()
    {
        string json = FileAccess.GetFileAsString(Base + "uniforms.json");
        if (string.IsNullOrEmpty(json)) throw new InvalidOperationException("Не удалось загрузить форму встроенной лиги");
        using var doc = JsonDocument.Parse(json);
        var result = new Dictionary<string, List<Uniform>>();
        foreach (var team in doc.RootElement.GetProperty("teams").EnumerateObject())
        {
            Uniform Parse(JsonElement kit, string id) => new(id, kit.GetProperty("name").GetString() ?? "",
                kit.GetProperty("jersey").GetString() ?? "#ffffff", kit.GetProperty("trim").GetString() ?? "#ffffff",
                kit.GetProperty("trim2").GetString() ?? "#ffffff", kit.GetProperty("numberFill").GetString() ?? "#ffffff",
                kit.GetProperty("numberStroke").GetString() ?? "#000000");
            var kits = new List<Uniform> { Parse(team.Value.GetProperty("home"), "home"), Parse(team.Value.GetProperty("away"), "away") };
            foreach (var kit in team.Value.GetProperty("alternates").EnumerateArray()) kits.Add(Parse(kit, kit.GetProperty("id").GetString() ?? ""));
            result.Add(team.Name, kits);
        }
        return result;
    }

}
