using System.Diagnostics;
using System.Globalization;

using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// Writes an image to a disc, and erases one when asked to, with xorriso.
/// </summary>
/// <remarks>
/// <para>
/// The twin of <c>WindowsBurner</c>. Everything answerable was answered before
/// this ran. What is left is the part that spends a disc.
/// </para>
/// <para>
/// <strong>Nothing here erases on its own initiative.</strong> Erasing is a
/// separate call, made only when somebody has said so, because whatever is on
/// the disc goes.
/// </para>
/// <para>
/// <strong>A write that has begun is not stopped</strong>, as on Windows.
/// Stopping it would leave a disc good for nothing, and a write that is let
/// finish is a disc.
/// </para>
/// </remarks>
/// <param name="programs">Starts xorriso.</param>
/// <param name="drives">Asks what is in the drive, afresh.</param>
/// <param name="tray">Moves the tray.</param>
/// <param name="disc">Lets go of a disc the desktop has open.</param>
/// <param name="log">Where it is written down.</param>
/// <param name="xorriso">Where it is, or its name when it is the system's own.</param>
public sealed class LinuxBurner(
    IRunPrograms programs,
    IFindRecorders drives,
    IAskADrive tray,
    WhereADiscIsOpened disc,
    IKeepALog? log = null,
    string xorriso = XorrisoImageMaker.Program) : IBurnDiscs, IEraseDiscs
{
    private readonly IKeepALog _log = log ?? new NothingIsLogged();

    public Task<Outcome<BurnedDisc>> Burn(
        string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct) =>
        Task.Run(
            () => OneSpeedAfterAnother.Burn(
                onto,
                speed => Write(imagePath, onto, speed, progress, ct),
                () => IsStillBlank(onto),
                _log),
            ct);

    /// <summary>
    /// Erases a rewritable disc, taking everything on it: the quick way, as on
    /// Windows, which is under a minute where the whole surface takes twenty.
    /// </summary>
    public Task<Outcome<string>> BlankIt(Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct) =>
        Task.Run(() => DoTheErase(disc, progress), ct);

    private bool IsStillBlank(Recorder onto) => drives.All().Any(each => each.Id == onto.Id && each.Blank);

    private OneSpeedAfterAnother.Attempt Write(
        string imagePath, Recorder onto, int? speed, IProgress<BurnProgress>? progress, CancellationToken ct)
    {
        if (!File.Exists(imagePath))
        {
            return new(Refusals.ThereIsNothingToPutOnADisc());
        }

        progress?.Report(new BurnProgress("starting the drive", null, null));

        // A disc that can be written again and again is written over by
        // xorriso without a word. Between the question and this moment
        // somebody may have put another one in.
        if (OpticalMedia.CanBeErased(onto.MediaType) && !IsStillBlank(onto))
        {
            return new(Refusals.ThatDiscCannotBeWrittenTo(onto.Drive, onto.Holding));
        }

        ct.ThrowIfCancellationRequested();

        // A blank is never open, so what is open here is the disc that was in
        // the drive before it, taken out without a word to the system. Nothing
        // could write to the drive while that stands.
        disc.LetGoOf(onto.Id);

        List<string> said = [];
        WhatAWriteSays writing = new(progress);
        Stopwatch clock = Stopwatch.StartNew();

        string? wrong = Run(TheWrite(imagePath, onto, speed), line =>
        {
            if (!writing.Heard(line, clock.Elapsed))
            {
                said.Add(line);
            }
        }, said);

        clock.Stop();

        if (wrong is not null)
        {
            _log.Write($"The write stopped after {(int)clock.Elapsed.TotalSeconds} seconds: {wrong}");

            return new(
                Refusals.TheDriveCouldNotWriteIt(onto.Drive, FirstLineOf(wrong)),
                writing.Reports == 0 && WhatADriveSaid.ItRefusedTheSpeed(wrong));
        }

        // Ejected on purpose. The check afterwards has to read a freshly
        // mounted volume rather than whatever the system remembers about the
        // blank that used to be in there.
        if (!tray.Eject(onto.Id))
        {
            _log.Write($"{onto.Drive} would not put the disc out.");
        }

        return new(new BurnedDisc(onto.Drive, (int)clock.Elapsed.TotalSeconds, writing.Reports, Watched: true));
    }

    /// <summary>What xorriso is asked, one argument each.</summary>
    /// <remarks>
    /// <para>
    /// As cdrecord, because that way it writes an image somebody has and
    /// closes the disc, so that it reads everywhere. A disc left open confuses
    /// older drives, which are exactly the audience for a game on a disc.
    /// </para>
    /// <para>
    /// A new BD-RE or DVD-RAM has to be formatted before its first write, and
    /// <c>as_needed</c> does that and nothing else to a disc that is blank.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<string> TheWrite(string imagePath, Recorder onto, int? speed) =>
    [
        "-as", "cdrecord", "-v",
        "dev=" + onto.Id,
        .. speed is int sectors ? [WhatADriveSaid.TheSpeed(sectors, onto.MediaType)] : Array.Empty<string>(),
        .. OpticalMedia.CanBeErased(onto.MediaType) ? ["blank=as_needed"] : Array.Empty<string>(),
        imagePath
    ];

    private Outcome<string> DoTheErase(Recorder rewritable, IProgress<EraseProgress>? progress)
    {
        if (!OpticalMedia.CanBeErased(rewritable.MediaType))
        {
            return Refusals.ThatDiscCannotBeWrittenTo(rewritable.Drive, rewritable.Holding);
        }

        // The desktop opens a disc by itself, and nothing can erase one that
        // is open.
        disc.LetGoOf(rewritable.Id);

        progress?.Report(new EraseProgress("erasing the disc", 0));

        List<string> said = [];
        Stopwatch clock = Stopwatch.StartNew();

        string? wrong = Run(["-outdev", rewritable.Id, "-blank", "fast"], line =>
        {
            if (WhatADriveSaid.HowFarTheEraseIs(line) is double far)
            {
                progress?.Report(new EraseProgress(
                    $"erasing the disc, {(int)clock.Elapsed.TotalSeconds} seconds so far", Math.Min(0.99, far)));
            }
            else
            {
                said.Add(line);
            }
        }, said);

        if (wrong is not null)
        {
            _log.Write($"The erase stopped after {(int)clock.Elapsed.TotalSeconds} seconds: {wrong}");
            return Refusals.TheDriveCouldNotWriteIt(rewritable.Drive, FirstLineOf(wrong));
        }

        return $"The {rewritable.Holding} in {rewritable.Drive} is blank again.";
    }

    /// <summary>Runs xorriso to its end, and says what went wrong, or nothing.</summary>
    private string? Run(IReadOnlyList<string> arguments, Action<string> heard, List<string> said)
    {
        try
        {
            int ended = programs.Run(xorriso, arguments, heard, CancellationToken.None).GetAwaiter().GetResult();

            return ended == 0 ? null
                : WhatXorrisoSaid.WhatWentWrong(said) is { Length: > 0 } why ? why
                : $"xorriso ended with {ended.ToString(CultureInfo.InvariantCulture)}.";
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or IOException)
        {
            return wrong.Message;
        }
    }

    private static string FirstLineOf(string said) =>
        said.Split('\r', '\n', StringSplitOptions.RemoveEmptyEntries) is [string first, ..] ? first : said;
}
