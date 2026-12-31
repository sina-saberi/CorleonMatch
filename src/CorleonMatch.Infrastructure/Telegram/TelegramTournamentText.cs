using System.Globalization;
using System.Text.Json;
using CorleonMatch.Domain.Telegram.Entities;
using CorleonMatch.Domain.Tournaments.Entities;
using CorleonMatch.Domain.Tournaments.Enums;

namespace CorleonMatch.Infrastructure.Telegram;

internal sealed record TelegramTournamentText(string Text, string KeyboardJson)
{
    public static TelegramTournamentText Announcement(TelegramConfiguration config, Tournament tournament, TelegramWebsiteLinks links)
    {
        var accepting = config.NotifyParticipation && tournament.Status == TournamentStatus.Upcoming && !tournament.IsArchived;
        var text = $"⚔️ {Limit(tournament.Name, 256)}";
        if (config.AnnounceTournaments)
        {
            var scheduled = tournament.ScheduledDate.ToDateTime(tournament.ScheduledTime);
            var maps = string.Join('\n', tournament.Maps.OrderBy(m => m.Order).Select(m => $"• {m.MapName}"));
            text = $"🔥 مسابقه این هفتمون\n\n{text}\n\n" +
                $"📅 زمان: {Digits(scheduled.ToString("dddd، d MMMM yyyy 'ساعت' HH:mm", CultureInfo.GetCultureInfo("fa-IR")))} (UTC)\n\n" +
                $"🗺 نقشه‌ها:\n{maps}\n\n👥 ظرفیت: {Number(tournament.Capacity)} بازیکن\n" +
                $"🎯 فرمت: {Number(tournament.Configuration.Rounds)} راند در هر نقشه | تعویض سمت بعد از راند {Number(tournament.Configuration.SwitchAfter)}";
        }
        if (config.NotifyParticipation)
        {
            text += $"\n\n🎮 کی پایه‌ست؟\n✅ آماده: {Number(tournament.Participants.Count(p => p.Status == ParticipantStatus.Ready))} / {Number(tournament.Capacity)}\n❌ انصراف: {Number(tournament.Participants.Count(p => p.Status == ParticipantStatus.Withdrawn))}";
            text += accepting ? "\n\nبرای اعلام آمادگی می‌تونی بری صفحه مسابقه 👇\nیا تلگرامت رو وصل کنی و همین‌جا اعلام آمادگی کنی 👇"
                : "\n\nثبت آمادگی این مسابقه بسته شده؛ توی مسابقه بعدی می‌بینیمت 🙂";
        }
        var buttons = new List<object[]>();
        if (accepting) buttons.Add([new { text = "✅ آماده‌ام", callback_data = "tournament:ready" }, new { text = "❌ انصراف", callback_data = "tournament:withdraw" }]);
        AddLink(buttons, "🔗 صفحه مسابقه", links.Tournament(tournament.Id));
        if (accepting) AddLink(buttons, TelegramCopy.ConnectLabel, links.Connect);
        return Create(text, buttons);
    }

    public static TelegramTournamentText Results(string name, Guid id, IReadOnlyList<(Guid Id, string Name, int Alpha, int Bravo)> maps,
        IReadOnlySet<Guid> demoMaps, TelegramWebsiteLinks links)
    {
        var alpha = maps.Count(m => m.Alpha > m.Bravo); var bravo = maps.Count(m => m.Bravo > m.Alpha);
        var outcome = alpha == bravo ? "🤝 مسابقه مساوی شد!" : alpha > bravo ? "🏆 برنده مسابقه تیم آلفا!" : "🏆 برنده مسابقه تیم براوو!";
        var text = $"🏁 {name}\n\n{outcome}\nدم همتون گرم، بازی خوبی بود 🔥\n\n" +
            string.Join("\n\n", maps.Select(m => $"🗺 {m.Name}\nآلفا {Number(m.Alpha)} – {Number(m.Bravo)} براوو"));
        var buttons = new List<object[]>();
        foreach (var map in maps.Where(m => demoMaps.Contains(m.Id))) AddLink(buttons, $"🎬 دموی {map.Name}", links.Demo(id, map.Id));
        AddLink(buttons, "📊 جزئیات و آمار مسابقه", links.Statistics(id));
        return Create(text, buttons);
    }

    public static TelegramTournamentText Highlights(string name, Guid id, IReadOnlyList<(string Key, string Winners)> awards, TelegramWebsiteLinks links)
    {
        var text = $"🏆 {name} — بهترینامون!\n\n" + string.Join('\n', awards.Select(a => $"{AwardName(a.Key)}: {a.Winners}")) + "\n\nGG بچه‌ها، دمتون گرم ❤️";
        var buttons = new List<object[]>(); AddLink(buttons, "📊 آمار کامل مسابقه", links.Statistics(id));
        return Create(text, buttons);
    }

    private static void AddLink(List<object[]> buttons, string text, string? url) { if (url is not null) buttons.Add([new { text, url }]); }
    private static TelegramTournamentText Create(string text, List<object[]> buttons) => new(Limit(text, 4000), JsonSerializer.Serialize(new { inline_keyboard = buttons }));
    private static string Number(int value) => Digits(value.ToString(CultureInfo.InvariantCulture));
    private static string Digits(string value) => string.Concat(value.Select(c => c is >= '0' and <= '9' ? (char)('۰' + c - '0') : c));
    private static string Limit(string text, int length) => text.Length <= length ? text : text[..(length - 1)] + "…";
    private static string AwardName(string key) => key switch
    {
        "mvp" => "👑 MVP", "mostKills" => "🎯 بیشترین کیل", "accuracy" => "🔫 بهترین Accuracy", "streak" => "🔥 طولانی‌ترین کیل استریک",
        "utility" => "💣 بیشترین دمیج یوتیلیتی", "clutch" => "🧠 بهترین کلاچ", _ => key
    };
}
