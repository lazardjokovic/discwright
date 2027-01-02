using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Burning: one disc, or a whole set one disc at a time, written, read back
/// and said how it came out. The Burn to a disc button, and what it does.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Somebody has built an image, or a set of
/// them, and wants them on real discs. They press Burn to a disc, and each
/// disc is written to the drive they picked or whichever is ready, read back
/// against what it should hold, and the window says how it came out. A set
/// is walked in order, asking for each blank, and keeps its place in case it
/// is stopped and picked up later.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The images in the output folder, which of
/// them are a set, whether Burn is live, how the last disc came out, how far
/// through a set the last burn got, and the line that says either. The
/// burn itself, from the press to the disc coming back.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The output folder, the disc's name and
/// what the last build made, asked of the screen. The burner, the disk and
/// the note a set leaves, from the machine. The drive picked, from the
/// drives, through a function the screen hands it. The work, to know whether
/// something else is running and to write what it is doing.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never builds an image and never
/// erases a disc on its own. Finding a drive ready to write, and erasing a
/// used one when a burn asks to, go through the settling the screen hands
/// both this and erasing. It never reaches into another area: what it tells
/// the drives, that a disc was just written or that they should look again,
/// and the blanks, that one was used, goes through functions the screen
/// hands it. As a burn starts and ends it says one thing back to the screen,
/// that it started, and the screen announces everything a run changes,
/// asking this for its part at the points it always did.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the last slice of
/// drives, blanks, burning and erasing, moved as it was with nothing it does
/// changed.
/// </para>
/// </remarks>
public sealed class BurningADisc : INotifyPropertyChanged, IRunThatCanBeLeft
{
    private readonly IBurnDiscs _burner;
    private readonly IFileSystem _disk;
    private readonly IKeepTheSetsPlace _setsPlace;
    private readonly Func<string, long> _howBigIs;
    private readonly SettlingOnADrive _settling;
    private readonly TheWork _work;
    private readonly Func<string> _label;
    private readonly Func<string> _outputFolder;
    private readonly Func<BuiltDiscs?> _made;
    private readonly Func<Recorder?> _theDrivePicked;
    private readonly Action<string, double> _say;
    private readonly Action _started;
    private readonly Action<string?> _aboutTheImage;
    private readonly Action<Recorder> _aBlankWasUsed;
    private readonly Action<string> _justWrittenTo;
    private readonly Func<Task> _lookAgainIfADiscMoved;

    /// <summary>Burning, handed what it writes with, what it reads, and what to say back.</summary>
    /// <param name="burner">What writes an image to a disc.</param>
    /// <param name="disk">The disk, to find the images in the output folder.</param>
    /// <param name="setsPlace">Where a set part way through keeps its place.</param>
    /// <param name="howBigIs">How big a file is.</param>
    /// <param name="settling">What finds a drive ready to write, and erases one when a burn asks.</param>
    /// <param name="reading">What reads a written disc back against what it should hold.</param>
    /// <param name="comingBack">What waits for a written disc to be read back in once its tray is shut.</param>
    /// <param name="work">Whether something is running, and where what it is doing and what went wrong are written.</param>
    /// <param name="label">The disc's name.</param>
    /// <param name="outputFolder">The folder the images are in.</param>
    /// <param name="made">What the last build made, or nothing.</param>
    /// <param name="theDrivePicked">The drive somebody picked, or nothing for whichever is ready.</param>
    /// <param name="say">One line about what is happening, and how far through it is.</param>
    /// <param name="started">As a burn starts and ends: the screen announces everything a run changes.</param>
    /// <param name="aboutTheImage">What the drive said about its own reporting, for the line under the bar.</param>
    /// <param name="aBlankWasUsed">A disc was written to: one blank fewer. Handed the drive as it was, blank in it, before the burn.</param>
    /// <param name="justWrittenTo">The drive holding the disc just written.</param>
    /// <param name="lookAgainIfADiscMoved">Once the burn is over: the drives are looked at if a disc moved meanwhile.</param>
    internal BurningADisc(
        IBurnDiscs burner,
        IFileSystem disk,
        IKeepTheSetsPlace setsPlace,
        Func<string, long> howBigIs,
        SettlingOnADrive settling,
        ReadingBackWhatWasWritten reading,
        WaitingForTheDiscToComeBack comingBack,
        TheWork work,
        Func<string> label,
        Func<string> outputFolder,
        Func<BuiltDiscs?> made,
        Func<Recorder?> theDrivePicked,
        Action<string, double> say,
        Action started,
        Action<string?> aboutTheImage,
        Action<Recorder> aBlankWasUsed,
        Action<string> justWrittenTo,
        Func<Task> lookAgainIfADiscMoved)
    {
        _burner = burner;
        _disk = disk;
        _setsPlace = setsPlace;
        _howBigIs = howBigIs;
        _settling = settling;
        _reading = reading;
        _comingBack = comingBack;
        _work = work;
        _label = label;
        _outputFolder = outputFolder;
        _made = made;
        _theDrivePicked = theDrivePicked;
        _say = say;
        _started = started;
        _aboutTheImage = aboutTheImage;
        _aBlankWasUsed = aBlankWasUsed;
        _justWrittenTo = justWrittenTo;
        _lookAgainIfADiscMoved = lookAgainIfADiscMoved;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // What ends the burn that is running, or nothing while none is.
    private CancellationTokenSource? _stopping;

    // How far it is, for closing the window: see WhatClosingABurnAsks.
    private HowFarABurnIs _howFar;

    // Which disc of a set it is at, or nothing for a disc on its own, and how
    // many of the set are written and checked.
    private WhichDisc.OfASet? _at;
    private int _done;

    // Somebody is leaving, and the disc in the drive is the last of this run.
    private bool _noMoreAfterThisOne;

    /// <summary>
    /// Reading a disc back against the right thing, once it is written.
    /// </summary>
    /// <remarks>
    /// Out here for the same reason as the settling: the only way in was to
    /// burn a disc, and the choice it makes was written twice in this file.
    /// </remarks>
    private readonly ReadingBackWhatWasWritten _reading;

    /// <summary>
    /// Waiting for a written disc to be read back in once its tray is shut,
    /// and saying so while it takes.
    /// </summary>
    private readonly WaitingForTheDiscToComeBack _comingBack;

    /// <summary>The images sitting in the output folder.</summary>
    public IReadOnlyList<string> TheImages { get; private set; } = [];

    /// <summary>
    /// The images of the one set the last build made, in the order its discs
    /// are burned, or nothing when it made no set.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A set is the discs that continue one another, and only those. The
    /// window took any build with more than one disc for a set, so several
    /// games that each got a disc of their own were walked as "disc 1 of 3,
    /// disc 2 of 3", and from the second disc on each was read back against
    /// the first game's folder and called wrong. Here rather than in the
    /// window, where that decision could not be tested.
    /// </para>
    /// <para>
    /// Discs that stand alone are burned one at a time, chosen from whatever
    /// images are in the folder, which is the ordinary way to burn one disc.
    /// </para>
    /// <para>
    /// <strong>When this sitting built nothing, the folder answers.</strong>
    /// Opening a finished project and pressing Burn is the ordinary way to
    /// finish a set, and it got one image at a time from a list that did not
    /// say which were done, with the note beside the discs never offered. The
    /// images in the folder that are named as this disc's set, 1 upwards with
    /// no gap, are the set.
    /// </para>
    /// </remarks>
    public IReadOnlyList<string> TheSetToBurn =>
        _made() is null
            ? TheImageOf.TheSetAmong(TheImages, _label())
            : [.. _made()!.Discs.Where(disc => disc.OfDiscs > 1).OrderBy(disc => disc.Number).Select(TheImageOf.That)];

    /// <summary>
    /// Whether there is anything to burn.
    /// </summary>
    /// <remarks>
    /// An image on disk is the only thing worth checking here. Whether a
    /// recorder exists and what is in it is asked at the moment of pressing,
    /// because a disc can be put in after the window opened, and asking the
    /// burning service on every keystroke would make the whole window crawl.
    /// </remarks>
    public bool CanBurn => TheImages.Count > 0 && !_work.IsWorking;

    /// <summary>What reading the last burned disc back found, or null.</summary>
    public DiscCheck? HowTheDiscCameOut { get; private set; }

    /// <summary>How far through a set the last burn got, or null.</summary>
    public TheSetSoFar? HowTheSetWent { get; private set; }

    /// <summary>
    /// How the last burn came out, in one line that stays on the window, or
    /// nothing when no disc has been burned since the window last changed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It used to arrive in a message box and be gone at OK, and it is the
    /// one sentence somebody holding the disc wants to look at twice.
    /// Everything else the window has to say is a quiet line that stays, and
    /// this is the line that most deserved to.
    /// </para>
    /// <para>
    /// A set's sentence over a single disc's, because the set's is about all
    /// of them and already carries the disc that stopped it. While a set is
    /// still being written the last disc's own result shows, so the line
    /// under the bar says how disc 1 came out while disc 2 writes.
    /// </para>
    /// </remarks>
    public string HowTheBurnWent =>
        HowTheSetWent?.InWords ?? HowTheDiscCameOut?.InWords ?? string.Empty;

    /// <summary>
    /// Whether that line is bad news, so the window can colour it the way it
    /// colours a disc of the wrong size. A disc that could not be checked at
    /// all is a refusal, not this.
    /// </summary>
    public bool TheBurnWentBadly =>
        HowTheSetWent is TheSetSoFar set ? !set.Whole : HowTheDiscCameOut is { Good: false };

    /// <summary>
    /// Writes an image to a disc, and reads the disc back afterwards.
    /// </summary>
    /// <param name="image">Which image, out of whatever is in the folder.</param>
    /// <param name="chooseADrive">
    /// Asked only when more than one drive is ready, because choosing for
    /// somebody is how a disc ends up written in the wrong one.
    /// </param>
    /// <param name="whichToErase">
    /// Asked only when nothing is ready and an erase would fix it, and given
    /// every disc that an erase would fix. With one there is a question to
    /// answer; with two there is a choice to make, and neither is a decision to
    /// take on somebody's behalf. Answering with nothing erases nothing.
    /// </param>
    /// <param name="shutTheTray">
    /// Called after the disc is ejected, to get it back in so it can be read.
    /// It answers whether the disc came back.
    /// </param>
    public async Task BurnIt(
        string image,
        Func<IReadOnlyList<Recorder>, Task<Recorder?>> chooseADrive,
        Func<IReadOnlyList<Recorder>, Task<Recorder?>> whichToErase,
        Func<Recorder, Task<bool>> shutTheTray,
        CancellationToken ct = default)
    {
        if (_work.IsWorking)
        {
            return;
        }

        _work.IsWorking = true;
        _work.ItWentWrong = null;
        HowTheDiscCameOut = null;
        HowTheSetWent = null;
        _work.Doing = "looking at the drives";
        _work.HowFar = 0;
        _started();

        using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(ct);
        ct = Begin(stopping, null);

        try
        {
            // A drive chosen in the window is the answer, so nothing is asked.
            Recorder? onto = _theDrivePicked() is Recorder picked
                ? TheDriveIn(await _settling.OnThatOne(
                    picked.Drive, _howBigIs(image), whichToErase, ct))
                : TheDriveIn(await _settling.OnWhicheverIsReady(
                    _howBigIs(image), chooseADrive, whichToErase, ct));

            if (onto is null)
            {
                return;
            }

            Progress<BurnProgress> saying = new(step => _say(step.ToString(), step.HowFar ?? 0));

            switch (await Write(image, onto, saying, ct))
            {
                case Outcome<BurnedDisc>.No stopped:
                    _work.ItWentWrong = stopped.Refusal;
                    return;

                case Outcome<BurnedDisc>.Ok(BurnedDisc burned):
                    _aboutTheImage(burned.AboutTheReporting);
                    _aBlankWasUsed(onto);

                    // Written is not the same as readable. The drive ejected so
                    // that whatever reads it next sees a freshly mounted volume.
                    _say("waiting for the disc to come back", 0);

                    bool isShut = await shutTheTray(onto);

                    // Told to stop while the tray was asked about: a disc that
                    // is not checked is then what was asked for.
                    ct.ThrowIfCancellationRequested();

                    if (!isShut
                        || await _comingBack.For(onto, said => _say(said, 0), ct) is null)
                    {
                        _work.ItWentWrong = Refusals.TheDiscWasNotChecked(onto.Drive);
                        return;
                    }

                    await HowTheDiscCameBack(onto, new WhichDisc.TheImageCalled(image), ct);

                    // A disc burned on its own counts towards the set too.
                    //
                    // Only walking a set from the beginning ever moved the
                    // note on, so finishing one over two evenings left it
                    // saying the last disc was still to do however well that
                    // disc read back. Lazar hit exactly that: disc 2 verified
                    // against its own checksums and the note beside it went
                    // on saying "to do".
                    if (HowTheDiscCameOut is { Good: true })
                    {
                        TickThatDiscOff(image);
                    }

                    break;
            }
        }
        catch (OperationCanceledException)
        {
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
            await _lookAgainIfADiscMoved();
        }
    }

    /// <summary>The smallest size that image burns to, for asking for the next blank.</summary>
    public Medium? TheSmallestSizeFor(string image) =>
        _howBigIs(image) is > 0 and long bytes ? Media.TheSmallestFor(bytes) : null;

    /// <summary>
    /// Writes a whole set, one disc at a time, in order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>A set is only a set once every disc is written</strong>, and the
    /// things most likely to go wrong are burning them out of order and losing
    /// count. So this walks them: disc 1, then ask, disc 2, then ask.
    /// </para>
    /// <para>
    /// <strong>The drive is settled once, before the first disc.</strong> A set
    /// that wanders between two writers is a set whose discs were written by
    /// two different lasers at two different speeds.
    /// </para>
    /// <para>
    /// <strong>A disc that does not read back stops the walk.</strong> Disc 2
    /// is no use at all if disc 1 came out wrong, and carrying on would spend
    /// the rest of somebody's blanks on a set that is already broken.
    /// </para>
    /// </remarks>
    /// <param name="theNextBlankPlease">
    /// Asked between discs, to take the one just written out and put a blank
    /// in. Answering no stops the walk where it is, which is a decision and not
    /// a failure.
    /// </param>
    /// <param name="carryOnFromDisc">
    /// Asked once, at the start, when the note beside the discs says some of
    /// them are already written: carry on from that disc, or start again from
    /// the first. Never decided here, because a note saying a disc was written
    /// and checked is not the same as that disc still being in the room.
    /// </param>
    public async Task BurnTheSet(
        IReadOnlyList<string> images,
        Func<IReadOnlyList<Recorder>, Task<Recorder?>> chooseADrive,
        Func<IReadOnlyList<Recorder>, Task<Recorder?>> whichToErase,
        Func<Recorder, Task<bool>> shutTheTray,
        Func<int, int, Recorder, Task<bool>> theNextBlankPlease,
        Func<int, int, Task<bool>> carryOnFromDisc,
        CancellationToken ct = default)
    {
        if (_work.IsWorking || images.Count == 0)
        {
            return;
        }

        _work.IsWorking = true;
        _work.ItWentWrong = null;
        HowTheDiscCameOut = null;
        HowTheSetWent = null;
        _started();

        using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(ct);
        ct = Begin(stopping, new WhichDisc.OfASet(1, images.Count));

        int written = 0;
        int broughtForward = 0;
        string? stopped = null;

        try
        {
            // What is beside the discs now, which is what decides whether a
            // note left there before is still about this set.
            NotedImage[] now =
            [
                .. images.Select(each => new NotedImage(
                    System.IO.Path.GetFileName(each), _howBigIs(each)))
            ];

            // Asked before a drive is settled. Somebody who is about to carry
            // on from disc 3 should not have to answer questions about which
            // drive first, and the disc that has to fit in it is disc 3's.
            TheNoteBesideTheDiscs? note = TheNoteBesideTheDiscs.Read(
                _setsPlace.WhatItSays(_outputFolder()));

            if (note is not null
                && note.PartWayThrough
                && note.Matches(_label(), now)
                && await carryOnFromDisc(note.CarryOnFrom, images.Count))
            {
                broughtForward = note.Written;
                written = broughtForward;
                _done = written;
                _at = new WhichDisc.OfASet(written + 1, images.Count);
            }

            // Once, before the first disc this run writes, and not at all
            // when the window already says which drive.
            Recorder? drive = _theDrivePicked() is Recorder picked
                ? TheDriveIn(await _settling.OnThatOne(
                    picked.Drive, _howBigIs(images[broughtForward]), whichToErase, ct))
                : TheDriveIn(await _settling.OnWhicheverIsReady(
                    _howBigIs(images[broughtForward]), chooseADrive, whichToErase, ct));

            if (drive is null)
            {
                stopped = _work.ItWentWrong?.Headline ?? "no drive was chosen";
                return;
            }

            for (int at = broughtForward; at < images.Count; at++)
            {
                ct.ThrowIfCancellationRequested();

                // Which disc of how many, said the same way by every line
                // below it, the ones about writing and the ones about reading
                // it back. The window has nothing else telling somebody where
                // in the half hour they are.
                WhichDisc.OfASet where = new(at + 1, images.Count);

                // The disc before this one is written and checked, which is
                // what somebody who closed the window was waiting for.
                if (_noMoreAfterThisOne)
                {
                    stopped = ItWasStopped;
                    return;
                }

                _howFar = HowFarABurnIs.NotWriting;
                _at = where;

                // The first disc this run writes goes into the drive that was
                // just settled, whether that is disc 1 or disc 3. It is the
                // ones after it that need somebody to swap.
                if (at > broughtForward)
                {
                    _say(where.WaitingForABlank, 0);

                    if (!await theNextBlankPlease(where.Number, where.OfThem, drive))
                    {
                        stopped = ct.IsCancellationRequested ? ItWasStopped : "nobody put the next blank in";
                        return;
                    }

                    // Asked again, because what is in that drive has changed:
                    // the disc just written came out and something else went
                    // in, and it may not be blank.
                    switch (await _settling.OnThatOne(
                        drive.Drive, _howBigIs(images[at]), whichToErase, ct))
                    {
                        case Outcome<Recorder>.Ok(Recorder next):
                            drive = next;
                            break;

                        // Nobody was asked which drive, so there is no answer
                        // here but the disc taking it or a refusal saying why
                        // not. The sentence somebody reads is the refusal's
                        // own, which names the drive and the disc in it.
                        case Outcome<Recorder>.No refused:
                            _work.ItWentWrong = refused.Refusal;
                            stopped = refused.Refusal.Headline;
                            return;
                    }
                }

                _say(where.InWords, 0);

                Progress<BurnProgress> saying = new(step =>
                    _say(where.Saying(step.ToString()), step.HowFar ?? 0));

                switch (await Write(images[at], drive, saying, ct))
                {
                    case Outcome<BurnedDisc>.No refused:
                        _work.ItWentWrong = refused.Refusal;
                        stopped = refused.Refusal.Headline;
                        return;
                }

                // Written, so a blank of that size is gone, however the
                // disc reads back.
                _aBlankWasUsed(drive);

                // Said before the tray, which may wait for a hand, so the
                // window stops repeating the last thing the burn reported.
                // It said "flushing the drive's buffer" for ten minutes on an
                // older laptop while this went on.
                _say(where.Saying("waiting for the disc to come back"), 0);

                bool isShut = await shutTheTray(drive);
                ct.ThrowIfCancellationRequested();

                if (!isShut
                    || await _comingBack.For(drive, said => _say(where.Saying(said), 0), ct) is null)
                {
                    _work.ItWentWrong = Refusals.TheDiscWasNotChecked(drive.Drive);
                    stopped = "the disc could not be read back";
                    return;
                }

                await HowTheDiscCameBack(drive, where, ct);

                // Disc 2 is no use at all if disc 1 came out wrong.
                if (HowTheDiscCameOut is not DiscCheck came || !came.Good)
                {
                    stopped = HowTheDiscCameOut?.InWords ?? "the disc did not read back";
                    return;
                }

                written++;
                _done = written;

                // After the disc was read back, and never before it. A note
                // written on the way in would count a coaster as done, and the
                // whole point of the note is that it gets believed later.
                KeepThePlace(now, written);
            }
        }
        catch (OperationCanceledException)
        {
            stopped = ItWasStopped;
        }
        finally
        {
            HowTheSetWent = new TheSetSoFar(written, images.Count, stopped, broughtForward);

            _stopping = null;

            lock (_work.OneAtATime)
            {
                _work.IsWorking = false;
                _work.Doing = string.Empty;
                _work.HowFar = 0;
            }

            TellHowTheBurnWent();
            _started();
            await _lookAgainIfADiscMoved();
        }
    }

    private const string ItWasStopped = "it was stopped";

    // A run begins: where it is, for closing the window, and what stops it.
    private CancellationToken Begin(CancellationTokenSource stopping, WhichDisc.OfASet? at)
    {
        _stopping = stopping;
        _howFar = HowFarABurnIs.NotWriting;
        _noMoreAfterThisOne = false;
        _done = 0;
        _at = at;

        return stopping.Token;
    }

    /// <summary>Writes one disc, and keeps that it is being written, which nothing can stop.</summary>
    /// <remarks>
    /// Windows writes a disc in one call that does not come back until the
    /// drive has finished, so being told to stop has to be heard before it.
    /// </remarks>
    private async Task<Outcome<BurnedDisc>> Write(
        string image, Recorder onto, IProgress<BurnProgress> saying, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _howFar = HowFarABurnIs.Writing;

        Outcome<BurnedDisc> came = await _burner.Burn(image, onto, saying, ct);
        _howFar = HowFarABurnIs.Checking;

        return came;
    }

    /// <summary>
    /// Moves the note beside the discs on by one, after a disc burned on its
    /// own read back clean.
    /// </summary>
    /// <remarks>
    /// Only a note that still describes the images sitting there now, by the
    /// same rule the walk through uses to decide whether to believe one. A
    /// note about some earlier build of the set is already ignored for
    /// carrying on, and writing to it would make it look current.
    /// </remarks>
    private void TickThatDiscOff(string image)
    {
        if (_outputFolder().Length == 0)
        {
            return;
        }

        NotedImage[] now =
        [
            .. TheImages.Select(each => new NotedImage(
                System.IO.Path.GetFileName(each), _howBigIs(each)))
        ];

        TheNoteBesideTheDiscs? note = TheNoteBesideTheDiscs.Read(
            _setsPlace.WhatItSays(_outputFolder()));

        if (note is null || !note.Matches(_label(), now))
        {
            return;
        }

        if (note.WithThatOneDone(System.IO.Path.GetFileName(image)) is TheNoteBesideTheDiscs moved)
        {
            _setsPlace.Leave(_outputFolder(), moved.AsText());
        }
    }

    /// <summary>
    /// Leaves the note saying how far the set has got.
    /// </summary>
    private void KeepThePlace(IReadOnlyList<NotedImage> images, int written) =>
        _setsPlace.Leave(
            _outputFolder(),
            new TheNoteBesideTheDiscs(_label(), images, written).AsText());

    /// <summary>
    /// The drive out of an answer, having kept the refusal when there is one.
    /// </summary>
    /// <remarks>
    /// Nothing to show for a question answered with no drive, which is a
    /// decision somebody took and not a thing that went wrong. A refusal is
    /// kept rather than shown here, because every caller is inside a build
    /// whose end tells the window about it.
    /// </remarks>
    private Recorder? TheDriveIn(Settled settled)
    {
        if (settled is Settled.No refused)
        {
            _work.ItWentWrong = refused.Why;
        }

        return (settled as Settled.ThisOne)?.Drive;
    }

    /// <inheritdoc cref="TheDriveIn(Settled)"/>
    /// <remarks>
    /// The same thing for a drive somebody already named, where there is no
    /// question to answer with no drive and so no third answer to handle.
    /// </remarks>
    private Recorder? TheDriveIn(Outcome<Recorder> settled)
    {
        if (settled is Outcome<Recorder>.No refused)
        {
            _work.ItWentWrong = refused.Refusal;
        }

        return settled is Outcome<Recorder>.Ok(Recorder ready) ? ready : null;
    }

    /// <summary>
    /// Reads the disc back and says how it came out, or says that nobody can
    /// speak for it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Both ways in land here: a disc burned on its own, known by the image it
    /// came from, and a disc of a set, known by its number. What differs
    /// between them is in <see cref="WhichDisc"/> and nowhere else.
    /// </para>
    /// <para>
    /// <strong>It announces either way.</strong> The half of this that read a
    /// disc of a set against the list the disc carries set the answer and said
    /// nothing, so a window showing the previous disc's result went on showing
    /// it. Nothing caught that, because nothing can press Burn.
    /// </para>
    /// </remarks>
    private async Task HowTheDiscCameBack(Recorder onto, WhichDisc which, CancellationToken ct)
    {
        // Written, and back in the drive: see TheDrives.JustWrittenTo.
        _justWrittenTo(onto.Drive);

        switch (await _reading.HowItCameOut(onto, which, _made(), ct))
        {
            case Outcome<DiscCheck>.Ok(DiscCheck how):
                HowTheDiscCameOut = how;
                break;

            case Outcome<DiscCheck>.No refused:
                // The disc is written, and that is all that can honestly be
                // said about it.
                HowTheDiscCameOut = null;
                _work.ItWentWrong = refused.Refusal;
                break;
        }

        TellHowTheBurnWent();
    }

    /// <summary>
    /// Says that how the last burn came out has changed, in all four of the
    /// ways the window reads it: the two records, the line and its colour.
    /// </summary>
    /// <remarks>
    /// One place, because the line follows two records and whichever of them
    /// moves, the line has moved. Said from every start and every end through
    /// <see cref="Started"/>, and from the middle of a set when a disc has
    /// just been read back, which is the one change that happens between.
    /// </remarks>
    internal void TellHowTheBurnWent()
    {
        Tell(nameof(HowTheDiscCameOut));
        Tell(nameof(HowTheSetWent));
        Tell(nameof(HowTheBurnWent));
        Tell(nameof(TheBurnWentBadly));
    }

    /// <summary>
    /// What images are sitting in the output folder.
    /// </summary>
    /// <remarks>
    /// Looked at whenever the folder box changes, which is every keystroke,
    /// so only the folder itself is read and never what is under it: the
    /// images are written straight into it. Reading everything under it made
    /// typing <c>C:\</c> walk the whole drive on the window's thread.
    /// </remarks>
    internal void LookForImages()
    {
        TheImages = _outputFolder().Length > 0 && _disk.FolderExists(_outputFolder())
            ?
            [
                .. _disk.ListHere(_outputFolder()).Files
                    .Where(file => file.RelativePath.EndsWith(".iso", StringComparison.OrdinalIgnoreCase))
                    .Select(file => System.IO.Path.Combine(_outputFolder(), file.RelativePath))
                    .Order(StringComparer.OrdinalIgnoreCase)
            ]
            : [];

        Tell(nameof(TheImages));
        Tell(nameof(CanBurn));

        // Which of them are a set follows the list, and follows the name, so
        // it is said again from Told as well.
        Tell(nameof(TheSetToBurn));
    }

    /// <summary>Forgets how the last disc and the last set came out, for a build or a new disc. Says nothing.</summary>
    internal void ForgetHowTheLastBurnWent()
    {
        HowTheDiscCameOut = null;
        HowTheSetWent = null;
    }

    /// <summary>Forgets the images found, for a new disc. Says nothing.</summary>
    internal void ForgetTheImages() => TheImages = [];

    /// <summary>Says again which images are a set, after the name or what was built moved it.</summary>
    internal void TellTheSet() => Tell(nameof(TheSetToBurn));

    /// <summary>Says again whether Burn is live, after a run started or stopped.</summary>
    internal void TellCanBurn() => Tell(nameof(CanBurn));

    /// <summary>Says again the images found, after they were forgotten.</summary>
    internal void TellTheImages() => Tell(nameof(TheImages));

    /// <summary>Says again how the last disc and the last set came out, after they were forgotten.</summary>
    internal void TellHowTheDiscAndTheSetCameOut()
    {
        Tell(nameof(HowTheDiscCameOut));
        Tell(nameof(HowTheSetWent));
    }

    /// <inheritdoc />
    public AQuestion? BeforeLeavingIt() =>
        _stopping is { IsCancellationRequested: false }
            ? WhatClosingABurnAsks.At(_settling.IsErasing ? HowFarABurnIs.Erasing : _howFar, _at, _done)
            : null;

    /// <inheritdoc />
    public bool IsEnding() => _stopping is { IsCancellationRequested: true };

    /// <inheritdoc />
    /// <remarks>
    /// A disc being written is finished and checked, because stopping it would
    /// ruin it and a disc nobody checked is a blank spent on a doubt. Anything
    /// else ends now.
    /// </remarks>
    public void LeaveIt()
    {
        if (_howFar == HowFarABurnIs.Writing)
        {
            _noMoreAfterThisOne = true;
            return;
        }

        _stopping?.Cancel();
    }

    /// <inheritdoc />
    public void StayAfterAll() => _noMoreAfterThisOne = false;

    /// <inheritdoc />
    /// <remarks>
    /// The disc's own result and not the line about the set, which is bad news
    /// about every set that is not whole, also one somebody chose to leave.
    /// </remarks>
    public bool EndedWithBadNews() => _work.ItWentWrong is not null || HowTheDiscCameOut is { Good: false };

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
