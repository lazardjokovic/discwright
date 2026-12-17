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
/// </remarks>
public static class AGogInstallersKind
{
    /// <summary>How much of the front of an installer is worth reading for its mark.</summary>
    public const int HowMuchOfTheFrontToRead = 1024 * 1024;

    private static readonly byte[] TheMark = Encoding.ASCII.GetBytes("Inno Setup Setup Data (");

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

        if (TheVersionOfInnoSetupIn(theFrontOfItsInstaller) is not string version)
        {
            return null;
        }

        long parts = game.ThePartsOfItsInstaller.Sum(part => part.Bytes);
        long all = game.Installer.Bytes + parts;

        // GOG's older kind. Measured on one, in four parts: it installed
        // without a window of GOG's and read 1.21 times all of itself.
        if (version.StartsWith("5.5.", StringComparison.Ordinal))
        {
            return new AQuietInstall(all, AQuietInstall.TheOlderKindReads);
        }

        // GOG's current kind, all in one file. Measured on six.
        if (version.StartsWith("5.6.", StringComparison.Ordinal) && parts == 0)
        {
            return new AQuietInstall(all, AQuietInstall.TheCurrentKindReads);
        }

        // The current kind in parts, a small .exe beside its .bin files, is
        // how a big modern game arrives, and none was tried. Nor was any
        // other version. GOG's own window, until one has been.
        return null;
    }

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
