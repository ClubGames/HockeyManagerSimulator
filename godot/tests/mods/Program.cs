using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HockeyManagerSimulator.Game;

// Zips every fixture folder (with junk and hostile entries added), installs it through ModLibrary, lists and loads it.
string work = args[0], fixtures = Path.Combine(work, "fixtures");
var kernel = new ModKernel(File.ReadAllText("godot/assets/runtime/mod-kernel.js"));
string libRoot = Path.Combine(work, "library"); if (Directory.Exists(libRoot)) Directory.Delete(libRoot, true);
var lib = new ModLibrary(libRoot, kernel);
int checks = 0; void Check(bool ok, string what) { if (!ok) throw new Exception(what); checks++; }
var cases = JsonNode.Parse(File.ReadAllText(Path.Combine(work, "cases.json")))!.AsArray();
foreach (var c in cases)
{
    string dir = c![0]!.GetValue<string>(), id = c[1]!.GetValue<string>();
    string zipPath = Path.Combine(work, dir == "no_meta_pack" ? "no_meta_pack.zip" : dir.Replace(' ', '-') + ".zip");
    using (var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
    {
        string folder = Path.Combine(fixtures, dir), prefix = dir == "no_meta_pack" ? "" : dir + "/";
        foreach (var f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            zip.CreateEntryFromFile(f, prefix + Path.GetRelativePath(folder, f).Replace('\\', '/'));
        foreach (var junk in new[] { "__MACOSX/" + prefix + "._roster.json", prefix + ".DS_Store", "../outside.txt" })
            using (var w = new StreamWriter(zip.CreateEntry(junk).Open())) w.Write("junk");
    }
    var r = lib.InstallZip(zipPath);
    Check(r.Errors.Count == 0 && r.Installed.Count == 1 && r.Installed[0].Id == id && !r.Installed[0].Replaced, $"{id}: install {JsonSerializer.Serialize(r)}");
    Check(!File.Exists(Path.Combine(libRoot, "outside.txt")) && !File.Exists(Path.Combine(work, "outside.txt")), "zip-slip entry escaped");
    Check(!Directory.Exists(Path.Combine(libRoot, "__MACOSX")) && !File.Exists(Path.Combine(libRoot, id, ".DS_Store")), "junk installed");
}
// Reinstalling replaces the old copy: a stale file of the old version disappears.
File.WriteAllText(Path.Combine(libRoot, "Mini", "stale.txt"), "old");
var again = lib.InstallZip(Path.Combine(work, "Mini.zip"));
Check(again.Installed.Single().Replaced && !File.Exists(Path.Combine(libRoot, "Mini", "stale.txt")), "reinstall must replace the folder");
Check(again.Installed.Single().Name == "Мини-лига (тест)", "installed name from mod.json without BOM");
// Paths cannot leave the mod folder.
Check(lib.FilePath("Mini", "../no_meta_pack/roster.json") == null && lib.FilePath("Mini", "/etc/passwd") == null && lib.FilePath("Mini", "http://x/y.json") == null && lib.FilePath("Mini", "./logos/a.png") != null, "file path guard");
try { lib.Folder("../x"); Check(false, "bad id accepted"); } catch (ArgumentException) { checks++; }
// An archive without a roster is refused with the original's message.
string empty = Path.Combine(work, "empty.zip");
using (var zip = ZipFile.Open(empty, ZipArchiveMode.Create)) using (var w = new StreamWriter(zip.CreateEntry("readme.txt").Open())) w.Write("no mod");
try { lib.InstallZip(empty); Check(false, "archive without roster accepted"); } catch (Exception e) when (e.Message.Contains("roster.json")) { checks++; }
var listed = lib.List();
var result = new JsonObject
{
    ["zipPlan"] = kernel.ZipPlan(JsonNode.Parse(File.ReadAllText(Path.Combine(work, "zip-entries.json")))!.AsArray().Select(e => (e!["name"]!.GetValue<string>(), e["dir"]!.GetValue<bool>())), "pack.zip"),
    ["listed"] = new JsonArray(listed.Select(m => (JsonNode)new JsonObject { ["id"] = m.Id, ["name"] = m.Name }).ToArray()),
    ["loaded"] = new JsonObject(),
};
foreach (var c in cases)
{
    string id = c![1]!.GetValue<string>(); uint seed = c[2]!.GetValue<uint>();
    var loaded = lib.Load(id, seed);
    result["loaded"]![id] = new JsonObject { ["roster"] = loaded.Roster, ["warnings"] = new JsonArray(loaded.Warnings.Select(w => (JsonNode)w).ToArray()) };
}
Check(lib.Remove("no_meta_pack") && lib.List().All(m => m.Id != "no_meta_pack"), "remove");
result["checks"] = checks;
File.WriteAllText(Path.Combine(work, "result.json"), result.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
Console.WriteLine($"ModLibrary: {cases.Count} archives, {checks} checks.");
