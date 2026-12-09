using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using DiscWright.Core;
using DiscWright.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The drives as the window sees them: which writers there are, which one
/// somebody picked, what the discs in them have to say about the size
/// chosen, and whether a tray will need a hand.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Before anything is pressed, somebody can
/// see which drive will be written to, choose another, read that the disc in
/// it is a CD when a DVD is planned, and know whether they have to stay in
/// the room to push a tray. Looked at when the window opens and whenever a
/// disc goes in or comes out, and nowhere else.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The writers found at the last look, the one
/// picked, what each said about shutting its own tray, the drive holding the
/// disc just written, the line about the discs in the drives and the line
/// about the trays, and whether a disc moved while something was running.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The drives and their trays, through the
/// two it is handed, always off the thread the window is drawn on. From the
/// screen: the size chosen, whether somebody has settled it, and whether
/// something is running, from the work.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never writes to a drive, never
/// erases one and never reads a disc back: burning and erasing are the
/// screen's until they move, and they tell this which drive was just
/// written. It never looks at a drive while something runs, only remembers
/// that a disc moved and looks once the run is over. It never chooses the
/// size against a person. When the drives suggest one it hands it to the
/// screen, which takes it only while nobody has chosen. After a look it says
/// two things back: the list changed, so the erase button is judged again,
/// and, last, the drives changed, so the plan is made again. It never reaches
/// into another area.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the second slice of
/// drives, blanks, burning and erasing, moved as it was with nothing it does
/// changed.
/// </para>
/// </remarks>
public sealed class TheDrives : INotifyPropertyChanged
{
    private readonly IFindRecorders _finder;
    private readonly IWorkTheTray _tray;
    private readonly TheWork _work;
    private readonly Func<Medium> _theSize;
    private readonly Func<bool> _theSizeIsSettled;
    private readonly Action<Medium> _theDrivesSayTheSize;
    private readonly Action _theListChanged;
    private readonly Action _theDrivesChanged;
    private readonly Action<string> _afterSaying;

    /// <summary>The drives, handed what they need to look and what to say back.</summary>
    /// <param name="finder">What says which writers are on the machine.</param>
    /// <param name="tray">What asks a drive whether it shuts its own tray.</param>
    /// <param name="work">Whether something is running, so no drive is asked while one is at work.</param>
    /// <param name="theSize">The size chosen on the window.</param>
    /// <param name="theSizeIsSettled">Whether somebody chose the size, or asked for it to follow what is on the window.</param>
    /// <param name="theDrivesSayTheSize">The size the discs in the drives suggest, while nobody has settled one.</param>
    /// <param name="theListChanged">After a look replaced the list: the erase button is judged again.</param>
    /// <param name="theDrivesChanged">Last, after a look: the plan is made again.</param>
    /// <param name="afterSaying">After each thing said, with its name, so the screen can look at its amber lines again.</param>
    internal TheDrives(
        IFindRecorders finder,
        IWorkTheTray tray,
        TheWork work,
        Func<Medium> theSize,
        Func<bool> theSizeIsSettled,
        Action<Medium> theDrivesSayTheSize,
        Action theListChanged,
        Action theDrivesChanged,
        Action<string> afterSaying)
    {
        _finder = finder;
        _tray = tray;
        _work = work;
        _theSize = theSize;
        _theSizeIsSettled = theSizeIsSettled;
        _theDrivesSayTheSize = theDrivesSayTheSize;
        _theListChanged = theListChanged;
        _theDrivesChanged = theDrivesChanged;
        _afterSaying = afterSaying;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _lookingAtTheDrives;

    private Recorder? _theDrive;

    private IReadOnlyList<Recorder> _lastSeen = [];

    /// <summary>
    /// The drive that holds the disc just written, until a look at the drives
    /// finds it empty or holding a blank.
    /// </summary>
    /// <remarks>
    /// A disc just written is read only, so the line under the size said "The
    /// disc in D: is a DVD-ROM, read only" the moment a burn had gone well,
    /// in amber, about the very disc the window had just made. The owner saw
    /// it after the real three-DVD set on 25 November 2026. That disc is not
    /// a blank somebody has put in by mistake, so it is not worth a word.
    /// </remarks>
    private string? _justWritten;

    /// <summary>
    /// What each drive said about shutting its own tray, by letter.
    /// </summary>
    /// <remarks>
    /// Remembered because the answer costs a call to the drive and belongs
    /// nowhere near the thread the window is drawn on, and because it is
    /// about the drive rather than about the disc in it: D: shuts its own
    /// tray and the Blu-ray writer here never does, whatever is loaded.
    /// Keeping it means choosing a different drive can narrow the warning
    /// straight away instead of waiting for the next disc to go in.
    /// </remarks>
    private Dictionary<string, bool> _traysThatShut = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether a disc went in or out while something was running.</summary>
    private bool _aDiscMovedMeanwhile;

    /// <summary>
    /// Every writer on the machine, as of the last look.
    /// </summary>
    /// <remarks>
    /// For choosing one BEFORE pressing burn. Being asked in the middle of a
    /// burn is being asked at the worst moment: the question arrives after
    /// somebody has walked away, and on a machine with two writers the answer
    /// decides whether the run needs a hand at all.
    /// </remarks>
    public IReadOnlyList<Recorder> Drives { get; private set; } = [];

    /// <summary>
    /// The one to write to, or nothing to let it work that out.
    /// </summary>
    /// <remarks>
    /// Nothing is the right default. A machine with one writer has no question
    /// to answer, and asking somebody to pick the only drive they own is a
    /// decision shaped like a chore.
    /// </remarks>
    public Recorder? TheDrive
    {
        get => _theDrive;
        set
        {
            _theDrive = value;
            Tell(nameof(TheDrive));
            SayWhatTheTraysNeed();

            // The sentence under the size is about the drive being written
            // to, so choosing a different drive asks it again. Off what was
            // last seen rather than off the drives themselves: this is the
            // thread the window is drawn on, and asking a drive that has
            // spun down costs seconds of a window that has stopped moving.
            SayWhatIsInTheDrives();
        }
    }

    /// <summary>
    /// What is worth saying about trays, or nothing when no drive needs a hand.
    /// </summary>
    /// <remarks>
    /// Said before anything is written, because the point of saying it is that
    /// somebody can decide whether to stay in the room.
    /// </remarks>
    public string AboutTheTray { get; private set; } = string.Empty;

    /// <summary>
    /// Whether what is in the drives is a different size from the one chosen.
    /// </summary>
    /// <remarks>
    /// For the window to pick an ink with. It is a worry and never a refusal:
    /// somebody planning a DVD with last week's CD still in the drive is doing
    /// something perfectly ordinary, and the disc gets built for what was asked
    /// for either way.
    /// </remarks>
    public bool TheDiscIsADifferentSize { get; private set; }

    /// <summary>
    /// What the discs in the drives have to say about that size, or nothing
    /// when they have nothing to say.
    /// </summary>
    public string AboutTheDiscInTheDrive { get; private set; } = string.Empty;

    /// <summary>
    /// Everything worth knowing about the drives, for the picker to hover
    /// with: what it does when nobody chooses, and any tray that needs a push.
    /// </summary>
    /// <remarks>
    /// The tray warning had a line of its own and that was still a line, on a
    /// window where every row was being counted. It belongs on the picker:
    /// the warning is about a drive, the picker is where a drive is chosen,
    /// and hovering it is where somebody already goes to ask what the drives
    /// are doing.
    ///
    /// Nothing is lost by moving it. A burn stops and asks when a tray needs
    /// a push, so the fact still reaches whoever is standing there, and this
    /// is the part that reaches them beforehand.
    /// </remarks>
    public string WhatTheDrivesAreDoing =>
        WhatTheDrivesMean.WhatThePickerSays(AboutTheTray, WhyTheTrayMatters);

    /// <summary>
    /// Why a tray that needs pushing matters, for the window to hover with.
    /// </summary>
    /// <remarks>
    /// The warning itself is short enough not to wrap, because it has to be
    /// read before an unattended run is started. This is the reason behind
    /// it, which only has to be findable by somebody who wonders.
    /// </remarks>
    [SuppressMessage("Performance", "CA1822", Justification = "A binding cannot reach a static property.")]
    public string WhyTheTrayMatters => TheDiscsThatAreIn.WhyTheTrayMatters;

    /// <summary>
    /// Looks at what is in the drives, and takes the size from it while nobody
    /// has chosen one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Called when the window opens and whenever a disc goes in or comes out,
    /// and nowhere else. Asking a drive is not free, and asking one on every
    /// keystroke would spin a disc up to answer a question nobody asked.
    /// </para>
    /// <para>
    /// <strong>Off the thread the window is drawn on.</strong> Asking two
    /// drives with discs in them took thirteen seconds here, because a drive
    /// that has spun down has to spin up to answer, and done in front of the
    /// window that is thirteen seconds of nothing on screen at all. It was
    /// exactly that on the first go at this.
    /// </para>
    /// <para>
    /// <strong>It never overrules a person.</strong> The default was DVD5 for
    /// everybody always, which is how a 700 MB disc in the tray came to be
    /// planned as one 4.7 GB disc, so now it starts from what is actually
    /// there. The moment somebody picks a size themselves, this stops moving
    /// it and only comments.
    /// </para>
    /// </remarks>
    public async Task LookAtTheDrives()
    {
        if (_lookingAtTheDrives)
        {
            return;
        }

        // NEVER WHILE A DRIVE IS AT WORK. Windows says a device changed every
        // time a tray opens or a disc goes in, a burn's own included, and
        // answering it asked every drive what it held while one of them was
        // writing. The burning drive answered "this drive cannot write data
        // discs" in the log of the owner's set on 2026-11-10, a second into
        // writing disc 2, and two programs asking one busy drive is how the
        // window froze that night. Remembered instead, and looked at once the
        // work is done.
        if (_work.IsWorking)
        {
            _aDiscMovedMeanwhile = true;
            return;
        }

        _lookingAtTheDrives = true;

        IReadOnlyList<Recorder> drives;
        Dictionary<string, bool> shut;

        try
        {
            // The trays are asked about out here too. Each answer costs a
            // call to a drive, and doing it in front of the window is how the
            // window came to take thirteen seconds to open.
            //
            // Every drive worth asking, not only the chosen one. Narrowing
            // happens afterwards, where it is free, and asking about all of
            // them is what lets choosing a different drive narrow to it
            // without going near a drive again.
            (drives, shut) = await Task.Run(() =>
            {
                IReadOnlyList<Recorder> found = _finder.All();

                Dictionary<string, bool> said = new(StringComparer.OrdinalIgnoreCase);

                foreach (Recorder drive in found.Where(each => each.Ready || each.ErasingWouldHelp))
                {
                    said[drive.Drive] = _tray.CanShutItsOwnTray(drive);
                }

                return (found, said);
            });
        }
        catch (Exception)
        {
            // A drive that will not answer is not a reason to fail: the size
            // simply stays whatever it was, which is where it started anyway.
            return;
        }
        finally
        {
            _lookingAtTheDrives = false;
        }

        // What is on the window decides the size when that was asked for,
        // and then a blank going into the tray is not a reason to move it.
        if (WhatTheDrivesMean.TheSizeToStartFrom(
                drives, _theSize(), _theSizeIsSettled(), _work.IsWorking)
            is Medium found)
        {
            // Not through the setter, which would count as a person choosing
            // and stop the drives mattering ever again.
            _theDrivesSayTheSize(found);
        }

        SayWhatIsInTheDrives(drives);

        // Remembered BEFORE the list is replaced, because replacing the list
        // is what loses it. The picker is bound two ways to the drive and to
        // the list, and a fresh look hands it a list of fresh records: a
        // record is a photograph of a drive at a moment, so none of them is
        // equal to the one that was picked, the picker finds its selection
        // gone and writes null straight back into TheDrive. All of that
        // happens inside the announcement below, before anything after it
        // runs, which is how a drive chosen before a burn was forgotten the
        // moment a blank went in. Measured with a window bound exactly this
        // way: the setter was called with null during Tell(Drives) every
        // time the list changed.
        Recorder? chosen = _theDrive;

        Drives = drives;
        Tell(nameof(Drives));

        // Whether there is anything to erase changes with them, and a button
        // nobody tells about is judged once at startup, when there are no
        // drives yet, and stays dead for the rest of the run.
        _theListChanged();
        Tell(nameof(WhatTheDrivesAreDoing));

        if (chosen is not null)
        {
            // Through the setter, after the list, so that the choice is put
            // back over whatever the picker did to it. The same drive again
            // when it is still there, which is a fresher photograph of the
            // drive somebody picked, and nothing when it has gone, because
            // losing the drive changes the tray warning and the line about
            // the disc in it, and the setter is what says all of that.
            TheDrive = WhatTheDrivesMean.TheSameDriveAgain(chosen, drives);
        }

        _traysThatShut = shut;
        SayWhatTheTraysNeed();

        // Last, and the whole point of the ones above it. A disc swapped for
        // a bigger one moves the size this is aiming at, and the size decides
        // how many discs it will take, whether anything has to be cut and
        // whether any of it fits at all. None of that was worked out again,
        // so the window went on showing the answer to the question the
        // previous disc had asked: "a set of 3 discs" over a drive now
        // holding a DVD, and a refusal about a file too big for a disc it is
        // no longer being written to.
        //
        // It is here rather than in the window because every path into this
        // method is a drive changing, and a drive changing is exactly when
        // all of it stops being true.
        _theDrivesChanged();
    }

    /// <summary>
    /// The look a run put off, once the run is over, and nothing when no disc
    /// moved: a build that touched no drive must not spin one up afterwards.
    /// </summary>
    internal async Task LookAgainIfADiscMovedMeanwhile()
    {
        if (!_aDiscMovedMeanwhile)
        {
            return;
        }

        _aDiscMovedMeanwhile = false;
        await LookAtTheDrives();
    }

    /// <summary>
    /// Works out the tray warning for the drive this would be written to.
    /// </summary>
    /// <remarks>
    /// Off what the drives last said rather than off the drives, so it can
    /// run on the thread the window is drawn on. Only drives that were asked
    /// are in the question at all, so there is no drive to guess about: a
    /// default either way would be a rule nothing could reach, and one of
    /// them would have somebody standing by a drive that never wanted them.
    /// </remarks>
    private void SayWhatTheTraysNeed()
    {
        IReadOnlyList<Recorder> asking = WhatTheDrivesMean.TheOnesToAskAboutTrays(
            _lastSeen, _traysThatShut, _theDrive?.Drive);

        AboutTheTray = TheDiscsThatAreIn.WhatToSayAboutTheTray(
            asking, drive => _traysThatShut[drive.Drive]) ?? string.Empty;

        Tell(nameof(AboutTheTray));
        Tell(nameof(WhatTheDrivesAreDoing));
    }

    internal void SayWhatIsInTheDrives(IReadOnlyList<Recorder>? drives = null)
    {
        IReadOnlyList<Recorder> seen = drives ?? _lastSeen;

        bool TheOneJustWritten(Recorder drive) =>
            string.Equals(drive.Drive, _justWritten, StringComparison.OrdinalIgnoreCase);

        // Only a fresh look can say the disc has gone: what was seen before
        // the burn still has the blank in it.
        if (drives is not null && _justWritten is not null
            && drives.FirstOrDefault(TheOneJustWritten) is not Recorder { NothingInIt: false, MediaType: not 0, Blank: false })
        {
            _justWritten = null;
        }

        string said = TheDiscsThatAreIn.WhatIsWorthSaying(
            _justWritten is null ? seen : [.. seen.Where(drive => !TheOneJustWritten(drive))],
            _theSize(),
            _theDrive?.Drive) ?? string.Empty;

        if (drives is not null)
        {
            _lastSeen = drives;
        }

        AboutTheDiscInTheDrive = said;
        TheDiscIsADifferentSize = said.Length > 0;

        Tell(nameof(AboutTheDiscInTheDrive));
        Tell(nameof(TheDiscIsADifferentSize));
    }

    /// <summary>
    /// A disc was just written in this drive and is back in it. Read only
    /// now, and not worth a word: see <see cref="_justWritten"/>.
    /// </summary>
    internal void JustWrittenTo(string drive)
    {
        _justWritten = drive;
        SayWhatIsInTheDrives();
    }

    /// <summary>
    /// Looks again as an erase ends, whether or not a disc moved: erasing
    /// changed what is in the drive.
    /// </summary>
    internal async Task LookAgainNow()
    {
        _aDiscMovedMeanwhile = false;
        await LookAtTheDrives();
    }

    private void Tell(string name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        _afterSaying(name);
    }
}
