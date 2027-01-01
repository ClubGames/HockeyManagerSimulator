using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Jint;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// The original's mod importer (mods.ts loadMod, zip.ts modsInZip, modStore.ts naming) run through Jint over
/// godot/assets/runtime/mod-kernel.js. Engine-free: the file system side lives in ModLibrary.
/// </summary>
public sealed class ModKernel
{
    private readonly string _script; private readonly string _key; private readonly TimeSpan _ts = TimeSpan.FromSeconds(60);
    public ModKernel(string script)
    {
        if (string.IsNullOrWhiteSpace(script)) throw new ArgumentException("Не найден загрузчик модов.");
        _script = script; _key = EngineCache.Key(script, _ts, 4000, true);
    }
    private string Call(string expr, params (string Name, object? Value)[] args)
    {
        return EngineCache.Run(_key, _script, _ts, 4000, true, engine =>
        {
            foreach (var (name, value) in args) engine.SetValue(name, value);
            return engine.Evaluate(expr).AsString();
        });
    }
    public JsonObject Manifest(string id, string? modJson) =>
        JsonNode.Parse(Call("HockeyMods.manifest(__id,__text)", ("__id", id), ("__text", modJson)))!.AsObject();
    public string Load(JsonObject entry, string roster, string? uniforms, string? schedule, uint seed) =>
        Call("HockeyMods.load(__entry,__roster,__uniforms,__schedule,__seed)", ("__entry", entry.ToJsonString()), ("__roster", roster), ("__uniforms", uniforms), ("__schedule", schedule), ("__seed", (double)seed));
    public JsonArray ZipPlan(IEnumerable<(string Name, bool Dir)> entries, string archiveName)
    {
        var list = new JsonArray(entries.Select(e => (JsonNode)new JsonObject { ["name"] = e.Name, ["dir"] = e.Dir }).ToArray());
        return JsonNode.Parse(Call("HockeyMods.zipPlan(__entries,__archive)", ("__entries", list.ToJsonString()), ("__archive", archiveName)))!.AsArray();
    }
    public string InstalledName(string id, string? modJson) => Call("HockeyMods.installedName(__id,__text)", ("__id", id), ("__text", modJson));
    public string SafeFolderName(string name) => Call("HockeyMods.safeFolderName(__name)", ("__name", name));
}

/// <summary>
/// Installed mods in a folder (user://mods in the game): one sub-folder per mod, as the Android app keeps them on disk.
/// Installing an archive writes each mod's files fresh (an older copy of the same id is removed first), like
/// storeModZip; loading reads mod.json, the roster, uniforms.json and the calendar and hands them to the importer.
/// Engine-free (System.IO over a real directory), so CI tests it without Godot.
/// </summary>
public sealed class ModLibrary
{
    public sealed record Installed(string Id, string Name, bool Replaced);
    public sealed record InstallResult(List<Installed> Installed, List<string> Errors);
    public sealed record ModInfo(string Id, string Name, string? Description, string? Author, string? Version, JsonObject Entry);
    public sealed record Loaded(ModInfo Mod, JsonObject Roster, List<string> Warnings);
    /// <summary>The original's limits are the browser's; these keep a broken archive from filling the device.</summary>
    public const long MaxArchiveBytes = 200L << 20, MaxFileBytes = 64L << 20;
    public const int MaxFiles = 5000;

    private readonly string root; private readonly ModKernel kernel;
    public string Root => root;
    public ModLibrary(string rootDirectory, ModKernel kernel) { root = Path.GetFullPath(rootDirectory); this.kernel = kernel; Directory.CreateDirectory(root); }

    public string Folder(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id is "." or ".." || id.IndexOfAny(new[] { '/', '\\' }) >= 0 || id != kernel.SafeFolderName(id)) throw new ArgumentException("Недопустимое имя мода: " + id);
        return Path.Combine(root, id);
    }
    /// <summary>A file inside a mod folder; relative paths only, no way out of the folder.</summary>
    public string? FilePath(string id, string rel)
    {
        string s = rel.Trim().Replace('\\', '/');
        while (s.StartsWith("./", StringComparison.Ordinal)) s = s[2..];
        if (s.Length == 0 || s.StartsWith('/') || System.Text.RegularExpressions.Regex.IsMatch(s, "^[a-z][a-z0-9+.-]*:", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) return null;
        var parts = s.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(p => p is ".." or ".")) return null;
        string folder = Folder(id), full = Path.GetFullPath(Path.Combine(folder, Path.Combine(parts)));
        return full.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? full : null;
    }
    private string? ReadText(string id, string rel)
    {
        var path = FilePath(id, rel);
        if (path != null && File.Exists(path)) return File.ReadAllText(path, Encoding.UTF8);
        // Case-insensitive fallback (mods are often made on Windows): «Roster.json», «Logos/…».
        var folder = Folder(id); if (!Directory.Exists(folder)) return null;
        var want = rel.Trim().Replace('\\', '/').TrimStart('.', '/');
        foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            if (string.Equals(Path.GetRelativePath(folder, f).Replace('\\', '/'), want, StringComparison.OrdinalIgnoreCase)) return File.ReadAllText(f, Encoding.UTF8);
        return null;
    }

    /// <summary>
    /// listMods for a stored mod: a readable mod.json goes through entryFrom (its name, or the id with «_» as spaces);
    /// without one (or a broken one) the stored name — the folder — stays.
    /// </summary>
    private static string ListedName(string id, string? meta, JsonObject entry)
    {
        if (meta == null) return id;
        try { using var _ = JsonDocument.Parse(meta.TrimStart('\ufeff')); return entry["name"]!.GetValue<string>(); }
        catch (JsonException) { return id; }
    }
    public List<ModInfo> List()
    {
        var o = new List<ModInfo>();
        if (!Directory.Exists(root)) return o;
        foreach (var dir in Directory.EnumerateDirectories(root).OrderBy(d => d, StringComparer.Ordinal))
        {
            string id = Path.GetFileName(dir);
            if (id.StartsWith('.') || id != kernel.SafeFolderName(id)) continue;
            string? meta = ReadText(id, "mod.json");
            var entry = kernel.Manifest(id, meta);
            // A folder is a mod when it has its roster (the shipped ones are listed by index.json; here the folder tells).
            if (ReadText(id, entry["roster"]!.GetValue<string>()) == null) continue;
            string name = ListedName(id, meta, entry);
            o.Add(new ModInfo(id, name, (string?)entry["description"], (string?)entry["author"], (string?)entry["version"], entry));
        }
        return o;
    }

    /// <summary>mods.ts loadMod for an installed mod: the normalized roster with mod = {id, name, base, roster}.</summary>
    public Loaded Load(string id, uint seed)
    {
        var meta = ReadText(id, "mod.json");
        var entry = kernel.Manifest(id, meta);
        string name = ListedName(id, meta, entry);
        entry["name"] = name;
        string rosterRel = entry["roster"]!.GetValue<string>();
        string roster = ReadText(id, rosterRel) ?? throw new FileNotFoundException($"{entry["base"]}/{rosterRel}: файл не найден");
        string? uniforms = ReadText(id, "uniforms.json");
        string? scheduleRel = (string?)entry["schedule"];
        string? schedule = scheduleRel == null ? null : ReadText(id, scheduleRel);
        var json = JsonNode.Parse(kernel.Load(entry, roster, uniforms, schedule, seed))!.AsObject();
        var warnings = (json["warnings"] as JsonArray)?.Select(w => (string?)w ?? "").ToList() ?? new List<string>();
        json.Remove("warnings");
        var info = new ModInfo(id, name, (string?)entry["description"], (string?)entry["author"], (string?)entry["version"], entry);
        return new Loaded(info, json, warnings);
    }

    public bool Remove(string id)
    {
        var folder = Folder(id); if (!Directory.Exists(folder)) return false;
        Directory.Delete(folder, true); return true;
    }

    /// <summary>
    /// storeModZip over the entries of an archive: (name, is directory, size, reader). Every mod folder found by
    /// modsInZip is written to a staging folder and then swapped in for any older copy of the same id.
    /// </summary>
    public InstallResult Install(IReadOnlyList<(string Name, bool Dir, long Size, Func<byte[]> Read)> entries, string archiveName)
    {
        var result = new InstallResult(new List<Installed>(), new List<string>());
        if (entries.Count > MaxFiles) throw new InvalidDataException($"В архиве слишком много файлов ({entries.Count}, допустимо {MaxFiles})");
        long total = entries.Where(e => !e.Dir).Sum(e => Math.Max(0, e.Size));
        if (total > MaxArchiveBytes) throw new InvalidDataException($"Архив слишком большой в распакованном виде ({total >> 20} МБ, допустимо {MaxArchiveBytes >> 20} МБ)");
        var plan = kernel.ZipPlan(entries.Select(e => (e.Name, e.Dir)), archiveName);
        var byName = new Dictionary<string, (string Name, bool Dir, long Size, Func<byte[]> Read)>(StringComparer.Ordinal);
        foreach (var e in entries) byName.TryAdd(e.Name, e);
        foreach (var pack in plan.OfType<JsonObject>())
        {
            string id = pack["id"]!.GetValue<string>(); string name = id;
            string stage = Path.Combine(root, ".install-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(stage);
                string? meta = null;
                foreach (var f in pack["files"]!.AsArray().OfType<JsonObject>())
                {
                    string rel = f["rel"]!.GetValue<string>(); var e = byName[f["name"]!.GetValue<string>()];
                    var parts = rel.Split('/');
                    if (parts.Any(p => p is "" or "." or ".." || p.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) { result.Errors.Add($"{id}: пропущен файл с недопустимым именем «{rel}»"); continue; }
                    var bytes = e.Read();
                    if (bytes.LongLength > MaxFileBytes) throw new InvalidDataException($"файл {rel} больше {MaxFileBytes >> 20} МБ");
                    string target = Path.GetFullPath(Path.Combine(stage, Path.Combine(parts)));
                    if (!target.StartsWith(stage + Path.DirectorySeparatorChar, StringComparison.Ordinal)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.WriteAllBytes(target, bytes);
                    if (string.Equals(rel, "mod.json", StringComparison.OrdinalIgnoreCase)) meta = Encoding.UTF8.GetString(bytes);
                }
                name = kernel.InstalledName(id, meta);
                string folder = Folder(id); bool replaced = Directory.Exists(folder);
                if (replaced) Directory.Delete(folder, true);
                Directory.Move(stage, folder);
                result.Installed.Add(new Installed(id, name, replaced));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                result.Errors.Add($"{name}: не удалось записать файлы мода ({ex.Message})");
            }
            finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
        }
        return result;
    }

    /// <summary>Installs a .zip file from disk (System.IO.Compression; the Godot UI uses the same path).</summary>
    public InstallResult InstallZip(string zipPath, string? archiveName = null)
    {
        var info = new FileInfo(zipPath);
        if (!info.Exists) throw new FileNotFoundException("Архив не найден", zipPath);
        if (info.Length > MaxArchiveBytes) throw new InvalidDataException("Архив слишком большой");
        using var zip = System.IO.Compression.ZipFile.OpenRead(zipPath);
        var entries = zip.Entries.Select(e =>
        {
            var entry = e; bool dir = entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\');
            return (entry.FullName.Replace('\\', '/'), dir, entry.Length, (Func<byte[]>)(() =>
            {
                using var s = entry.Open(); using var m = new MemoryStream();
                var buffer = new byte[81920]; int n; long read = 0;
                while ((n = s.Read(buffer, 0, buffer.Length)) > 0) { read += n; if (read > MaxFileBytes) throw new InvalidDataException("файл в архиве слишком большой"); m.Write(buffer, 0, n); }
                return m.ToArray();
            }));
        }).ToList();
        return Install(entries, archiveName ?? Path.GetFileName(zipPath));
    }
}
