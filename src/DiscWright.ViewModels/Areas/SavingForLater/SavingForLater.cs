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
/// went.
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

    /// <summary>Saving, handed what it writes with and what it asks of the screen.</summary>
    /// <param name="builder">Writes the recipe where the discs would go.</param>
    /// <param name="worthSaving">Whether nothing is running and there is anything on the disc.</param>
    /// <param name="asAProject">The project as it stands.</param>
    /// <param name="medium">The size of disc chosen.</param>
    /// <param name="outputFolder">The folder the discs go to, where the recipe goes too.</param>
    internal SavingForLater(
        IBuildDiscs builder,
        Func<bool> worthSaving,
        Func<DiscProject> asAProject,
        Func<Medium> medium,
        Func<string> outputFolder)
    {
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

        HowTheSaveWent = $"Saved. Open one you built finds it in {_outputFolder()}.";
        Tell(nameof(HowTheSaveWent));
    }
    /// <summary>Drops the line about the last save, saying nothing yet.</summary>
    /// <remarks>
    /// The screen says so later, in the order it always has, so a run that
    /// starts or a new disc does not leave "Saved" on a window that has moved
    /// on.
    /// </remarks>
    internal void Forget() => HowTheSaveWent = null;

    /// <summary>Says again where the last save went, or that there is none.</summary>
    internal void TellHowItWent() => Tell(nameof(HowTheSaveWent));

    /// <summary>Says again whether there is something to save and somewhere to save it.</summary>
    internal void TellCanSave() => Tell(nameof(CanSaveItForLater));

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
