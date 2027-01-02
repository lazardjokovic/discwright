using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Building: the disc folders and images made from what is on the screen,
/// one disc or a set, stopped if somebody asks, and what was made. The Make
/// it button and the Stop button, and what they do.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Somebody has chosen their games and the
/// rest and pressed Make it. The disc, or each disc of a set, is staged in a
/// folder and made into an image, with the bar saying how far it has got.
/// Before it starts the window asks whether to build over an earlier disc in
/// the same folder. They can stop it, and what it wrote so far is deleted,
/// because a disc stopped part way is not a disc and looks like one.
/// </para>
/// <para>
/// <strong>What it owns.</strong> What the last build made, what the image
/// had to say, whether the disc folders were kept, whether a build can be
/// stopped and how the last stop went, and the build itself, from the press
/// to the look at the drives afterwards: making the images, leaving only the
/// images when that was ticked, clearing away what an earlier build left and
/// this one did not replace, and taking away what a stopped build wrote.
/// </para>
/// <para>
/// <strong>What it reads.</strong> Whether a disc can be made, the project as
/// it stands, the size, the output folder, the name, the games and whether the images are to be readable on old Windows, and
/// whether a file somebody chose has gone, all asked of the screen. The
/// builder, the image maker, the disk and the remover, from the machine. The
/// work, to write what it is doing and what went wrong.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never decides whether a disc can
/// be made: that is the screen's refusal, which it only asks. It never burns
/// and never reaches into another area. Forgetting the last burn and the last
/// save as a build starts, and looking at the drives once it is over, go
/// through functions the screen hands it. As a build starts and ends it says
/// one thing back to the screen, that it started, and the screen announces
/// everything a run changes, asking this for its part at the points it
/// always did.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class BuildingTheDisc : INotifyPropertyChanged, IRunThatCanBeLeft
{
    private readonly IBuildDiscs _builder;
    private readonly IMakeImages _images;
    private readonly IFileSystem _disk;
    private readonly IRemoveADiscFolder? _remover;
    private readonly TheWork _work;
    private readonly Func<bool> _canMakeIt;
    private readonly Func<Refusal?> _aChosenFileIsGone;
    private readonly Func<DiscProject> _asAProject;
    private readonly Func<Medium> _medium;
    private readonly Func<string> _outputFolder;
    private readonly Func<string> _label;
    private readonly Func<bool> _wantsLegacyFileSystems;
    private readonly Func<IEnumerable<string>> _theGames;
    private readonly Action _started;
    private readonly Action _forgetTheLastBurnAndSave;
    private readonly Func<Task> _lookAgainIfADiscMoved;

    /// <summary>Building, handed what it builds with, what it reads, and what to say back.</summary>
    /// <param name="builder">What stages a disc, or each disc of a set, in a folder.</param>
    /// <param name="images">What makes a staged folder into an image.</param>
    /// <param name="disk">The disk, to find what an earlier build left.</param>
    /// <param name="remover">What deletes a disc folder, or nothing on a machine that cannot.</param>
    /// <param name="work">Whether something is running, and where what it is doing and what went wrong are written.</param>
    /// <param name="canMakeIt">Whether the screen would let a disc be made now.</param>
    /// <param name="aChosenFileIsGone">Why not, when a file somebody chose has gone since; otherwise nothing.</param>
    /// <param name="asAProject">The project as it stands.</param>
    /// <param name="medium">The size of disc.</param>
    /// <param name="outputFolder">The folder the disc goes into.</param>
    /// <param name="label">The disc's name.</param>
    /// <param name="wantsLegacyFileSystems">Whether the images are to be readable on Windows XP and older, asked as each is made.</param>
    /// <param name="theGames">The names of the games on it.</param>
    /// <param name="started">As a build starts and ends: the screen announces everything a run changes.</param>
    /// <param name="forgetTheLastBurnAndSave">As a build starts: the lines about the last burn and the last save go.</param>
    /// <param name="lookAgainIfADiscMoved">Once the build is over: the drives are looked at if a disc moved meanwhile.</param>
    internal BuildingTheDisc(
        IBuildDiscs builder,
        IMakeImages images,
        IFileSystem disk,
        IRemoveADiscFolder? remover,
        TheWork work,
        Func<bool> canMakeIt,
        Func<Refusal?> aChosenFileIsGone,
        Func<DiscProject> asAProject,
        Func<Medium> medium,
        Func<string> outputFolder,
        Func<string> label,
        Func<bool> wantsLegacyFileSystems,
        Func<IEnumerable<string>> theGames,
        Action started,
        Action forgetTheLastBurnAndSave,
        Func<Task> lookAgainIfADiscMoved)
    {
        _builder = builder;
        _images = images;
        _disk = disk;
        _remover = remover;
        _work = work;
        _canMakeIt = canMakeIt;
        _aChosenFileIsGone = aChosenFileIsGone;
        _asAProject = asAProject;
        _medium = medium;
        _outputFolder = outputFolder;
        _label = label;
        _wantsLegacyFileSystems = wantsLegacyFileSystems;
        _theGames = theGames;
        _started = started;
        _forgetTheLastBurnAndSave = forgetTheLastBurnAndSave;
        _lookAgainIfADiscMoved = lookAgainIfADiscMoved;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What the last build produced, or null when none has.</summary>
    public BuiltDiscs? Made { get; private set; }

    /// <summary>
    /// Something the image had to say that did not stop it, or null.
    /// </summary>
    public string? AboutTheImage { get; private set; }

    /// <summary>
    /// Whether the disc folders of what was just built are still there. Not
    /// after a build that kept only its images.
    /// </summary>
    public bool TheDiscFoldersWereKept { get; private set; } = true;

    /// <summary>
    /// What to tell somebody when a build has finished, and the folder to
    /// offer to open, or nothing when nothing was built.
    /// </summary>
    /// <remarks>
    /// Worded here so a test can read it. It named the disc folder whatever
    /// had become of it, and offered to open a folder that a build keeping
    /// only its image had just deleted.
    /// </remarks>
    public (string Words, string Folder)? WhatToSayOfWhatWasMade()
    {
        if (Made is not { Discs.Count: > 0 } made)
        {
            return null;
        }

        string disc = made.Discs[0].Folder;
        string beside = TheFolderThatHoldsThemAll(made.Discs);
        bool one = made.Discs.Count == 1;

        if (!TheDiscFoldersWereKept)
        {
            return (one ? "The disc image is ready in:" : $"All {made.Discs.Count} disc images are ready in:", beside);
        }

        return one
            ? ("The disc is ready in:", disc)
            : ($"All {made.Discs.Count} discs are ready in:", beside);
    }

    // The nearest folder every disc is somewhere inside. xniwo, 20 December
    // 2026, with a disc for each game: the folder named and opened was the
    // first game's, which holds one disc of however many were made. The
    // folder one above the first disc is right for a set, whose discs sit
    // side by side, and wrong when each disc is in a folder of its game.
    private static string TheFolderThatHoldsThemAll(IReadOnlyList<BuiltDisc> discs)
    {
        string first = discs[0].Folder;
        string holds = System.IO.Path.GetDirectoryName(first) ?? first;

        foreach (BuiltDisc disc in discs)
        {
            while (!IsInside(disc.Folder, holds))
            {
                // Discs with no folder in common, on two drives say: the
                // first one's own folder is the best there is to offer.
                if (System.IO.Path.GetDirectoryName(holds) is not { Length: > 0 } above)
                {
                    return System.IO.Path.GetDirectoryName(first) ?? first;
                }

                holds = above;
            }
        }

        return holds;
    }

    private static bool IsInside(string folder, string holds)
    {
        string under = holds.TrimEnd('\\', '/') + System.IO.Path.DirectorySeparatorChar;

        return folder.StartsWith(under, StringComparison.OrdinalIgnoreCase);
    }

    // What stops the build that is running, or nothing while none is.
    private CancellationTokenSource? _stopping;

    // Every image is made, and only what is no longer wanted is still to go.
    private bool _theDiscsAreMade;

    // A stopped build could not delete everything it had written.
    private bool _somethingStayed;

    /// <summary>
    /// Whether a build is running that can be stopped. The window shows Stop
    /// in place of Build it while this is so.
    /// </summary>
    /// <remarks>
    /// Only a build. A burn has its own way of being given up, at the drive,
    /// and stopping one half way leaves a disc that is spent.
    /// </remarks>
    public bool CanStopTheBuild => _stopping is { IsCancellationRequested: false };

    /// <summary>How the last stop went: what it took away, or what it could not. Null when nothing was stopped.</summary>
    public string? HowTheStopWent { get; private set; }

    /// <summary>
    /// What stopping the build would lose, asked before it is stopped.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The owner, 21 November 2026, forty minutes into a build with a game
    /// of 150 GB in it: "should there be a way to stop the build? That
    /// would of course delete everything that was created, with the
    /// previous warning, and if the user clicks yes the build stops and
    /// everything that was built is deleted." There was no way at all:
    /// the builder had always known how to stop when told, and nothing on
    /// the window ever told it.
    /// </para>
    /// <para>
    /// The likely answer is to stop, because that is what was just pressed.
    /// Shutting the question keeps building, so a press that was a mistake
    /// costs nothing, and stopping wears red because it deletes.
    /// </para>
    /// </remarks>
    public AQuestion? WhatStoppingWouldLose() =>
        CanStopTheBuild
            ? new AQuestion(
                "Stop the build, and delete what it has made so far?",
                "The disc folders and images this build has written are deleted, because a disc stopped part way "
                    + "is not a disc and looks like one. It cannot be picked up where it left off. Your games "
                    + "are not touched, and neither is anything else in the folder.",
                "Stop the build",
                "Keep building")
            {
                IfClosed = AnAnswer.TheOtherWay,
                ThrowsSomethingAway = AnAnswer.TheLikelyOne,
            }
            : null;

    /// <summary>
    /// Stops the build that is running. What it had written is taken away
    /// as it stops, and <see cref="HowTheStopWent"/> says how that went.
    /// </summary>
    public void StopTheBuild()
    {
        if (!CanStopTheBuild)
        {
            return;
        }

        _stopping!.Cancel();

        lock (_work.OneAtATime)
        {
            _work.Doing = "Stopping, and deleting what was built";
        }

        _work.Tell(nameof(TheWork.Doing));
        Tell(nameof(CanStopTheBuild));
    }

    public AQuestion? WhatBuildingHereReplaces()
    {
        if (!_canMakeIt())
        {
            return null;
        }

        // Wherever an earlier build of these games may have put them: at
        // the top, and in a folder for each game. All of it goes when this
        // build is made, so all of it is counted here.
        WhatAnEarlierBuildLeft there = WhatAnEarlierBuildLeft.In(
            _disk, _outputFolder(), _label(), _theGames());

        if (!there.IsThere)
        {
            return null;
        }

        bool one = there.Folders.Count + there.Images.Count == 1;

        return new AQuestion(
            "Build over the disc that is already in this folder?",
            $"{_outputFolder()} holds {there.InWords} from an earlier build. Building here deletes "
                + (one ? "it" : "them")
                + " and makes the disc again. To keep the earlier one, cancel and choose another folder.",
            "Build over it",
            "Cancel")
        {
            IfClosed = AnAnswer.TheOtherWay,
            ThrowsSomethingAway = AnAnswer.TheLikelyOne,
        };
    }

    public async Task MakeIt(CancellationToken ct = default)
    {
        // CanMakeIt is already false while a build is running, so this is the
        // whole of the guard. Saying it twice was two things to keep in step.
        if (!_canMakeIt())
        {
            return;
        }

        // Before anything starts, so a file moved since it was chosen is
        // named rather than met half way through a build.
        if (_aChosenFileIsGone() is Refusal gone)
        {
            _work.ItWentWrong = gone;
            _work.Tell(nameof(TheWork.ItWentWrong));
            return;
        }

        _work.IsWorking = true;
        Made = null;
        _work.ItWentWrong = null;
        AboutTheImage = null;
        TheDiscFoldersWereKept = true;

        // The line about the last burn is about discs this build is about to
        // replace, so it goes with the drive's note rather than staying under
        // a bar that has started again. The saved line goes the same way: the
        // build writes the same file again, so the sentence about the old
        // save is about to stop being the story.
        _forgetTheLastBurnAndSave();
        HowTheStopWent = null;
        _work.HowFar = 0;
        _work.Doing = "Starting";

        // Stopped by the Stop button, or by whoever called this and wants
        // it stopped: either is a stop.
        using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _stopping = stopping;
        _theDiscsAreMade = false;
        _somethingStayed = false;
        ct = stopping.Token;

        // What the image step has begun, and what the builder finished, for
        // a stop that comes after the folders are built.
        List<string> imagesBegun = [];
        BuiltDiscs? built = null;

        _started();
        Tell(nameof(CanStopTheBuild));
        Tell(nameof(HowTheStopWent));

        Progress<BuildProgress> saying = new(step =>
        {
            // A report can be in flight on another thread while the build
            // finishes. Looking at whether it is still running and then writing
            // afterwards is two steps, and the end can happen between them,
            // which leaves a finished build showing a bar stuck halfway. So the
            // looking and the writing happen together.
            bool worth;

            lock (_work.OneAtATime)
            {
                worth = _work.IsWorking;

                if (worth)
                {
                    _work.Doing = step.ToString();
                    _work.HowFar = step.OfSteps == 0 ? 0 : (double)step.Step / step.OfSteps;
                }
            }

            // Outside the lock: whoever is listening is not this class's
            // business, and a window that took a while to redraw would hold up
            // the build.
            if (worth)
            {
                _work.Tell(nameof(TheWork.Doing));
                _work.Tell(nameof(TheWork.HowFar));
            }
        });

        // Read on this thread, before the pool gets involved: the window's
        // thread is free while the build runs, so these can change mid-build,
        // and the build must be of what was on the window at the press.
        DiscProject project = _asAProject();
        Medium medium = _medium();
        string into = _outputFolder();

        // Looked for before anything is written, because afterwards this
        // build's own discs are there too and nothing tells the two apart.
        WhatAnEarlierBuildLeft before = WhatAnEarlierBuildLeft.In(
            _disk, into, project.Label, project.Games.Select(game => game.Name));

        try
        {
            // On the pool, not on this thread. The staging copy is
            // synchronous by design, and this is the thread the window is
            // drawn on: run here, pressing Build froze the window for the
            // whole copy, "Starting" was set and never painted, and the
            // first thing anybody saw was the image writer's report seconds
            // later, watched on 2026-11-09. The reports still land on this
            // thread, because the Progress above was made on it.
            switch (await Task.Run(() => _builder.Build(project, medium, into, saying, ct), CancellationToken.None))
            {
                case Outcome<BuiltDiscs>.Ok(BuiltDiscs made):
                    built = made;

                    // The folder is the disc and the image is the same disc as
                    // one file. Both, every time, because the folder is what
                    // somebody checks and the image is what they burn, and
                    // having to ask for the second one is a step nobody wants.
                    _work.ItWentWrong = await Images(made, imagesBegun, ct);
                    Made = made;
                    _theDiscsAreMade = _work.ItWentWrong is null;

                    // Only once every image is made, and only then: a
                    // folder deleted before its image was written would be
                    // a build that left nothing.
                    if (_work.ItWentWrong is null && project.Options.OnlyTheImage)
                    {
                        await LeaveOnlyTheImages(made);
                    }

                    // Only once this build is whole. Until then the earlier
                    // one is the only finished disc there is.
                    if (_work.ItWentWrong is null)
                    {
                        await ClearAwayWhatWasNotReplaced(before, made);
                    }

                    break;

                case Outcome<BuiltDiscs>.No stopped:
                    _work.ItWentWrong = stopped.Refusal;
                    break;
            }
        }
        catch (OperationCanceledException stopped)
        {
            // Not a failure. But what it had written is not a disc, so it
            // goes, and the line under the bar says that it went: somebody
            // who pressed stop knows why it stopped and not what became of
            // forty minutes of copying.
            List<string> stayed = [.. (stopped as ABuildThatWasStopped)?.LeftBehind ?? []];

            if (built is not null)
            {
                stayed.AddRange(await TakeAwayWhatWasBuilt(built, imagesBegun, into));
            }

            _somethingStayed = stayed.Count > 0;

            // Nothing was made: Made was emptied when the build began, and
            // is only filled once every image is written.
            HowTheStopWent = stayed.Count == 0
                ? "The build was stopped, and what it had written was deleted."
                : "The build was stopped. Something has these open, so they could not be deleted: "
                    + string.Join(", ", stayed) + ".";
        }
        finally
        {
            _stopping = null;

            lock (_work.OneAtATime)
            {
                _work.IsWorking = false;
                _work.Doing = string.Empty;
                _work.HowFar = 0;
            }

            _started();
            Tell(nameof(CanStopTheBuild));
            Tell(nameof(HowTheStopWent));
            Tell(nameof(Made));
            await _lookAgainIfADiscMoved();
        }
    }

    /// <summary>
    /// Makes an image of each disc that was built, and says what went wrong if
    /// anything did.
    /// </summary>
    /// <remarks>
    /// A worry from the image is kept, because the thing it has to say, that
    /// the older file systems were left off, is true of the disc somebody now
    /// holds and will not be said again.
    /// </remarks>
    private async Task<Refusal?> Images(BuiltDiscs made, List<string> begun, CancellationToken ct)
    {
        foreach (BuiltDisc disc in made.Discs)
        {
            ct.ThrowIfCancellationRequested();

            Progress<ImageProgress> saying = new(step =>
            {
                bool worth;

                lock (_work.OneAtATime)
                {
                    worth = _work.IsWorking;

                    if (worth)
                    {
                        _work.Doing = TheImageOf.BeingWritten(disc, step);
                        _work.HowFar = step.HowFar;
                    }
                }

                if (worth)
                {
                    _work.Tell(nameof(TheWork.Doing));
                    _work.Tell(nameof(TheWork.HowFar));
                }
            });

            string image = TheImageOf.That(disc);

            // Begun before it is made, so a stop in the middle of this one
            // takes it away with the ones that were finished.
            begun.Add(image);

            Outcome<MadeImage> one = await _images.Make(
                disc.Folder,
                image,
                disc.Label,
                _wantsLegacyFileSystems(),
                disc.Number,
                disc.OfDiscs,
                saying,
                ct);

            if (one is Outcome<MadeImage>.No stopped)
            {
                return stopped.Refusal;
            }

            if (((Outcome<MadeImage>.Ok)one).Value.Worry is string worry)
            {
                AboutTheImage = worry;
                Tell(nameof(AboutTheImage));
            }
        }

        return null;
    }

    /// <summary>
    /// Deletes the disc folders of a build whose images are all made.
    /// </summary>
    /// <remarks>
    /// A folder that will not go is not a failed build. The image is made
    /// and is what was asked for, so the folder is left and a line says so,
    /// in words that name it and say what to do.
    /// </remarks>
    private async Task LeaveOnlyTheImages(BuiltDiscs made)
    {
        if (_remover is not IRemoveADiscFolder remover)
        {
            return;
        }

        _work.Doing = "Deleting the disc folder";
        _work.Tell(nameof(TheWork.Doing));

        List<string> stayed = [];

        // On the pool: sixty gigabytes of files take a while to delete, and
        // this is the thread the window is drawn on.
        await Task.Run(() =>
        {
            foreach (BuiltDisc disc in made.Discs)
            {
                try
                {
                    remover.Remove(disc.Folder);
                }
                catch (Exception held) when (held is System.IO.IOException or UnauthorizedAccessException)
                {
                    stayed.Add(disc.Folder);
                }
            }
        });

        TheDiscFoldersWereKept = stayed.Count > 0;

        if (stayed.Count > 0)
        {
            string left = stayed.Count == 1
                ? $"The image is made, but {stayed[0]} could not be deleted because something has it open. "
                    + "Close whatever is using it and delete the folder by hand."
                : $"The images are made, but {stayed.Count} disc folders could not be deleted because something "
                    + $"has them open, {stayed[0]} among them. Close whatever is using them and delete them by hand.";

            AboutTheImage = AboutTheImage is null ? left : AboutTheImage + " " + left;
            Tell(nameof(AboutTheImage));
        }

        Tell(nameof(TheDiscFoldersWereKept));
    }

    /// <summary>
    /// Deletes what an earlier build left in this folder that this build did
    /// not write over: the discs of a longer set, the set that games now
    /// given a disc each used to share, and the folders of games that now
    /// share a set.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The window asks before a build over an earlier one and says building
    /// deletes it. It did so only by writing over it, so whatever the new
    /// build did not happen to write stayed: a set of five rebuilt as three
    /// kept discs four and five, with their images, and looked like a set of
    /// five to anybody who opened the folder.
    /// </para>
    /// <para>
    /// After this build and never before it. A build that is stopped or
    /// fails leaves the earlier one as it was, wherever it had not yet
    /// written.
    /// </para>
    /// <para>
    /// Something that will not go is not a failed build. The discs are made,
    /// and a line names what stayed and says what to do about it.
    /// </para>
    /// </remarks>
    private async Task ClearAwayWhatWasNotReplaced(WhatAnEarlierBuildLeft before, BuiltDiscs made)
    {
        WhatAnEarlierBuildLeft left = before.NotAmong(
            made.Discs.Select(disc => disc.Folder), made.Discs.Select(TheImageOf.That));

        if (!left.IsThere || _remover is not IRemoveADiscFolder remover)
        {
            return;
        }

        _work.Doing = "Deleting what the earlier build left";
        _work.Tell(nameof(TheWork.Doing));

        List<string> stayed = [];

        // On the pool, as every deleting here is: a disc folder is gigabytes.
        await Task.Run(() =>
        {
            foreach (string image in left.Images)
            {
                try
                {
                    remover.RemoveTheImage(image);
                }
                catch (Exception held) when (held is System.IO.IOException or UnauthorizedAccessException)
                {
                    stayed.Add(image);
                }
            }

            foreach (string folder in left.Folders)
            {
                try
                {
                    remover.Remove(folder);
                }
                catch (Exception held) when (held is System.IO.IOException or UnauthorizedAccessException)
                {
                    stayed.Add(folder);
                }
            }

            // A folder made for one game's discs, when nothing is left in
            // it. One this build wrote into is not empty, and stays.
            foreach (string above in left.OfOneGame)
            {
                remover.RemoveIfEmpty(above);
            }
        });

        if (stayed.Count == 0)
        {
            return;
        }

        string says = stayed.Count == 1
            ? $"An earlier build left {stayed[0]}, which could not be deleted because something has it open. "
                + "Close whatever is using it and delete it by hand."
            : $"An earlier build left {stayed.Count} things that could not be deleted because something has them "
                + $"open, {stayed[0]} among them. Close whatever is using them and delete them by hand.";

        AboutTheImage = AboutTheImage is null ? says : AboutTheImage + " " + says;
        Tell(nameof(AboutTheImage));
    }

    /// <summary>
    /// Takes away the disc folders a stopped build had finished and the
    /// images it had begun, for a stop that came while the images were
    /// being written. Says which it could not.
    /// </summary>
    /// <remarks>
    /// The project file stays. It is the recipe and not the disc, it is
    /// small, and it is how somebody builds the same thing again.
    /// </remarks>
    private async Task<List<string>> TakeAwayWhatWasBuilt(BuiltDiscs built, List<string> images, string into)
    {
        List<string> stayed = [];

        if (_remover is not IRemoveADiscFolder remover)
        {
            return stayed;
        }

        // On the pool: a disc folder of sixty gigabytes takes a while to
        // delete, and this is the thread the window is drawn on.
        await Task.Run(() =>
        {
            foreach (string image in images)
            {
                try
                {
                    remover.RemoveTheImage(image);
                }
                catch (Exception held) when (held is System.IO.IOException or UnauthorizedAccessException)
                {
                    stayed.Add(image);
                }
            }

            foreach (BuiltDisc disc in built.Discs)
            {
                try
                {
                    remover.Remove(disc.Folder);
                }
                catch (Exception held) when (held is System.IO.IOException or UnauthorizedAccessException)
                {
                    stayed.Add(disc.Folder);
                }
            }

            // A folder made for one game's discs, when nothing is left in it.
            foreach (string above in built.Discs
                         .Select(disc => System.IO.Path.GetDirectoryName(disc.Folder))
                         .Where(above => above is not null
                                         && !string.Equals(
                                             above.TrimEnd((char)92), into.TrimEnd((char)92), StringComparison.OrdinalIgnoreCase))
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .Cast<string>())
            {
                remover.RemoveIfEmpty(above);
            }
        });

        return stayed;
    }

    /// <summary>What the drive said about its own reporting, for the line under the bar.</summary>
    internal void TheDriveSaidAboutTheImage(string? said)
    {
        AboutTheImage = said;
        Tell(nameof(AboutTheImage));
    }

    /// <summary>Forgets what was made and what the image said, for a new disc. Says nothing.</summary>
    internal void ForgetWhatWasMade()
    {
        Made = null;
        AboutTheImage = null;
    }

    /// <summary>Says again what was made, after a run or a new disc.</summary>
    internal void TellWhatWasMade() => Tell(nameof(Made));

    /// <summary>Says again the line about the image, after a run or a new disc.</summary>
    internal void TellAboutTheImage() => Tell(nameof(AboutTheImage));

    /// <inheritdoc />
    /// <remarks>
    /// Not the Stop button's question, because what was pressed here is the
    /// cross and not Stop: the likely answer is to go on building, and a stop
    /// means the window goes as well.
    /// </remarks>
    public AQuestion? BeforeLeavingIt() =>
        CanStopTheBuild && !_theDiscsAreMade
            ? new AQuestion(
                "Stop the build and close?",
                "The disc is still being built. Closing stops the build and deletes the disc folders and images it has "
                    + "written so far. Your games are not touched, and neither is anything else in the folder.",
                "Keep building",
                "Stop and close")
            {
                IfClosed = AnAnswer.TheLikelyOne,
                ThrowsSomethingAway = AnAnswer.TheOtherWay,
            }
            : null;

    /// <inheritdoc />
    public bool IsEnding() => _stopping is { } running && (running.IsCancellationRequested || _theDiscsAreMade);

    /// <inheritdoc />
    public void LeaveIt() => StopTheBuild();

    /// <inheritdoc />
    /// <remarks>Nothing to take back: a build is stopped at once or not at all.</remarks>
    public void StayAfterAll()
    {
    }

    /// <inheritdoc />
    public bool EndedWithBadNews() => _work.ItWentWrong is not null || _somethingStayed;

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
