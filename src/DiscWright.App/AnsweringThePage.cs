using System.Windows;

using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// What the window does when the page a menu is arranged in asks it for
/// something: open Artwork, music and extras, or write the page again.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 12 December 2026, asked for a way from the page to
/// the artwork, and for the page to keep up when the artwork changes. The
/// page is another program's window and can only leave a note in its folder:
/// <see cref="WhatIsBeingArranged"/> reads the notes, and this is what each
/// one comes to.
/// </para>
/// <para>
/// Sent there from the page, somebody is handed back to it when they close
/// what they were sent to: written again when they changed anything it
/// shows, and simply put in front when they did not. A change made in this
/// window without being sent is only told to the page, which offers to show
/// it, because writing a page again forgets what it could undo.
/// </para>
/// </remarks>
internal static class AnsweringThePage
{
    /// <summary>Has what follows the page tell it when it falls behind, and answer what it asks.</summary>
    /// <param name="window">The window that is asked.</param>
    /// <param name="screen">The disc on that window.</param>
    /// <param name="pages">The pages this program has open.</param>
    /// <param name="says">What takes each save of the page.</param>
    /// <param name="artwork">Opens Artwork, music and extras, and comes back when it is closed.</param>
    /// <param name="again">Writes the page again and opens it.</param>
    public static WhatIsBeingArranged For(
        Window window,
        MakeADisc screen,
        OnePreviewAtATime pages,
        WhatThePageSays says,
        Action artwork,
        Action again)
    {
        WhatIsBeingArranged following = new(says.Take, new PicturesThePageAsksFor(new WindowsImages(), APartInAZip.Unpacked));

        following.WrittenFrom = says.WhatItIsWrittenFrom;
        following.Opened = says.Opened;

        // Another picture behind the menu or a font of somebody's own, chosen
        // on the page: put on the disc, and the page written again to show
        // it. One that cannot be used is said on the page. Not while a disc is
        // being made or something is open over the window, which may be the
        // very window that picture is chosen in.
        following.Handed = (what, path) => window.Dispatcher.BeginInvoke(() =>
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

            if (following.TheDiscHasMovedOn)
            {
                again();
            }
            else
            {
                pages.BringTheLastForward();
            }

            // To the page as it is now, which may be a new one.
            if (toSay is not null)
            {
                following.Say(toSay);
            }
        });

        // Not from inside the look that found the ask: opening a window
        // there would leave that look unfinished for as long as it is open.
        following.Asked = what => window.Dispatcher.BeginInvoke(() =>
        {
            if (!following.IsFollowing)
            {
                return;
            }

            if (window.WindowState == WindowState.Minimized)
            {
                window.WindowState = WindowState.Normal;
            }

            window.Activate();

            // Something is already open over the window, or a disc is being
            // made: the window is in front now, and that is all.
            if (window.OwnedWindows.Count > 0 || screen.Work.IsWorking)
            {
                return;
            }

            if (what == WhatIsBeingArranged.Again)
            {
                again();
                return;
            }

            artwork();

            if (!following.IsFollowing)
            {
                return;
            }

            if (following.TheDiscHasMovedOn)
            {
                again();
            }
            else
            {
                pages.BringTheLastForward();
            }
        });

        return following;
    }
}
