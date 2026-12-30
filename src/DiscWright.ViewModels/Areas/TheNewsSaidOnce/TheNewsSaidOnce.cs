using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// What is new in this version, said once, the first time it is opened after
/// an older one.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The owner, 30 December 2026: after an
/// update nothing said what had changed, and the release page is only looked
/// at by somebody who goes there. One line under the program's name says it in
/// a few words, with a link to the whole list and a cross.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The words for this version, whether they are
/// shown, and the version it writes down as opened.
/// </para>
/// <para>
/// <strong>What it reads.</strong> This build's own version, the version that
/// was opened last here, and whether DiscWright was on this PC before at all.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never asks the network: the words
/// are built in, and the page opens only when its link is pressed. It never
/// speaks to somebody new, to whom all of it is new, nor to somebody who went
/// back to an older version.
/// </para>
/// </remarks>
public sealed class TheNewsSaidOnce : INotifyPropertyChanged
{
    /// <summary>
    /// The version <see cref="InAFewWords"/> is about. A build of any other
    /// version says nothing, and a test fails until both are written again.
    /// </summary>
    public const string Of = "2.5.0";

    /// <summary>What is new in it, in one short sentence.</summary>
    public const string InAFewWords =
        "Install all puts in every game on a disc, there are eight more looks for the menu, and a set can end on a smaller disc.";

    /// <summary>Works out whether to say it, and writes down that this version was opened.</summary>
    /// <param name="thisBuild">This build's own version, as the header shows it.</param>
    /// <param name="openedLast">The version opened last on this PC, or nothing when none was written down.</param>
    /// <param name="wasHereBefore">Whether DiscWright was used on this PC before. The versions up to 2.5.0 wrote nothing down.</param>
    /// <param name="keep">Writes down the version that was opened.</param>
    public TheNewsSaidOnce(string thisBuild, string? openedLast, bool wasHereBefore, Action<string> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);

        if (HowThisBuildCompares.Reading(thisBuild) is not Version mine)
        {
            return;
        }

        Version? last = HowThisBuildCompares.Reading(openedLast);

        IsShown = mine == HowThisBuildCompares.Reading(Of) && (last is null ? wasHereBefore : mine > last);

        // At once and not at the cross, so that it is said once.
        if (mine != last)
        {
            keep(thisBuild);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Whether the line is on the window.</summary>
    public bool IsShown { get; private set; }

    /// <summary>The line itself.</summary>
    public string Line { get; } = $"New in {Of}: {InAFewWords}";

    /// <summary>The page with all of it.</summary>
    public string Page { get; } = $"https://github.com/lazardjokovic/discwright/releases/tag/v{Of}";

    /// <summary>The cross was pressed.</summary>
    public void PutAside()
    {
        IsShown = false;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsShown)));
    }
}
