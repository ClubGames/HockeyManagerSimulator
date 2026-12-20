using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using HockeyManagerSimulator.Game;

namespace HockeyManagerSimulator.UI;

// The leagues a career or a quick game can use: the built-in «ХЛ» (byte copies of the original's files) and the
// user's mods installed into user://mods (imported by the original's loader through ModKernel/ModLibrary).
internal static class LeagueCatalog
{
    internal const string Base = "res://assets/reference/mods/HL_2627/";
    internal const string BuiltInId = "HL_2627";
    internal const string BuiltInName = "ХЛ — Хоккейная Лига 2026/27";
    internal sealed record Choice(string Id, string Name, string? Description, string? Author, string? Version, bool BuiltIn);
    private static ModKernel? _kernel; private static ModLibrary? _library;
    internal static ModKernel Kernel => _kernel ??= new ModKernel(FileAccess.GetFileAsString("res://assets/runtime/mod-kernel.js"));
    internal static ModLibrary Library => _library ??= new ModLibrary(ProjectSettings.GlobalizePath("user://mods"), Kernel);
    private const string SelectionFile = "user://league.cfg";
    private static string? _current;
    private static (string Id, ModLibrary.Loaded Loaded)? _loaded;
    /// <summary>The league in use: the remembered choice (mods.ts rememberMod), the built-in one by default or when the mod is gone.</summary>
    internal static string CurrentId
    {
        get
        {
            if (_current != null) return _current;
            var cfg = new ConfigFile(); string id = cfg.Load(SelectionFile) == Error.Ok ? cfg.GetValue("league", "id", BuiltInId).AsString() : BuiltInId;
            _current = id == BuiltInId || Choices().Any(c => c.Id == id && !c.BuiltIn) ? id : BuiltInId;
            return _current;
        }
    }
    internal static bool IsBuiltIn => CurrentId == BuiltInId && !UserModReplacesBuiltIn();
    private static List<ModLibrary.ModInfo>? _mods;
    /// <summary>The installed mods, read once until Invalidate (the folder only changes through the picker).</summary>
    private static List<ModLibrary.ModInfo> Mods()
    {
        if (_mods != null) return _mods;
        try { _mods = Library.List(); } catch (Exception e) { GD.PushWarning("Mods unavailable: " + e.Message); _mods = new(); }
        return _mods;
    }
    private static bool UserModReplacesBuiltIn() => Mods().Any(m => m.Id == BuiltInId);
    /// <summary>listMods: the built-in league, then installed mods (one with the built-in id replaces it).</summary>
    internal static List<Choice> Choices()
    {
        var o = new List<Choice>(); var mods = Mods();
        if (mods.All(m => m.Id != BuiltInId)) o.Add(new Choice(BuiltInId, BuiltInName, "Стандартная лига: 24 вымышленных клуба в двух конференциях.", "ClubGames", "1.0", true));
        o.AddRange(mods.Select(m => new Choice(m.Id, m.Name, m.Description, m.Author, m.Version, false)));
        return o;
    }
    internal static void Select(string id)
    {
        _current = id; _loaded = null;
        var cfg = new ConfigFile(); cfg.SetValue("league", "id", id); cfg.Save(SelectionFile);
    }
    /// <summary>Forget what was read (after installing or removing a mod).</summary>
    internal static void Invalidate() { _loaded = null; _current = null; _mods = null; _textures.Clear(); }
    /// <summary>The selected mod's import, once per session (its generated data stays the same between the club list and the new career).</summary>
    internal static ModLibrary.Loaded LoadedMod()
    {
        string id = CurrentId;
        if (_loaded is { } l && l.Id == id) return l.Loaded;
        var loaded = Library.Load(id, (uint)System.Random.Shared.Next(1, int.MaxValue));
        _loaded = (id, loaded); return loaded;
    }
    /// <summary>The normalized roster of the league (what CareerCreation and the quick games take); a fresh copy.</summary>
    internal static JsonObject NormalizedRoster() => IsBuiltIn
        ? JsonNode.Parse(FileAccess.GetFileAsString("res://assets/reference/builtin-career-roster.json"))!.AsObject()
        : (JsonObject)LoadedMod().Roster.DeepClone();
    internal static IReadOnlyList<string> Warnings => IsBuiltIn ? Array.Empty<string>() : LoadedMod().Warnings;
    internal static string LeagueName => IsBuiltIn ? BuiltInName : LoadedMod().Mod.Name;
    internal static string LeagueShort { get { if (IsBuiltIn) return "ХЛ"; var r = LoadedMod().Roster; return (string?)r["leagueName"] ?? LoadedMod().Mod.Name; } }
    /// <summary>A mod's asset url (rebaseRosterAssets: «./mods/&lt;id&gt;/…») as a Godot path; null — not a file of a mod.</summary>
    internal static string? AssetPath(string url)
    {
        if (string.IsNullOrEmpty(url)) return null;
        if (!url.StartsWith("./mods/", StringComparison.Ordinal)) return IsBuiltIn ? Base + url : null;
        var rest = url["./mods/".Length..]; int slash = rest.IndexOf('/'); if (slash <= 0) return null;
        string id = Uri.UnescapeDataString(rest[..slash]), rel = rest[(slash + 1)..];
        if (id == BuiltInId && !UserModReplacesBuiltIn()) return Base + rel;
        try { return Library.FilePath(id, rel) is string full ? full : null; } catch (ArgumentException) { return null; }
    }
    private static readonly Dictionary<string, Texture2D?> _textures = new();
    /// <summary>A club logo: crisp 2x lossless SVG rasterization with mipmaps (for built-in and mod SVGs) and mipmapped raster images.</summary>
    internal static Texture2D? LogoTexture(Team team)
    {
        var path = AssetPath(team.Logo); if (path == null) return null;
        if (_textures.TryGetValue(path, out var cached)) return cached;
        Texture2D? texture = null;
        var ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
        if (path.StartsWith("res://", StringComparison.Ordinal))
        {
            if (ext == ".svg" && Godot.FileAccess.FileExists(path))
            {
                var bytes = Godot.FileAccess.GetFileAsBytes(path);
                if (bytes.Length > 0)
                {
                    var img = new Image();
                    if (img.LoadSvgFromBuffer(bytes, 2.0f) == Error.Ok && !img.IsEmpty())
                    {
                        img.GenerateMipmaps();
                        texture = ImageTexture.CreateFromImage(img);
                    }
                }
            }
            if (texture == null)
            {
                var loaded = GD.Load<Texture2D>(path);
                if (loaded != null)
                {
                    var img = loaded.GetImage();
                    if (img != null && !img.IsEmpty() && !img.HasMipmaps())
                    {
                        if (img.IsCompressed()) img.Decompress();
                        img.GenerateMipmaps();
                        texture = ImageTexture.CreateFromImage(img);
                    }
                    else texture = loaded;
                }
            }
        }
        else if (System.IO.File.Exists(path))
        {
            var image = new Image();
            var bytes = System.IO.File.ReadAllBytes(path);
            var err = ext switch { ".png" => image.LoadPngFromBuffer(bytes), ".jpg" or ".jpeg" => image.LoadJpgFromBuffer(bytes), ".webp" => image.LoadWebpFromBuffer(bytes), ".svg" => image.LoadSvgFromBuffer(bytes, 2.0f), _ => Error.FileUnrecognized };
            if (err == Error.Ok && !image.IsEmpty())
            {
                if (!image.HasMipmaps()) image.GenerateMipmaps();
                texture = ImageTexture.CreateFromImage(image);
            }
        }
        _textures[path] = texture; return texture;
    }
    private static string Cyrillic(string position) => position switch { "G" => "В", "D" => "З", "C" => "Ц", "LW" => "ЛК", "RW" => "ПК", _ => position };
    /// <summary>Clubs of a normalized roster (a mod) in the shape of the built-in catalog.</summary>
    internal static List<Team> FromNormalized(JsonObject roster)
    {
        var players = roster["players"] as JsonObject ?? new JsonObject(); var result = new List<Team>();
        foreach (var t in (roster["teams"] as JsonArray ?? new JsonArray()).OfType<JsonObject>())
        {
            string S(JsonNode? n) => n is JsonValue v && v.TryGetValue<string>(out var x) ? x : "";
            var list = new List<Player>();
            foreach (var idNode in (t["players"] as JsonArray ?? new JsonArray()))
            {
                if (players[S(idNode)] is not JsonObject p) continue;
                string pos = S(p["position"]);
                var skills = new Dictionary<string, double?>();
                if (p["skills"] is JsonObject sk) foreach (var (k, v) in sk) if (v is JsonValue jv && jv.TryGetValue<double>(out var d)) skills[k] = d;
                int overall = (int)Ratings.ComputeOverall(new Ratings.Player(pos, skills));
                double Skill(string key) => skills.TryGetValue(key, out var value) && value.HasValue ? value.Value : 65;
                int I(JsonNode? n) => n is JsonValue v && v.TryGetValue<double>(out var x) ? (int)x : 0;
                list.Add(new Player(S(p["id"]), S(p["name"]), Cyrillic(pos), overall, I(p["number"]), I(p["age"]), S(p["country"]), p["inVhl"] is JsonValue f && f.TryGetValue<bool>(out var farm) && farm, Skill("shooting"), Skill("puckControl"), Skill("skating")));
            }
            var coaches = (t["coaches"] as JsonArray ?? new JsonArray()).OfType<JsonObject>().Select(c => new Coach(S(c["name"]), S(c["role"]), S(c["label"]))).ToList();
            long budget = t["budget"] is JsonValue b && b.TryGetValue<double>(out var bd) ? (long)bd : 0;
            result.Add(new Team(S(t["id"]), S(t["name"]), S(t["short"]), S(t["city"]), S(t["conference"]), S(t["division"]), S(t["logo"]), budget, S(t["primaryColor"]), list, coaches));
        }
        return result;
    }
    internal static Dictionary<string, List<Uniform>> UniformsFromNormalized(JsonObject roster)
    {
        var result = new Dictionary<string, List<Uniform>>();
        foreach (var t in (roster["teams"] as JsonArray ?? new JsonArray()).OfType<JsonObject>())
        {
            if (t["uniforms"] is not JsonObject u) continue;
            static string C(JsonObject k, string key, string fallback) => k[key] is JsonValue v && v.TryGetValue<string>(out var x) && x.Length > 0 ? x : fallback;
            Uniform Parse(JsonObject k, string id) => new(id, C(k, "name", id), C(k, "jersey", "#ffffff"), C(k, "trim", "#ffffff"), C(k, "trim2", "#ffffff"), C(k, "numberFill", "#ffffff"), C(k, "numberStroke", "#000000"));
            var kits = new List<Uniform>();
            if (u["home"] is JsonObject h) kits.Add(Parse(h, "home"));
            if (u["away"] is JsonObject a) kits.Add(Parse(a, "away"));
            foreach (var alt in (u["alternates"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()) kits.Add(Parse(alt, C(alt, "id", "alt")));
            if (kits.Count > 0) result[(string?)t["id"] ?? ""] = kits;
        }
        return result;
    }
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
        if (!IsBuiltIn) return FromNormalized(LoadedMod().Roster);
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
        if (!IsBuiltIn) return UniformsFromNormalized(LoadedMod().Roster);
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
