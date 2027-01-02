namespace DiscWright.Core;

/// <summary>
/// What the computer DiscWright runs on is called in its sentences, and the
/// few things people do differently on it.
/// </summary>
/// <remarks>
/// <para>
/// Most sentences that say Windows speak of the computer that will read the
/// disc. That one is Windows whoever built the disc, and those sentences are
/// the same everywhere. These are the others: who would not open the drive,
/// whose look is followed.
/// </para>
/// <para>
/// Said once, by the program as it starts, and Windows until then. So nothing
/// else has to ask which system this is, and on Windows no letter changes.
/// </para>
/// </remarks>
/// <param name="Name">What goes before "said:".</param>
/// <param name="HowToLetGoOfAnImage">After "If it was mounted to look inside, eject it first:".</param>
/// <param name="WhoseCodepage">After "AutoRun reads a disc's name in".</param>
/// <param name="WhoseLook">After "Appearance: following".</param>
/// <param name="WhyReadingWaits">After a wait for a file to be opened has been said; nothing when there is nothing to add.</param>
/// <param name="NotInAnImage">What an image made here does not keep in a name, besides what Windows will not have.</param>
public sealed record TheSystemHere(
    string Name, string HowToLetGoOfAnImage, string WhoseCodepage, string WhoseLook, string WhyReadingWaits, string NotInAnImage = "")
{
    public static TheSystemHere Windows { get; } = new(
        "Windows",
        "right-click the drive in This PC and choose Eject",
        "this machine's codepage",
        "Windows",
        " A big file is checked for viruses first, which can take a minute or two.");

    /// <remarks>
    /// The codepage is the one Windows has in the language of this computer,
    /// because that is the best guess there is at who will read the disc.
    /// </remarks>
    public static TheSystemHere Linux { get; } = new(
        "Linux",
        "find it among the drives in the file manager and choose Eject or Unmount",
        "one codepage, which depends on the language of Windows,",
        "the system",
        string.Empty,
        NamesAnIsoImageLoses.BeforeAVersion.ToString());

    /// <summary>The one DiscWright runs on.</summary>
    public static TheSystemHere Is { get; private set; } = Windows;

    /// <summary>Said once, before the first sentence.</summary>
    public static void RunsOn(TheSystemHere system) =>
        Is = system ?? throw new ArgumentNullException(nameof(system));
}
