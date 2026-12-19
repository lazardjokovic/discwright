using System.Buffers.Binary;
using System.Text;

namespace DiscWright.Core;

/// <summary>
/// What a game takes on somebody's drive once it is installed, read from
/// GOG's installer when the disc is made, so the disc's menu can say it
/// before anything is installed and refuse a drive it will not fit on.
/// </summary>
/// <remarks>
/// <para>
/// An installer's own size does not give it away: measured, a game was
/// between 1 and 4.3 times its installer. Windows does not know either: it
/// said 2 MB for a Hollow Knight that took 5 GB. Without the figure the menu
/// could refuse only a drive smaller than the installer itself, and a game
/// that did not fit failed part of the way through, minutes in.
/// </para>
/// <para>
/// The installer knows. GOG's current kind is made with Inno Setup, which
/// keeps a list of everything it installs inside the installer, packed.
/// Beside each piece of the game GOG left a note for its own use,
/// <c>after_install('...', 120955, 672256)</c>: what the piece is called,
/// how big it is as it is kept in the installer, and how big it is unpacked.
/// The unpacked figures added together are the game. What the installer
/// keeps that is not such a piece, its own few files, is added as it is.
/// </para>
/// <para>
/// Read on 18 December 2026 from the fifteen installers on the development
/// PC and held against the four games really installed on the test machine:
/// Hollow Knight 5,055 MB told and 5,025 there, Alan Wake 9,257 and 9,224,
/// Metro Exodus with both its add-ons 79,799 and 79,741, Akalabeth 17 and
/// 15. Always a little over, never under, which is the side to be wrong on
/// for a figure that says what is needed.
/// </para>
/// <para>
/// Only for the kind those were. GOG's older kind (Dead Space) leaves no
/// such notes, and neither does a patch. For those nothing is told, and the
/// menu says no figure, as it did for every game before.
/// </para>
/// </remarks>
public static class TheSizeAGogGameTakes
{
    /// <summary>
    /// How much is read from where the list begins. The biggest of the
    /// fifteen, Metro Exodus with 7,395 pieces, is a little over 1 MB there.
    /// </summary>
    public const int HowMuchOfItsListToRead = 16 * 1024 * 1024;

    /// <summary>The most a list may unpack to. The biggest of the fifteen is 3.5 MB.</summary>
    private const int TheMostAListUnpacksTo = 256 * 1024 * 1024;

    // What Inno Setup writes in front of the table that says where its list
    // is: the same twelve bytes in every installer from 5.1.5 on.
    private static readonly byte[] TheTablesMark = [(byte)'r', (byte)'D', (byte)'l', (byte)'P', (byte)'t', (byte)'S', 0xCD, 0xE6, 0xD7, 0x7B, 0x0B, 0x2A];

    private const int WhereInTheTableTheListIs = 32;
    private const int TheTableTakes = 44;

    // The list begins with 64 bytes saying what wrote it. Only this kind
    // was held against a game really installed.
    private const int TheListsNameTakes = 64;
    private static readonly byte[] TheKindThatWasMeasured = Encoding.ASCII.GetBytes("Inno Setup Setup Data (5.6.");

    // Each packed stretch: a check, how many bytes follow, whether packed.
    // Then the bytes, in blocks of 4,096 with a check of four in front of each.
    private const int AStretchBeginsWith = 9;
    private const int ABlock = 4096;
    private const int ABlocksCheck = 4;

    // One line of the second stretch, which says where each stored thing is
    // in the installer: its size as stored is eight bytes, twenty in.
    private const int AStoredThingTakes = 74;
    private const int WhereItsSizeIs = 20;

    // Text in the list is in two-byte letters wherever it falls, at an even
    // place or an odd one. Looking for the bytes finds both.
    private static readonly byte[] ANoteBegins = Encoding.Unicode.GetBytes("after_install('");
    private const int ANamesLetters = 32;
    private const int TheMostFiguresInASize = 15;

    /// <summary>
    /// The quiet install the menu is told of, with what the game takes when
    /// the installer says, and as it was when it does not.
    /// </summary>
    /// <param name="quietly">What the menu is told already, or nothing.</param>
    /// <param name="theFrontOfItsInstaller">The first bytes of the installer's file.</param>
    /// <param name="aPieceOfItsInstaller">
    /// Reads the installer's file from a place in it, as many bytes as asked
    /// for or all there are after that place.
    /// </param>
    public static AQuietInstall? Told(
        AQuietInstall? quietly, ReadOnlySpan<byte> theFrontOfItsInstaller, Func<long, int, byte[]> aPieceOfItsInstaller)
    {
        if (quietly is null || WhereItsListIs(theFrontOfItsInstaller) is not long at)
        {
            return quietly;
        }

        long takes = From(aPieceOfItsInstaller(at, HowMuchOfItsListToRead));

        return takes > 0 ? quietly with { InstalledBytes = takes } : quietly;
    }

    /// <summary>
    /// Where in the installer's file its list begins, or nothing when the
    /// front of the file has no table saying so.
    /// </summary>
    public static long? WhereItsListIs(ReadOnlySpan<byte> theFrontOfItsInstaller)
    {
        int at = theFrontOfItsInstaller.IndexOf(TheTablesMark);

        if (at < 0 || theFrontOfItsInstaller.Length - at < TheTableTakes)
        {
            return null;
        }

        uint where = BinaryPrimitives.ReadUInt32LittleEndian(theFrontOfItsInstaller[(at + WhereInTheTableTheListIs)..]);

        return where == 0 ? null : where;
    }

    /// <summary>
    /// Everything the list says, unpacked, from the list as it is in the
    /// file. Nothing when it is not the kind that was measured, is cut
    /// short, or will not unpack.
    /// </summary>
    public static byte[]? EverythingItsListSays(ReadOnlySpan<byte> itsList) =>
        itsList.Length < TheListsNameTakes || !itsList.StartsWith(TheKindThatWasMeasured)
            ? null
            : AStretch(itsList[TheListsNameTakes..], out _);

    /// <summary>
    /// What the game takes once installed, in bytes, from the installer's
    /// list as it is in the file. Nothing, which is 0, when it is not the
    /// kind that was measured, is cut short, or carries no notes.
    /// </summary>
    public static long From(ReadOnlySpan<byte> itsList)
    {
        if (itsList.Length < TheListsNameTakes || !itsList.StartsWith(TheKindThatWasMeasured))
        {
            return 0;
        }

        if (AStretch(itsList[TheListsNameTakes..], out int next) is not byte[] everything
            || AStretch(itsList[(TheListsNameTakes + next)..], out _) is not byte[] whereThingsAre)
        {
            return 0;
        }

        long unpacked = 0;
        Dictionary<string, long> asStored = [];
        ReadOnlySpan<byte> left = everything;

        while (left.IndexOf(ANoteBegins) is int at and >= 0)
        {
            left = left[(at + ANoteBegins.Length)..];

            if (ANote(left) is (string name, long stored, long whole))
            {
                unpacked += whole;

                // The same piece can be two of the game's files. It is kept
                // once and installed twice.
                asStored[name] = stored;
            }
        }

        if (asStored.Count == 0)
        {
            return 0;
        }

        return unpacked + Math.Max(0, AllThatIsStored(whereThingsAre) - asStored.Values.Sum());
    }

    // The rest of a note after its beginning: thirty-two letters of a name,
    // then "', ", a size, ", ", a size and ")". Nothing when it is not that.
    private static (string Name, long Stored, long Whole)? ANote(ReadOnlySpan<byte> after)
    {
        if (after.Length < ANamesLetters * 2)
        {
            return null;
        }

        string name = Encoding.Unicode.GetString(after[..(ANamesLetters * 2)]);

        foreach (char letter in name)
        {
            if (!char.IsAsciiHexDigitLower(letter) && !char.IsAsciiDigit(letter))
            {
                return null;
            }
        }

        after = after[(ANamesLetters * 2)..];

        if (!Says(ref after, "', ") || AFigure(ref after) is not long stored
            || !Says(ref after, ", ") || AFigure(ref after) is not long whole
            || !Says(ref after, ")"))
        {
            return null;
        }

        return (name, stored, whole);
    }

    private static bool Says(ref ReadOnlySpan<byte> after, string words)
    {
        foreach (char letter in words)
        {
            if (after.Length < 2 || after[0] != letter || after[1] != 0)
            {
                return false;
            }

            after = after[2..];
        }

        return true;
    }

    private static long? AFigure(ref ReadOnlySpan<byte> after)
    {
        long figure = 0;
        int figures = 0;

        while (after.Length >= 2 && after[1] == 0 && after[0] is >= (byte)'0' and <= (byte)'9')
        {
            if (++figures > TheMostFiguresInASize)
            {
                return null;
            }

            figure = (figure * 10) + (after[0] - '0');
            after = after[2..];
        }

        return figures == 0 ? null : figure;
    }

    private static long AllThatIsStored(ReadOnlySpan<byte> whereThingsAre)
    {
        if (whereThingsAre.Length % AStoredThingTakes != 0)
        {
            return 0;
        }

        long all = 0;

        for (int at = 0; at < whereThingsAre.Length; at += AStoredThingTakes)
        {
            long size = BinaryPrimitives.ReadInt64LittleEndian(whereThingsAre[(at + WhereItsSizeIs)..]);

            if (size < 0)
            {
                return 0;
            }

            all += size;
        }

        return all;
    }

    // One stretch of the list, unpacked, and how many bytes of the file it
    // took. Nothing when it is cut short or will not unpack.
    private static byte[]? AStretch(ReadOnlySpan<byte> from, out int took)
    {
        took = 0;

        if (from.Length < AStretchBeginsWith)
        {
            return null;
        }

        long follow = BinaryPrimitives.ReadUInt32LittleEndian(from[4..]);
        bool packed = from[8] != 0;

        if (follow > from.Length - AStretchBeginsWith)
        {
            return null;
        }

        ReadOnlySpan<byte> blocks = from.Slice(AStretchBeginsWith, (int)follow);
        byte[] joined = new byte[blocks.Length];
        int have = 0;

        while (blocks.Length > ABlocksCheck)
        {
            int take = Math.Min(ABlock, blocks.Length - ABlocksCheck);

            blocks.Slice(ABlocksCheck, take).CopyTo(joined.AsSpan(have));
            have += take;
            blocks = blocks[(ABlocksCheck + take)..];
        }

        took = AStretchBeginsWith + (int)follow;

        return packed
            ? UnpackingLzma.Unpacked(joined.AsSpan(0, have), TheMostAListUnpacksTo)
            : joined[..have];
    }
}
