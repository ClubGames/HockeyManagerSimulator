using System;
using System.Collections.Generic;

namespace HockeyManagerSimulator.Game;

/// <summary>League foreign-player rules from legionnaires.ts.</summary>
public static class NationalityRules
{
    public const int DefaultForeignLimit=5;
    private static readonly HashSet<string> Domestic = new(StringComparer.Ordinal) { "", "-", "—", "россия", "рф", "rus", "russia", "беларусь", "белоруссия", "blr", "belarus", "казахстан", "kaz", "kazakhstan", "армения", "arm", "armenia", "кыргызстан", "киргизия", "kgz", "kyrgyzstan" };
    private static readonly HashSet<string> ForeignIds=new(StringComparer.Ordinal) { "barys", "dinamo-mn", "dynamo-minsk", "dynamo-riga", "kunlun", "shanghai-dragons", "zubry" };
    private static readonly string[] ForeignCities={"минск","minsk","астана","astana","нур-султан","алматы","шанхай","shanghai","пекин","beijing","рига","riga","хельсинки","helsinki","братислава","прага","загреб","таллин","ташкент"};
    public static bool IsLegionnaire(string? country)=>!Domestic.Contains((country??"").Trim().ToLowerInvariant());
    public static int? TeamForeignLimit(string? id,string? city,string? name,int leagueLimit=DefaultForeignLimit)
    {
        if(ForeignIds.Contains((id??"").ToLowerInvariant()))return null;
        string c=(city??"").Trim().ToLowerInvariant(),n=(name??"").Trim().ToLowerInvariant();
        foreach(string token in ForeignCities)if(c.Contains(token,StringComparison.Ordinal)||n.Contains(token,StringComparison.Ordinal))return null;
        return leagueLimit;
    }
}
