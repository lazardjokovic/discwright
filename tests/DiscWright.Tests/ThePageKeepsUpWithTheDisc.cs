using DiscWright.Core;
using DiscWright.ViewModels;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The window knows when the page a menu is arranged in has fallen behind the
/// disc, and never mistakes what the page did itself for that.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 12 December 2026: he chose another background with
/// the arranging page open, and the page went on showing the old one. What
/// reads and writes the notes between the two is held to account in
/// <see cref="TheArrangingPageSeesOnlyCheckedPictures"/>, beside the other
/// thing the page asks the app for.
/// </remarks>
public sealed class ThePageKeepsUpWithTheDisc
{
    private static DiscProject AProject() => new(
        "SHELF",
        [],
        new DiscOptions(Look: new MenuLook(Heading: "My Shelf"), Design: new MenuDesign(Panel: new DesignPanel(10, 10, 240, 370))),
        Artwork: new DiscArtwork(BackgroundPath: @"C:\art\one.png", Kept: new KeptPart(0.2, 0.3, 2.0)),
        Extras: new DiscExtras(MusicPath: @"C:\art\tune.mp3"),
        AddOns: []);

    [Fact]
    public void What_the_page_sets_itself_is_no_part_of_what_it_was_written_from()
    {
        DiscProject project = AProject();
        string written = WhatAPageIsWrittenFrom.Of(project, "DVD5");

        // Arranged differently, headed differently, another part of the
        // background kept: all done on the page, and the page shows them.
        Assert.Equal(written, WhatAPageIsWrittenFrom.Of(
            project with
            {
                Options = project.Options with { Design = null, Look = project.Options.Look! with { Heading = "Another" } },
                Artwork = project.Artwork! with { Kept = null }
            },
            "DVD5"));

        Assert.Equal(written, WhatAPageIsWrittenFrom.Of(
            project with { Options = project.Options with { Design = new MenuDesign(Panel: new DesignPanel(300, 20, 200, 300)) } }, "DVD5"));
    }

    [Fact]
    public void Everything_else_somebody_can_change_in_the_window_is()
    {
        DiscProject project = AProject();
        string written = WhatAPageIsWrittenFrom.Of(project, "DVD5");

        DiscProject[] changed =
        [
            project with { Artwork = project.Artwork! with { BackgroundPath = @"C:\art\two.png" } },
            project with { Artwork = project.Artwork! with { BackgroundColour = "#102030" } },
            project with { Artwork = project.Artwork! with { MenuFontPath = @"C:\art\a.ttf" } },
            project with { Artwork = project.Artwork! with { BackgroundAsIs = true } },
            project with { Artwork = null },
            project with { Extras = new DiscExtras(MusicPath: @"C:\art\other.mp3") },
            project with { Extras = project.Extras! with { ManualPath = @"C:\art\manual.pdf" } },
            project with { Label = "ANOTHER" },
            project with { Options = project.Options with { Look = project.Options.Look! with { ListOn = MenuSide.Left } } },
            project with { Options = project.Options with { Look = project.Options.Look! with { HeadingHidden = true } } },
            project with { Options = project.Options with { Look = project.Options.Look! with { Ink = "#FFD24A" } } },
            project with { Options = project.Options with { ADiscForEachGame = true } }
        ];

        Assert.All(changed, each => Assert.NotEqual(written, WhatAPageIsWrittenFrom.Of(each, "DVD5")));

        // And the size of disc, which decides how many discs the menu is on.
        Assert.NotEqual(written, WhatAPageIsWrittenFrom.Of(project, "CD"));
    }

    [Fact]
    public void What_the_page_saves_never_makes_the_screen_look_moved_on_and_a_change_in_the_window_does()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        screen.Label = "SHELF";

        string written = screen.Preview.WhatAPageWouldBeWrittenFrom();
        Action<string> take = new WhatThePageSays(screen).Take;

        // Everything a page saves at once: parts moved, a heading typed, the
        // background framed, words chosen.
        take("{ \"format\": 1, \"panel\": { \"left\": 262, \"top\": 10, \"width\": 240, \"height\": 370, \"colour\": \"#102030\", \"opacity\": 40 },"
            + " \"list\": { \"left\": 60, \"top\": 60, \"width\": 220, \"height\": 300 }, \"line\": { \"left\": 72, \"top\": 356, \"width\": 260 },"
            + " \"words\": { \"Exit\": \"Leave\" }, \"menuHeading\": \"My Shelf of Old Games\","
            + " \"backgroundKept\": { \"across\": 0.2, \"down\": 0.3, \"zoom\": 2 } }");

        Assert.True(screen.IsArranged);
        Assert.Equal("My Shelf of Old Games", screen.Look.MenuHeading);
        Assert.Equal(written, screen.Preview.WhatAPageWouldBeWrittenFrom());

        screen.Artwork.BackgroundColourText = "#1b3a4b";

        Assert.NotEqual(written, screen.Preview.WhatAPageWouldBeWrittenFrom());

        // Changed back, and the page is not behind after all.
        screen.Artwork.BackgroundColourText = string.Empty;

        Assert.Equal(written, screen.Preview.WhatAPageWouldBeWrittenFrom());
    }

    [Fact]
    public void The_window_has_what_follows_the_page_answer_it_and_hands_somebody_back()
    {
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml.cs"));
        string answering = File.ReadAllText(Repository.File("src", "DiscWright.App", "AnsweringThePage.cs")).ReplaceLineEndings("\n");

        Assert.Contains(
            "Arranged ??= AnsweringThePage.For(this, _screen, _previews, new WhatThePageSays(_screen), ",
            window,
            StringComparison.Ordinal);
        Assert.Contains("() => WhatElseGoesOnIt(this, e), () => ArrangeTheMenu(this, e));", window, StringComparison.Ordinal);

        // As a page is opened, what it starts by saying is noted.
        Assert.Contains("following.Opened = says.Opened;", answering, StringComparison.Ordinal);

        Assert.Contains("following.WrittenFrom = screen.Preview.WhatAPageWouldBeWrittenFrom;", answering, StringComparison.Ordinal);

        // Never from inside the look that found the ask.
        Assert.Contains("following.Asked = what => window.Dispatcher.BeginInvoke(() =>", answering, StringComparison.Ordinal);

        // Not over a window that is already open, nor while a disc is being made.
        Assert.Contains("if (window.OwnedWindows.Count > 0 || screen.Work.IsWorking)\n            {\n                return;\n            }", answering, StringComparison.Ordinal);

        // Sent to the artwork: written again when it changed, put in front when not.
        Assert.Contains(
            "artwork();\n\n            if (!following.IsFollowing)\n            {\n                return;\n            }\n\n"
                + "            if (following.TheDiscHasMovedOn)\n            {\n                again();\n            }\n            else\n            {\n                pages.BringTheLastForward();\n            }",
            answering,
            StringComparison.Ordinal);
    }
}
