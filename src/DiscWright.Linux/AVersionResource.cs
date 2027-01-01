using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace DiscWright.Linux;

/// <summary>
/// The version strings inside a Windows executable, read by walking the file.
/// </summary>
/// <remarks>
/// <para>
/// A GOG installer is an Inno Setup program, and the game's name is in its
/// version resource as ProductName. On Windows that is one call to
/// <c>FileVersionInfo</c>. On Linux the same call answers with an empty string
/// for every Windows executable there is, with no exception to say so:
/// measured on Ubuntu on 2026-11-15 against <c>where.exe</c>,
/// <c>charmap.exe</c> and a real GOG installer that Windows reads as "Alan
/// Wake". So the format is walked here by hand.
/// </para>
/// <para>
/// It reads the headers, the section table and the few places in the resources
/// that lead to the version, and nothing else. An installer with no .bin parts can be several
/// gigabytes, and none of that is loaded.
/// </para>
/// <para>
/// The Windows suite lays every answer beside Windows' own, on the programs
/// Windows itself is made of.
/// </para>
/// </remarks>
public static class AVersionResource
{
    /// <summary>The resource type Windows files a version under.</summary>
    private const uint VersionType = 16;

    /// <summary>Which of the optional header's directories is the resources.</summary>
    private const int ResourceDirectory = 2;

    /// <summary>
    /// A version is a few kilobytes at most. One claiming to be larger than
    /// this is a damaged file, and reading it would mean loading whatever the
    /// damaged number says.
    /// </summary>
    private const long LargestVersion = 1L << 20;

    /// <summary>A subdirectory rather than a leaf, in the resource tree.</summary>
    private const uint IsADirectory = 0x80000000;

    /// <summary>
    /// Every string in the version resource, or null when the file has none,
    /// is not a Windows executable, or cannot be read.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Null and never an exception. A download that stopped half way, a disc
    /// going bad and a file that is not a program at all are ordinary things
    /// to be pointed at, and "it has no name in it" is the whole answer to
    /// each of them.
    /// </para>
    /// <para>
    /// Values come back as stored, with the spaces Inno Setup pads them with,
    /// because that is what Windows hands over too. A program can hold one
    /// table of them for each language: see <see cref="TheTableWindowsReads"/>.
    /// </para>
    /// </remarks>
    public static IReadOnlyDictionary<string, string>? StringsIn(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);

            return StringsIn(file);
        }
        catch (Exception closed) when (closed is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The same, of a file that is open already.</summary>
    public static IReadOnlyDictionary<string, string>? StringsIn(Stream file)
    {
        try
        {
            return Read(file);
        }
        catch (Exception damaged) when (damaged is ArgumentException or OverflowException or EndOfStreamException)
        {
            // A number in the file that points outside the file. Every read
            // below goes through a span, so a damaged offset ends here rather
            // than as a wrong answer.
            return null;
        }
    }

    private static Dictionary<string, string>? Read(Stream file)
    {
        byte[] head = UpTo(file, 65536);

        if (head.Length < 2 || head[0] != 'M' || head[1] != 'Z')
        {
            return null;
        }

        long pe = U32(head, 0x3C);

        if (pe + 24 > head.Length || U32(head, pe) != 0x00004550)
        {
            return null;
        }

        int sections = U16(head, pe + 6);
        long optionalHeader = pe + 24;
        long sectionTable = optionalHeader + U16(head, pe + 20);

        // The two layouts differ only in where the directories start.
        long directories;

        switch (U16(head, optionalHeader))
        {
            case 0x10B:
                directories = optionalHeader + 96;
                break;
            case 0x20B:
                directories = optionalHeader + 112;
                break;
            default:
                return null;
        }

        if (U32(head, directories - 4) <= ResourceDirectory)
        {
            return null;
        }

        long resources = U32(head, directories + (8 * ResourceDirectory));

        if (resources == 0)
        {
            return null;
        }

        // Find the section holding the resources, and read just that one.
        for (int index = 0; index < sections; index++)
        {
            long section = sectionTable + (40 * index);
            long address = U32(head, section + 12);
            long sizeOnDisk = U32(head, section + 16);
            long whereOnDisk = U32(head, section + 20);
            long sizeInMemory = U32(head, section + 8);

            if (resources < address || resources >= address + Math.Max(sizeInMemory, sizeOnDisk))
            {
                continue;
            }

            return FromTheResources(new Section(file, whereOnDisk, sizeOnDisk), resources - address, address);
        }

        return null;
    }

    /// <summary>
    /// Type, then name, then language, then the data: three levels down.
    /// </summary>
    /// <remarks>
    /// Offsets inside the tree count from the start of the resource directory,
    /// with the top bit marking a subdirectory. The data itself is addressed
    /// as it would sit in memory, which is why the section's own address is
    /// needed to find it in the file.
    /// </remarks>
    private static Dictionary<string, string>? FromTheResources(Section section, long root, long sectionAddress)
    {
        if (Under(section, root, name => name == VersionType) is not uint names || (names & IsADirectory) == 0
            || Under(section, root + (names & ~IsADirectory), _ => true) is not uint languages || (languages & IsADirectory) == 0)
        {
            return null;
        }

        long spoken = root + (languages & ~IsADirectory);
        uint? leaf = null;

        foreach (uint each in TheLanguagesInOrder())
        {
            leaf ??= Under(section, spoken, name => name == each);
        }

        leaf ??= Under(section, spoken, _ => true);

        if (leaf is not uint at || (at & IsADirectory) != 0)
        {
            return null;
        }

        long start = section.U32(root + at) - sectionAddress;
        long size = section.U32(root + at + 4);

        return size > LargestVersion ? null : FromTheVersion(section.Bytes(start, size));
    }

    /// <summary>
    /// Which language is taken when a program has a version for each: the one
    /// that is for everybody, the one of whoever is asking, and English.
    /// </summary>
    private static IEnumerable<uint> TheLanguagesInOrder()
    {
        uint own = (uint)CultureInfo.CurrentUICulture.LCID;

        // The low ten bits are the language and the rest is the country:
        // German of Austria is content with German of Germany.
        return [0, own, (own & 0x3FF) | 0x400, 0x409];
    }

    /// <summary>Where the first entry of a resource directory that will do points.</summary>
    private static uint? Under(Section section, long directory, Func<uint, bool> willDo)
    {
        int entries = section.U16(directory + 12) + section.U16(directory + 14);

        for (int index = 0; index < entries; index++)
        {
            long entry = directory + 16 + (8 * index);

            // An entry with a name of its own has the top bit set, so it is
            // never taken for a numbered one.
            if (willDo(section.U32(entry)))
            {
                return section.U32(entry + 4);
            }
        }

        return null;
    }

    /// <summary>
    /// The part of the file that holds the resources, read where it is asked
    /// about and never whole: some installers keep all they install in it.
    /// </summary>
    private sealed class Section(Stream file, long from, long length)
    {
        public ushort U16(long at) => BinaryPrimitives.ReadUInt16LittleEndian(Bytes(at, 2));

        public uint U32(long at) => BinaryPrimitives.ReadUInt32LittleEndian(Bytes(at, 4));

        public byte[] Bytes(long at, long howMany)
        {
            if (at < 0 || at + howMany > length)
            {
                throw new ArgumentOutOfRangeException(nameof(at));
            }

            byte[] read = new byte[howMany];
            file.Seek(from + at, SeekOrigin.Begin);
            file.ReadExactly(read);

            return read;
        }
    }

    private static Dictionary<string, string>? FromTheVersion(byte[] version)
    {
        Block whole = BlockAt(version, 0);

        if (whole.Key != "VS_VERSION_INFO")
        {
            return null;
        }

        Dictionary<string, Dictionary<string, string>> tables = new(StringComparer.OrdinalIgnoreCase);
        string? said = null;

        foreach (Block info in whole.Children.Select(child => BlockAt(version, child)))
        {
            if (info.Key == "StringFileInfo")
            {
                foreach (Block table in info.Children.Select(each => BlockAt(version, each)))
                {
                    tables.TryAdd(table.Key, StringsOf(version, table));
                }
            }
            else if (info.Key == "VarFileInfo" && said is null && info.Children.Count > 0)
            {
                byte[] first = BlockAt(version, info.Children[0]).Value;
                said = first.Length < 4 ? null : $"{U16(first, 0):X4}{U16(first, 2):X4}";
            }
        }

        return TheTableWindowsReads(tables, said);
    }

    /// <summary>
    /// The one table whose names are given: the language the program puts
    /// first, or else English in one of three spellings.
    /// </summary>
    /// <remarks>
    /// The same order .NET asks Windows in, and its same rule for when a table
    /// will do, which is that it says a file version. Any other order gives a
    /// program in several languages one name on Windows and another here, and
    /// that name goes on the disc.
    /// </remarks>
    private static Dictionary<string, string> TheTableWindowsReads(
        Dictionary<string, Dictionary<string, string>> tables, string? said)
    {
        Dictionary<string, string> read = [];

        foreach (string language in new[] { said ?? "040904E4", "040904B0", "040904E4", "04090000" })
        {
            read = tables.GetValueOrDefault(language) ?? [];

            if (!string.IsNullOrEmpty(read.GetValueOrDefault("FileVersion")))
            {
                break;
            }
        }

        return read;
    }

    private static Dictionary<string, string> StringsOf(byte[] version, Block table)
    {
        Dictionary<string, string> strings = new(StringComparer.OrdinalIgnoreCase);

        foreach (Block one in table.Children.Select(each => BlockAt(version, each)))
        {
            string text = Encoding.Unicode.GetString(one.Value);
            int ends = text.IndexOf((char)0, StringComparison.Ordinal);

            strings.TryAdd(one.Key, ends < 0 ? text : text[..ends]);
        }

        return strings;
    }

    /// <summary>One block of a version resource: a key, a value, and blocks inside it.</summary>
    private sealed record Block(string Key, byte[] Value, IReadOnlyList<int> Children);

    /// <summary>
    /// Every block is laid out alike: its length, the length of its value,
    /// whether the value is text, its key ending in a zero, then the value and
    /// the blocks inside it, each starting on a multiple of four.
    /// </summary>
    private static Block BlockAt(byte[] data, int at)
    {
        int length = U16(data, at);
        int valueLength = U16(data, at + 2);
        bool isText = U16(data, at + 4) == 1;
        int end = Math.Min(at + length, data.Length);

        int keyAt = at + 6;
        int keyEnd = keyAt;

        while (keyEnd + 1 < end && (data[keyEnd] != 0 || data[keyEnd + 1] != 0))
        {
            keyEnd += 2;
        }

        string key = Encoding.Unicode.GetString(data, keyAt, keyEnd - keyAt);

        // A text value's length is counted in characters of two bytes, and a
        // binary one's in bytes. Reading the first as the second gives half a
        // name, which is how a reader of this format usually goes wrong.
        int valueAt = Rounded(keyEnd + 2);
        int valueBytes = isText ? valueLength * 2 : valueLength;
        int valueFrom = Math.Min(valueAt, end);
        int valueTo = Math.Max(valueFrom, Math.Min(valueAt + valueBytes, end));

        List<int> children = [];
        int child = Rounded(valueAt + valueBytes);

        while (child + 6 <= end)
        {
            int childLength = U16(data, child);

            if (childLength == 0)
            {
                break;
            }

            children.Add(child);
            child = Rounded(child + childLength);
        }

        return new Block(key, data[valueFrom..valueTo], children);
    }

    /// <summary>Up to the next multiple of four.</summary>
    private static int Rounded(int offset) => (offset + 3) & ~3;

    private static ushort U16(byte[] data, long at) =>
        BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(checked((int)at), 2));

    private static uint U32(byte[] data, long at) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(checked((int)at), 4));

    /// <summary>As many bytes as were asked for, or as many as there are.</summary>
    private static byte[] UpTo(Stream file, int bytes)
    {
        byte[] buffer = new byte[(int)Math.Min(bytes, Math.Max(0, file.Length - file.Position))];
        file.ReadExactly(buffer);

        return buffer;
    }
}
