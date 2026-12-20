using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Connects season settlement to the ported offseason transition; not a day or match controller.</summary>
public static class CareerSeasonFlow
{
    /// <summary>
    /// Finalizes a completed playoff and starts offseason using the provided name resources and
    /// common random stream. Caller must persist notices in order, invalidate the actual trade
    /// cache, and guard against committing the same season twice. No next-season transition is included.
    /// </summary>
    public static bool Finish(JsonObject state,Func<double> random,DraftClassGenerator.NamePools names,
        Action clearTradeCache,List<PlayoffBracket.Notice> notices,string leagueName="КХЛ",Func<double,string>? idSuffix=null)
    {
        return SeasonSettlement.Finish(state,s=>{
            var extra=new List<OffseasonTransition.Notice>();
            var plan=OffseasonTransition.Start(s,random,names,clearTradeCache,extra,leagueName,idSuffix);
            foreach(var n in extra)notices.Add(new PlayoffBracket.Notice(n.Type,n.Text,n.Team));return plan;
        },notices);
    }
}
