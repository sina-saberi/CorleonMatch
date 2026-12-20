using CorleonMatch.Application.Players.Models;

namespace CorleonMatch.Application.Players.Interfaces;

public interface IPlayerAvatarStorage
{
    Task StoreAsync(string key, PlayerAvatarImage image, CancellationToken token);
    Task<byte[]?> ReadAsync(string key, CancellationToken token);
}
