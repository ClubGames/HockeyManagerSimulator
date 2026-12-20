using System;
using System.IO;
using System.Linq;
using HockeyManagerSimulator.Game;

string path = Path.Combine(Path.GetTempPath(), "hms-copies-" + Guid.NewGuid().ToString("N"));
string source = File.ReadAllText("godot/assets/reference/career-views-smoke.json");
try {
    var repo = new PreviewCopyRepository(path);
    if (repo.List().Count != 0) throw new Exception("initial list");
    MustFail(() => repo.Add("{}", "invalid"));
    MustFail(() => repo.Add(source, " "));
    var one = repo.Add(source, "Оригинал 🏒"); var two = repo.Add(source, "Другая копия");
    if (one.Id == two.Id || repo.List().Count != 2 || repo.Read(one.Id) != source) throw new Exception("copy failed");
    var reopened = new PreviewCopyRepository(path);
    reopened.Rename(one.Id, "Новая подпись");
    if (reopened.List().Single(x => x.Id == one.Id).Name != "Новая подпись" || reopened.Read(one.Id) != source) throw new Exception("rename failed");
    MustFail(() => reopened.Rename(one.Id, new string('x',49)));
    MustFail(() => reopened.Delete("../escape"));
    if (reopened.Read(one.Id) != source) throw new Exception("failed operation modified data");
    string file = Path.Combine(path, two.Id + ".hmsc"); var bytes = File.ReadAllBytes(file); bytes[^1] ^= 1; File.WriteAllBytes(file, bytes);
    if (!reopened.List().Single(x=>x.Id == two.Id).Damaged) throw new Exception("corruption not detected");
    MustFail(() => reopened.Read(two.Id)); MustFail(() => reopened.Rename(two.Id,"bad"));
    reopened.Delete(two.Id); if (reopened.List().Count != 1) throw new Exception("delete failed");
    if (Directory.EnumerateFiles(path, "*.tmp").Any()) throw new Exception("temporary files left");
    Console.WriteLine("Preview copies: isolation, round trip, reopen, rename, delete, invalid input and corruption detection passed.");
} finally { if (Directory.Exists(path)) Directory.Delete(path,true); }
static void MustFail(Action action) { try { action(); } catch (Exception e) when (e is ArgumentException or IOException or FormatException) {return;} throw new Exception("Operation unexpectedly succeeded"); }
