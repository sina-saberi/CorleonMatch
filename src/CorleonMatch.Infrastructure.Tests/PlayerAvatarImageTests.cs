using System.Buffers.Binary;
using CorleonMatch.Application.Players.Models;
using Xunit;

namespace CorleonMatch.Infrastructure.Tests;

public sealed class PlayerAvatarImageTests
{
    public static byte[] Png => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAusB9Wl6RzUAAAAASUVORK5CYII=");

    [Fact]
    public void RecognizesPngContentWithoutTrustingAFileNameOrMimeType()
    {
        var image = PlayerAvatarImage.Parse(Png);
        Assert.Equal("image/png", image.ContentType);
        Assert.Equal("png", image.Extension);
        Assert.Equal(Png, image.Content);
    }

    [Fact]
    public void RejectsEmptyOversizedTruncatedAndExecutableContent()
    {
        foreach (var bytes in new[] { Array.Empty<byte>(), new byte[PlayerAvatarImage.MaxBytes + 1], Png[..24],
            System.Text.Encoding.UTF8.GetBytes("<svg xmlns='http://www.w3.org/2000/svg' onload='alert(1)'/>"),
            System.Text.Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>") })
            Assert.Throws<ArgumentException>(() => PlayerAvatarImage.Parse(bytes));
    }

    [Theory]
    [InlineData(0U, 1U)]
    [InlineData(4097U, 1U)]
    [InlineData(1U, 4097U)]
    [InlineData(uint.MaxValue, 1U)]
    public void RejectsUnsafeDimensionsWithoutIntegerOverflow(uint width, uint height)
    {
        var image = Png;
        BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(16, 4), width);
        BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(20, 4), height);
        Assert.Throws<ArgumentException>(() => PlayerAvatarImage.Parse(image));
    }
}
