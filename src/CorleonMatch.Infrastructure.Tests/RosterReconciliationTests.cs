using CorleonMatch.Domain.Matches.Entities;
using CorleonMatch.Infrastructure.Telemetry;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class RosterReconciliationTests
{
    private static readonly Guid Run = Guid.NewGuid();
    private static MatchPlayer[] Roster()
    {
        var mapId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        return new[] { "human", "bot" }.Select(userId => new MatchPlayer
        {
            MapMatchId = mapId,
            TournamentId = tournamentId,
            TournamentParticipantId = Guid.NewGuid(),
            TournamentTeamId = Guid.NewGuid(),
            UserId = userId,
            DisplayName = userId,
            IsBot = userId == "bot"
        }).ToArray();
    }

    private static string Admission(string app, int id, int bot, int team = 3) =>
        $"CORLEON_ID run={Run} app={app} userid={id} bot={bot} team={team}";

    [Fact]
    public void ResolvesBothPlayersAndReconnectSessions()
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read(string.Join('\n', Admission("human", 1, 0), Admission("bot", 2, 1, 2),
            Admission("human", 3, 0, 2), Admission("human", 1, 0)), Run, 0, roster);
        Assert.True(decoder.TryGetRoster(roster, out var map));
        Assert.Equal(3, map.Count);
        Assert.Same(roster[0], map[1]);
        Assert.Same(roster[0], map[3]);
        Assert.Same(roster[1], map[2]);
    }

    [Theory]
    [InlineData("bot", 1, 1)]
    [InlineData("unknown", 3, 0)]
    [InlineData("human", 3, 1)]
    [InlineData("human", 0, 0)]
    [InlineData("human", 3, 2)]
    public void InvalidAdmissionFailsClosed(string app, int id, int bot)
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read(string.Join('\n', Admission("human", 1, 0), Admission("bot", 2, 1, 2),
            Admission(app, id, bot)), Run, 0, roster);
        Assert.False(decoder.TryGetRoster(roster, out var map));
        Assert.Empty(map);
    }

    [Fact]
    public void SnapshotAloneCannotEstablishAdmission()
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.ReadRosterEvidence("""CM_PLAYER {"playerId":"human","userId":1,"team":3,"bot":false}""", roster);
        decoder.Read(Admission("bot", 2, 1, 2), Run, 0, roster);
        Assert.False(decoder.TryGetRoster(roster, out var map));
        Assert.Empty(map);
        decoder.Read(Admission("human", 1, 0), Run, 0, roster);
        Assert.True(decoder.TryGetRoster(roster, out map));
    }

    [Fact]
    public void MissingOrDuplicateFrozenIdentityFailsClosed()
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.Read(Admission("human", 1, 0), Run, 0, roster);
        Assert.False(decoder.TryGetRoster(roster, out var map));
        Assert.Empty(map);
        Assert.False(decoder.TryGetRoster([roster[0], roster[0]], out map));
        Assert.Empty(map);
    }

    [Fact]
    public void MalformedSnapshotFailsClosedWithoutThrowing()
    {
        var roster = Roster();
        var decoder = new SourceServerEvidenceDecoder();
        decoder.ReadRosterEvidence("CM_PLAYER {}", roster);
        Assert.Equal(1, decoder.InvalidIdentityLines);
        Assert.False(decoder.TryGetRoster(roster, out var map));
        Assert.Empty(map);
    }
}
