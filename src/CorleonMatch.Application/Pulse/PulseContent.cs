using System.Text;
using System.Text.Json;

namespace CorleonMatch.Application.Pulse;

public sealed record PulseContent(string Json, string Text)
{
    public static PulseContent Plain(string value)
    {
        var text = value.Length > 2000 ? value[..2000] : value;
        return Parse(JsonSerializer.Serialize(new { type = "doc", content = new[] { new { type = "paragraph", content = new[] { new { type = "text", text } } } } }));
    }

    public static PulseContent Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 32768) throw new ArgumentException("Invalid summary.");
        try
        {
            using var document = JsonDocument.Parse(value, new JsonDocumentOptions { MaxDepth = 32 });
            using var stream = new MemoryStream();
            using var writer = new Utf8JsonWriter(stream);
            var plain = new StringBuilder();
            var nodes = 0;
            WriteNode(document.RootElement, "root", writer, plain, ref nodes, 0);
            writer.Flush();
            var text = plain.ToString().Trim();
            if (text.Length > 2000) throw new ArgumentException("Summary exceeds 2000 characters.");
            return new(Encoding.UTF8.GetString(stream.ToArray()), text);
        }
        catch (JsonException error) { throw new ArgumentException("Invalid summary JSON.", error); }
    }

    private static void WriteNode(JsonElement node, string parent, Utf8JsonWriter writer, StringBuilder text, ref int count, int depth)
    {
        if (++count > 400 || depth > 12 || node.ValueKind != JsonValueKind.Object || !node.TryGetProperty("type", out var kind) || kind.ValueKind != JsonValueKind.String) throw new ArgumentException("Invalid rich text node.");
        var type = kind.GetString()!;
        var valid = parent switch
        {
            "root" => type == "doc",
            "doc" or "listItem" => type is "paragraph" or "bulletList" or "orderedList",
            "bulletList" or "orderedList" => type == "listItem",
            "paragraph" => type is "text" or "hardBreak",
            _ => false,
        };
        if (!valid) throw new ArgumentException("Unsupported rich text structure.");
        writer.WriteStartObject(); writer.WriteString("type", type);
        if (type == "text")
        {
            if (!node.TryGetProperty("text", out var content) || content.ValueKind != JsonValueKind.String) throw new ArgumentException("Invalid rich text.");
            var value = content.GetString()!; text.Append(value); writer.WriteString("text", value);
            if (node.TryGetProperty("marks", out var marks))
            {
                if (marks.ValueKind != JsonValueKind.Array || marks.GetArrayLength() > 5) throw new ArgumentException("Invalid formatting.");
                writer.WriteStartArray("marks");
                foreach (var mark in marks.EnumerateArray())
                {
                    if (mark.ValueKind != JsonValueKind.Object || !mark.TryGetProperty("type", out var markType) || markType.ValueKind != JsonValueKind.String || markType.GetString() is not ("bold" or "italic" or "underline" or "strike" or "link")) throw new ArgumentException("Unsupported formatting.");
                    writer.WriteStartObject(); writer.WriteString("type", markType.GetString());
                    if (markType.GetString() == "link")
                    {
                        if (!mark.TryGetProperty("attrs", out var attributes) || attributes.ValueKind != JsonValueKind.Object || !attributes.TryGetProperty("href", out var href) || href.ValueKind != JsonValueKind.String ||
                            !Uri.TryCreate(href.GetString(), UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https" or "mailto")) throw new ArgumentException("Unsupported link.");
                        writer.WriteStartObject("attrs"); writer.WriteString("href", uri.AbsoluteUri); writer.WriteEndObject();
                    }
                    writer.WriteEndObject();
                }
                writer.WriteEndArray();
            }
        }
        else if (type == "hardBreak") text.Append('\n');
        else
        {
            if (type == "orderedList" && node.TryGetProperty("attrs", out var attrs) && attrs.ValueKind == JsonValueKind.Object && attrs.TryGetProperty("start", out var start) && start.ValueKind == JsonValueKind.Number && start.TryGetInt32(out var number) && number > 0)
            { writer.WriteStartObject("attrs"); writer.WriteNumber("start", number); writer.WriteEndObject(); }
            writer.WriteStartArray("content");
            if (node.TryGetProperty("content", out var children))
            {
                if (children.ValueKind != JsonValueKind.Array) throw new ArgumentException("Invalid rich text content.");
                foreach (var child in children.EnumerateArray()) WriteNode(child, type, writer, text, ref count, depth + 1);
            }
            writer.WriteEndArray();
            if (type == "paragraph") text.Append('\n');
        }
        if (text.Length > 2001) throw new ArgumentException("Summary exceeds 2000 characters.");
        writer.WriteEndObject();
    }
}
