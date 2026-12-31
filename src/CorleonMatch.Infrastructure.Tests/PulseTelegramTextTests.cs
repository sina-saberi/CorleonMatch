using CorleonMatch.Application.Pulse;
using CorleonMatch.Infrastructure.Pulse;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class PulseTelegramTextTests
{
    [Fact]
    public void PreservesSupportedMarksWithUtf16OffsetsAndLiteralMarkupCharacters()
    {
        var content = PulseContent.Parse("""
            {"type":"doc","content":[{"type":"paragraph","content":[
              {"type":"text","text":"🎮 سلام & <test> ","marks":[{"type":"bold"},{"type":"italic"}]},
              {"type":"text","text":"under","marks":[{"type":"underline"}]},
              {"type":"hardBreak"},
              {"type":"text","text":"old","marks":[{"type":"strike"}]},
              {"type":"text","text":"link","marks":[{"type":"link","attrs":{"href":"https://example.com/?a=1&b=2"}}]}
            ]}]}
            """);
        var rendered = PulseTelegramText.Render("Title 🎯", content.Json);
        Assert.Equal("Title 🎯\n\n🎮 سلام & <test> under\noldlink", rendered.Text);
        Assert.Contains(rendered.Entities, e => e.Type == "bold" && e.Offset == 0 && e.Length == "Title 🎯".Length);
        var bodyOffset = "Title 🎯\n\n".Length;
        Assert.Contains(rendered.Entities, e => e.Type == "italic" && e.Offset == bodyOffset && e.Length == "🎮 سلام & <test> ".Length);
        Assert.Contains(rendered.Entities, e => e.Type == "underline" && rendered.Text.Substring(e.Offset, e.Length) == "under");
        Assert.Contains(rendered.Entities, e => e.Type == "strikethrough" && rendered.Text.Substring(e.Offset, e.Length) == "old");
        Assert.Contains(rendered.Entities, e => e.Type == "text_link" && rendered.Text.Substring(e.Offset, e.Length) == "link" && e.Url == "https://example.com/?a=1&b=2");
    }

    [Fact]
    public void PreservesParagraphsAndListLabelsIncludingStartingNumber()
    {
        var content = PulseContent.Parse("""
            {"type":"doc","content":[
              {"type":"paragraph","content":[{"type":"text","text":"Plan"}]},
              {"type":"bulletList","content":[{"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"Warm up"}]}]}]},
              {"type":"orderedList","attrs":{"start":3},"content":[
                {"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"Join"}]}]},
                {"type":"listItem","content":[{"type":"paragraph","content":[{"type":"text","text":"Play","marks":[{"type":"bold"}]}]}]}
              ]}
            ]}
            """);
        var rendered = PulseTelegramText.Render("Event", content.Json);
        Assert.Equal("Event\n\nPlan\n\n• Warm up\n\n3. Join\n4. Play", rendered.Text);
        Assert.Contains(rendered.Entities, e => e.Type == "bold" && rendered.Text.Substring(e.Offset, e.Length) == "Play");
    }

    [Fact]
    public void TruncationKeepsEntityRangesAndEmojiValid()
    {
        var rendered = PulseTelegramText.Render(new string('x', 3999) + "🎯", PulseContent.Plain("").Json);
        Assert.Equal(4000, rendered.Text.Length);
        Assert.EndsWith("x…", rendered.Text);
        Assert.DoesNotContain(rendered.Text, char.IsSurrogate);
        Assert.All(rendered.Entities, e => Assert.InRange(e.Offset + e.Length, 1, rendered.Text.Length - 1));
    }
}
