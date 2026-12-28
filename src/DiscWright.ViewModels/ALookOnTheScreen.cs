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
        screen.Artwork.FlipTheBackground,
        () => new ALooksSounds(screen.MusicAndExtras.Music, screen.MusicAndExtras.MoveSound, screen.MusicAndExtras.PressSound),
        sounds =>
        {
            screen.MusicAndExtras.Music = sounds.Music;
            screen.MusicAndExtras.MoveSound = sounds.Moving;
            screen.MusicAndExtras.PressSound = sounds.Pressing;
        });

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
