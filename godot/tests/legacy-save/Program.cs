using System;
using System.IO;
using System.Text.Json;
using HockeyManagerSimulator.Game;

if(args.Length != 1) throw new ArgumentException("Expected reference JSON path");
using var fixture=JsonDocument.Parse(File.ReadAllText(args[0]));
int count=0;
foreach(var item in fixture.RootElement.GetProperty("cases").EnumerateArray()) {
    string text=item.GetProperty("text").GetString()!;
    bool ok=LegacySaveEnvelope.TryRead(text,out var result);
    Check(item.GetProperty("ok").GetBoolean(),ok,$"case {count} valid");
    if(ok) {
        if(result==null) throw new Exception("Missing result");
        Check(text,result.OriginalText,$"case {count} original retained");
        Check(item.GetProperty("wrapped").GetBoolean(),result.Wrapped,$"case {count} envelope");
        var version=item.GetProperty("version");
        Check(version.ValueKind==JsonValueKind.Null?(int?)null:version.GetInt32(),result.StateVersion,$"case {count} version");
        // Source document has already been disposed by TryRead; state must be an independent clone.
        Check(item.GetProperty("state").GetString(),result.State.GetRawText(),$"case {count} complete state");
        Check("🏒",result.State.GetProperty("extraModField").GetProperty("arbitrary")[1].GetString(),$"case {count} mod extension");
    } else if(result!=null) throw new Exception("Rejected input returned a result");
    count++;
}
Check(false,LegacySaveEnvelope.TryRead(null!,out _),"null input");
Console.WriteLine($"Legacy save inspection: {count} real-save and invalid-input cases passed; no file writes.");
static void Check<T>(T expected,T actual,string label) {if(!Equals(expected,actual))throw new Exception($"{label}: expected {expected}, got {actual}");}
