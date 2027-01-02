using System.ComponentModel;

using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Copying a disc, or a whole set, onto a USB stick. The Copy to a USB stick
/// button, and what it does.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Somebody with no disc drive. A stick
/// carries the same name and picture in This PC and the same menu, and until
/// this it had to be filled by hand: open the image, copy everything, and
/// know that a set would not work.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The copy, from the press to the last file
/// read back: which stick, what is asked before a byte is written, the bar,
/// stopping it, and the line that says how it came out.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The images in the output folder, the same
/// ones a burn offers, handed to it by whoever makes it. An image and not the
/// folder it was made from, because the folder may be gone and the image is
/// what a burned disc would hold.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never formats a stick, never
/// empties one and never writes over a file that is on it. A copy that does
/// not finish takes off again what it had put on, and nothing else.
/// </para>
/// </remarks>
public sealed class CopyingToAStick : INotifyPropertyChanged, IRunThatCanBeLeft
{
    /// <summary>What stands between two folders: Windows' one, and the one Linux has.</summary>
    private static readonly char[] TheStrokes = ['\\', '/'];

    private readonly ISticks _sticks;
    private readonly IOpenImages _images;
    private readonly TheWork _work;
    private readonly Func<bool> _anythingToCopy;
    private readonly Func<string> _label;
    private readonly Action<string, double> _say;
    private readonly Action _started;
    private CancellationTokenSource? _stopping;
    private bool _copying;

    /// <summary>Copying, handed the sticks, the images and what it says back.</summary>
    /// <param name="sticks">The sticks on this machine, and what may be done to one.</param>
    /// <param name="images">What opens an image so its files can be read.</param>
    /// <param name="work">Whether something is running, and where what went wrong is written.</param>
    /// <param name="anythingToCopy">Whether there is an image to copy from.</param>
    /// <param name="label">What the disc is called.</param>
    /// <param name="say">One line about what is happening, and how far through it is.</param>
    /// <param name="started">As it starts and as it ends: every button a run holds back is judged again.</param>
    internal CopyingToAStick(
        ISticks sticks,
        IOpenImages images,
        TheWork work,
        Func<bool> anythingToCopy,
        Func<string> label,
        Action<string, double> say,
        Action started)
    {
        _sticks = sticks;
        _images = images;
        _work = work;
        _anythingToCopy = anythingToCopy;
        _label = label;
        _say = say;
        _started = started;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Whether there is a built disc and nothing else is running. Whether a
    /// stick is in is asked at the press, because one can be put in after the
    /// window opened.
    /// </summary>
    public bool CanCopy => _anythingToCopy() && !_work.IsWorking;

    /// <summary>Whether a copy is running that can still be stopped.</summary>
    public bool CanStopTheCopy => _stopping is { IsCancellationRequested: false };

    /// <summary>How the last copy came out, in one line that stays, or nothing.</summary>
    public string HowTheCopyWent { get; private set; } = string.Empty;

    /// <summary>Whether that line is bad news.</summary>
    public bool TheCopyWentBadly { get; private set; }

    /// <summary>Stops the copy that is running. What it had copied is taken off the stick again.</summary>
    public void StopTheCopy()
    {
        _stopping?.Cancel();
        Tell(nameof(CanStopTheCopy));
    }

    /// <summary>
    /// What closing the window asks while a copy runs, or nothing when none
    /// does. Closed without a word it would leave half a disc on the stick,
    /// and the next copy would be refused for what the last one left.
    /// </summary>
    public AQuestion? BeforeLeavingIt() =>
        CanStopTheCopy
            ? new AQuestion(
                "Stop the copy and close?",
                "The disc is still being copied to the stick. Closing stops it and takes what was copied off again. "
                    + "Everything else on the stick stays.",
                "Keep copying",
                "Stop and close")
            {
                IfClosed = AnAnswer.TheLikelyOne,
                ThrowsSomethingAway = AnAnswer.TheOtherWay,
            }
            : null;

    /// <summary>
    /// Copies those images onto a stick, one after another into the same
    /// place, and reads every file back off it.
    /// </summary>
    /// <param name="images">One disc, or every disc of a set in its order.</param>
    /// <param name="whichStick">
    /// Asked every time, one stick or several, because where it goes is never
    /// a choice to make on somebody's behalf. Nothing is copied when it is
    /// answered with nothing.
    /// </param>
    public async Task CopyIt(IReadOnlyList<string> images, Func<IReadOnlyList<Stick>, Task<Stick?>> whichStick)
    {
        _work.ItWentWrong = null;
        HowTheCopyWent = string.Empty;
        TheCopyWentBadly = false;
        _copying = true;
        _work.IsWorking = true;
        _started();
        TellAll();
        _say("Looking for USB sticks", 0);

        try
        {
            IReadOnlyList<Stick> sticks = await Task.Run(_sticks.All);

            if (sticks.Count == 0)
            {
                _work.ItWentWrong = Refusals.ThereIsNoStick();
                return;
            }

            if (await whichStick(sticks) is not Stick onto)
            {
                return;
            }

            using CancellationTokenSource stopping = new();
            _stopping = stopping;
            Tell(nameof(CanStopTheCopy));

            await Task.Run(() => Copy(images, onto, stopping.Token));
        }
        catch (Exception nobodyExpected)
        {
            _work.ItWentWrong = Refusals.SomethingNobodyExpected("copying to the stick", nobodyExpected.Message);
        }
        finally
        {
            _stopping = null;
            _work.IsWorking = false;
            _work.Tell(nameof(TheWork.ItWentWrong));
            _started();
            _copying = false;
            TellAll();
        }
    }

    /// <summary>
    /// Says again whether the button is live, after the images or a run
    /// changed it. The line about the last copy goes once something else runs
    /// or another disc is on the window, because it is not about that.
    /// </summary>
    internal void TellCanCopy()
    {
        if (!_copying && HowTheCopyWent.Length > 0 && (_work.IsWorking || !_anythingToCopy()))
        {
            HowTheCopyWent = string.Empty;
            TheCopyWentBadly = false;
            TellAll();
            return;
        }

        Tell(nameof(CanCopy));
    }

    private void Copy(IReadOnlyList<string> images, Stick onto, CancellationToken ct)
    {
        List<IOpenedImage> open = [];
        List<string> written = [];
        List<string> made = [];

        try
        {
            foreach (string image in images)
            {
                _say($"Opening {APath.GetFileName(image)}", 0);

                switch (_images.Open(image))
                {
                    case Outcome<IOpenedImage>.Ok(IOpenedImage opened):
                        open.Add(opened);
                        break;

                    case Outcome<IOpenedImage>.No(Refusal why):
                        _work.ItWentWrong = why;
                        return;
                }
            }

            string root = APath.WithASlashAtTheEnd(onto.Drive);
            IReadOnlyList<OntoTheStick> files = WhatGoesOnAStick.From([.. open.Select(each => each.Files)]);
            string[] there = [.. WhatGoesOnAStick.TheTopOf(files).Where(name => _sticks.IsThere(root + name))];

            if (WhatGoesOnAStick.WhyNot(onto, files, there) is Refusal whyNot)
            {
                _work.ItWentWrong = whyNot;
                return;
            }

            Dictionary<string, string> sums = PutThemOn(files, open, root, written, made, ct);

            // One list for the whole set, so its menu can check all of it.
            if (WhatGoesOnAStick.TheListOf(_label(), files, [.. open.Select(TheListOn)]) is string list)
            {
                written.Add(root + ChecksumList.FileName);
                _sticks.Write(root + ChecksumList.FileName, list);
            }

            ReadThemBack(files, root, onto, sums, ct);
        }
        catch (Exception stopped) when (stopped is OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            bool tidied = TakenOffAgain(written, made);

            if (stopped is OperationCanceledException && tidied)
            {
                Went($"Stopped. What had been copied is off {onto.Drive} again.", badly: false);
                return;
            }

            _work.ItWentWrong = Refusals.TheCopyDidNotFinish(
                onto.Drive, stopped is OperationCanceledException ? "it was stopped." : stopped.Message, tidied);
        }
        finally
        {
            foreach (IOpenedImage each in open)
            {
                each.Dispose();
            }
        }
    }

    private Dictionary<string, string> PutThemOn(
        IReadOnlyList<OntoTheStick> files, List<IOpenedImage> open, string root,
        List<string> written, List<string> made, CancellationToken ct)
    {
        Dictionary<string, string> sums = [];
        Bar bar = new(files.Sum(each => each.File.Bytes), 0, "Copying file", files.Count, _say);

        foreach (OntoTheStick each in files)
        {
            ct.ThrowIfCancellationRequested();
            bar.Next();

            string to = root + each.File.RelativePath;

            // Noted before it is begun, so that a file cut short is taken off
            // with the rest. It was not there: that was asked, and the copy
            // itself refuses one that is.
            foreach (string folder in FoldersOver(each.File.RelativePath))
            {
                if (!made.Contains(root + folder))
                {
                    made.Add(root + folder);
                }
            }

            written.Add(to);
            sums[each.File.RelativePath] = _sticks.Copy(() => open[each.Disc].Read(each.File), to, bar.Read, ct);
        }

        return sums;
    }

    private void ReadThemBack(
        IReadOnlyList<OntoTheStick> files, string root, Stick onto, Dictionary<string, string> sums, CancellationToken ct)
    {
        List<string> wrong = [];
        Bar bar = new(files.Sum(each => each.File.Bytes), 0.5, "Reading it back, file", files.Count, _say);

        foreach (OntoTheStick each in files)
        {
            ct.ThrowIfCancellationRequested();
            bar.Next();

            string came;

            try
            {
                came = _sticks.ReadBack(root + each.File.RelativePath, bar.Read, ct);
            }
            catch (IOException) when (!_sticks.IsThere(root))
            {
                // The stick is gone, which says nothing about whether it is
                // any good. Blamed as failing, a good one was thrown away.
                Went(
                    $"{onto.Drive} was pulled out while it was being read back, so what is on it is not checked. "
                        + "To be sure of it, delete the copy and make it again.",
                    badly: true);
                return;
            }
            catch (IOException)
            {
                // It will not read, which is what this was asking.
                came = string.Empty;
            }

            if (came != sums[each.File.RelativePath])
            {
                wrong.Add(each.File.RelativePath);
            }
        }

        if (wrong.Count > 0)
        {
            Went(
                $"{wrong.Count} of {files.Count} files on {onto.Drive} did not read back as they were written, "
                    + $"{wrong[0]} among them. The stick may be failing. Try another one.",
                badly: true);
            return;
        }

        // A disc can be made without Start Here, and an older one has none.
        string menu = files.Any(each => each.File.RelativePath.Equals("Start Here.hta", StringComparison.OrdinalIgnoreCase))
            ? "Start Here on the stick"
            : "menu.hta in the AUTORUN folder on the stick";

        Went(
            $"{onto.Drive} holds the disc: {files.Count} files, all read back and right. To open the menu, open "
                + $"{menu}, because Windows never opens one by itself. Its name and picture show in This PC "
                + "once the stick is unplugged and plugged back in.",
            badly: false);
    }

    private static string? TheListOn(IOpenedImage disc)
    {
        if (disc.Files.FirstOrDefault(file => file.RelativePath.Equals(ChecksumList.FileName, StringComparison.OrdinalIgnoreCase)) is not FileOnADisc list)
        {
            return null;
        }

        using StreamReader reading = new(disc.Read(list));
        return reading.ReadToEnd();
    }

    private static IEnumerable<string> FoldersOver(string file)
    {
        for (int at = file.IndexOfAny(TheStrokes); at > 0; at = file.IndexOfAny(TheStrokes, at + 1))
        {
            yield return file[..at];
        }
    }

    private bool TakenOffAgain(List<string> written, List<string> made)
    {
        try
        {
            _say("Taking off what had been copied", 1);
            _sticks.TakeAway(written, made);
            return true;
        }
        catch (Exception gone) when (gone is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private void Went(string words, bool badly)
    {
        HowTheCopyWent = words;
        TheCopyWentBadly = badly;
        _say(words, 1);
    }

    private void TellAll()
    {
        Tell(nameof(CanCopy));
        Tell(nameof(CanStopTheCopy));
        Tell(nameof(HowTheCopyWent));
        Tell(nameof(TheCopyWentBadly));
    }

    /// <inheritdoc />
    public bool IsEnding() => _stopping is { IsCancellationRequested: true };

    /// <inheritdoc />
    public void LeaveIt() => StopTheCopy();

    /// <inheritdoc />
    /// <remarks>Nothing to take back: a copy is stopped at once or not at all.</remarks>
    public void StayAfterAll()
    {
    }

    /// <inheritdoc />
    public bool EndedWithBadNews() => _work.ItWentWrong is not null || TheCopyWentBadly;

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>
    /// One half of the bar: copying is the first and reading back the second,
    /// so it runs once from end to end and is not full with half still to do.
    /// </summary>
    private sealed class Bar(long bytes, double from, string doing, int files, Action<string, double> say)
    {
        private long _done;
        private int _file;

        public void Next()
        {
            _file++;
            Say();
        }

        public void Read(long more)
        {
            _done += more;
            Say();
        }

        private void Say()
        {
            double half = bytes > 0 ? Math.Min(1, (double)_done / bytes) : 1;
            say($"{doing} {_file} of {files}, {ByteSize.Describe(_done)} of {ByteSize.Describe(bytes)}", from + (half / 2));
        }
    }
}
