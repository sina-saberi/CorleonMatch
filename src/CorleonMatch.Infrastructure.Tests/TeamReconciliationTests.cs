using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Domain.Tournaments.Enums;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class TeamReconciliationTests
{
    private static readonly Guid Run = Guid.NewGuid();

    private static MatchPlayer[] Roster()
    {
        var alpha = Guid.NewGuid();
        var bravo = Guid.NewGuid();
        var map = Guid.NewGuid();
        var tournament = Guid.NewGuid();
        return Enumerable.Range(1, 10).Select(i => new MatchPlayer
        {
            MapMatchId = map, TournamentId = tournament,
            TournamentParticipantId = Guid.NewGuid(),
            TournamentTeamId = i <= 5 ? alpha : bravo,
            UserId = $"player-{i}", DisplayName = $"Player {i}", IsBot = i != 1
        }).ToArray();
    }

    private static string Admission(MatchPlayer player, int session, int side) =>
        $"CORLEON_ID run={Run} app={player.UserId} userid={session} bot={(player.IsBot ? 1 : 0)} team={side}";

    private static SourceServerEvidenceDecoder Initial(MatchPlayer[] roster)
    {
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read(string.Join('\n', roster.Select((p, i) => Admission(p, i + 1, i < 5 ? 3 : 2))), Run, 0, roster);
        return decoder;
    }

    private static void Halftime(SourceServerEvidenceDecoder decoder, MatchPlayer[] roster) =>
        decoder.Read($"CORLEON_ROUND run={Run} map=0 seq=1 alpha=1 bravo=0\nCORLEON_ROUND run={Run} map=0 seq=2 alpha=1 bravo=1", Run, 0, roster);

    private static bool Resolve(SourceServerEvidenceDecoder decoder, MatchPlayer[] roster,
        out Guid alpha, out Dictionary<Guid, TeamSide> teams)
    {
        decoder.TryGetRoster(roster, out var sessions);
        return SourceTeamReconciliation.TryResolve(roster, sessions, decoder.SideObservations, 2, 4, out alpha, out teams);
    }

    [Fact]
    public void FullFiveVersusFiveRosterResolvesWithoutAmbiguity()
    {
        var roster = Roster();
        var decoder = Initial(roster);
        Assert.True(Resolve(decoder, roster, out var alpha, out var teams));
        Assert.Equal(roster[0].TournamentTeamId, alpha);
        Assert.Equal(10, teams.Count);
        Assert.All(roster.Take(5), p => Assert.Equal(TeamSide.Alpha, teams[p.Id]));
        Assert.All(roster.Skip(5), p => Assert.Equal(TeamSide.Bravo, teams[p.Id]));
    }

    [Fact]
    public void HalftimeReconnectAndRepeatedAdmissionPreserveOriginalTeam()
    {
        var roster = Roster();
        var decoder = Initial(roster);
        Halftime(decoder, roster);
        decoder.Read(string.Join('\n', Admission(roster[0], 11, 2), Admission(roster[5], 12, 3),
            Admission(roster[1], 2, 2), Admission(roster[6], 7, 3)), Run, 0, roster);
        Assert.True(Resolve(decoder, roster, out var alpha, out var teams));
        Assert.Equal(roster[0].TournamentTeamId, alpha);
        Assert.Equal(TeamSide.Alpha, teams[roster[0].Id]);
        Assert.Equal(TeamSide.Bravo, teams[roster[5].Id]);
        Assert.Equal(10, teams.Count);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 3)]
    public void ConflictingSideObservationFailsClosed(bool secondHalf, int side)
    {
        var roster = Roster();
        var decoder = Initial(roster);
        if (secondHalf) Halftime(decoder, roster);
        decoder.Read(Admission(roster[0], 11, side), Run, 0, roster);
        Assert.False(Resolve(decoder, roster, out var alpha, out var teams));
        Assert.Equal(Guid.Empty, alpha);
        Assert.Empty(teams);
    }

    [Fact]
    public void BothPermanentTeamsOnSameSideAreRejected()
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read(string.Join('\n', roster.Select((p, i) => Admission(p, i + 1, 3))), Run, 0, roster);
        Assert.False(Resolve(decoder, roster, out _, out var teams));
        Assert.Empty(teams);
    }

    [Fact]
    public void UnknownSubstituteCannotChangeFrozenTeam()
    {
        var roster = Roster();
        var decoder = Initial(roster);
        decoder.Read($"CORLEON_ID run={Run} app=substitute userid=11 bot=0 team=3", Run, 0, roster);
        Assert.False(Resolve(decoder, roster, out _, out var teams));
        Assert.Empty(teams);
    }

    [Fact]
    public void MissingAdmissionCannotAssignTeam()
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read(string.Join('\n', roster.Take(9).Select((p, i) => Admission(p, i + 1, i < 5 ? 3 : 2))), Run, 0, roster);
        Assert.False(Resolve(decoder, roster, out _, out var teams));
        Assert.Empty(teams);
    }
}
