using System;
using System.Collections.Generic;
using System.Linq;

namespace HockeyManagerSimulator.UI;

// For the bundled roster only. Mirrors packTeam -> autoLineup -> shootoutCandidates:
// quick play clears injuries and farm assignments, then dresses four forward lines,
// three defence pairs and eligible U20 extras. Not used by the career engine.
internal static class QuickLineup
{
    private static bool Forward(LeagueCatalog.Player p) => p.Position is "Ц" or "ЛК" or "ПК";
    private static bool Defense(LeagueCatalog.Player p) => p.Position == "З";
    private static bool Domestic(LeagueCatalog.Player p) => new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "", "-", "—", "россия", "рф", "rus", "russia", "беларусь", "белоруссия", "blr", "belarus",
        "казахстан", "kaz", "kazakhstan", "армения", "arm", "armenia", "кыргызстан", "киргизия", "kgz", "kyrgyzstan"
    }.Contains(p.Country.Trim());
    internal static List<LeagueCatalog.Player> Candidates(LeagueCatalog.Team team)
    {
        var forwards = team.Players.Where(Forward).ToList();
        var defenders = team.Players.Where(Defense).OrderByDescending(p => p.Overall).ThenBy(p => p.Age).ToList();
        var used = new HashSet<string>(); var dressed = new List<LeagueCatalog.Player>();
        for (int line = 0; line < 4; line++) foreach (string position in new[] { "Ц", "ЛК", "ПК" })
        {
            LeagueCatalog.Player? best = null; int score = int.MinValue;
            foreach (var player in forwards)
            {
                if (used.Contains(player.Id)) continue;
                int candidate = player.Overall - (player.Position == position ? 0 : player.Position == "Ц" ? 5 : 3);
                if (candidate > score) { score = candidate; best = player; }
            }
            if (best != null) { used.Add(best.Id); dressed.Add(best); }
        }
        foreach (var p in defenders.Take(6)) { used.Add(p.Id); dressed.Add(p); }
        foreach (var list in new[] { forwards, defenders })
        {
            var extra = list.Where(p => !used.Contains(p.Id) && p.Age <= 20 && Domestic(p)).OrderByDescending(p => p.Overall).ThenBy(p => p.Age).FirstOrDefault();
            if (extra != null) { used.Add(extra.Id); dressed.Add(extra); }
        }
        return dressed.OrderByDescending(p => p.Shooting * .55 + p.PuckControl * .3 + p.Skating * .15).ToList();
    }
}
