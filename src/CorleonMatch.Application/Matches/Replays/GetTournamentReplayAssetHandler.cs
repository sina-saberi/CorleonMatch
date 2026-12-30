using System.Text.RegularExpressions;
using CorleonMatch.Application.Authentication.Interfaces;
using CorleonMatch.Application.Common.Persistence;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Application.Matches.Replays;

public static class GetTournamentReplayAssetHandler
{
    public static async Task<TournamentReplayAssetResult> Handle(GetTournamentReplayAssetQuery query,
        IAuthenticationService authentication, IRepository<Tournament> tournaments, IReplayAssetStorage storage,
        CancellationToken token)
    {
        var user = await authentication.CurrentUserAsync() ?? throw new UnauthorizedAccessException();
        var tournament = await tournaments.FindAsync([query.TournamentId], token) ?? throw new KeyNotFoundException();
        if (tournament.IsArchived || tournament.Kind != SessionKind.Tournament) throw new KeyNotFoundException();
        if (!user.CanViewTournament(tournament.HostUserId)) throw new UnauthorizedAccessException();
        if (!Regex.IsMatch(query.Name, @"\A[a-zA-Z0-9_-]+\z", RegexOptions.CultureInvariant) ||
            (query.Name is not ("t" or "ct" or "gear") && !tournament.Maps.Any(map => map.MapName == query.Name)))
            throw new KeyNotFoundException();
        return new(storage.Open(query.Name));
    }
}
