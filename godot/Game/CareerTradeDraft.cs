using System.Linq;
using System.Text.Json.Nodes;

namespace HockeyManagerSimulator.Game;

/// <summary>Detect an executed trade from committed ownership, not from localized message text.</summary>
public static class CareerTradeDraft
{
    public static bool WasExecuted(JsonObject state,JsonObject args)
    {
        string? user=state["userTeamId"]?.GetValue<string>(),partner=args["partner"]?.GetValue<string>();
        if(user==null||partner==null||args["give"] is not JsonArray give||args["get"] is not JsonArray get||give.Count+get.Count==0||state["players"] is not JsonObject players)return false;
        return give.All(id=>id!=null&&players[id.GetValue<string>()]?["teamId"]?.GetValue<string>()==partner)
            && get.All(id=>id!=null&&players[id.GetValue<string>()]?["teamId"]?.GetValue<string>()==user);
    }
}
