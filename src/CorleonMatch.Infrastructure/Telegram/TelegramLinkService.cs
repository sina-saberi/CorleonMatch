using System.Security.Cryptography;
using System.Text;
using CorleonMatch.Application.Settings;
using CorleonMatch.Domain.Identity.Entities;
using CorleonMatch.Domain.Identity.Enums;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed class TelegramLinkService(ApplicationDbContext db, ITelegramBotClient bot, TelegramConnection connection) : ITelegramLinkService
{
    public async Task<TelegramLinkReceipt> BeginAsync(string userId, CancellationToken token)
    {
        var stored = await db.Set<TelegramConfiguration>().FindAsync([TelegramConfiguration.SingletonId], token);
        var config = connection.Resolve(stored ?? TelegramConfiguration.Create());
        if (config?.IsEnabled != true || await db.ConnectedAccounts.AnyAsync(a => a.UserId == userId && a.Provider == ConnectedAccountProvider.Telegram, token))
            throw new InvalidOperationException("Telegram linking is unavailable.");
        var result = await bot.CallAsync(config, "getMe", new { }, token);
        if (result is not { } identity || !identity.TryGetProperty("username", out var username) ||
            username.GetString() is not { } name || !name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            throw new InvalidOperationException("Telegram bot is unavailable.");
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var hash = Hash(code);
        var expires = DateTime.UtcNow.AddMinutes(10);
        var ticket = await db.Set<TelegramLinkTicket>().FindAsync([userId], token);
        if (ticket is null) db.Add(TelegramLinkTicket.Create(userId, hash, expires));
        else ticket.Renew(hash, expires);
        await db.SaveChangesAsync(token);
        return new($"https://t.me/{name}?start={code}");
    }

    public async Task UnlinkAsync(string userId, CancellationToken token)
    {
        var link = await db.ConnectedAccounts.SingleOrDefaultAsync(a => a.UserId == userId && a.Provider == ConnectedAccountProvider.Telegram, token);
        if (link is not null) db.Remove(link);
        var ticket = await db.Set<TelegramLinkTicket>().FindAsync([userId], token);
        if (ticket is not null) db.Remove(ticket);
        await db.SaveChangesAsync(token);
    }

    public async Task<bool> RedeemAsync(string code, string telegramId, string? name, CancellationToken token)
    {
        if (code.Length != 48 || !code.All(char.IsAsciiHexDigit)) return false;
        var hash = Hash(code);
        var ticket = await db.Set<TelegramLinkTicket>().SingleOrDefaultAsync(x => x.CodeHash == hash, token);
        if (ticket is null || ticket.IsExpired(DateTime.UtcNow)) return false;
        if (await db.ConnectedAccounts.AnyAsync(a => a.Provider == ConnectedAccountProvider.Telegram && (a.UserId == ticket.UserId || a.ExternalId == telegramId), token) ||
            !await db.Users.AnyAsync(u => u.Id == ticket.UserId && !u.IsDisabled, token)) return false;
        var now = DateTime.UtcNow;
        db.Add(ConnectedAccount.LinkVerified(ticket.UserId, ConnectedAccountProvider.Telegram, telegramId, name ?? telegramId,
            DateOnly.FromDateTime(now), TimeOnly.FromDateTime(now)));
        db.Remove(ticket);
        return true;
    }

    private static string Hash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
}
