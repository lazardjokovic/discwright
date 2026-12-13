using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// What a project opened again named that did not come back: the amber line
/// under the list.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Asked for in discwright#98, about files
/// "more prone to being moved around": being told, after loading a project,
/// that something it lists is missing. The news used to arrive in a box, and
/// a box is gone at OK while the games are still gone an hour later.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The line about what did not come back, and
/// when it is said and forgotten.
/// </para>
/// <para>
/// <strong>What it reads.</strong> What opening the project found, handed to
/// it by the screen as it opens one.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never opens a project and never
/// puts anything on the disc: opening sets the whole screen and stays with
/// it. It only says, and the screen says when.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 13 December 2026, moved as it was with
/// nothing it does changed, ahead of xniwo's ask of 12 December: a game that
/// did not come back kept, in red, with a way to find it.
/// </para>
/// </remarks>
public sealed class WhatOpeningFound : INotifyPropertyChanged
{
    private readonly Action<string> _said;

    /// <summary>Reopening, handed where to say that its line changed.</summary>
    /// <param name="said">Told the name of what changed, so the amber lines look again.</param>
    internal WhatOpeningFound(Action<string> said) => _said = said;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// What the last opened project named that could not be brought back, or
    /// nothing, because everything came back or nothing was opened.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The games that did not come back are the one part of a project that
    /// cannot sit on the window as rows, so this line is their only trace.
    /// </para>
    /// <para>
    /// It stays through builds, because a disc built while something is
    /// missing is a disc built without it, which is exactly when the line is
    /// worth reading again. A new disc, or another project opened, is a new
    /// story, and each starts the line over.
    /// </para>
    /// </remarks>
    public string? WhatDidNotComeBack { get; private set; }

    /// <summary>What opening a project found, said.</summary>
    internal void TakeTheNewsOf(Reopened back)
    {
        WhatDidNotComeBack = TheNewsAbout(back);
        TellWhatDidNotComeBack();
    }

    /// <summary>The line gone, for a new disc. Said with the rest, by <see cref="TellWhatDidNotComeBack"/>.</summary>
    internal void Forget() => WhatDidNotComeBack = null;

    internal void TellWhatDidNotComeBack()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WhatDidNotComeBack)));
        _said(nameof(WhatDidNotComeBack));
    }

    /// <summary>The line about it, or nothing when it all came back.</summary>
    private static string? TheNewsAbout(Reopened back)
    {
        if (back.WholeAgain)
        {
            return null;
        }

        List<string> said = [];

        if (back.Gone.Count > 0)
        {
            string named = back.Gone.Count <= 5
                ? string.Join(", ", back.Gone)
                : string.Join(", ", back.Gone.Take(5)) + $" and {back.Gone.Count - 5} more";

            said.Add(back.Gone.Count == 1
                ? $"1 thing this project points at is not where it left it: {named}."
                : $"{back.Gone.Count} things this project points at are not where it left them: {named}.");
        }

        if (back.Trouble.Count > 0)
        {
            said.Add(back.Trouble.Count == 1
                ? $"1 folder is still there but could not be read as a game: {back.Trouble[0].Headline}."
                : $"{back.Trouble.Count} folders are still there but could not be read as games: "
                    + string.Join("; ", back.Trouble.Select(each => each.Headline)) + ".");
        }

        said.Add("The saved file still names all of it, so putting it back and opening the project again brings it back.");

        return string.Join(" ", said);
    }
}
