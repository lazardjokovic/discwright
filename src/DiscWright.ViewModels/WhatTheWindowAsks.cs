using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// The questions the window asks of its own accord, worded here so a test can
/// read them: replacing what is on the window, starting a new disc, erasing a
/// disc, pushing a tray shut, and an add-on added on its own.
/// </summary>
/// <remarks>
/// They were worded inside the window, where nothing could read them, beside
/// the set's questions and the preview's, which already lived here. Moved as
/// they were, word for word, so the next change to how a question is asked
/// has every question in front of it.
/// </remarks>
public static class WhatTheWindowAsks
{
    /// <summary>Before a disc opened from a file takes the place of what is on the window.</summary>
    public static AQuestion ToReplaceWhatIsHere() => new(
        "Replace what is on the window?",
        "Opening a disc puts its games, its name and its settings here, and takes away what is here now. "
            + "Nothing on disk is touched either way.",
        "Open it",
        "Leave this alone")
    {
        IfClosed = AnAnswer.TheOtherWay,
        ThrowsSomethingAway = AnAnswer.TheLikelyOne,
    };

    /// <summary>Before a look dropped on the window takes the place of the one the menu wears.</summary>
    /// <param name="look">The file, by its own name.</param>
    public static AQuestion ToWearAnotherLook(string look) => new(
        $"Put {look} on the menu?",
        "The background, the font, the colours and how the menu was arranged are replaced. "
            + "To be able to go back, keep the look it has now first, under Artwork, music and extras.",
        "Use this look",
        "Leave the menu alone")
    {
        IfClosed = AnAnswer.TheOtherWay,
        ThrowsSomethingAway = AnAnswer.TheLikelyOne,
    };

    /// <summary>Before Start a new disc clears the window.</summary>
    public static AQuestion ToStartANewDisc() => new(
        "Start a new disc?",
        "What is on the screen now goes: the games, the name, the artwork and the manual. "
            + "Nothing already built or burned is touched. A folder you chose for the discs stays; "
            + "one that was only suggested from the game goes with it.",
        "Keep what is here",
        "Start a new disc")
    {
        IfClosed = AnAnswer.TheLikelyOne,
        ThrowsSomethingAway = AnAnswer.TheOtherWay,
    };

    /// <summary>Before the one disc an erase would make usable is erased, on a machine with one writer.</summary>
    /// <param name="holding">What is in the drive, as the drive says it.</param>
    /// <param name="drive">The drive's letter.</param>
    public static AQuestion ToErase(string holding, string drive) => new(
        $"Erase the {holding} in {drive}?",
        "Everything on it goes, and it cannot be got back. A quick erase takes under a minute, and "
            + "then the disc can be written to again.",
        "Leave it alone",
        "Erase it")
    {
        IfClosed = AnAnswer.TheLikelyOne,
        ThrowsSomethingAway = AnAnswer.TheOtherWay,
    };

    /// <summary>When a written disc has been pushed out and the drive cannot pull its tray in.</summary>
    /// <param name="drive">The drive's letter.</param>
    public static AQuestion ToPushTheTrayShut(string drive) => new(
        $"Push the tray of {drive} shut",
        $"The disc is written, and {drive} has pushed it out so it can be read back properly. "
            + "This drive cannot pull its own tray in. Once it is shut, every file on the disc is checked.",
        "The tray is shut",
        "Do not check it")
    {
        IfClosed = AnAnswer.TheOtherWay,
    };

    /// <summary>
    /// When Find it... was pointed at a folder that holds a game, and nothing
    /// says it is the one that is missing.
    /// </summary>
    /// <param name="missing">The game that was asked for.</param>
    /// <param name="there">The game the folder holds.</param>
    public static AQuestion WhetherItIsThatGame(AGameNotFound missing, GameFolder there)
    {
        ArgumentNullException.ThrowIfNull(missing);
        ArgumentNullException.ThrowIfNull(there);

        string itWas = missing.Game.Installer is { Length: > 0 } installer
            ? $"Its installer was {APath.GetFileName(installer)}"
            : $"It was in a folder called {NameOf(missing.Folder)}";
        string thisIs = missing.Game.Installer is { Length: > 0 } && there.Installer is ListedFile here
            ? $"the one in this folder is {here.Name}"
            : $"this folder is called {NameOf(there.Path)}";

        return new(
            $"Is that {missing.Name}?",
            $"{itWas}, and {thisIs}. Taken anyway, what is in this folder goes on the disc as {missing.Name}.",
            $"Yes, that is {missing.Name}",
            "No, leave it missing")
        {
            IfClosed = AnAnswer.TheOtherWay,
        };
    }

    private static string NameOf(string folder)
    {
        string trimmed = folder.TrimEnd('\\', '/');

        return APath.GetFileName(trimmed) is { Length: > 0 } name ? name : trimmed;
    }

    /// <summary>When what was added installs onto a game rather than being one.</summary>
    /// <param name="installer">The add-on's installer, by name.</param>
    public static AQuestion AboutAnAddOnOnItsOwn(string? installer) => new(
        "That looks like an add-on, not a game",
        $"{installer} installs onto a game rather than being one. On a disc of its own it appears "
            + "in the menu as a game, and running it does nothing, because the game it belongs to is not "
            + "there. To put it with its game, add the game first, pick it in the list, and press "
            + "Attach an add-on under the list.",
        "Leave it for now",
        "Put it on anyway")
    {
        IfClosed = AnAnswer.TheLikelyOne,
    };
}
