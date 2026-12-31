using System.Text.RegularExpressions;
using CorleonMatch.Domain.Telegram.Entities;
using Microsoft.Extensions.Configuration;

namespace CorleonMatch.Infrastructure.Telegram;

// One protected in-memory token per process. Never fall back to database credentials.
internal sealed class TelegramConnection
{
    private readonly string? protectedToken;
    private readonly string? botIdentity;
    private readonly long? chatId;

    public TelegramConnection(IConfiguration configuration, ITelegramBotClient bot)
    {
        var token = configuration["Telegram:BotToken"]?.Trim();
        if (!string.IsNullOrEmpty(token))
        {
            if (!Regex.IsMatch(token, @"\A[0-9]{1,20}:[A-Za-z0-9_-]{20,128}\z"))
                throw new InvalidOperationException("Telegram:BotToken has an invalid format.");
            protectedToken = bot.ProtectToken(token);
            botIdentity = token.Split(':', 2)[0];
        }
        chatId = configuration.GetValue<long?>("Telegram:ChatId");
        if (chatId == 0) throw new InvalidOperationException("Telegram:ChatId must be a nonzero identifier.");
    }

    public TelegramConfiguration Resolve(TelegramConfiguration stored) => stored.WithConnection(protectedToken, botIdentity, chatId);
}
