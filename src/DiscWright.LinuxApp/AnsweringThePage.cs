using Avalonia.Controls;
using Avalonia.Threading;

using DiscWright.Linux;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// What the window does when the page a menu is arranged in asks it for
/// something: the twin of AnsweringThePage in the Windows app, which says why
/// it is so and not otherwise.
/// </summary>
internal static class AnsweringThePage
{
    /// <summary>Has what follows the page tell it when it falls behind, and answer what it asks.</summary>
    /// <param name="window">The window that is asked.</param>
    /// <param name="screen">The disc on that window.</param>
    /// <param name="shown">The pages this program has open.</param>
    /// <param name="says">What takes each save of the page.</param>
    /// <param name="artwork">Opens Artwork, music and extras, and comes back when it is closed.</param>
    /// <param name="again">Writes the page again and opens it.</param>
    public static WhatIsBeingArranged For(
        Window window,
        MakeADisc screen,
        MenusShown shown,
        WhatThePageSays says,
        Func<Task> artwork,
        Func<Task> again)
    {
        WhatIsBeingArranged following = new(says.Take, new PicturesThePageAsksFor(new SkiaImages(), APartInAZip.Unpacked));

        following.WrittenFrom = says.WhatItIsWrittenFrom;
        following.Opened = says.Opened;

        // Another picture behind the menu or a font of somebody's own, chosen
        // on the page. Not while a disc is being made or something is open
        // over the window, which may be the very window that picture is
        // chosen in.
        following.Handed = (what, path) => Dispatcher.UIThread.Post(async () =>
        {
            if (!following.IsFollowing || window.OwnedWindows.Count > 0 || screen.Work.IsWorking)
            {
                return;
            }

            string? toSay = what switch
            {
                WhatIsBeingArranged.Font => says.TakeAFont(path),
                WhatIsBeingArranged.Fit => says.TakeAWayToFit(path),
                _ => says.TakeABackground(path),
            };

            await Shown();

            // To the page as it is now, which may be a new one.
            if (toSay is not null)
            {
                following.Say(toSay);
            }
        });

        // Not from inside the look that found the ask: opening a window
        // there would leave that look unfinished for as long as it is open.
        following.Asked = what => Dispatcher.UIThread.Post(async () =>
        {
            if (!following.IsFollowing)
            {
                return;
            }

            shown.BringForward(0);

            // Something is already open over the window, or a disc is being
            // made: the window is in front now, and that is all.
            if (window.OwnedWindows.Count > 0 || screen.Work.IsWorking)
            {
                return;
            }

            if (what == WhatIsBeingArranged.Again)
            {
                await again();
                return;
            }

            await artwork();

            if (following.IsFollowing)
            {
                await Shown();
            }
        });

        return following;

        // Written again when it no longer shows the disc as it is, and
        // otherwise only put in front.
        async Task Shown()
        {
            if (following.TheDiscHasMovedOn)
            {
                await again();
            }
            else
            {
                shown.BringTheLastForward();
            }
        }
    }
}
