using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Saving the project to come back to, without building it: the link under
/// the window's top buttons, and the line that says where it went.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Asked for in discwright#98: keeping a
/// project used to mean building the whole thing first. Saving writes the
/// same recipe a build leaves, to the same place, so a saved project and a
/// built one are opened the same way.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether there is something worth saving and
/// somewhere to save it, writing the recipe, and the line saying where it
/// went. And, since 21 December 2026, whether the disc on the window is kept
/// anywhere as it stands, which is what closing the window asks about.
/// </para>
/// <para>
/// <strong>Closing asks only when there is something to lose.</strong> xniwo,
/// 20 December 2026: closing DiscWright asked nothing and the disc he was
/// making was gone. The owner: ask, but only when something changed since it
/// was last saved or built, because a question on every close is one people
/// learn to press through. So the project is remembered as it stood when it
/// was saved, when a build made a disc of it, and when it was opened, and
/// closing compares what is there now with that. Typing a name and typing it
/// back is not a change. The size of disc is left out of the comparison: it
/// follows what is on the disc by itself, and a question nobody caused would
/// be asked for it.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The builder, which writes the recipe.
/// Whether nothing is running and there is anything on the disc, the project
/// as it stands, the size of disc and the folder the discs go to, all from
/// the screen.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never builds, never opens a saved
/// project and never starts a new one: opening and starting again set the
/// whole screen, and stay with it. The screen says when the answer to whether
/// it can save may have changed, and when the last save's line should go.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class SavingForLater : INotifyPropertyChanged
{
    private readonly IBuildDiscs _builder;
    private readonly Func<bool> _worthSaving;
    private readonly Func<DiscProject> _asAProject;
    private readonly Func<Medium> _medium;
    private readonly Func<string> _outputFolder;
    private readonly Func<bool> _aDiscWasMade;

    // The project as it stood when it was last kept, and how it was kept.
    private string? _kept;
    private HowItWasKept _how;

    // A project has just been opened, and is taken as kept once the window
    // has finished filling in.
    private bool _whatIsThereWasOpened;

    // The project as it stood when the build now running began.
    private string? _beingBuilt;

    private enum HowItWasKept
    {
        Never,
        Saved,
        Built,
        Opened
    }

    /// <summary>Saving, handed what it writes with and what it asks of the screen.</summary>
    /// <param name="builder">Writes the recipe where the discs would go.</param>
    /// <param name="worthSaving">Whether nothing is running and there is anything on the disc.</param>
    /// <param name="asAProject">The project as it stands.</param>
    /// <param name="medium">The size of disc chosen.</param>
    /// <param name="outputFolder">The folder the discs go to, where the recipe goes too.</param>
    /// <param name="aDiscWasMade">Whether the last build made a disc.</param>
    internal SavingForLater(
        IBuildDiscs builder,
        Func<bool> worthSaving,
        Func<DiscProject> asAProject,
        Func<Medium> medium,
        Func<string> outputFolder,
        Func<bool>? aDiscWasMade = null)
    {
        _aDiscWasMade = aDiscWasMade ?? (() => false);
        _builder = builder;
        _worthSaving = worthSaving;
        _asAProject = asAProject;
        _medium = medium;
        _outputFolder = outputFolder;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Whether there is a project worth keeping and somewhere to keep it.
    /// </summary>
    /// <remarks>
    /// The folder is part of the question rather than a refusal after the
    /// press: the recipe lands where the discs would, so with nowhere named
    /// there is nowhere to save, and a dead button says so the way every
    /// other button on this window does.
    /// </remarks>
    public bool CanSaveItForLater =>
        _worthSaving() && _outputFolder().Trim().Length > 0;

    /// <summary>Where the recipe went when it was saved, or null.</summary>
    public string? HowTheSaveWent { get; private set; }

    /// <summary>
    /// Writes <c>discproject.json</c> where the discs would go, and builds
    /// nothing.
    /// </summary>
    /// <remarks>
    /// Asked for in discwright#98: saving a project to come back to used to
    /// mean building the whole thing first, minutes of discs for a file of
    /// recipe. The build writes the same file to the same place, so a saved
    /// project and a built one are opened the same way and there is no
    /// second kind of project file to teach anything about.
    /// </remarks>
    public void SaveItForLater()
    {
        if (!CanSaveItForLater)
        {
            return;
        }

        _builder.SaveTheRecipe(_asAProject(), _medium(), _outputFolder());

        _kept = AsItStands();
        _how = HowItWasKept.Saved;
        _whatIsThereWasOpened = false;

        HowTheSaveWent = $"Saved. Open one you built finds it in {_outputFolder()}.";
        Tell(nameof(HowTheSaveWent));
    }

    /// <summary>
    /// What closing the window asks, or nothing when it can just close:
    /// nothing on the disc, something running, or the disc kept as it stands.
    /// </summary>
    /// <remarks>
    /// Nothing is asked while a disc is being made or burned. Nothing can be
    /// saved then, so the question would have no first answer. What a close
    /// does to a run is asked first, by <c>ClosingDuringARun</c>, and this
    /// question comes once the run has ended.
    /// </remarks>
    public WhatClosingAsks? WhatClosingAsks()
    {
        SettleWhatIsKept();

        if (!_worthSaving() || (_kept is string kept && kept == AsItStands()))
        {
            return null;
        }

        string headline = _how switch
        {
            HowItWasKept.Saved => "This disc has changed since it was saved",
            HowItWasKept.Built => "This disc has changed since it was built",
            HowItWasKept.Opened => "This disc has changed since it was opened",
            _ => "This disc has not been saved"
        };

        string loses = _how == HowItWasKept.Never
            ? "Closing now loses what is on the window."
            : "Closing now loses the changes.";

        return CanSaveItForLater
            ? new(headline, $"{loses} Saving keeps it in {_outputFolder().Trim()}, and Open one you built brings it back.",
                "Save it for later and close", "Close without saving", "Stay")
            : new(headline, $"{loses} To save it, stay and say where the disc goes, then press Save it for later.",
                null, "Close without saving", "Stay");
    }

    /// <summary>
    /// Saves for the question's first answer, and says whether the window
    /// may close now.
    /// </summary>
    /// <remarks>
    /// A save that fails must not be followed by the window closing, which
    /// would lose the disc after the person asked to keep it. So the failure
    /// is caught here and said on the line where a save says how it went,
    /// and the window stays.
    /// </remarks>
    public bool SaveItBeforeClosing()
    {
        try
        {
            SaveItForLater();
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            HowTheSaveWent = $"It could not be saved in {_outputFolder().Trim()}: {wrong.Message}";
            Tell(nameof(HowTheSaveWent));

            return false;
        }

        return WhatClosingAsks() is null;
    }

    /// <summary>
    /// A build has begun: the line about the last save goes, and the project
    /// is remembered as it is being built.
    /// </summary>
    /// <remarks>
    /// It counts as kept only once the build has made a disc, which
    /// <see cref="TellCanSave"/> hears about when the run ends. A build that
    /// was refused or stopped wrote nothing anybody can open again.
    /// </remarks>
    internal void ABuildBegan()
    {
        HowTheSaveWent = null;
        _beingBuilt = AsItStands();
    }

    /// <summary>
    /// Another project has been opened: the line about the last save goes,
    /// and what the window holds once it has filled in is kept already, in
    /// the file it was opened from.
    /// </summary>
    internal void AProjectWasOpened()
    {
        HowTheSaveWent = null;
        _whatIsThereWasOpened = true;
    }

    private void SettleWhatIsKept()
    {
        if (_whatIsThereWasOpened)
        {
            _whatIsThereWasOpened = false;
            _kept = AsItStands();
            _how = HowItWasKept.Opened;
        }

        // Only once the run is over, which is when a disc was made or not.
        if (_beingBuilt is string built && _worthSaving())
        {
            _beingBuilt = null;

            if (_aDiscWasMade())
            {
                _kept = built;
                _how = HowItWasKept.Built;
            }
        }
    }

    // The project in the words a save writes it in, without the things that
    // differ between two saves of the same disc: who wrote it, where to,
    // when, and the size of disc.
    private string AsItStands() =>
        TheProjectAsJson.Of(_asAProject(), string.Empty, string.Empty, string.Empty, default);
    /// <summary>Drops the line about the last save, saying nothing yet.</summary>
    /// <remarks>
    /// The screen says so later, in the order it always has, so a run that
    /// starts or a new disc does not leave "Saved" on a window that has moved
    /// on.
    /// </remarks>
    internal void Forget()
    {
        HowTheSaveWent = null;

        // A new disc is kept nowhere, whatever the last one was.
        _kept = null;
        _how = HowItWasKept.Never;
        _whatIsThereWasOpened = false;
        _beingBuilt = null;
    }

    /// <summary>Says again where the last save went, or that there is none.</summary>
    internal void TellHowItWent() => Tell(nameof(HowTheSaveWent));

    /// <summary>Says again whether there is something to save and somewhere to save it.</summary>
    /// <remarks>
    /// Said after anything on the window changes and when a run starts or
    /// ends, so it is also where a project just opened, or a build just
    /// over, is taken as kept.
    /// </remarks>
    internal void TellCanSave()
    {
        SettleWhatIsKept();
        Tell(nameof(CanSaveItForLater));
    }

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
