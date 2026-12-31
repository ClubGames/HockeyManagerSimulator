using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Full playable importer for legacy (non-Godot) JSON exports produced by src/game/state.ts.
/// Mirrors migrateState defaults and creates an isolated Godot career slot (.hmsg) without
/// ever modifying or deleting the original file.
/// </summary>
public static class LegacySaveImporter
{
    public const int MaxBytes = CareerSaveRepository.MaxBytes;
    public const int TargetVersion = 2;
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private static readonly JsonSerializerOptions CamelJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public sealed record Prepared(JsonObject State, string OriginalSaveId, string StateHash, string SaveName, int? SourceVersion);
    public sealed record AutoImportReport(int Imported, int Skipped, IReadOnlyList<string> Names);

    private sealed class AutoImportIndex
    {
        public int Version { get; set; } = 1;
        public HashSet<string> FileHashes { get; set; } = new(StringComparer.Ordinal);
        public HashSet<string> StateHashes { get; set; } = new(StringComparer.Ordinal);
    }

    private static string? Str(JsonObject o, string key) =>
        o[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static double Num(JsonObject o, string key, double fallback = 0)
    {
        if (o[key] is not JsonValue v) return fallback;
        if (v.TryGetValue<double>(out var d) && double.IsFinite(d)) return d;
        if (v.TryGetValue<long>(out var l)) return l;
        if (v.TryGetValue<int>(out var i)) return i;
        return fallback;
    }

    private static int Int(JsonObject o, string key, int fallback = 0)
    {
        if (o[key] is not JsonValue v) return fallback;
        if (v.TryGetValue<int>(out var i)) return i;
        if (v.TryGetValue<long>(out var l) && l is >= int.MinValue and <= int.MaxValue) return (int)l;
        if (v.TryGetValue<double>(out var d) && double.IsFinite(d)) return (int)Math.Floor(d + 0.5);
        return fallback;
    }

    private static bool Bool(JsonObject o, string key) =>
        o[key] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    private static void DefaultArray(JsonObject o, string key)
    {
        if (o[key] is not JsonArray) o[key] = new JsonArray();
    }

    private static void DefaultObject(JsonObject o, string key)
    {
        if (o[key] is not JsonObject) o[key] = new JsonObject();
    }

    private static void DefaultNull(JsonObject o, string key)
    {
        if (!o.ContainsKey(key)) o[key] = null;
    }

    private static string CleanName(string? raw, string fallback)
    {
        string value = string.Concat((raw ?? "").Where(c => !char.IsControl(c))).Trim();
        if (value.Length == 0) value = string.Concat(fallback.Where(c => !char.IsControl(c))).Trim();
        if (value.Length == 0) value = "Импортированная карьера";
        return value.Length > 160 ? value[..160] : value;
    }

    private static string Sha256Hex(string text) =>
        Convert.ToHexString(SHA256.HashData(Utf8.GetBytes(text)));

    /// <summary>
    /// Validates and migrates a wrapped (khl-gm-save) or bare legacy career JSON into a normalized
    /// JsonObject ready for CareerSaveRepository.Create. Never mutates external files.
    /// </summary>
    public static bool TryPrepare(
        string text,
        long nowMs,
        out Prepared? prepared,
        out string error,
        CoachingManagement.Resources? coaches = null,
        string? preferredName = null)
    {
        prepared = null;
        error = "";
        if (string.IsNullOrEmpty(text))
        {
            error = "Файл сохранения пуст.";
            return false;
        }
        if (Utf8.GetByteCount(text) > MaxBytes)
        {
            error = "Файл слишком велик (максимум 32 МБ).";
            return false;
        }
        if (!LegacySaveEnvelope.TryRead(text, out var env) || env == null)
        {
            error = "Это не распознанное сохранение карьеры (ожидается экспорт khl-gm-save в формате JSON).";
            return false;
        }

        JsonObject state;
        string stateRaw = env.State.GetRawText();
        try
        {
            state = JsonNode.Parse(stateRaw) as JsonObject
                ?? throw new FormatException("Некорректный JSON карьеры.");
        }
        catch (Exception e) when (e is JsonException or FormatException)
        {
            error = "Не удалось разобрать JSON сохранения: " + e.Message;
            return false;
        }

        string userId = Str(state, "userTeamId") ?? "";
        if (state["teams"] is not JsonObject teams || teams[userId] is not JsonObject userTeam)
        {
            error = "В сохранении отсутствует клуб игрока.";
            return false;
        }
        if (state["players"] is not JsonObject players)
        {
            error = "В сохранении отсутствует список игроков.";
            return false;
        }
        if (state["schedule"] is not JsonArray schedule || state["teamOrder"] is not JsonArray)
        {
            error = "В сохранении отсутствует расписание или порядок команд.";
            return false;
        }
        if (state["league"] is not JsonObject league)
        {
            error = "В сохранении отсутствуют данные лиги.";
            return false;
        }

        string originalSaveId = Str(state, "saveId") ?? "";
        string stateHash = Sha256Hex(stateRaw);
        string fallbackName = Str(userTeam, "name") ?? userId;
        string saveName = CleanName(preferredName ?? Str(state, "saveName"), fallbackName);

        long createdAt = (long)Num(state, "createdAt", 0);
        if (createdAt <= 0) createdAt = nowMs;

        // Assign a fresh Godot slot saveId; keep legacy origin metadata for deduplication/audit.
        state["saveId"] = Guid.NewGuid().ToString("N");
        state["saveName"] = saveName;
        state["createdAt"] = createdAt;
        if (originalSaveId.Length > 0) state["legacySourceId"] = originalSaveId;
        state["legacySourceHash"] = stateHash;

        // Mirror src/game/state.ts migrateState defaults.
        DefaultArray(state, "news");
        DefaultArray(state, "offers");
        DefaultArray(state, "trophies");
        DefaultArray(state, "summaries");
        DefaultArray(state, "freeAgents");
        DefaultNull(state, "offseason");
        DefaultNull(state, "playoffs");
        DefaultArray(state, "announcedWindows");
        DefaultArray(state, "hallOfFame");
        DefaultArray(state, "waivers");
        DefaultArray(state, "rfaOffers");
        DefaultNull(state, "allStar");
        if (state["fans"] is not JsonValue) state["fans"] = 60;
        DefaultNull(state, "press");
        DefaultArray(state, "roomEvents");
        DefaultArray(state, "roomPromises");
        DefaultNull(state, "preseason");
        DefaultObject(state, "inboxDismissed");

        // Scouting & trade block defaults.
        if (state["scouting"] is not JsonObject scouting)
        {
            scouting = new JsonObject();
            state["scouting"] = scouting;
        }
        DefaultObject(scouting, "knowledge");
        DefaultArray(scouting, "assignments");

        if (state["tradeBlock"] is not JsonObject tradeBlock)
        {
            tradeBlock = new JsonObject();
            state["tradeBlock"] = tradeBlock;
        }
        if (tradeBlock["wants"] is not JsonObject wants)
        {
            wants = new JsonObject();
            tradeBlock["wants"] = wants;
        }
        DefaultArray(wants, "positions");
        if (wants["minOvr"] is not JsonValue) wants["minOvr"] = 0;
        if (wants["maxAge"] is not JsonValue) wants["maxAge"] = 40;
        if (wants["maxSalary"] is not JsonValue) wants["maxSalary"] = 0;

        // League defaults.
        if (league["foreignLimit"] is not JsonValue) league["foreignLimit"] = NationalityRules.DefaultForeignLimit;
        if (state["playoffs"] is JsonObject playoffs) DefaultArray(playoffs, "awards");

        string phase = Str(state, "phase") ?? "season";
        if (state["phase"] is not JsonValue) state["phase"] = phase;

        // Normalize players (fatigue, injury, LTIR cleanup in offseason).
        foreach (var (_, node) in players)
        {
            if (node is not JsonObject p) continue;
            if (p["fatigue"] is not JsonValue) p["fatigue"] = 0;
            if (p.TryGetPropertyValue("injury", out var rawInjury) && rawInjury != null)
            {
                using var injuryDoc = JsonDocument.Parse(rawInjury.ToJsonString());
                var norm = MedicalRules.NormalizeInjury(injuryDoc.RootElement);
                p["injury"] = norm == null ? null : JsonSerializer.SerializeToNode(norm, CamelJson);
            }
            else
            {
                p["injury"] = null;
            }
            if (p["injury"] == null && phase == "offseason") p["inLtir"] = false;
        }

        // Normalize teams (facilities, tactics, coaching staff, 2-point rule recompute).
        foreach (var (_, node) in teams)
        {
            if (node is not JsonObject t) continue;
            if (Str(t, "id") == "shanghai-dragons" && Str(t, "short") == "ШАН") t["short"] = "ШХД";
            if (t["deadCap"] is not JsonValue) t["deadCap"] = 0;
            if (t["capViolationDays"] is not JsonValue) t["capViolationDays"] = 0;
            if (t["capViolationGames"] is not JsonValue) t["capViolationGames"] = 0;
            if (t["capFinesTotal"] is not JsonValue) t["capFinesTotal"] = 0;
            t["tactics"] = TeamTactics.Get(t["tactics"] as JsonObject);
            DefaultObject(t, "chemGP");
            if (t["roadStreak"] is not JsonValue) t["roadStreak"] = 0;
            if (t["seasonGateRevenue"] is not JsonValue) t["seasonGateRevenue"] = 0;
            try
            {
                using var teamDoc = JsonDocument.Parse(t.ToJsonString());
                t["facilities"] = JsonSerializer.SerializeToNode(MedicalRules.EnsureFacilities(teamDoc.RootElement), CamelJson);
            }
            catch
            {
                if (t["facilities"] is not JsonObject)
                    t["facilities"] = JsonSerializer.SerializeToNode(MedicalRules.DefaultFacilities(Num(t, "budget", 0)), CamelJson);
            }
            if (coaches != null && t["players"] is JsonArray)
            {
                try { CoachingManagement.Ensure(t, coaches); }
                catch { /* keep legacy staff if minimal fixture lacks fields */ }
            }
            if (t["record"] is JsonObject r)
            {
                int capPenalty = Int(r, "capPenaltyPoints", 0);
                r["capPenaltyPoints"] = capPenalty;
                int wins = Int(r, "w") + Int(r, "otw") + Int(r, "sow");
                int otLosses = Int(r, "otl") + Int(r, "sol");
                r["points"] = wins * 2 + otLosses - capPenalty;
            }
        }

        // Normalize played schedule results.
        foreach (var dayNode in schedule)
        {
            if (dayNode is not JsonArray day) continue;
            foreach (var gameNode in day)
            {
                if (gameNode is not JsonObject g || g["result"] is not JsonObject res) continue;
                DefaultArray(res, "events");
                DefaultObject(res, "lines");
                DefaultArray(res, "homeDressed");
                DefaultArray(res, "awayDressed");
            }
        }

        // Board goal if absent and full roster data is present.
        if (state["board"] is not JsonObject && userTeam["players"] is JsonArray)
        {
            try { BoardGoals.SetGoal(state); }
            catch { /* minimal fixtures may omit ratings */ }
        }

        if (state["deadlinePassed"] is not JsonValue) state["deadlinePassed"] = false;
        state["version"] = TargetVersion;

        prepared = new Prepared(state, originalSaveId, stateHash, saveName, env.StateVersion);
        return true;
    }

    /// <summary>Imports a JSON save text directly into a new playable CareerSaveRepository slot.</summary>
    public static CareerSaveRepository.Loaded ImportText(
        CareerSaveRepository repository,
        string text,
        long nowMs,
        CoachingManagement.Resources? coaches = null,
        string? preferredName = null)
    {
        if (!TryPrepare(text, nowMs, out var prepared, out string error, coaches, preferredName) || prepared == null)
            throw new FormatException(error);
        return repository.Create(prepared.State);
    }

    /// <summary>
    /// Standard shared handoff directories where the legacy desktop/Android auto-export bridge
    /// writes JSON snapshots (or where a user can drop exported .json saves).
    /// </summary>
    public static IReadOnlyList<string> DefaultHandoffDirectories(string? systemDocuments = null, string? systemDownloads = null)
    {
        var dirs = new List<string>();
        void Add(string? p)
        {
            if (!string.IsNullOrWhiteSpace(p) && !dirs.Contains(p, StringComparer.OrdinalIgnoreCase))
                dirs.Add(p);
        }

        if (!string.IsNullOrWhiteSpace(systemDocuments))
            Add(Path.Combine(systemDocuments, "Hockey Simulator Manager", "saves"));
        if (!string.IsNullOrWhiteSpace(systemDownloads))
            Add(Path.Combine(systemDownloads, "HockeyManagerSaves"));

        string? userProfile = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrWhiteSpace(userProfile))
            Add(Path.Combine(userProfile, "Hockey Simulator Manager", "saves"));

        string? appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (!string.IsNullOrWhiteSpace(appData))
            Add(Path.Combine(appData, "KHL-GM", "legacy-exports"));

        // Common Android shared-storage locations (gracefully skipped when scoped storage denies access).
        Add("/storage/emulated/0/Documents/Hockey Simulator Manager/saves");
        Add("/storage/emulated/0/Download/HockeyManagerSaves");
        return dirs;
    }

    private static AutoImportIndex LoadIndex(string indexPath)
    {
        try
        {
            if (!File.Exists(indexPath)) return new AutoImportIndex();
            var parsed = JsonSerializer.Deserialize<AutoImportIndex>(File.ReadAllText(indexPath, Utf8));
            if (parsed == null) return new AutoImportIndex();
            parsed.FileHashes ??= new HashSet<string>(StringComparer.Ordinal);
            parsed.StateHashes ??= new HashSet<string>(StringComparer.Ordinal);
            return parsed;
        }
        catch
        {
            return new AutoImportIndex();
        }
    }

    private static void SaveIndex(string indexPath, AutoImportIndex index)
    {
        try
        {
            string? dir = Path.GetDirectoryName(indexPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = indexPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(index), Utf8);
            File.Move(tmp, indexPath, true);
        }
        catch
        {
            // Non-fatal: failing to write the dedup index should not break the career screen.
        }
    }

    /// <summary>
    /// Scans handoff directories for legacy JSON career exports and automatically imports any new
    /// saves as playable Godot slots (.hmsg). Already-imported files/states are skipped using the
    /// index file. Original files are never changed or deleted.
    /// </summary>
    public static AutoImportReport ScanAndImport(
        CareerSaveRepository repository,
        IEnumerable<string> directories,
        string indexPath,
        long nowMs,
        CoachingManagement.Resources? coaches = null)
    {
        var index = LoadIndex(indexPath);
        int imported = 0, skipped = 0;
        var names = new List<string>();
        bool indexChanged = false;

        foreach (string dir in directories)
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;
            IEnumerable<string> files;
            try
            {
                if (!Directory.Exists(dir)) continue;
                files = Directory.EnumerateFiles(dir, "*.json", SearchOption.TopDirectoryOnly).Take(128).ToArray();
            }
            catch
            {
                continue;
            }

            foreach (string filePath in files)
            {
                try
                {
                    var info = new FileInfo(filePath);
                    if (!info.Exists || info.Length < 20 || info.Length > MaxBytes) { skipped++; continue; }
                    string text = File.ReadAllText(filePath, Utf8);
                    string fileHash = Sha256Hex(text);
                    if (index.FileHashes.Contains(fileHash)) { skipped++; continue; }

                    if (!TryPrepare(text, nowMs, out var prepared, out _, coaches) || prepared == null)
                    {
                        skipped++;
                        continue;
                    }
                    if (index.StateHashes.Contains(prepared.StateHash))
                    {
                        index.FileHashes.Add(fileHash);
                        indexChanged = true;
                        skipped++;
                        continue;
                    }

                    repository.Create(prepared.State);
                    index.FileHashes.Add(fileHash);
                    index.StateHashes.Add(prepared.StateHash);
                    indexChanged = true;
                    imported++;
                    names.Add(prepared.SaveName);
                }
                catch
                {
                    skipped++;
                }
            }
        }

        if (indexChanged) SaveIndex(indexPath, index);
        return new AutoImportReport(imported, skipped, names);
    }
}
