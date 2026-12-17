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

        if (!SaysItIsGogs(theFrontOfItsInstaller)
            || TheVersionOfInnoSetupIn(theFrontOfItsInstaller) is not string version)
        {
            return null;
        }

        int howMany = game.ThePartsOfItsInstaller.Count;
        long parts = game.ThePartsOfItsInstaller.Sum(part => part.Bytes);
        long all = game.Installer.Bytes + parts;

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
