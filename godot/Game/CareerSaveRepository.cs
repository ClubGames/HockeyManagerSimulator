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
/// Private Godot career slots. Separate from original saves and read-only preview copies.
/// Optimistic revision checking prevents stale in-process updates; the directory lock protects
/// cooperating repository instances and processes. A previous valid version is retained as backup.
/// </summary>
public sealed class CareerSaveRepository
{
    public const int MaxBytes=32*1024*1024,MaxSlots=64;
    private const string Format="hms-godot-career",Extension=".hmsg";
    private static readonly UTF8Encoding Utf8=new(false,true);
    private readonly string directory;
    public sealed record Slot(string Id,string Name,long Created,long Revision,bool Damaged,bool HasBackup);
    public sealed record Loaded(string Id,long Revision,JsonObject State);
    public CareerSaveRepository(string directory){this.directory=Path.GetFullPath(directory);}
    private string PathFor(string id)
    {
        if(!Guid.TryParseExact(id,"N",out var parsed)||parsed.ToString("N")!=id)throw new ArgumentException("Invalid career slot ID");return Path.Combine(directory,id+Extension);
    }
    private FileStream Lock()
    {
        Directory.CreateDirectory(directory);return new FileStream(Path.Combine(directory,".lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
    }
    private static string? S(JsonObject o,string key)=>o[key] is JsonValue v&&v.TryGetValue<string>(out var s)?s:null;
    private static long Long(JsonObject o,string key){if(o[key] is JsonValue v){if(v.TryGetValue<long>(out var n))return n;if(v.TryGetValue<int>(out var i))return i;}throw new FormatException("Invalid "+key);}
    private static void Validate(JsonObject state)
    {
        if(state["teams"] is not JsonObject teams||state["players"] is not JsonObject||state["schedule"] is not JsonArray||state["teamOrder"] is not JsonArray||state["league"] is not JsonObject)throw new FormatException("Некорректное состояние карьеры.");
        string id=S(state,"userTeamId")??"",saveId=S(state,"saveId")??"",name=S(state,"saveName")??"";
        if(id.Length==0||teams[id] is not JsonObject||saveId.Length==0||saveId.Length>160||name.Trim().Length==0||name.Length>160||name.Any(char.IsControl))throw new FormatException("Некорректные данные карьеры.");
        Long(state,"createdAt");
    }
    private static byte[] Encode(JsonObject state,long revision)
    {
        Validate(state);if(revision<1)throw new ArgumentOutOfRangeException(nameof(revision));string payload=state.ToJsonString();byte[] data=Utf8.GetBytes(payload);if(data.Length>MaxBytes)throw new IOException("Карьера превышает 32 МБ.");
        var envelope=new JsonObject{["format"]=Format,["version"]=1,["revision"]=revision,["sha256"]=Convert.ToHexString(SHA256.HashData(data)),["state"]=payload};return Utf8.GetBytes(envelope.ToJsonString());
    }
    private static Loaded ReadPath(string path,string id)
    {
        var info=new FileInfo(path);if(info.Length>MaxBytes*2L+4096||info.Length<10)throw new FormatException("Некорректный размер слота.");
        var root=JsonNode.Parse(File.ReadAllBytes(path)) as JsonObject??throw new FormatException("Некорректный слот.");
        if(S(root,"format")!=Format||Long(root,"version")!=1)throw new FormatException("Неизвестный формат слота.");long revision=Long(root,"revision");if(revision<1)throw new FormatException("Некорректная версия слота.");
        string payload=S(root,"state")??throw new FormatException("Нет состояния карьеры.");byte[] data=Utf8.GetBytes(payload);if(data.Length>MaxBytes)throw new FormatException("Карьера превышает 32 МБ.");
        string digest=S(root,"sha256")??"";if(!StringComparer.Ordinal.Equals(digest,Convert.ToHexString(SHA256.HashData(data))))throw new FormatException("Контрольная сумма карьеры не совпадает.");
        var state=JsonNode.Parse(payload) as JsonObject??throw new FormatException("Нет состояния карьеры.");Validate(state);return new Loaded(id,revision,state);
    }
    private void AtomicWrite(string path,byte[] data,bool replace)
    {
        string temp=Path.Combine(directory,"."+Guid.NewGuid().ToString("N")+".tmp");try
        {
            using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){file.Write(data);file.Flush(true);}File.Move(temp,path,replace);
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    private void AtomicCopy(string source,string destination)
    {
        string temp=Path.Combine(directory,"."+Guid.NewGuid().ToString("N")+".tmp");try
        {
            using(var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){input.CopyTo(output);output.Flush(true);}File.Move(temp,destination,true);
        }
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public Loaded Create(JsonObject state)
    {
        byte[] data=Encode(state,1);using var locked=Lock();if(Directory.EnumerateFiles(directory,"*"+Extension).Take(MaxSlots).Count()>=MaxSlots)throw new IOException("Достигнут предел в 64 карьеры.");
        string id=Guid.NewGuid().ToString("N"),path=PathFor(id);AtomicWrite(path,data,false);return ReadPath(path,id);
    }
    public Loaded Load(string id){using var locked=Lock();return ReadPath(PathFor(id),id);}
    public Loaded LoadBackup(string id){using var locked=Lock();return ReadPath(PathFor(id)+".bak",id);}
    public Loaded Save(string id,long expectedRevision,JsonObject state)
    {
        using var locked=Lock();string path=PathFor(id);var existing=ReadPath(path,id);if(existing.Revision!=expectedRevision)throw new InvalidOperationException("Карьера уже изменена в другом сеансе; откройте её заново.");
        if(S(existing.State,"saveId")!=S(state,"saveId"))throw new InvalidOperationException("Нельзя заменить слот другой карьерой.");
        long next=checked(expectedRevision+1);byte[] data=Encode(state,next);byte[] old=File.ReadAllBytes(path);AtomicWrite(path+".bak",old,true);AtomicWrite(path,data,true);return ReadPath(path,id);
    }
    /// <summary>Explicitly restores a valid backup only when the primary is damaged.</summary>
    public Loaded RestoreDamaged(string id)
    {
        using var locked=Lock();string path=PathFor(id);var backup=ReadPath(path+".bak",id);bool damaged=false;
        try{ReadPath(path,id);}catch(Exception e)when(e is IOException or FormatException or JsonException or DecoderFallbackException or ArgumentException){damaged=true;}
        if(!damaged)throw new InvalidOperationException("Основной слот исправен; восстановление не требуется.");
        if(File.Exists(path))AtomicCopy(path,path+".corrupt");
        long next=Math.Max(checked(backup.Revision+1),DateTime.UtcNow.Ticks);AtomicWrite(path,Encode(backup.State,next),true);return ReadPath(path,id);
    }
    /// <summary>Deletes a damaged slot only after explicit confirmation by the caller.</summary>
    public void DeleteDamaged(string id)
    {
        using var locked=Lock();string path=PathFor(id);if(!File.Exists(path))throw new FileNotFoundException("Слот не найден.",path);bool damaged=false;
        try{ReadPath(path,id);}catch(Exception e)when(e is IOException or FormatException or JsonException or DecoderFallbackException or ArgumentException){damaged=true;}
        if(!damaged)throw new InvalidOperationException("Слот исправен; обновите список.");File.Delete(path);File.Delete(path+".bak");File.Delete(path+".corrupt");
    }
    public void Delete(string id,long expectedRevision)
    {
        using var locked=Lock();string path=PathFor(id);var existing=ReadPath(path,id);if(existing.Revision!=expectedRevision)throw new InvalidOperationException("Карьера уже изменена в другом сеансе; откройте её заново.");File.Delete(path);File.Delete(path+".bak");File.Delete(path+".corrupt");
    }
    public IReadOnlyList<Slot> List()
    {
        if(!Directory.Exists(directory))return Array.Empty<Slot>();using var locked=Lock();var slots=new List<Slot>();foreach(string path in Directory.EnumerateFiles(directory,"*"+Extension))
        {
            string id=Path.GetFileNameWithoutExtension(path);if(!Guid.TryParseExact(id,"N",out var guid)||guid.ToString("N")!=id)continue;bool backup=File.Exists(path+".bak");
            try{var loaded=ReadPath(path,id);slots.Add(new Slot(id,S(loaded.State,"saveName")!,Long(loaded.State,"createdAt"),loaded.Revision,false,backup));}
            catch(Exception e)when(e is IOException or FormatException or JsonException or DecoderFallbackException or ArgumentException){slots.Add(new Slot(id,"Повреждённая карьера",0,0,true,backup));}
        }
        return slots.OrderByDescending(s=>s.Created).ThenBy(s=>s.Id,StringComparer.Ordinal).ToArray();
    }
}
