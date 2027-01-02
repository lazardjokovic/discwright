using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace DiscWright.Core;

/// <summary>
/// A font file somebody chose for the disc's menu, made into the one form
/// the menu will load from a disc on any machine.
/// </summary>
/// <remarks>
/// <para>
/// The owner, 2026-11-20, after the list of six faces: "would it work on
/// every Windows machine if the user uploads their own font?" Measured the
/// same day in a real menu window, which is Internet Explorer's engine in
/// its version 9 manner: a TrueType file named in the page's style loaded
/// only when the font's own embedding flag says it may be installed. One
/// flagged restricted or editable was passed over without a word, and the
/// menu fell back to the next face. The very same restricted font, wrapped
/// as WOFF, loaded.
/// </para>
/// <para>
/// So whatever is chosen goes onto the disc as WOFF. That is a wrapping and
/// not a conversion: the font's own tables, each squeezed, behind a header
/// that says where they are. Nothing about the letters changes, and nothing
/// here reads them. A WOFF file is taken as it is.
/// </para>
/// <para>
/// Whether somebody may put a font on a disc is between them and whoever
/// made it. The window says so where the file is chosen.
/// </para>
/// </remarks>
public static class AFontForTheMenu
{
    /// <summary>What the font is called on the disc, beside the menu's page.</summary>
    public const string FileName = "menu-font.woff";

    /// <summary>What the page's style calls it, which is no font any machine has.</summary>
    public const string FamilyOnThePage = "DiscWright Menu Font";

    /// <summary>The kinds of file the picker offers.</summary>
    public const string ForThePicker = "A font|*.ttf;*.otf;*.woff|Anything|*.*";

    private const uint Woff = 0x774F4646;      // wOFF
    private const uint TrueType = 0x00010000;
    private const uint AppleTrueType = 0x74727565; // true
    private const uint OpenTypeCff = 0x4F54544F; // OTTO
    private const uint Collection = 0x74746366; // ttcf

    /// <summary>
    /// Why these bytes cannot be the menu's font, in words somebody can act
    /// on, or nothing when they can.
    /// </summary>
    public static string? WhyNot(ReadOnlySpan<byte> file)
    {
        if (file.Length < 12)
        {
            return "It is not a font file.";
        }

        uint kind = BinaryPrimitives.ReadUInt32BigEndian(file);

        if (kind == Collection)
        {
            return "It is a collection of several fonts in one file. Choose a file that holds one.";
        }

        if (kind == Woff)
        {
            return null;
        }

        if (kind is not (TrueType or AppleTrueType or OpenTypeCff))
        {
            return "It is not a TrueType, OpenType or WOFF font.";
        }

        return TablesOf(file) is null ? "The font file is damaged: its list of tables runs past its end." : null;
    }

    /// <summary>
    /// The font as WOFF, or nothing for a file <see cref="WhyNot"/> turns
    /// away. A file that is WOFF already comes back as it is.
    /// </summary>
    public static byte[]? AsWoff(ReadOnlySpan<byte> file)
    {
        if (WhyNot(file) is not null)
        {
            return null;
        }

        if (BinaryPrimitives.ReadUInt32BigEndian(file) == Woff)
        {
            return file.ToArray();
        }

        List<(uint Tag, uint Checksum, int Offset, int Length)> tables = TablesOf(file)!;

        // Each table squeezed, and kept squeezed only when that is smaller:
        // the format says a table whose two lengths agree was stored plain.
        List<byte[]> stored = [];

        foreach ((uint _, uint _, int offset, int length) in tables)
        {
            ReadOnlySpan<byte> plain = file.Slice(offset, length);
            byte[] squeezed = Squeezed(plain);

            stored.Add(squeezed.Length < length ? squeezed : plain.ToArray());
        }

        const int Header = 44;
        const int Entry = 20;

        int at = Header + (Entry * tables.Count);
        int[] offsets = new int[tables.Count];

        for (int each = 0; each < tables.Count; each++)
        {
            offsets[each] = at;
            at += Padded(stored[each].Length);
        }

        byte[] woff = new byte[at];
        Span<byte> into = woff;

        // What the font would come to unwrapped: its own header and list,
        // then every table on a boundary of four.
        int unwrapped = 12 + (16 * tables.Count) + tables.Sum(table => Padded(table.Length));

        BinaryPrimitives.WriteUInt32BigEndian(into, Woff);
        BinaryPrimitives.WriteUInt32BigEndian(into[4..], BinaryPrimitives.ReadUInt32BigEndian(file));
        BinaryPrimitives.WriteUInt32BigEndian(into[8..], (uint)woff.Length);
        BinaryPrimitives.WriteUInt16BigEndian(into[12..], (ushort)tables.Count);
        BinaryPrimitives.WriteUInt32BigEndian(into[16..], (uint)unwrapped);

        // The version, and no metadata and no private block: all noughts,
        // which the array already is.
        BinaryPrimitives.WriteUInt16BigEndian(into[20..], 1);

        for (int each = 0; each < tables.Count; each++)
        {
            Span<byte> entry = into[(Header + (Entry * each))..];

            BinaryPrimitives.WriteUInt32BigEndian(entry, tables[each].Tag);
            BinaryPrimitives.WriteUInt32BigEndian(entry[4..], (uint)offsets[each]);
            BinaryPrimitives.WriteUInt32BigEndian(entry[8..], (uint)stored[each].Length);
            BinaryPrimitives.WriteUInt32BigEndian(entry[12..], (uint)tables[each].Length);
            BinaryPrimitives.WriteUInt32BigEndian(entry[16..], tables[each].Checksum);

            stored[each].CopyTo(into[offsets[each]..]);
        }

        return woff;
    }

    /// <summary>
    /// The font's tables in the order of their names, which is the order
    /// the format asks for, or nothing when the list or a table runs past
    /// the end of the file.
    /// </summary>
    private static List<(uint Tag, uint Checksum, int Offset, int Length)>? TablesOf(ReadOnlySpan<byte> file)
    {
        int count = BinaryPrimitives.ReadUInt16BigEndian(file[4..]);

        if (count == 0 || 12 + (16 * count) > file.Length)
        {
            return null;
        }

        List<(uint Tag, uint Checksum, int Offset, int Length)> tables = [];

        for (int each = 0; each < count; each++)
        {
            ReadOnlySpan<byte> entry = file[(12 + (16 * each))..];
            uint offset = BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);
            uint length = BinaryPrimitives.ReadUInt32BigEndian(entry[12..]);

            if ((ulong)offset + length > (ulong)file.Length)
            {
                return null;
            }

            tables.Add((
                BinaryPrimitives.ReadUInt32BigEndian(entry),
                BinaryPrimitives.ReadUInt32BigEndian(entry[4..]),
                (int)offset,
                (int)length));
        }

        tables.Sort((one, other) => one.Tag.CompareTo(other.Tag));

        return tables;
    }

    private static byte[] Squeezed(ReadOnlySpan<byte> plain)
    {
        using MemoryStream into = new();

        using (ZLibStream squeezing = new(into, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            squeezing.Write(plain);
        }

        return into.ToArray();
    }

    private static int Padded(int length) => (length + 3) & ~3;

    private const uint TheHead = 0x68656164; // head
    private const uint TheMetrics = 0x4F532F32; // OS/2
    private const uint TheVariations = 0x66766172; // fvar
    private const uint TheNames = 0x6E616D65; // name

    /// <summary>What the window says of a font that holds every weight in one file.</summary>
    public const string TheMenuDrawsAVariableFontInOneWeight =
        "It is a variable font, one file holding every weight. The menu is drawn by a part of Windows older than those, which shows one weight of it and can draw some letters thin. See what it will look like before you build.";

    /// <summary>
    /// What to know about how the menu will draw this font, in words for the
    /// window, when there is something; nothing otherwise.
    /// </summary>
    /// <remarks>
    /// Bahnschrift, which comes with Windows, was chosen from the list of
    /// installed fonts for a disc on 16 December 2026, and the menu drew its
    /// capital T with a hairline for a stem. It is a variable font, and the
    /// menu is an HTA, drawn by the engine of Internet Explorer, which was
    /// finished before such fonts were. The window had nothing to say about
    /// it, and the list of installed fonts offers these as readily as any
    /// other. A font says it is one by carrying a table of its variations.
    /// This is a warning and not a refusal: some of them draw well enough,
    /// and whoever chose it can see for themselves.
    /// </remarks>
    public static string? HowTheMenuDrawsIt(ReadOnlySpan<byte> file)
    {
        if (WhyNot(file) is not null)
        {
            return null;
        }

        try
        {
            return TableOf(file, TheVariations) is not null ? TheMenuDrawsAVariableFontInOneWeight : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>What the window says of a font whose maker marks it as never to be embedded.</summary>
    public const string ItsMakerSaysNotToEmbedIt =
        "Its maker has marked it as not to be put into anything else, which is what a disc does with it. Check its licence before you use it.";

    /// <summary>
    /// What the font's maker says about putting it into something else, in
    /// words for the window, when that is no; nothing otherwise.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A font carries its maker's word on this in its OS/2 table: whether
    /// it may be installed with a document, only shown and printed, edited
    /// with it, or not put into anything at all. The last, "restricted", is
    /// the one that says no. The menu still wears such a font, wrapped as
    /// WOFF, measured 2026-11-20, so this is a warning and not a refusal:
    /// whether somebody may is between them and whoever made it, and they
    /// may have a licence that says yes. A font that says nothing, or a file
    /// that is not whole, gives nothing.
    /// </para>
    /// <para>
    /// Since 2.0.7 the menu can wear a font installed on this machine, and
    /// that list makes it as easy to choose a font somebody does not own as
    /// one they do. This is the one thing the file itself can say about it.
    /// </para>
    /// </remarks>
    public static string? WhatItsMakerSays(ReadOnlySpan<byte> file)
    {
        if (WhyNot(file) is not null)
        {
            return null;
        }

        try
        {
            byte[]? metrics = TableOf(file, TheMetrics);

            if (metrics is null || metrics.Length < 10)
            {
                return null;
            }

            // The low four bits are the one choice; 2 alone is restricted.
            int allows = BinaryPrimitives.ReadUInt16BigEndian(metrics.AsSpan(8)) & 0x000F;

            return allows == 0x0002 ? ItsMakerSaysNotToEmbedIt : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>
    /// How tall the font's capitals are, as a share of its size, or nothing
    /// when the file does not say.
    /// </summary>
    /// <remarks>
    /// So a step of the menu's text size is the same height of letter in a
    /// font of somebody's own as in Tahoma: see
    /// <see cref="MenuTextSizes.ForTheLetters"/>. The figure is the font's
    /// own, in its OS/2 table from the table's second version on, against
    /// the size of its square in its head table. A font older than that,
    /// one that says nought, one that says something no font is, or a file
    /// that is not whole, gives nothing, and the menu writes it at the step
    /// as it always did rather than at a size made up from a wrong number.
    /// </remarks>
    public static double? CapHeightOf(ReadOnlySpan<byte> file)
    {
        if (WhyNot(file) is not null)
        {
            return null;
        }

        try
        {
            byte[]? head = TableOf(file, TheHead);
            byte[]? metrics = TableOf(file, TheMetrics);

            if (head is null || head.Length < 20 || metrics is null || metrics.Length < 90
                || BinaryPrimitives.ReadUInt16BigEndian(metrics) < 2)
            {
                return null;
            }

            int square = BinaryPrimitives.ReadUInt16BigEndian(head.AsSpan(18));
            int capitals = BinaryPrimitives.ReadInt16BigEndian(metrics.AsSpan(88));

            if (square == 0 || capitals <= 0)
            {
                return null;
            }

            double share = (double)capitals / square;

            // Below a third or past the whole square is no font's capitals.
            return share is >= 0.3 and <= 1.0 ? share : null;
        }
        catch (InvalidDataException)
        {
            // A squeezed table that does not unsqueeze.
            return null;
        }
    }

    /// <summary>
    /// What the font is called, out of its own file, or nothing when it does
    /// not say.
    /// </summary>
    /// <remarks>
    /// Windows keeps a list of the fonts on it with their names. Linux has
    /// only the files, and "NotoSans-SemiCondensedLight.ttf" is no name to
    /// choose a font by. A font holds its name many times over, for several
    /// systems and in several languages. What is taken is the whole name,
    /// "Georgia Bold", in English where there is one, which is the one
    /// Windows lists. A font with no whole name has the two halves put
    /// together, and "Regular" left off as Windows leaves it off.
    ///
    /// Only the names are read off the disk. There are hundreds of fonts, and
    /// reading each whole took six seconds on the test machine.
    /// Whether the rest of it is whole is asked when it is chosen.
    /// </remarks>
    /// <param name="file">A TrueType or OpenType file, which can be read from any place in it.</param>
    public static string? NameOf(Stream file)
    {
        byte[] start = new byte[12];

        if (file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false) < start.Length
            || BinaryPrimitives.ReadUInt32BigEndian(start) is not (TrueType or AppleTrueType or OpenTypeCff))
        {
            return null;
        }

        byte[] tables = new byte[16 * BinaryPrimitives.ReadUInt16BigEndian(start.AsSpan(4))];

        if (file.ReadAtLeast(tables, tables.Length, throwOnEndOfStream: false) < tables.Length)
        {
            return null;
        }

        for (int at = 0; at < tables.Length; at += 16)
        {
            if (BinaryPrimitives.ReadUInt32BigEndian(tables.AsSpan(at)) != TheNames)
            {
                continue;
            }

            uint offset = BinaryPrimitives.ReadUInt32BigEndian(tables.AsSpan(at + 8));
            uint length = BinaryPrimitives.ReadUInt32BigEndian(tables.AsSpan(at + 12));

            if (length < 6 || (long)offset + length > file.Length)
            {
                return null;
            }

            byte[] names = new byte[length];
            file.Position = offset;
            file.ReadExactly(names);

            return TheWholeNameIn(names);
        }

        return null;
    }

    private static string? TheWholeNameIn(ReadOnlySpan<byte> names)
    {
        if (TheNameOfKind(4, names) is string whole)
        {
            return whole;
        }

        string? family = TheNameOfKind(1, names);
        string? cut = TheNameOfKind(2, names);

        return family is null || cut is null or "Regular" ? family : family + " " + cut;
    }

    private static string? TheNameOfKind(int kind, ReadOnlySpan<byte> names)
    {
        const int Header = 6;
        const int Entry = 12;

        int count = BinaryPrimitives.ReadUInt16BigEndian(names[2..]);
        int letters = BinaryPrimitives.ReadUInt16BigEndian(names[4..]);
        string? best = null;
        int howGood = 0;

        for (int at = 0; at < count && Header + (Entry * (at + 1)) <= names.Length; at++)
        {
            ReadOnlySpan<byte> entry = names[(Header + (Entry * at))..];

            if (BinaryPrimitives.ReadUInt16BigEndian(entry[6..]) != kind)
            {
                continue;
            }

            int good = HowGoodANameIs(
                BinaryPrimitives.ReadUInt16BigEndian(entry),
                BinaryPrimitives.ReadUInt16BigEndian(entry[2..]),
                BinaryPrimitives.ReadUInt16BigEndian(entry[4..]));
            int length = BinaryPrimitives.ReadUInt16BigEndian(entry[8..]);
            int from = letters + BinaryPrimitives.ReadUInt16BigEndian(entry[10..]);

            if (good <= howGood || from + length > names.Length)
            {
                continue;
            }

            // An old Mac's name is a byte a letter, all others are two.
            string name = (good == OfAnOldMac ? Encoding.Latin1 : Encoding.BigEndianUnicode)
                .GetString(names.Slice(from, length)).Trim('\0', ' ');

            if (name.Length > 0)
            {
                (best, howGood) = (name, good);
            }
        }

        return best;
    }

    private const int OfAnOldMac = 1;

    /// <summary>Which of a font's many names to take: the higher, the sooner. Nought is one that cannot be read.</summary>
    private static int HowGoodANameIs(int system, int letters, int language) => (system, letters, language) switch
    {
        (3, 0 or 1 or 10, 0x0409) => 5,
        (3, 0 or 1 or 10, _) when (language & 0x3FF) == 0x09 => 4,
        (3, 0 or 1 or 10, _) => 3,
        (0, _, _) => 2,
        (1, 0, 0) => OfAnOldMac,
        _ => 0,
    };

    /// <summary>One table, plain, from a TrueType, OpenType or WOFF file, or nothing.</summary>
    private static byte[]? TableOf(ReadOnlySpan<byte> file, uint tag)
    {
        if (BinaryPrimitives.ReadUInt32BigEndian(file) != Woff)
        {
            foreach ((uint each, uint _, int offset, int length) in TablesOf(file)!)
            {
                if (each == tag)
                {
                    return file.Slice(offset, length).ToArray();
                }
            }

            return null;
        }

        const int Header = 44;
        const int Entry = 20;

        if (file.Length < Header)
        {
            return null;
        }

        int count = BinaryPrimitives.ReadUInt16BigEndian(file[12..]);

        for (int at = 0; at < count && Header + (Entry * (at + 1)) <= file.Length; at++)
        {
            ReadOnlySpan<byte> entry = file[(Header + (Entry * at))..];

            if (BinaryPrimitives.ReadUInt32BigEndian(entry) != tag)
            {
                continue;
            }

            uint offset = BinaryPrimitives.ReadUInt32BigEndian(entry[4..]);
            uint stored = BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);
            uint plain = BinaryPrimitives.ReadUInt32BigEndian(entry[12..]);

            if ((ulong)offset + stored > (ulong)file.Length || plain > 1 << 20)
            {
                return null;
            }

            ReadOnlySpan<byte> bytes = file.Slice((int)offset, (int)stored);

            if (stored == plain)
            {
                return bytes.ToArray();
            }

            using ZLibStream unsqueezing = new(new MemoryStream(bytes.ToArray()), CompressionMode.Decompress);
            byte[] into = new byte[plain];
            unsqueezing.ReadExactly(into);

            return into;
        }

        return null;
    }
}

/// <summary>Reading a font file, and making it the menu's.</summary>
/// <remarks>
/// A port, because a file is read off the machine. What is done with its
/// bytes is <see cref="AFontForTheMenu"/>'s, which a test can hold without
/// one.
/// </remarks>
public interface IFonts
{
    /// <summary>Why this file cannot be the menu's font, or nothing when it can.</summary>
    string? WhyNot(string path);

    /// <summary>Writes it as the menu's font. Nothing is written for a file that cannot be one.</summary>
    void WriteForTheMenu(string source, string destination);

    /// <summary>
    /// How tall its capitals are, as a share of its size, or nothing when
    /// the file cannot be read or does not say.
    /// </summary>
    double? CapHeight(string path);

    /// <summary>
    /// What its maker says about putting it into something else, when that
    /// is no, or nothing: see <see cref="AFontForTheMenu.WhatItsMakerSays"/>.
    /// </summary>
    string? WhatItsMakerSays(string path);

    /// <summary>
    /// What to know about how the menu will draw it, or nothing: see
    /// <see cref="AFontForTheMenu.HowTheMenuDrawsIt"/>.
    /// </summary>
    string? HowTheMenuDrawsIt(string path);
}
