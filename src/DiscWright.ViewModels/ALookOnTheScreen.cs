using System.Text;
using System.Text.Json;

using DiscWright.Core;
using DiscWright.ViewModels.Areas;

namespace DiscWright.ViewModels;

/// <summary>
/// The doors a look goes through on the screen, each one a choice the window
/// already offers somebody by hand.
/// </summary>
/// <remarks>
/// Outside the areas and outside the screen, because the screen is never to
/// grow and an area never names it. Only public doors are used, so nothing a
/// look does could not have been done with the mouse.
/// </remarks>
public static class ALookOnTheScreen
{
    /// <summary>What a look reads from this screen and puts back on it.</summary>
    public static WhatALookTouches Of(MakeADisc screen) => new(
        () => screen.Options.Look,
        screen.Look.Wear,
        () => screen.Options.Design,
        design => screen.TakeTheDesign(design is null ? null : AsText(design)),
        () => screen.Artwork.Background,
        path => screen.Artwork.Background = path,
        () => screen.Artwork.HowTheBackgroundFits?.How ?? BackgroundFit.Fill,
        fit => screen.Artwork.HowTheBackgroundFits = WaysToFit.For(fit),
        () => screen.Artwork.BackgroundColourText,
        colour => screen.Artwork.BackgroundColourText = colour,
        () => screen.Artwork.MenuFontFile,
        path => screen.Artwork.MenuFontFile = path,
        () => screen.Artwork.TheInstalledFont,
        () => screen.Artwork.TheInstalledFonts,
        screen.Artwork.TheFraming,
        screen.Artwork.FrameTheBackground,
        screen.Artwork.TheFlip,
        screen.Artwork.FlipTheBackground);

    /// <summary>
    /// What takes each save of the page a menu is arranged in: the design to
    /// the menu's look, and how the background was framed to the artwork,
    /// which keeps the one framing both windows show.
    /// </summary>
    /// <remarks>
    /// And the heading typed on the page to the box it is typed in here, but
    /// only when the page's heading changed since it last said one. The page
    /// says its heading in every save, from what this window gave it, and a
    /// heading typed here while the page is open would otherwise be put back
    /// by the page's next save of something else.
    /// </remarks>
    public static Action<string> WhatTheArrangingPageSaves(MakeADisc screen)
    {
        string? lastTyped = null;

        return saved =>
        {
            screen.TakeTheDesign(saved);
            screen.Artwork.TakeTheFramingFrom(saved);

            if (TheHeadingTypedOnThePage.In(saved) is string typed && typed != lastTyped)
            {
                lastTyped = typed;

                if (MenuLook.TidiedHeading(typed) != MenuLook.TidiedHeading(screen.Look.MenuHeading))
                {
                    screen.Look.MenuHeading = typed;
                }
            }
        };
    }

    /// <summary>A design as the arranging page saves one, which is how the screen takes a design.</summary>
    private static string AsText(MenuDesign design)
    {
        using MemoryStream text = new();

        using (Utf8JsonWriter writing = new(text))
        {
            design.WriteTo(writing);
        }

        return Encoding.UTF8.GetString(text.ToArray());
    }
}
