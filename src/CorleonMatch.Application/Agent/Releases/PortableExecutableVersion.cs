using System.Buffers.Binary;
using System.Reflection.PortableExecutable;
using System.Text;

namespace CorleonMatch.Application.Agent.Releases;

internal static class PortableExecutableVersion
{
    // Native PE version resources can be read on both Linux and Windows without executing the file.
    public static Version Read(Stream content)
    {
        try
        {
            using var pe = new PEReader(content, PEStreamOptions.LeaveOpen);
            if (pe.PEHeaders.CoffHeader.Machine != Machine.Amd64 || pe.PEHeaders.IsDll || pe.PEHeaders.PEHeader is not { } header)
                throw new BadImageFormatException();
            var directory = header.ResourceTableDirectory;
            if (directory.Size is < 16 or > 16 * 1024 * 1024) throw new BadImageFormatException();
            var resources = pe.GetSectionData(directory.RelativeVirtualAddress).GetContent(0, directory.Size).AsSpan();
            // Version resources have numeric type RT_VERSION (16), then name and language directories.
            var type = FindEntry(resources, 0, 16, true);
            var name = FindEntry(resources, type, null, true);
            var data = FindEntry(resources, name, null, false);
            var rva = checked((int)ReadUInt(resources, data));
            var size = checked((int)ReadUInt(resources, data + 4));
            if (size is < 92 or > 65536) throw new BadImageFormatException();
            var value = pe.GetSectionData(rva).GetContent(0, size).AsSpan();
            // VS_VERSION_INFO has three WORDs, a NUL-terminated UTF-16 key, alignment padding and VS_FIXEDFILEINFO.
            if (Encoding.Unicode.GetString(value.Slice(6, 32)) != "VS_VERSION_INFO\0" || ReadUInt(value, 40) != 0xFEEF04BD)
                throw new BadImageFormatException();
            if (value.IndexOf(Encoding.Unicode.GetBytes("CorleonMatch.Agent\0")) < 0)
                throw new BadImageFormatException();
            var majorMinor = ReadUInt(value, 48);
            var buildRevision = ReadUInt(value, 52);
            return new Version((int)(majorMinor >> 16), (int)(majorMinor & 0xFFFF), (int)(buildRevision >> 16), (int)(buildRevision & 0xFFFF));
        }
        catch (Exception e) when (e is BadImageFormatException or ArgumentOutOfRangeException or OverflowException)
        { throw new ArgumentException("Invalid Windows x64 executable or missing version resource.", e); }
    }

    private static int FindEntry(ReadOnlySpan<byte> resources, int directory, uint? id, bool isDirectory)
    {
        var entries = BinaryPrimitives.ReadUInt16LittleEndian(resources.Slice(directory + 12, 2)) +
            BinaryPrimitives.ReadUInt16LittleEndian(resources.Slice(directory + 14, 2));
        for (var index = 0; index < entries; index++)
        {
            var offset = checked(directory + 16 + index * 8);
            if (id is not null && ReadUInt(resources, offset) != id) continue;
            var entry = ReadUInt(resources, offset + 4);
            if (((entry & 0x80000000) != 0) != isDirectory) throw new BadImageFormatException();
            return (int)(entry & 0x7FFFFFFF);
        }
        throw new BadImageFormatException();
    }

    private static uint ReadUInt(ReadOnlySpan<byte> content, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(content.Slice(offset, 4));
}
