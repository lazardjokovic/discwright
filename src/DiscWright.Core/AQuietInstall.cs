namespace DiscWright.Core;

/// <summary>
/// What a disc's menu has to be told about an installer to run it without
/// GOG's window and still show how far it has got.
/// </summary>
/// <remarks>
/// <para>
/// GOG's installers have a mode that opens nothing and asks nothing. Measured
/// on the test machine on 16 December 2026, 20 installs of 7 games, it leaves
/// the same game as clicking through. It also tells nobody anything, so the
/// menu follows it by what Windows says the installer has read, and for that
/// it needs two figures only whoever made the disc can know.
/// </para>
/// <para>
/// A game with none of these is installed the way it always was, in GOG's own
/// window. That is every installer this program cannot tell is GOG's: the
/// switches that silence GOG's mean whatever another setup takes them to mean.
/// </para>
/// </remarks>
/// <param name="InstallerBytes">
/// The installer's own size on the disc, the parts beside it included.
/// </param>
/// <param name="ReadsInHundredths">
/// How much this kind of installer reads for every byte of itself by the time
/// it has finished, in hundredths: 290 is 2.9 times. Nothing when that is not
/// known for its kind, and then the menu shows a bar with no figure rather
/// than one that creeps and jumps.
/// </param>
/// <param name="InstalledBytes">
/// What the game takes once installed, or nothing when that is not known. An
/// installer's size does not give it away: measured, between 1 and 4.3 times.
/// </param>
public sealed record AQuietInstall(long InstallerBytes, int ReadsInHundredths, long InstalledBytes = 0)
{
    /// <summary>
    /// What GOG's current kind of installer reads, all in one file. Measured
    /// on six of them: 2.88, 2.96 and 2.93 from 77 MB to 1.2 GB, a little
    /// less for the three smallest.
    /// </summary>
    public const int TheCurrentKindReads = 290;

    /// <summary>
    /// What GOG's older kind reads. Measured on one, Dead Space in four
    /// parts: 1.21. With the other figure its bar would have crept to 40% in
    /// ten minutes and jumped to done.
    /// </summary>
    public const int TheOlderKindReads = 120;
}
