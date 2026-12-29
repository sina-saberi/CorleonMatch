using CorleonMatch.Application.Matches.Processing;
using CorleonMatch.Domain.Matches.Statistics;

namespace CorleonMatch.Application.Matches.Results;

public sealed record StatisticMetric(decimal? Value, string Status, string Explanation);
public sealed record StatisticsPlayer(string UserId, string Name, string Team, bool IsBot, Dictionary<string, StatisticMetric> Metrics);
public sealed record StatisticsTeam(string Team, Dictionary<string, StatisticMetric> Metrics);
public sealed record StatisticsAward(string Key, IReadOnlyList<StatisticsWinner> Winners, StatisticMetric Metric);
public sealed record StatisticsWinner(string UserId, string Name);
public sealed record StatisticsWeapon(string Weapon, StatisticMetric Kills, StatisticMetric Headshots, StatisticMetric HeadshotPercentage, StatisticMetric Share);
public sealed record StatisticsMap(Guid TournamentMapId, string Name, IReadOnlyList<StatisticsPlayer> Players);
public sealed record TournamentStatisticsReport(string FormulaVersion, IReadOnlyList<Guid> SourceRevisions,
    IReadOnlyList<StatisticsPlayer> Players, IReadOnlyList<StatisticsTeam> Teams, IReadOnlyList<StatisticsAward> Awards,
    IReadOnlyList<StatisticsWeapon> Weapons, StatisticMetric WeaponCoverage, IReadOnlyList<StatisticsMap> Maps, DuelReport? Duels = null);

public static class TournamentStatisticsCalculator
{
    public static string? Winner(IReadOnlyList<TournamentMapResult> maps)
    {
        if (maps.Count == 0 || maps.Any(m => !m.Completed || m.AlphaScore is null || m.BravoScore is null)) return null;
        var alpha = maps.Sum(m => m.AlphaScore!.Value);
        var bravo = maps.Sum(m => m.BravoScore!.Value);
        return alpha == bravo ? "Draw" : alpha > bravo ? "Alpha" : "Bravo";
    }

    private static StatisticMetric Known(decimal value) => new(value, "Complete", "Complete");
    private static StatisticMetric Missing(string status = "IncompleteEvidence", string? reason = null) => new(null, status, reason ?? status);
    private static int? Sum(IEnumerable<int?> values)
    {
        var all = values.ToArray();
        return all.Length == 0 || all.Any(v => v == null) ? null : all.Sum(v => v!.Value);
    }
    private static StatisticMetric Metric(int? value, string missing) => value is int n ? Known(n) : Missing(missing);
    private static StatisticMetric Ratio(int? a, int? b, string zero, string missing) => a is null || b is null ? Missing(missing) : b == 0 ? Missing(zero) : Known((decimal)a.Value / b.Value);

    public static TournamentStatisticsReport Build(IReadOnlyList<TournamentMapResult> source, bool deathmatch = false)
    {
        var maps = source.Where(m => m.Completed).ToArray();
        var identities = maps.SelectMany(m => m.Players).Where(p => p.Rounds != 0).GroupBy(p => p.UserId).Select(g => g.Last()).ToArray();
        var players = identities.Select(p => Player(p, maps)).ToArray();
        var tournamentComplete = source.Count > 0 && source.All(m => m.Completed);
        var pending = !tournamentComplete || maps.Length == 0 || maps.Any(m => m.AnalysisStatus is "Pending" or "Processing" or "AwaitingUpload" or "NotCaptured");
        var missing = pending ? "PendingAnalysis" : "IncompleteEvidence";
        var allRoster = tournamentComplete && maps.Length > 0 && maps.All(m => m.Players.Count > 0);
        var awards = new List<StatisticsAward>();
        foreach (var (key, field) in new[] { ("mvp", "rating"), ("mostKills", "kills"), ("accuracy", "accuracy"), ("streak", "longestStreak"), ("utility", "heDamage") })
        {
            var covered = allRoster && players.All(p => p.Metrics[field].Status == "Complete" || (field == "accuracy" && p.Metrics[field].Status == "NoShots"));
            var eligible = players.Where(p => p.Metrics[field].Status == "Complete").ToArray();
            if (!covered)
            {
                var status = field == "accuracy" && players.Length > 0 && players.All(p => p.Metrics[field].Status == "NotRecorded") ? "NotRecorded" : missing;
                awards.Add(new(key, [], Missing(status, "ComparisonIncomplete"))); continue;
            }
            var top = eligible.Select(p => p.Metrics[field].Value).Max();
            if (top is null || (top == 0 && field != "accuracy" && field != "rating"))
            { awards.Add(new(key, [], Missing(field == "accuracy" ? "NoShots" : "NoWinner"))); continue; }
            awards.Add(new(key, eligible.Where(p => p.Metrics[field].Value == top).Select(p => new StatisticsWinner(p.UserId, p.Name)).ToArray(), Known(top.Value)));
        }
        if (!allRoster || players.Any(p => p.Metrics["bestClutch"].Status != "Complete")) awards.Add(new("clutch", [], Missing(missing, "ComparisonIncomplete")));
        else
        {
            var ranked = players.OrderByDescending(p => p.Metrics["bestClutch"].Value).ThenByDescending(p => p.Metrics["clutchWins"].Value).ToArray();
            var best = ranked.FirstOrDefault();
            awards.Add(best is null || best.Metrics["bestClutch"].Value == 0 ? new("clutch", [], Missing("NoWinner")) :
                new("clutch", ranked.Where(p => p.Metrics["bestClutch"].Value == best.Metrics["bestClutch"].Value && p.Metrics["clutchWins"].Value == best.Metrics["clutchWins"].Value)
                    .Select(p => new StatisticsWinner(p.UserId, p.Name)).ToArray(), best.Metrics["bestClutch"]));
        }
        var sidesComplete = allRoster && maps.All(m => m.AlphaScore != null && m.BravoScore != null &&
            m.Rounds.Count(r => r.Eligible) == m.AlphaScore + m.BravoScore &&
            m.Rounds.Where(r => r.Eligible).All(r => r.Winner is "Alpha" or "Bravo" && r.CounterTerroristTeam is "Alpha" or "Bravo") &&
            m.Rounds.Count(r => r.Eligible && r.Winner == "Alpha") == m.AlphaScore && m.Rounds.Count(r => r.Eligible && r.Winner == "Bravo") == m.BravoScore);
        var teams = new[] { "Alpha", "Bravo" }.Select(team =>
        {
            var own = maps.SelectMany(m => m.Players.Where(p => p.Team == team && p.Rounds != 0).Select(p => Player(p, [m]))).ToArray();
            StatisticMetric Total(string key) => own.Length > 0 && own.All(p => p.Metrics[key].Status == "Complete") ? Known(own.Sum(p => p.Metrics[key].Value!.Value)) : Missing(missing);
            var rounds = maps.SelectMany(m => m.Rounds.Where(r => r.Eligible)).ToArray();
            var openers = maps.Select(m => m.Rounds.Where(r => r.Eligible).ToArray()).Select(r => r.Where((x,i) => i == 0 || x.CounterTerroristTeam != r[i-1].CounterTerroristTeam).ToArray()).ToArray();
            var advanced = maps.Length > 0 && maps.All(m => m.Statistics?.OrderedCombatComplete == true);
            return new StatisticsTeam(team, new()
            {
                ["rounds"] = Metric(Sum(maps.Select(m => team == "Alpha" ? m.AlphaScore : m.BravoScore)), missing),
                ["kills"] = Total("kills"), ["utilityDamage"] = Total("heDamage"),
                ["tSide"] = sidesComplete ? Known(rounds.Count(r => r.Winner == team && r.CounterTerroristTeam != team)) : Missing(missing),
                ["ctSide"] = sidesComplete ? Known(rounds.Count(r => r.Winner == team && r.CounterTerroristTeam == team)) : Missing(missing),
                ["pistolRounds"] = sidesComplete && openers.All(r => r.Length is >= 1 and <= 2) ? Known(openers.Sum(r => r.Count(x => x.Winner == team))) : Missing(missing),
                ["clutches"] = advanced ? Known(maps.Sum(m => m.Statistics!.Clutches.Where(c => c.Team == team && c.Outcome == "Won").Select(c => c.RoundSequence).Distinct().Count())) : Missing(missing),
                ["plants"] = maps.Length > 0 && maps.All(m => m.Statistics?.PlantsComplete == true) ? Known(maps.Sum(m => m.Statistics!.Plants.Where(p => p.Team == team).Select(p => p.RoundSequence).Distinct().Count())) : Missing(missing)
            });
        }).ToArray();
        var weaponsKnown = allRoster && maps.All(m => m.Players.All(p => p.CombatBreakdown != null));
        var weaponRows = maps.SelectMany(m => m.Players).SelectMany(p => p.CombatBreakdown?.Weapons ?? []).ToArray();
        var totalKills = weaponRows.Sum(w => w.Kills);
        var weapons = weaponsKnown ? weaponRows.GroupBy(w => w.Weapon).Select(g => (Weapon: g.Key, Kills: g.Sum(w => w.Kills), HS: g.Sum(w => w.Headshots)))
            .OrderByDescending(w => w.Kills).ThenBy(w => w.Weapon, StringComparer.Ordinal).Take(5)
            .Select(w => new StatisticsWeapon(w.Weapon, Known(w.Kills), Known(w.HS), Ratio(w.HS, w.Kills, "NoKills", missing), Ratio(w.Kills, totalKills, "NoKills", missing))).ToArray() : [];
        var report = new TournamentStatisticsReport(deathmatch ? DeathmatchAnalysisPolicy.Version : CorleonRating.Version, maps.Where(m => m.Analysis != null).Select(m => m.Analysis!.Id).ToArray(), players, teams, awards, weapons,
            weaponsKnown ? totalKills == 0 ? Missing("NoKills") : Known(totalKills) : Missing(missing),
            maps.Select(m => new StatisticsMap(m.TournamentMapId, m.Name, m.Players.Where(p => p.Rounds != 0).Select(p => Player(p, [m])).ToArray())).ToArray(), DuelStatisticsCalculator.Build(source, deathmatch));
        if (!deathmatch) return report;
        var fields = new HashSet<string> { "kills", "deaths", "kd", "headshots", "hs", "accuracy", "longestStreak" };
        return report with
        {
            Teams = [],
            Awards = report.Awards.Where(a => a.Key is "mostKills" or "accuracy" or "streak").ToArray(),
            Players = report.Players.Select(p => p with { Team = "", Metrics = p.Metrics.Where(m => fields.Contains(m.Key)).ToDictionary() }).ToArray(),
            Maps = []
        };
    }

    private static StatisticsPlayer Player(TournamentPlayerResult identity, IReadOnlyList<TournamentMapResult> maps)
    {
        var unknownRoster = maps.Any(m => m.Players.Count == 0);
        // An absent roster row means nonparticipation, not a minimum-coverage rule.
        // A map with no frozen roster still blocks tournament-wide award comparison.
        maps = maps.Where(m => m.Players.Any(p => p.UserId == identity.UserId && p.Rounds != 0)).ToArray();
        var entries = maps.Select(m => m.Players.SingleOrDefault(p => p.UserId == identity.UserId)).ToArray();
        var pending = maps.Count == 0 || maps.Any(m => m.AnalysisStatus is "Pending" or "Processing" or "AwaitingUpload" or "NotCaptured");
        var missing = pending ? "PendingAnalysis" : "IncompleteEvidence";
        var advanced = maps.Select((m,i) => m.Statistics?.Players.SingleOrDefault(p => p.MatchPlayerId == entries[i]?.MatchPlayerId)).ToArray();
        var kills = Sum(entries.Select(p => p?.Kills)); var deaths = Sum(entries.Select(p => p?.Deaths));
        var rounds = Sum(entries.Select(p => p?.Rounds)); var assists = Sum(entries.Select(p => p?.Assists));
        var damage = Sum(entries.Select(p => p?.EffectiveEnemyDamage)); var hs = Sum(entries.Select(p => p?.Headshots));
        var survival = Sum(advanced.Select(p => p?.RoundsSurvived)); var he = Sum(advanced.Select(p => p?.EnemyHeDamage));
        var rating = advanced.All(p => p?.FormulaVersion == CorleonRating.Version) ? CorleonRating.Calculate(kills, rounds, assists, damage, survival) : null;
        var clutchKnown = maps.Count > 0 && maps.All(m => m.Statistics?.OrderedCombatComplete == true) && entries.All(p => p != null);
        var clutches = maps.Select((m,i) => m.Statistics?.Clutches.Where(c => c.MatchPlayerId == entries[i]?.MatchPlayerId && c.Outcome == "Won").ToArray() ?? []).SelectMany(c => c).ToArray();
        var shots = Sum(entries.Select(p => p?.Shots)); var hits = Sum(entries.Select(p => p?.Hits));
        var accuracyMissing = pending ? "PendingAnalysis" : maps.All(m => m.Statistics?.AccuracyStatus is null or "NotRecorded") ? "NotRecorded" : "IncompleteEvidence";
        var row = new StatisticsPlayer(identity.UserId, identity.Name, identity.Team, identity.IsBot, new()
        {
            ["headshots"] = Metric(hs, missing), ["kills"] = Metric(kills, missing), ["deaths"] = Metric(deaths, missing), ["assists"] = Metric(assists, missing),
            ["kd"] = Ratio(kills, deaths, "NoDeaths", missing), ["hs"] = Ratio(hs, kills, "NoKills", missing),
            ["adr"] = Ratio(damage, rounds, "PendingAnalysis", missing), ["roundsSurvived"] = Metric(survival, missing),
            ["rating"] = rating is decimal r ? Known(r) : Missing(missing),
            ["accuracy"] = maps.All(m => m.Statistics?.AccuracyStatus is "Complete" or "NoShots")
                ? Ratio(hits, shots, "NoShots", accuracyMissing) : Missing(accuracyMissing), ["heDamage"] = Metric(he, missing),
            ["longestStreak"] = advanced.All(p => p?.LongestStreak != null) ? Known(advanced.Max(p => p!.LongestStreak!.Value)) : Missing(missing),
            ["clutchWins"] = clutchKnown ? Known(clutches.Length) : Missing(missing),
            ["bestClutch"] = clutchKnown ? Known(clutches.Select(c => c.Opponents).DefaultIfEmpty(0).Max()) : Missing(missing)
        });
        return unknownRoster ? row with { Metrics = row.Metrics.ToDictionary(p => p.Key, _ => Missing("IncompleteEvidence", "RosterCoverageIncomplete")) } : row;
    }
}
