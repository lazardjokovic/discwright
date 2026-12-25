using DiscWright.Core;

namespace DiscWright.Staging;

/// <summary>
/// Whether every game and add-on of a project is still where it was added
/// from, asked before a build writes anything.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, 20 December 2026, on 2.2.0: "Deleting a game folder ... after
/// adding it to DW and then clicking 'build it' will error." A game is read
/// once, when it is added, and the list on the window is what was read then.
/// Nothing looked again. The build found out when it came to copy the first
/// file that was not there: "Something went wrong while building the discs",
/// Windows' own words about a path, no game named, and every game before it
/// already copied into a disc folder that was left half made.
/// </para>
/// <para>
/// The first thing found is the one said. Somebody who puts it back and
/// builds again is told the next, if there is one, and a list of forty files
/// of a folder that was moved would say less than the folder's name does.
/// </para>
/// <para>
/// Only the games and their add-ons. The music, the manual and the extras
/// each have their own way of being missed, said on the window before a
/// build is asked for.
/// </para>
/// </remarks>
public static class WhatHasGoneSinceItWasAdded
{
    /// <summary>The first game, file or add-on that is not there, as a refusal, or nothing.</summary>
    public static Refusal? From(DiscProject project, IFileSystem files)
    {
        foreach (GameFolder game in project.Games)
        {
            if (!files.FolderExists(game.Path))
            {
                return Refusals.AGameIsNotWhereItWasAddedFrom(game.Name, game.Path);
            }

            foreach (ListedFile file in game.Files)
            {
                string here = System.IO.Path.Combine(game.Path, file.RelativePath);

                if (!files.FileExists(here))
                {
                    return Refusals.AFileOfAGameHasGone(game.Name, here);
                }
            }
        }

        foreach (AddOn addOn in project.AddOnsOrNone)
        {
            string? gone = !(addOn.IsFiles ? files.FolderExists(addOn.Path) : files.FileExists(addOn.Path))
                ? addOn.Path
                : addOn.PartsOrNone.Select(part => part.Path).FirstOrDefault(part => !files.FileExists(part));

            if (gone is not null)
            {
                return Refusals.AnAddOnHasGone(TheGameOf(project, addOn), gone);
            }
        }

        return null;
    }

    private static string TheGameOf(DiscProject project, AddOn addOn) =>
        addOn.BelongsTo >= 0 && addOn.BelongsTo < project.Games.Count ? project.Games[addOn.BelongsTo].Name : project.Label;
}
