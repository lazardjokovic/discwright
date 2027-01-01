using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The text at the heart of a look kept as a file, and the files beside it:
/// what goes in, and what a stranger's look may name when it comes back.
/// </summary>
/// <remarks>
/// Decided by the owner on 10 December 2026: one file, unpacked only by the
/// app; bare names inside; the background and an own font travel, music and
/// sounds stay out but their loudness travels; an installed font by name.
/// </remarks>
public sealed class ALookKeptAsAFile
{
    private const string Unpacked = @"C:\unpacked\look";

    private static readonly MenuLook SomeLook = new(
        ListOn: MenuSide.Left, Heading: "Emberfall", Font: MenuFont.Georgia, Ink: "#e0c080",
        MusicLoudness: MenuLoudness.Quieter, SoundsLoudness: MenuLoudness.Louder);

    private static readonly MenuDesign SomeDesign = new(
        Border: @"C:\Users\me\Pictures\stone\stone-border.png",
        Shaped: true,
        Pictures:
        [
            new DesignPicture(@"C:\Users\me\Pictures\logo.png", 455, 50, 280, 78),
            new DesignPicture(@"D:\other\logo.png", 10, 10, 100, 40),
            new DesignPicture(@"C:\Users\me\Pictures\logo.png", 10, 300, 100, 40),
            new DesignPicture(@"E:\third\LOGO.png", 10, 400, 100, 40),
            new DesignPicture(@"C:\Users\me\Pictures\Bob's logo.png", 300, 400, 100, 40),
        ]);

    [Theory]
    [InlineData(0, 1)]
    [InlineData(90, 6)]
    public void A_background_turned_is_kept_in_a_look_an_older_DiscWright_refuses(int turned, int format)
    {
        AKeptLook kept = new(SomeLook, Background: @"C:\art\back.png", Kept: new KeptPart(0.25, 0.5, 2, turned));

        string text = ALookFile.Write(kept).Text;

        Assert.Equal(format, System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty("format").GetInt32());
        Assert.Equal(new KeptPart(0.25, 0.5, 2, turned), Read(text).Kept);
    }

    [Fact]
    public void A_look_kept_and_read_again_is_the_look_that_was_kept()
    {
        AKeptLook kept = new(SomeLook, SomeDesign, @"C:\Users\me\Videos\embers.webp", BackgroundFit.Fit, null, @"C:\fonts\Cinzel.ttf");

        (string text, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(kept);
        AKeptLook back = Read(text);

        Assert.Equal(SomeLook, back.Look);
        Assert.Equal(BackgroundFit.Fit, back.Fit);
        Assert.Equal(APath.Combine(Unpacked, "background.webp"), back.Background);
        Assert.Equal(APath.Combine(Unpacked, "font.ttf"), back.FontFile);
        Assert.Null(back.InstalledFont);

        // The arrangement is the one kept, every picture named inside.
        Assert.Equal(SomeDesign.Naming(from => APath.Combine(Unpacked, files.Single(each => each.From == from).Inside)), back.Design);
    }

    [Fact]
    public void Every_file_goes_in_once_under_a_bare_name_of_its_own()
    {
        (_, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(
            new AKeptLook(SomeLook, SomeDesign, @"C:\x\logo.png", FontFile: @"C:\fonts\a.otf"));

        Assert.Equal(
            ["background.png", "font.otf", "stone-border.png", "logo.png", "logo-2.png", "LOGO-3.png", "Bob_s logo.png"],
            files.Select(each => each.Inside));
        Assert.Equal(files.Count, files.Select(each => each.From).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(files, each => Assert.True(ALookFile.IsABareName(each.Inside), each.Inside));
    }

    [Fact]
    public void Nothing_of_where_the_files_were_on_this_machine_goes_in()
    {
        (string text, _) = ALookFile.Write(new AKeptLook(SomeLook, SomeDesign, @"C:\Users\me\Videos\embers.webp", FontFile: @"C:\fonts\Cinzel.ttf"));

        Assert.DoesNotContain(@"\\", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Users", text, StringComparison.Ordinal);
        Assert.DoesNotContain("C:", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Music_and_sounds_stay_out_and_how_loud_they_play_goes_in()
    {
        (string text, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(new AKeptLook(SomeLook));

        Assert.Empty(files);
        Assert.Contains("\"MusicLoudness\": \"Quieter\"", text, StringComparison.Ordinal);
        Assert.DoesNotContain("MusicFile", text, StringComparison.Ordinal);
        Assert.DoesNotContain("SoundFile", text, StringComparison.Ordinal);
        Assert.Equal(MenuLoudness.Louder, Read(text).Look!.SoundsLoudness);
    }

    [Fact]
    public void An_installed_font_goes_by_its_name_alone()
    {
        (string text, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(new AKeptLook(SomeLook, InstalledFont: "Cinzel Decorative"));

        Assert.Empty(files);
        Assert.Equal("Cinzel Decorative", Read(text).InstalledFont);
        Assert.Null(Read(text).FontFile);
    }

    [Fact]
    public void A_name_given_a_number_never_takes_one_another_picture_already_has()
    {
        (_, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(new AKeptLook(Design: new MenuDesign(Pictures:
        [
            new DesignPicture(@"C:\a\logo-2.png", 1, 1, 10, 10),
            new DesignPicture(@"C:\b\logo.png", 1, 1, 10, 10),
            new DesignPicture(@"C:\c\logo.png", 1, 1, 10, 10),
        ])));

        Assert.Equal(["logo-2.png", "logo.png", "logo-3.png"], files.Select(each => each.Inside));
    }

    [Fact]
    public void A_font_file_of_its_own_is_worn_rather_than_an_installed_one_it_also_names()
    {
        AKeptLook back = Read("""{"format": 1, "kind": "look", "fontFile": "font.ttf", "installedFont": "Cinzel"}""");

        Assert.Equal(APath.Combine(Unpacked, "font.ttf"), back.FontFile);
        Assert.Null(back.InstalledFont);
    }

    [Fact]
    public void A_colour_comes_back_only_when_there_is_no_picture()
    {
        Assert.Equal("#102030", Read(ALookFile.Write(new AKeptLook(BackgroundColour: "#102030")).Text).BackgroundColour);
        Assert.Null(Read("""{"format": 1, "kind": "look", "background": "b.png", "backgroundColour": "#102030"}""").BackgroundColour);
    }

    [Theory]
    [InlineData("not a file")]
    [InlineData("[]")]
    [InlineData("""{"format": 1}""")]
    [InlineData("""{"format": 1, "kind": "template"}""")]
    public void Anything_that_does_not_say_it_is_a_look_is_not_one(string text)
    {
        Assert.Equal("That is not a DiscWright look", Refused(text).Headline);
    }

    [Fact]
    public void One_written_by_a_newer_DiscWright_is_left_to_it()
    {
        Assert.Equal("That look was made by a newer DiscWright", Refused("""{"format": 7, "kind": "look"}""").Headline);
        Assert.Equal("That look was made by a newer DiscWright", Refused("""{"format": 6.5, "kind": "look"}""").Headline);
    }

    // ------------------------------------------- a look says when it is newer

    private static readonly DesignPicture APicture = new(@"C:\x\p.png", 100, 100, 60, 40);

    /// <summary>Designs 2.1.0 knew all of, and designs it did not.</summary>
    public static TheoryData<string, int> WhatADesignNeeds => new()
    {
        { "none", 1 },
        { "a panel", 1 },
        { "how big it opens", 1 },
        { "lines across the pictures", 4 },
        { "a picture for one game", 4 },
        { "a picture", 1 },
        { "a picture at the menu's very edge", 1 },
        { "the list's bar", 2 },
        { "the disc's message", 2 },
        { "the list on a game's screen", 2 },
        { "a see-through picture", 2 },
        { "a turned picture", 2 },
        { "a picture flipped across", 2 },
        { "a picture flipped down", 2 },
        { "a picture off the left", 2 },
        { "a picture off the top", 2 },
        { "a picture off the right", 2 },
        { "a picture off the bottom", 2 },
        { "the second picture turned", 2 },
        { "round corners", 3 },
        { "the screens placed apart", 3 },
        { "the fade", 3 },
        { "the install bar", 1 },
        { "the buttons as they come", 1 },
        { "the buttons' letters", 3 },
        { "the buttons' ring", 3 },
        { "a thicker ring", 3 },
        { "the buttons pushed", 3 },
        { "a picture on top", 3 },
        { "a picture kept to a screen", 3 },
    };

    private static MenuDesign? TheDesignCalled(string what) => what switch
    {
        "none" => null,
        "a panel" => new MenuDesign(Panel: new DesignPanel(10, 10, 200, 300), List: new DesignList(20, 90, 180, 200)),
        "a picture" => new MenuDesign(Pictures: [APicture]),
        "a picture at the menu's very edge" => new MenuDesign(Pictures: [APicture with { Left = 0, Top = 0, Width = MenuDesign.StageWidth, Height = MenuDesign.StageHeight }]),
        "the list's bar" => new MenuDesign(Bar: new DesignBar(700, 96, 300)),
        "the disc's message" => new MenuDesign(Line: new DesignLine(20, 420, 300)),
        "the list on a game's screen" => new MenuDesign(List: new DesignList(20, 90, 180, 200), ListOfAGame: new DesignList(20, 90, 180, 100)),
        "a see-through picture" => new MenuDesign(Pictures: [APicture with { Opacity = 60 }]),
        "a turned picture" => new MenuDesign(Pictures: [APicture with { Turned = 90 }]),
        "a picture flipped across" => new MenuDesign(Pictures: [APicture with { FlipAcross = true }]),
        "a picture flipped down" => new MenuDesign(Pictures: [APicture with { FlipDown = true }]),
        "a picture off the left" => new MenuDesign(Pictures: [APicture with { Left = -1 }]),
        "a picture off the top" => new MenuDesign(Pictures: [APicture with { Top = -1 }]),
        "a picture off the right" => new MenuDesign(Pictures: [APicture with { Left = MenuDesign.StageWidth - 59 }]),
        "a picture off the bottom" => new MenuDesign(Pictures: [APicture with { Top = MenuDesign.StageHeight - 39 }]),
        "the second picture turned" => new MenuDesign(Pictures: [APicture, APicture with { Turned = 15 }]),
        "the screens placed apart" => new MenuDesign(OnAGame: new MenuDesign(LineIn: MenuDesign.LineInItsCorner)),
        "round corners" => new MenuDesign(Rounded: 12),
        "the fade" => new MenuDesign(Fade: true),
        "how big it opens" => new MenuDesign(OpensAt: 200),
        "lines across the pictures" => new MenuDesign(Scanlines: 30),
        "a picture for one game" => new MenuDesign(Pictures: [APicture, APicture with { ShownOn = "game", Game = "Harbour" }]),
        "the install bar" => new MenuDesign(Progress: new DesignProgress()),
        "the buttons as they come" => new MenuDesign(Buttons: new DesignButtons()),
        "the buttons' letters" => new MenuDesign(Buttons: new DesignButtons(Words: "#FFB000")),
        "the buttons' ring" => new MenuDesign(Buttons: new DesignButtons(Lit: "#FF3060")),
        "a thicker ring" => new MenuDesign(Buttons: new DesignButtons(LitWidth: 3)),
        "the buttons pushed" => new MenuDesign(Buttons: new DesignButtons(Pushed: true)),
        "a picture on top" => new MenuDesign(Pictures: [APicture, APicture with { OnTop = true }]),
        "a picture kept to a screen" => new MenuDesign(Pictures: [APicture with { ShownOn = "games" }]),
        _ => throw new ArgumentOutOfRangeException(nameof(what)),
    };

    [Theory]
    [MemberData(nameof(WhatADesignNeeds))]
    public void A_look_says_a_newer_format_only_when_its_arrangement_has_something_an_older_app_did_not_know(string what, int format)
    {
        // 2.1.0 took what it knew from a look and left the rest without a
        // word: a look made here opened there with its moved bar gone and its
        // turned picture upright. It refuses a format above its own by name,
        // so the look says 2, and only when it must, so the rest still open.
        MenuDesign? design = TheDesignCalled(what);

        Assert.Equal(format, design?.TheFormatItNeeds ?? 1);

        (string text, _) = ALookFile.Write(new AKeptLook(SomeLook, design));
        using System.Text.Json.JsonDocument written = System.Text.Json.JsonDocument.Parse(text);

        Assert.Equal(format, written.RootElement.GetProperty("format").GetInt32());

        if (design is not null)
        {
            // And the arrangement inside says the same, for the reader that
            // is handed that part alone.
            Assert.Equal(format, written.RootElement.GetProperty("design").GetProperty("format").GetInt32());

            // As does the arrangement written by itself, which is what a
            // saved project and the arranging page are handed.
            using System.Text.Json.JsonDocument alone = System.Text.Json.JsonDocument.Parse(design.Written());

            Assert.Equal(format, alone.RootElement.GetProperty("format").GetInt32());
        }
    }

    [Fact]
    public void A_look_that_says_2_is_read_here_with_everything_in_it()
    {
        MenuDesign design = new(
            List: new DesignList(20, 90, 180, 200),
            Line: new DesignLine(20, 420, 300),
            ListOfAGame: new DesignList(20, 90, 180, 100),
            Bar: new DesignBar(700, 96, 300, 12, "#102030", "#405060", true));

        AKeptLook back = Read(ALookFile.Write(new AKeptLook(SomeLook, design)).Text);

        Assert.Equal(design.Line, back.Design?.Line);
        Assert.Equal(design.ListOfAGame, back.Design?.ListOfAGame);
        Assert.Equal(design.Bar, back.Design?.Bar);
        Assert.Equal(6, ALookFile.Format);
    }

    public static TheoryData<string> NamesThatGoSomewhere =>
    [
        @"..\evil.png", @"C:\Windows\evil.png", @"\\server\share\evil.png", "sub/evil.png", "file:///C:/evil.png",
        "evil.exe", "evil.png.exe", "evil.hta", "evil..png", "evil.png:stream", "evil\"x.png", " evil.png",
    ];

    [Theory]
    [MemberData(nameof(NamesThatGoSomewhere))]
    public void A_background_named_anywhere_but_inside_refuses_the_look(string name)
    {
        Assert.Equal(
            "That look names a file it may not",
            Refused("{\"format\": 1, \"kind\": \"look\", \"background\": " + System.Text.Json.JsonSerializer.Serialize(name) + "}").Headline);
    }

    [Theory]
    [MemberData(nameof(NamesThatGoSomewhere))]
    [InlineData("font.png")]
    [InlineData("font.woff")]
    public void A_font_named_anywhere_but_inside_or_not_a_font_refuses_the_look(string name)
    {
        Assert.Equal(
            "That look names a file it may not",
            Refused("{\"format\": 1, \"kind\": \"look\", \"fontFile\": " + System.Text.Json.JsonSerializer.Serialize(name) + "}").Headline);
    }

    [Fact]
    public void A_picture_of_its_arrangement_named_anywhere_but_inside_refuses_the_look()
    {
        Assert.Equal(
            "That menu names a file it may not",
            Refused("""{"format": 1, "kind": "look", "design": {"format": 1, "kind": "template", "border": "..\\evil.png"}}""").Headline);
    }

    [Fact]
    public void An_arrangement_that_is_not_a_whole_menu_refuses_the_look()
    {
        Assert.Equal(
            "That is not a whole menu",
            Refused("""{"format": 1, "kind": "look", "design": {"format": 1, "kind": "border", "border": "b.png"}}""").Headline);
    }

    [Theory]
    [InlineData("background", "b.webp", ALookFile.MostABackgroundWeighs)]
    [InlineData("fontFile", "f.ttf", ALookFile.MostAFontWeighs)]
    public void A_file_it_names_that_is_missing_or_too_big_refuses_the_look(string what, string name, long most)
    {
        string text = "{\"format\": 1, \"kind\": \"look\", \"" + what + "\": \"" + name + "\"}";

        Assert.Equal("Part of that look is not there", Refused(text, _ => null).Headline);
        Assert.Equal("Part of that look is too big", Refused(text, _ => most + 1).Headline);
        Assert.IsType<Outcome<AKeptLook>.Ok>(ALookFile.Read(text, Unpacked, _ => most));
    }

    [Theory]
    [InlineData("Cinzel", "Cinzel")]
    [InlineData(@"..\fonts\evil.ttf", null)]
    [InlineData("C:evil", null)]
    [InlineData("", null)]
    public void An_installed_font_is_only_ever_a_name(string said, string? kept)
    {
        Assert.Equal(kept, Read("{\"format\": 1, \"kind\": \"look\", \"installedFont\": " + System.Text.Json.JsonSerializer.Serialize(said) + "}").InstalledFont);
    }

    [Fact]
    public void Only_the_files_it_names_are_asked_about_and_only_inside()
    {
        List<string> asked = [];
        (string text, _) = ALookFile.Write(new AKeptLook(SomeLook, SomeDesign, @"C:\x\b.png", FontFile: @"C:\f.ttf"));

        ALookFile.Read(text, Unpacked, path => { asked.Add(path); return 10; });

        Assert.All(asked, path => Assert.Equal(Unpacked, APath.GetDirectoryName(path)));
        Assert.Equal(7, asked.Count);
    }

    private static AKeptLook Read(string text) =>
        Assert.IsType<Outcome<AKeptLook>.Ok>(ALookFile.Read(text, Unpacked, _ => 10)).Value;

    private static Refusal Refused(string text, Func<string, long?>? sizeOf = null) =>
        Assert.IsType<Outcome<AKeptLook>.No>(ALookFile.Read(text, Unpacked, sizeOf ?? (_ => 10))).Refusal;
}
