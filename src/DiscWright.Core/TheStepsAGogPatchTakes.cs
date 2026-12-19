using System.Text;

namespace DiscWright.Core;

/// <summary>
/// How many steps one of GOG's patches takes, read from the patch when the
/// disc is made, so the disc's menu can say how far an update is and how
/// long is left, and not only that it is going on.
/// </summary>
/// <remarks>
/// <para>
/// A game's bar goes by what Windows says its installer has read, against
/// the installer's own size. A patch gives nothing to hold that against: it
/// reads the game it changes. Measured on 19 December 2026, a patch of 4 MB
/// read 355 MB. So the first update run from a menu had a bar with no figure.
/// </para>
/// <para>
/// The patch does say what it is doing, in the log it writes when asked for
/// one. It changes a game piece by piece, and takes each piece out of itself
/// under a name of thirty-two letters before it uses it, writing a line
/// each time. Its own list, the same one an installer has, names every one
/// of those pieces as <c>{tmp}\</c> and the name. Counted in the list, they
/// are how many such lines the log will have by the end.
/// </para>
/// <para>
/// Read on 19 December 2026 from the seven patches on the development PC:
/// 2, 4, 4, 82, 603, 1,015 and 1,802. Held against one really run through a
/// menu on the test machine, Hollow Knight 1.5.12618 to 1.5.12620: 603 in
/// its list, and its log went from none to 603 such lines evenly over the
/// 50 seconds it took, read by the menu as the plain user while the patch
/// wrote it.
/// </para>
/// </remarks>
public static class TheStepsAGogPatchTakes
{
    // Text in the list is in two-byte letters wherever it falls, at an even
    // place or an odd one. Looking for the bytes finds both.
    private static readonly byte[] APieceIsNamed = Encoding.Unicode.GetBytes(@"{tmp}\");
    private const int ANamesLetters = 32;

    /// <summary>
    /// The quiet patch the menu is told of, with how many steps it takes
    /// when its file says, and as it was when it does not.
    /// </summary>
    /// <param name="quietly">What the menu is told already, or nothing.</param>
    /// <param name="theFrontOfItsFile">The first bytes of the patch's file.</param>
    /// <param name="aPieceOfItsFile">
    /// Reads the patch's file from a place in it, as many bytes as asked for
    /// or all there are after that place.
    /// </param>
    public static AQuietInstall? Told(
        AQuietInstall? quietly, ReadOnlySpan<byte> theFrontOfItsFile, Func<long, int, byte[]> aPieceOfItsFile)
    {
        if (quietly is null || TheSizeAGogGameTakes.WhereItsListIs(theFrontOfItsFile) is not long at)
        {
            return quietly;
        }

        int steps = From(aPieceOfItsFile(at, TheSizeAGogGameTakes.HowMuchOfItsListToRead));

        return steps > 0 ? quietly with { Steps = steps } : quietly;
    }

    /// <summary>
    /// How many pieces the patch's list names, from the list as it is in the
    /// file. Nothing, which is 0, when the list cannot be read.
    /// </summary>
    /// <remarks>
    /// Every naming is counted, a piece named twice as two: the patch takes
    /// it out twice, and writes two lines.
    /// </remarks>
    public static int From(ReadOnlySpan<byte> itsList)
    {
        if (TheSizeAGogGameTakes.EverythingItsListSays(itsList) is not byte[] everything)
        {
            return 0;
        }

        int steps = 0;
        ReadOnlySpan<byte> left = everything;

        while (left.IndexOf(APieceIsNamed) is int at and >= 0)
        {
            left = left[(at + APieceIsNamed.Length)..];

            if (IsAPiecesName(left))
            {
                steps++;
            }
        }

        return steps;
    }

    // Thirty-two letters of a name in two-byte letters, each a figure or one
    // of a to f. The patch's own few files, its pictures and its fonts, are
    // named in words and are not the game's pieces.
    private static bool IsAPiecesName(ReadOnlySpan<byte> after)
    {
        if (after.Length < ANamesLetters * 2)
        {
            return false;
        }

        for (int at = 0; at < ANamesLetters * 2; at += 2)
        {
            byte letter = after[at];

            if (after[at + 1] != 0 || !((letter >= '0' && letter <= '9') || (letter >= 'a' && letter <= 'f')))
            {
                return false;
            }
        }

        return true;
    }
}
