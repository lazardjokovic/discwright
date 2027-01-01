using System.Text;

namespace DiscWright.Core;

/// <summary>
/// Whether an installer is one of GOG's that the menu can run without GOG's
/// window, told from the installer's own file when the disc is made.
/// </summary>
/// <remarks>
/// <para>
/// The switches that silence a GOG installer mean whatever another program's
/// setup takes them to mean, so the menu uses them only where this says so.
/// And this says so only for the kinds that were really run that way. A kind
/// nobody has tried keeps GOG's own window, which is what every disc did
/// before: being wrong here costs somebody a game that will not install.
/// </para>
/// <para>
/// GOG's installers are made with Inno Setup, which writes its own version
/// into the front of every installer it makes. Read on 17 December 2026 from
/// the fifteen installers on the development PC: fourteen say 5.6.2, at byte
/// 71,692, and Dead Space, whose file is numbered 2.0.0.2 in GOG's older way,
/// says 5.5.0, at byte 146,480. Those two are the kinds measured on the test
/// machine the day before.
/// </para>
/// <para>
/// Inno Setup makes many programs' installers, and a file called
/// <c>setup_something.exe</c> is all it takes to be found as a GOG download.
/// So the file has to say it is GOG's as well: every one of GOG's carries
/// "GOG.com" as its company, in the two-byte letters Windows keeps such
/// facts in. Read the same day from the sixteen game and add-on installers
/// there, at byte 189,740 in the current kind and 240,020 in the older.
/// </para>
/// </remarks>
public static class AGogInstallersKind
{
    /// <summary>How much of the front of an installer is worth reading for its mark.</summary>
    public const int HowMuchOfTheFrontToRead = 1024 * 1024;

    private static readonly byte[] TheMark = Encoding.ASCII.GetBytes("Inno Setup Setup Data (");

    private static readonly byte[] GogsName = Encoding.Unicode.GetBytes("GOG.com");

    /// <summary>How much of the end of a patch is worth reading for who signed it.</summary>
    public const int HowMuchOfTheEndToRead = 16 * 1024;

    // GOG's name as the one who signed a file, the way it stands in the
    // signature at the file's end. With two spaces in every one read, and
    // with one as well, should a later signature be written as the company is.
    private static readonly byte[][] GogsNameAsItSigns =
        [Encoding.ASCII.GetBytes("GOG  sp. z o.o"), Encoding.ASCII.GetBytes("GOG sp. z o.o")];

    /// <summary>
    /// What the menu is told to install this game quietly, or nothing when
    /// it is to open the installer's own window as it always did.
    /// </summary>
    /// <param name="game">The game as it was found.</param>
    /// <param name="theFrontOfItsInstaller">
    /// The first bytes of the installer's file, <see cref="HowMuchOfTheFrontToRead"/>
    /// of them or all there are.
    /// </param>
    public static AQuietInstall? HowItInstallsQuietly(GameFolder game, ReadOnlySpan<byte> theFrontOfItsInstaller)
    {
        if (game.Kind != GameKind.GogInstaller || game.Installer is null)
        {
            return null;
        }

        return HowAnInstallerInstallsQuietly(
            game.Installer.Bytes,
            game.ThePartsOfItsInstaller.Count,
            game.ThePartsOfItsInstaller.Sum(part => part.Bytes),
            theFrontOfItsInstaller);
    }

    /// <summary>
    /// What the menu is told to install an add-on quietly, or nothing when
    /// its button is to open the add-on's own window as it always did.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An add-on that is an installer of GOG's own, which is what a game's
    /// extra content arrives as: named <c>setup_</c> like the game's, made
    /// the same way, and saying it is GOG's. Measured on the test machine on
    /// 18 December 2026 with the two there are to try, Metro Exodus's The
    /// Two Colonels in one file and Sam's Story in two parts: run with the
    /// same switches and told no folder, each found the game's folder by
    /// itself, showed no window, and registered itself beside the game.
    /// </para>
    /// <para>
    /// Not a patch, which is told its own way: see
    /// <see cref="HowAPatchInstallsQuietly"/>.
    /// </para>
    /// </remarks>
    /// <param name="addOn">The add-on as it was added.</param>
    /// <param name="theFrontOfItsInstaller">The first bytes of its file.</param>
    public static AQuietInstall? HowAnAddOnInstallsQuietly(AddOn addOn, ReadOnlySpan<byte> theFrontOfItsInstaller)
    {
        string file = APath.GetFileName(addOn.Path);

        if (!file.StartsWith("setup_", StringComparison.OrdinalIgnoreCase)
            || !file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return HowAnInstallerInstallsQuietly(
            addOn.Bytes,
            addOn.PartsOrNone.Count,
            addOn.PartsOrNone.Sum(part => part.Bytes),
            theFrontOfItsInstaller);
    }

    /// <summary>
    /// What the menu is told to run a patch quietly, or nothing when the
    /// Update button is to open the patch's own window as it always did.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A patch of GOG's is named <c>patch_</c>, is one file, and is made as
    /// the current kind of installer is. Unlike an installer it does not
    /// name GOG as its company, so whose it is is told from its end, where
    /// the name of whoever signed it stands: read on 19 December 2026 from
    /// the seven patches on the development PC, every one says GOG there,
    /// some 3 KB before the end.
    /// </para>
    /// <para>
    /// Measured on the test machine the same day, on Hollow Knight at
    /// 1.5.12618 with its patch to 1.5.12620: run with the switches a game
    /// is, it showed no window and left the game the same, file for file, as
    /// 1.5.12620 from its own installer.
    /// </para>
    /// <para>
    /// It is told no figure for what it reads. A patch reads the game it
    /// changes, 355 MB for one of 4 MB, and nothing in its file says how
    /// much that will be: the menu shows a bar with no figure.
    /// </para>
    /// </remarks>
    /// <param name="addOn">The patch as it was added.</param>
    /// <param name="theFrontOfItsFile">The first bytes of its file.</param>
    /// <param name="theEndOfItsFile">
    /// The last bytes of its file, <see cref="HowMuchOfTheEndToRead"/> of
    /// them or all there are.
    /// </param>
    public static AQuietInstall? HowAPatchInstallsQuietly(
        AddOn addOn, ReadOnlySpan<byte> theFrontOfItsFile, ReadOnlySpan<byte> theEndOfItsFile)
    {
        string file = APath.GetFileName(addOn.Path);

        if (!file.StartsWith("patch_", StringComparison.OrdinalIgnoreCase)
            || !file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            || addOn.PartsOrNone.Count > 0)
        {
            return null;
        }

        if (!IsSignedAsGogs(theEndOfItsFile)
            || TheVersionOfInnoSetupIn(theFrontOfItsFile) is not string version
            || !version.StartsWith("5.6.", StringComparison.Ordinal))
        {
            return null;
        }

        return new AQuietInstall(addOn.Bytes, ReadsInHundredths: 0);
    }

    /// <summary>
    /// Whether the end of a file names GOG as the one who signed it.
    /// </summary>
    public static bool IsSignedAsGogs(ReadOnlySpan<byte> theEnd)
    {
        foreach (byte[] name in GogsNameAsItSigns)
        {
            if (theEnd.IndexOf(name) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private static AQuietInstall? HowAnInstallerInstallsQuietly(long bytes, int howMany, long parts, ReadOnlySpan<byte> theFront)
    {
        if (!SaysItIsGogs(theFront) || TheVersionOfInnoSetupIn(theFront) is not string version)
        {
            return null;
        }

        long all = bytes + parts;

        // GOG's older kind. Measured on one, in four parts: it installed
        // without a window of GOG's and read 1.21 times all of itself.
        if (version.StartsWith("5.5.", StringComparison.Ordinal))
        {
            return new AQuietInstall(all, AQuietInstall.TheOlderKindReads, Parts: howMany);
        }

        // GOG's current kind. All in one file, measured on six. In parts, a
        // small .exe beside its .bin files, which is how a big modern game
        // arrives, measured on two: it reads a little more of itself.
        if (version.StartsWith("5.6.", StringComparison.Ordinal))
        {
            return new AQuietInstall(
                all,
                howMany == 0 ? AQuietInstall.TheCurrentKindReads : AQuietInstall.TheCurrentKindInPartsReads,
                Parts: howMany);
        }

        // No other version was tried. GOG's own window, until one has been.
        return null;
    }

    /// <summary>
    /// Whether the front of an installer names GOG as the company it is from.
    /// </summary>
    public static bool SaysItIsGogs(ReadOnlySpan<byte> theFront) => theFront.IndexOf(GogsName) >= 0;

    /// <summary>
    /// The version Inno Setup wrote into an installer, such as "5.6.2", or
    /// nothing when the front of the file does not carry its mark.
    /// </summary>
    public static string? TheVersionOfInnoSetupIn(ReadOnlySpan<byte> theFront)
    {
        int at = theFront.IndexOf(TheMark);

        if (at < 0)
        {
            return null;
        }

        ReadOnlySpan<byte> after = theFront[(at + TheMark.Length)..];
        int ends = after.IndexOf((byte)')');

        // A version is a few figures and dots. Anything longer, or with
        // anything else in it, is some other text that happens to begin the
        // same way.
        if (ends is < 3 or > 16)
        {
            return null;
        }

        foreach (byte letter in after[..ends])
        {
            if (!(letter is (byte)'.' or (>= (byte)'0' and <= (byte)'9')))
            {
                return null;
            }
        }

        return Encoding.ASCII.GetString(after[..ends]);
    }
}
