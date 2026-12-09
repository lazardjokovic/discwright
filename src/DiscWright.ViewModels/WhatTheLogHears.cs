using System.ComponentModel;
using DiscWright.Core;
using DiscWright.ViewModels.Areas;

namespace DiscWright.ViewModels;

/// <summary>
/// Writes in the log what the window says, as the window is told it.
/// </summary>
/// <remarks>
/// <para>
/// <strong>It listens rather than being called.</strong> Every sentence the
/// window shows reaches it through an announcement, and
/// <c>TheWindowChecksItself</c> already holds the screen to announcing every
/// change it makes. So nothing has to remember to log anything: a new
/// refusal written next year is in the log the day it is written, because it
/// cannot reach the window any other way.
/// </para>
/// <para>
/// <strong>What it writes:</strong> what the window is doing, every refusal
/// with its reason, how a disc read back with the files that failed by name,
/// and how a set went. Those are the lines the night of 2026-11-10 had to be
/// rebuilt from screenshots. And the line under the version, so an update that
/// went wrong on somebody else's machine can be followed step by step.
/// </para>
/// <para>
/// Progress is written once a stage and once more each time its percentage
/// reaches a new tenth, which <see cref="TheProgressWorthWriting"/> decides. A
/// burn reports its percentage hundreds of times, and what anybody reading the
/// log afterwards wants is when each stage started and that it kept moving.
/// </para>
/// </remarks>
public sealed class WhatTheLogHears
{
    private readonly MakeADisc _screen;
    private readonly IKeepALog _log;
    private readonly Lock _oneAtATime = new();
    private readonly TheProgressWorthWriting _progress = new();
    private readonly TheProgressWorthWriting _versionClimb = new();
    private Refusal? _lastRefusal;
    private DiscCheck? _lastCheck;
    private TheSetSoFar? _lastSet;
    private string? _lastBurn;
    private string? _lastVersion;

    private WhatTheLogHears(MakeADisc screen, IKeepALog log)
    {
        _screen = screen;
        _log = log;
    }

    /// <summary>Starts writing down what this screen says, for as long as it lives.</summary>
    public static void Listen(MakeADisc screen, IKeepALog log)
    {
        WhatTheLogHears ears = new(screen, log);

        // How a disc came out, how far a set got and the line about the burn
        // are burning's, and since 9 December 2026 they are all the log ever
        // wrote from the screen itself, so it hears burning rather than the
        // screen. Listening to the screen alone would have left every burn
        // out of the log without a word.
        screen.Burning.PropertyChanged += ears.HeardTheBurning;

        // The version line is its own area's, so it is heard from there. Moved
        // with that area on 9 December 2026; listening to the screen alone
        // would have left every update out of the log without a word.
        screen.Updating.PropertyChanged += ears.HeardTheVersion;

        // What is running and what went wrong are the work's, shared by every
        // part that runs something, so they are heard from there too.
        screen.Work.PropertyChanged += ears.HeardTheWork;
    }

    private void HeardTheBurning(object? sender, PropertyChangedEventArgs e)
    {
        lock (_oneAtATime)
        {
            switch (e.PropertyName)
            {
                case nameof(BurningADisc.HowTheDiscCameOut):
                    if (_screen.Burning.HowTheDiscCameOut is DiscCheck came && !ReferenceEquals(came, _lastCheck))
                    {
                        _log.Write(AboutTheCheck(came));
                    }

                    _lastCheck = _screen.Burning.HowTheDiscCameOut;
                    break;

                case nameof(BurningADisc.HowTheSetWent):
                    if (_screen.Burning.HowTheSetWent is TheSetSoFar set && !Equals(set, _lastSet))
                    {
                        _log.Write($"The set: {set.Written} of {set.OfDiscs} written"
                            + (set.BroughtForward > 0 ? $", {set.BroughtForward} of them before this run" : string.Empty)
                            + (set.WhyItStopped is string why ? $", stopped because {why}." : "."));
                    }

                    _lastSet = _screen.Burning.HowTheSetWent;
                    break;

                case nameof(BurningADisc.HowTheBurnWent):
                    string burn = _screen.Burning.HowTheBurnWent;

                    // Stryker's "burn == _lastBurn" survives here and no test
                    // can kill it. The window announces a new result twice,
                    // once as it lands and again from Started as the run ends,
                    // so writing only on the repeat writes the same one line a
                    // moment later. The comparison is what keeps it one line.
                    if (burn.Length > 0 && burn != _lastBurn)
                    {
                        _log.Write($"Shown: {burn}");
                    }

                    _lastBurn = burn;
                    break;
            }
        }
    }

    private void HeardTheWork(object? sender, PropertyChangedEventArgs e)
    {
        lock (_oneAtATime)
        {
            switch (e.PropertyName)
            {
                case nameof(TheWork.Doing):
                    Doing(_screen.Work.Doing);
                    break;

                case nameof(TheWork.ItWentWrong):
                    if (_screen.Work.ItWentWrong is Refusal refused && !Equals(refused, _lastRefusal))
                    {
                        _log.Write($"Refused: {refused.Headline}. {refused.Because}");
                    }

                    _lastRefusal = _screen.Work.ItWentWrong;
                    break;
            }
        }
    }

    private void HeardTheVersion(object? sender, PropertyChangedEventArgs e)
    {
        lock (_oneAtATime)
        {
            if (e.PropertyName == nameof(UpdatingThisCopy.WhatTheVersionSays))
            {
                Version(_screen.Updating.WhatTheVersionSays);
            }
        }
    }

    private void Doing(string doing)
    {
        if (_progress.Worth(doing))
        {
            _log.Write($"Doing: {doing}");
        }
    }

    /// <summary>
    /// The line under the version: what asking GitHub found, and every step of
    /// an update, from the press to whether the download matched.
    /// </summary>
    /// <remarks>
    /// A download reports its bytes hundreds of times, so its percentage is
    /// written at every new tenth, the way a burn's is. Any other line is
    /// written whenever its words change, including a line that differs only
    /// in a version number, which is exactly the difference that matters here.
    /// </remarks>
    private void Version(string said)
    {
        bool climbed = _versionClimb.Worth(said);

        if (said.Length > 0 && said != _lastVersion
            && (climbed || TheProgressWorthWriting.TenthOf(said) < 0))
        {
            _log.Write($"Version: {said}");
        }

        _lastVersion = said;
    }

    /// <summary>
    /// How a disc read back, naming every file that failed, because the
    /// window shows the first few and the log is where the rest go.
    /// </summary>
    public static string AboutTheCheck(DiscCheck came)
    {
        List<string> parts = [$"Read back: {came.Matched} matched"];

        if (came.Unreadable.Count > 0)
        {
            parts.Add($"unreadable: {string.Join(", ", came.Unreadable)}");
        }

        if (came.Wrong.Count > 0)
        {
            parts.Add($"different: {string.Join(", ", came.Wrong)}");
        }

        if (came.Missing.Count > 0)
        {
            parts.Add($"missing: {string.Join(", ", came.Missing)}");
        }

        if (came.Unexpected.Count > 0)
        {
            parts.Add($"not expected: {string.Join(", ", came.Unexpected)}");
        }

        if (came.WhyNot is string why)
        {
            parts.Add($"could not check: {why}");
        }

        return string.Join("; ", parts) + (came.Good ? ". Good." : ". NOT GOOD.");
    }

    /// <inheritdoc cref="TheProgressWorthWriting.ShapeOf"/>
    public static string ShapeOf(string doing) => TheProgressWorthWriting.ShapeOf(doing);
}
