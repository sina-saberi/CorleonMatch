using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CorleonMatch.Infrastructure.Pulse;

internal sealed record PulseTelegramEntity(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("offset")] int Offset,
    [property: JsonPropertyName("length")] int Length,
    [property: JsonPropertyName("url"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Url = null);

internal sealed record PulseTelegramText(string Text, IReadOnlyList<PulseTelegramEntity> Entities)
{
    public static PulseTelegramText Render(string title, string summaryJson)
    {
        var text = new StringBuilder(title);
        var entities = new List<PulseTelegramEntity>();
        if (title.Length > 0) entities.Add(new("bold", 0, title.Length));
        text.Append("\n\n");
        using var document = JsonDocument.Parse(summaryJson);
        Write(document.RootElement, text, entities, 0);
        var value = text.ToString().TrimEnd('\n');
        // Telegram offsets use UTF-16 code units, matching .NET string indices.
        var limit = Math.Min(value.Length, 4000);
        if (limit < value.Length && char.IsHighSurrogate(value[limit - 1])) limit--;
        var visible = value[..limit];
        if (limit < value.Length) visible += "…";
        var marks = entities.Where(e => e.Offset < limit && e.Length > 0)
            .Select(e => e with { Length = Math.Min(e.Length, limit - e.Offset) }).Distinct()
            .OrderBy(e => e.Offset).ThenByDescending(e => e.Length).ToArray();
        return new(visible, marks);
    }

    private static void Write(JsonElement node, StringBuilder text, List<PulseTelegramEntity> entities, int depth)
    {
        var type = node.GetProperty("type").GetString();
        if (type == "text")
        {
            var value = node.GetProperty("text").GetString() ?? "";
            var offset = text.Length; text.Append(value);
            if (node.TryGetProperty("marks", out var marks)) foreach (var mark in marks.EnumerateArray())
            {
                var name = mark.GetProperty("type").GetString();
                if (name is "bold" or "italic" or "underline" or "strike")
                    entities.Add(new(name == "strike" ? "strikethrough" : name, offset, value.Length));
                else if (name == "link" && mark.TryGetProperty("attrs", out var attrs) && attrs.TryGetProperty("href", out var href) &&
                    Uri.TryCreate(href.GetString(), UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http" or "mailto")
                    entities.Add(new("text_link", offset, value.Length, uri.AbsoluteUri));
            }
            return;
        }
        if (type == "hardBreak") { text.Append('\n'); return; }
        if (!node.TryGetProperty("content", out var children)) return;
        var index = 0L;
        var start = type == "orderedList" && node.TryGetProperty("attrs", out var listAttrs) && listAttrs.TryGetProperty("start", out var startValue)
            ? startValue.GetInt64() : 1;
        foreach (var child in children.EnumerateArray())
        {
            if (index > 0 && type != "paragraph") text.Append(type == "doc" ? "\n\n" : "\n");
            if (type is "bulletList" or "orderedList")
            {
                text.Append(' ', depth * 2);
                text.Append(type == "bulletList" ? "• " : (start + index).ToString(CultureInfo.InvariantCulture) + ". ");
            }
            Write(child, text, entities, type is "bulletList" or "orderedList" ? depth + 1 : depth);
            index++;
        }
    }
}
