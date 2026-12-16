using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The plan: what building what is on the window would make, how much that
/// is, and how the games are shared across the discs of a set.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Somebody choosing games wants to know,
/// before they build anything, whether it is one disc or a set, how full the
/// disc is, whether a file has to be cut between discs, and which game lands
/// on which disc. These are the lines under the list that say so, and the
/// tick for a disc for each game, offered only when it is a real choice.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The last plan worked out, how many discs it
/// takes, whether there is a plan at all, and the words about it: what it
/// will make, how much that is, what splitting comes to, where each game
/// goes, and whether a disc for each game is a choice.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The size, asked of the screen, to say how
/// much of it the plan fills. Everything else arrives with the plan.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never works out a plan and never
/// refuses one. Reconsider on the screen does both, decides the refusal and
/// the size, and tells this what came of it at the points it always set the
/// lines itself. When the number of discs changes it tells the blanks,
/// through a function the screen hands it, at the moment the screen always
/// did. The screen announces its lines, asking this for its part at the
/// points it always did.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class ThePlan : INotifyPropertyChanged
{
    private readonly Func<Medium> _medium;
    private readonly Action _theDiscsChanged;

    /// <summary>The plan, handed the size and who to tell when the number of discs changes.</summary>
    /// <param name="medium">The size of disc, to say how much of it the plan fills.</param>
    /// <param name="theDiscsChanged">The number of discs has been settled: the blanks say again what there is.</param>
    internal ThePlan(Func<Medium> medium, Action theDiscsChanged)
    {
        _medium = medium;
        _theDiscsChanged = theDiscsChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// How many discs what is on the window takes at the size chosen, or
    /// none while there is no plan to say.
    /// </summary>
    internal int Discs { get; private set; }

    /// <summary>
    /// What building what is on the window would make, or nothing while
    /// there is no plan to say.
    /// </summary>
    internal PlannedBuild? WhatItWouldMake { get; private set; }

    /// <summary>Whether the last look worked out a set of discs at all.</summary>
    /// <remarks>
    /// Kept rather than asked for again, because working it out is the
    /// expensive half of Reconsider and this is read every time the window
    /// redraws a button.
    /// </remarks>
    internal bool IsSound { get; private set; }

    /// <summary>
    /// What pressing the button would produce: "one disc", "a set of 3 discs",
    /// "4 games, a disc each". Empty when it would produce nothing.
    /// </summary>
    public string WhatItWillMake { get; private set; } = string.Empty;

    /// <summary>
    /// How much goes onto it in all, the menu and everything else counted,
    /// or nothing when nothing would be made: see
    /// <see cref="PlannedBuild.HowMuchInWords"/>.
    /// </summary>
    public string HowMuchThatIs => WhatItWouldMake?.HowMuchInWords(_medium()) ?? string.Empty;

    /// <summary>
    /// What splitting a file is going to do to this project, or nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The box used to say "Split a file across two discs", which is a promise
    /// about two. The planner has never worked that way: it cuts a file into
    /// however many pieces the file and the chosen disc come to between them,
    /// and a DVD image on CDs is seven of them.
    /// </para>
    /// <para>
    /// So the box says what it does and this says what it will do, here, with
    /// these files and this size of disc. It is worked out from the same plan
    /// the disc count comes from, so the two cannot disagree.
    /// </para>
    /// <para>
    /// It also says when the disc chosen means more than one, ticked or not,
    /// because that is where the size was chosen; see
    /// <see cref="PlannedBuild.WhatCuttingComesTo"/>.
    /// </para>
    /// </remarks>
    public string WhatSplittingWouldDo { get; private set; } = string.Empty;

    /// <summary>
    /// Which games land on which disc, when several share a set, and that
    /// they go on in the order of the list. Empty for anything else.
    /// </summary>
    /// <remarks>
    /// Said before anything is built. Which games share a disc is the
    /// person's to decide, and the list is how they decide it: this is what
    /// the list comes to, and moving a game changes it.
    /// </remarks>
    public string WhereEachGameGoes { get; private set; } = string.Empty;

    /// <summary>
    /// Whether "Give each game a disc of its own" has anything to decide:
    /// several games, and more than one disc between them. Shown too while
    /// it is ticked or the plan is refused, so there is always a way back
    /// out of it.
    /// </summary>
    public bool ADiscForEachGameIsAChoice { get; private set; }

    /// <summary>What the tick for the list of checksums is called, on any disc.</summary>
    public const string TheListsTickAsItComes = "A list of what every file should be";

    /// <summary>What it is called on a set, which has the list either way.</summary>
    /// <remarks>
    /// Short, and not the name with more after it: the column is 330 wide and
    /// cut "(a set always has one)" off after "has on". Seen on the test machine.
    /// </remarks>
    public const string TheListsTickOnASet = "The list of every file (a set always has it)";

    /// <summary>
    /// What the tick for the list of checksums says: its name, and on a set
    /// that a set has the list whether it is ticked or not.
    /// </summary>
    /// <remarks>
    /// effedia, discwright#181, 15 December 2026: unticked it for a set and
    /// found checksums.sha256 on the discs all the same. That is meant, see
    /// WriteTheChecksumsStep: without the list no disc of a set knows what
    /// the others hold. The window never said so, and the tick looked broken.
    /// Asked of each thing that would be made, as the step is: three games
    /// with a disc each are three discs and no set.
    /// </remarks>
    public string TheListsTick =>
        WhatItWouldMake is { } planned && planned.Outputs.Any(output => output.Layout.Discs.Count > 1)
            ? TheListsTickOnASet
            : TheListsTickAsItComes;

    /// <summary>Settled below with the plan, and nothing until then. Says nothing.</summary>
    internal void Forget()
    {
        Discs = 0;
        WhatItWouldMake = null;
    }

    /// <summary>
    /// There is no plan to say: nothing on the window, no name, or a plan
    /// refused. Says nothing; the screen announces it with everything else.
    /// </summary>
    /// <param name="aDiscForEachGameIsAChoice">Whether the tick is offered all the same, which the screen decides.</param>
    internal void NothingToSay(bool aDiscForEachGameIsAChoice)
    {
        WhatItWillMake = string.Empty;
        WhatSplittingWouldDo = string.Empty;
        WhereEachGameGoes = string.Empty;
        ADiscForEachGameIsAChoice = aDiscForEachGameIsAChoice;
        IsSound = false;
    }

    /// <summary>A plan was worked out. Says nothing; the screen announces it with everything else.</summary>
    /// <param name="planned">What building would make.</param>
    /// <param name="cutFiles">Whether cutting files between discs is ticked.</param>
    /// <param name="moreThanOneGame">Whether there is more than one game on the window.</param>
    /// <param name="aDiscForEachGameIsTicked">Whether a disc for each game is ticked.</param>
    internal void Planned(PlannedBuild planned, bool cutFiles, bool moreThanOneGame, bool aDiscForEachGameIsTicked)
    {
        WhatItWillMake = planned.InWords;
        Discs = planned.Discs;
        WhatItWouldMake = planned;
        _theDiscsChanged();

        // A plan, whether or not there is anywhere to put what it
        // would make. A preview writes to a temporary folder of its
        // own and has never needed that one.
        IsSound = true;

        // How many discs, and whether anything is cut to get there.
        // The plan decides the words, ticked or not.
        WhatSplittingWouldDo = planned.WhatCuttingComesTo(cutFiles);

        WhereEachGameGoes = planned.WhereEachGameGoes.Length > 0
            ? planned.WhereEachGameGoes + " They go on in the order of the list."
            : string.Empty;
        ADiscForEachGameIsAChoice = moreThanOneGame && (planned.Discs > 1 || aDiscForEachGameIsTicked);
    }

    /// <summary>Says again what it will make and how much that is.</summary>
    internal void TellWhatItWillMake()
    {
        Tell(nameof(WhatItWillMake));
        Tell(nameof(HowMuchThatIs));
    }

    /// <summary>Says again how the games are shared across the discs.</summary>
    internal void TellHowTheGamesAreShared()
    {
        Tell(nameof(WhatSplittingWouldDo));
        Tell(nameof(WhereEachGameGoes));
        Tell(nameof(ADiscForEachGameIsAChoice));
        Tell(nameof(TheListsTick));
    }

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
