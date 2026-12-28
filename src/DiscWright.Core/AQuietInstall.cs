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
/// window. That is every installer this program cannot tell the kind of: the
/// switches that silence one mean whatever another setup takes them to mean.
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
/// <param name="Parts">
/// How many numbered parts the installer has beside it, none for one that is
/// all in one file. Told because of what a quiet installer does when one is
/// not there: measured on 17 December 2026, it opens a box of GOG's asking
/// where part 2 is, in the first second, and waits on it for ever. So the
/// menu looks for every part before it starts anything.
/// </param>
/// <param name="Steps">
/// How many steps a patch takes, or nothing when its file does not say. A
/// patch reads the game it changes and not itself, so what it has read says
/// nothing of how far it is. What it writes into its log does: see
/// <see cref="TheStepsAGogPatchTakes"/>.
/// </param>
/// <param name="FromAnotherShop">
/// Not GOG's: see <see cref="AnInnoSetupInstaller"/>. The menu then offers
/// the installer's own window as well, and looks for where the game went.
/// </param>
public sealed record AQuietInstall(long InstallerBytes, int ReadsInHundredths, long InstalledBytes = 0, int Parts = 0, int Steps = 0, bool FromAnotherShop = false)
{
    /// <summary>
    /// What GOG's current kind of installer reads, all in one file. Measured
    /// on six of them: 2.88, 2.96 and 2.93 from 77 MB to 1.2 GB, a little
    /// less for the three smallest.
    /// </summary>
    public const int TheCurrentKindReads = 290;

    /// <summary>
    /// What the current kind reads when it comes in parts, a small .exe
    /// beside its .bin files. Measured on 17 December 2026 on two: Alan Wake
    /// in two parts, 2.99, the same to the megabyte both times it was
    /// installed, and The Witcher in three, 3.21. Between them, so that the
    /// bar of the one stops a little short and the other waits a minute on
    /// "Nearly done", and neither creeps or jumps far.
    /// </summary>
    public const int TheCurrentKindInPartsReads = 310;

    /// <summary>
    /// What GOG's older kind reads. Measured on one, Dead Space in four
    /// parts: 1.21. With the other figure its bar would have crept to 40% in
    /// ten minutes and jumped to done.
    /// </summary>
    public const int TheOlderKindReads = 120;
}
