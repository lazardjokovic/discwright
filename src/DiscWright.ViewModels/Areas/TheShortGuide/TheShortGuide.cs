using System.ComponentModel;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Four short steps that show somebody new how a disc is made.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> xniwo, discwright#98, asked for a guide
/// inside the program. The owner chose it on 31 December 2026 from a sketch:
/// one line offers it once, each step points at the real button with the rest
/// dimmed, and nothing about it comes back by itself.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The words of the line and of the steps,
/// which controls each step is about, which step is showing, and whether the
/// line is still to be answered.
/// </para>
/// <para>
/// <strong>What it reads.</strong> What was written down about the line, and
/// whether DiscWright was on this PC before at all.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never presses anything, never asks
/// about the disc being made, and never offers itself to somebody who had
/// DiscWright before it knew how to. A link opens it for them.
/// </para>
/// </remarks>
public sealed class TheShortGuide : INotifyPropertyChanged
{
    private const string Offered = "offered";
    private const string Answered = "answered";

    private readonly Action<string> _keep;
    private int _at = -1;

    /// <summary>Works out whether to offer it.</summary>
    /// <param name="recalled">What was written down, or nothing.</param>
    /// <param name="wasHereBefore">Whether DiscWright was used on this PC before.</param>
    /// <param name="keep">Writes down how far the offer got.</param>
    public TheShortGuide(string? recalled, bool wasHereBefore, Action<string> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);
        _keep = keep;

        // Offered and closed without an answer, it is still to be answered,
        // though by now this PC has had DiscWright on it.
        IsOffered = recalled is null ? !wasHereBefore : recalled.Trim() == Offered;

        if (IsOffered && recalled is null)
        {
            keep(Offered);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The line that offers it.</summary>
    public string Offer { get; } = "New here? Four short steps show how a disc is made.";

    /// <summary>Whether that line is on the window.</summary>
    public bool IsOffered { get; private set; }

    /// <summary>Whether a step is showing.</summary>
    public bool IsOpen => _at >= 0;

    /// <summary>"1 of 4".</summary>
    public string WhichOne => $"{Math.Max(_at, 0) + 1} of {TheSteps().Count}";

    /// <summary>What the step is called.</summary>
    public string Heading => Now().Heading;

    /// <summary>The step in one or two short sentences.</summary>
    public string Words => Now().Words;

    /// <summary>All of it in one, for a screen reader.</summary>
    public string ReadOut => $"{WhichOne}. {Heading}. {Words}";

    /// <summary>Whether there is a step to go back to.</summary>
    public bool HasOneBefore => _at > 0;

    /// <summary>What the button that goes on says.</summary>
    public string OnSays => _at == TheSteps().Count - 1 ? "Done" : "Next";

    /// <summary>The names of the controls the step showing is about.</summary>
    public IReadOnlyList<string> WhatItIsAbout() => Now().About;

    /// <summary>Every step, in the order they are shown.</summary>
    public static IReadOnlyList<AStep> TheSteps() =>
    [
        new("Start with your games", "Press Add a game, or drop its folder on the list.", ["AddAGame"]),
        new("Name it and choose the disc", "The name is what This PC shows. Then pick your size of disc.", ["Label", "DiscSize"]),
        new("Make the menu yours", "Every disc opens with a menu. See it first, or arrange it your way.", ["PreviewTheMenu", "ArrangeTheMenu"]),
        new("Build it or burn it", "Build it puts the disc on this PC. Burn to a disc writes a real one.", ["BurnIt", "StopTheBuild", "MakeTheDisc"]),
    ];

    /// <summary>Opens it at the first step. Asked for, so the line has its answer.</summary>
    public void Open()
    {
        _at = 0;
        TheLineIsAnswered();
        Tell();
    }

    /// <summary>"No, thank you."</summary>
    public void NoThankYou()
    {
        TheLineIsAnswered();
        Tell();
    }

    /// <summary>The next step, and after the last one it closes.</summary>
    public void GoOn()
    {
        if (!IsOpen)
        {
            return;
        }

        _at = _at == TheSteps().Count - 1 ? -1 : _at + 1;
        Tell();
    }

    /// <summary>The step before.</summary>
    public void GoBack()
    {
        if (HasOneBefore)
        {
            _at--;
            Tell();
        }
    }

    /// <summary>Closes it wherever it is.</summary>
    public void Close()
    {
        if (IsOpen)
        {
            _at = -1;
            Tell();
        }
    }

    private AStep Now() => TheSteps()[Math.Max(_at, 0)];

    private void TheLineIsAnswered()
    {
        // Written once. Somebody who opens it from the link had no line to
        // answer, and nothing is written about them.
        if (IsOffered)
        {
            IsOffered = false;
            _keep(Answered);
        }
    }

    // Everything at once: every word on the bubble changes with the step.
    private void Tell() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
}

/// <summary>One step of the guide.</summary>
/// <param name="Heading">What it is called.</param>
/// <param name="Words">One or two short sentences.</param>
/// <param name="About">The AutomationId of each control it points at.</param>
public sealed record AStep(string Heading, string Words, IReadOnlyList<string> About);
