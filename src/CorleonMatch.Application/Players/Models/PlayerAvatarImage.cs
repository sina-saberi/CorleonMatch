using System.Buffers.Binary;

namespace CorleonMatch.Application.Players.Models;

public sealed class PlayerAvatarImage
{
    public const int MaxBytes = 2 * 1024 * 1024;
    private PlayerAvatarImage(byte[] content, string contentType, string extension)
    { Content = content; ContentType = contentType; Extension = extension; }
    public byte[] Content { get; }
    public string ContentType { get; }
    public string Extension { get; }

    public static PlayerAvatarImage Parse(byte[] bytes)
    {
        if (bytes.Length is < 24 or > MaxBytes) throw new ArgumentException("Invalid profile picture.");
        var data = bytes.AsSpan();
        int width = 0, height = 0;
        string type, extension;
        if (data[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
            data[12..16].SequenceEqual("IHDR"u8) && BinaryPrimitives.ReadUInt32BigEndian(data[8..12]) == 13 &&
            bytes.Length >= 45 && data[^8..^4].SequenceEqual("IEND"u8))
        {
            width = unchecked((int)BinaryPrimitives.ReadUInt32BigEndian(data[16..20]));
            height = unchecked((int)BinaryPrimitives.ReadUInt32BigEndian(data[20..24]));
            type = "image/png"; extension = "png";
        }
        else if (data[0] == 255 && data[1] == 216 && data[^2] == 255 && data[^1] == 217)
        {
            var offset = 2;
            while (offset + 4 <= data.Length)
            {
                if (data[offset++] != 255) break;
                while (offset < data.Length && data[offset] == 255) offset++;
                if (offset >= data.Length) break;
                var marker = data[offset++];
                if (marker is 0xD9 or 0xDA) break;
                if (marker is 0x01 or >= 0xD0 and <= 0xD7) continue;
                if (offset + 2 > data.Length) break;
                var length = BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);
                if (length < 2 || offset + length > data.Length) break;
                if (marker is >= 0xC0 and <= 0xCF && marker is not (0xC4 or 0xC8 or 0xCC) && length >= 8)
                {
                    height = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 3)..]);
                    width = BinaryPrimitives.ReadUInt16BigEndian(data[(offset + 5)..]);
                    break;
                }
                offset += length;
            }
            type = "image/jpeg"; extension = "jpg";
        }
        else if (data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8) &&
            BinaryPrimitives.ReadUInt32LittleEndian(data[4..8]) == data.Length - 8)
        {
            if (data[12..16].SequenceEqual("VP8X"u8) && data.Length >= 30 &&
                BinaryPrimitives.ReadUInt32LittleEndian(data[16..20]) == 10 && (data[20] & 2) == 0)
            {
                width = 1 + data[24] + (data[25] << 8) + (data[26] << 16);
                height = 1 + data[27] + (data[28] << 8) + (data[29] << 16);
            }
            else if (data[12..16].SequenceEqual("VP8 "u8) && data.Length >= 30 && data[23..26].SequenceEqual(new byte[] { 157, 1, 42 }))
            {
                width = BinaryPrimitives.ReadUInt16LittleEndian(data[26..28]) & 0x3FFF;
                height = BinaryPrimitives.ReadUInt16LittleEndian(data[28..30]) & 0x3FFF;
            }
            else if (data[12..16].SequenceEqual("VP8L"u8) && data.Length >= 25 && data[20] == 0x2F)
            {
                var bits = BinaryPrimitives.ReadUInt32LittleEndian(data[21..25]);
                width = (int)(bits & 0x3FFF) + 1;
                height = (int)((bits >> 14) & 0x3FFF) + 1;
            }
            type = "image/webp"; extension = "webp";
        }
        else throw new ArgumentException("Use a PNG, JPEG or static WebP picture.");
        if (width is < 1 or > 4096 || height is < 1 or > 4096)
            throw new ArgumentException("Profile picture dimensions must be at most 4096 by 4096.");
        return new(bytes, type, extension);
    }
}
