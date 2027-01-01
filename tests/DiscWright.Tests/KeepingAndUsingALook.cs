using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The window's half of a look kept as a file: what is kept from a disc, and
/// everything a kept look puts back on one, through the same doors a choice
/// made by hand goes through.
/// </summary>
public sealed class KeepingAndUsingALook
{
    private static readonly AnInstalledFont Cinzel = new("Cinzel", @"C:\Windows\Fonts\Cinzel.ttf", false);

    private static readonly AKeptLook AStonesLook = new(
        new MenuLook(ListOn: MenuSide.Left, Font: MenuFont.Georgia, Heading: "Somebody else's game", HeadingHidden: true, MusicLoudness: MenuLoudness.Quieter),
        new MenuDesign(Border: @"C:\looks\1\stone-border.png", Shaped: true),
        @"C:\looks\1\background.jpg",
        BackgroundFit.Fit,
        null,
        @"C:\looks\1\font.ttf");

    [Fact]
    public void A_look_used_is_put_on_whole_with_this_discs_own_heading_kept()
    {
        MakeADisc screen = TheScreen();
        screen.Look.MenuHeading = "Emberfall";

        KeepingALook keeping = Keeping(screen,new LooksThatHold(AStonesLook), @"C:\looks");
        keeping.Use(@"C:\Users\me\stone.dwlook");

        Assert.Equal(AStonesLook.Look! with { Heading = "Emberfall" }, screen.Options.Look);
        Assert.Equal(AStonesLook.Design, screen.Options.Design);
        Assert.Equal(AStonesLook.Background, screen.Artwork.Background);
        Assert.Equal(BackgroundFit.Fit, screen.Artwork.HowTheBackgroundFits!.How);
        Assert.Equal(AStonesLook.FontFile, screen.Artwork.MenuFontFile);
        Assert.Equal("Wearing the look from stone.dwlook.", keeping.WhatHappened);
    }

    private static readonly ALooksSounds Theirs = new(@"C:\looks\1\tune.mp3", @"C:\looks\1\tick.wav", @"C:\looks\1\press.wav");

    [Fact]
    public void A_disc_with_none_of_its_own_takes_the_heading_the_music_and_the_sounds_a_look_brings()
    {
        // The website's maker gives a menu a heading, and it was lost on the way in.
        MakeADisc screen = TheScreen();
        KeepingALook keeping = Keeping(screen, new LooksThatHold(AStonesLook with { Sounds = Theirs }), @"C:\looks");

        keeping.Use(@"C:\a.dwlook");

        Assert.Equal("Somebody else's game", screen.Look.MenuHeading);
        Assert.Equal(Theirs, new ALooksSounds(screen.MusicAndExtras.Music, screen.MusicAndExtras.MoveSound, screen.MusicAndExtras.PressSound));
        Assert.Equal("Wearing the look from a.dwlook. Its heading, its music and its sounds came with it.", keeping.WhatHappened);
    }

    [Fact]
    public void What_a_disc_has_of_them_stays_and_only_what_it_lacks_is_filled()
    {
        MakeADisc screen = TheScreen();
        screen.Look.MenuHeading = "Emberfall";
        screen.MusicAndExtras.Music = @"C:\mine\sea.flac";
        screen.MusicAndExtras.PressSound = @"C:\mine\click.wav";
        KeepingALook keeping = Keeping(screen, new LooksThatHold(AStonesLook with { Sounds = Theirs }), @"C:\looks");

        keeping.Use(@"C:\a.dwlook");

        Assert.Equal("Emberfall", screen.Look.MenuHeading);
        Assert.Equal(@"C:\mine\sea.flac", screen.MusicAndExtras.Music);
        Assert.Equal(Theirs.Moving, screen.MusicAndExtras.MoveSound);
        Assert.Equal(@"C:\mine\click.wav", screen.MusicAndExtras.PressSound);
        Assert.Equal("Wearing the look from a.dwlook. Its sounds came with it.", keeping.WhatHappened);
    }

    [Fact]
    public void A_look_with_none_of_them_takes_none_of_a_discs_away()
    {
        MakeADisc screen = TheScreen();
        screen.MusicAndExtras.Music = @"C:\mine\sea.flac";
        KeepingALook keeping = Keeping(screen, new LooksThatHold(new AKeptLook()), @"C:\looks");

        keeping.Use(@"C:\a.dwlook");

        Assert.Equal(@"C:\mine\sea.flac", screen.MusicAndExtras.Music);
        Assert.Equal("Wearing the look from a.dwlook.", keeping.WhatHappened);
    }

    [Fact]
    public void A_discs_own_music_and_sounds_are_not_kept_in_its_look()
    {
        // A game's music, and somebody may give the file away.
        MakeADisc screen = TheScreen();
        screen.MusicAndExtras.Music = @"C:\mine\sea.flac";

        Assert.Null(Keeping(screen, new LooksThatHold(AStonesLook), @"C:\looks").TheLookNow().Sounds);
    }

    [Fact]
    public void A_look_used_is_unpacked_into_a_folder_of_its_own_each_time()
    {
        LooksThatHold looks = new(AStonesLook);
        KeepingALook keeping = Keeping(TheScreen(), looks,@"C:\looks");

        keeping.Use(@"C:\a.dwlook");
        keeping.Use(@"C:\a.dwlook");

        Assert.Equal(2, looks.Into.Distinct().Count());
        Assert.All(looks.Into, into => Assert.Equal(@"C:\looks", APath.GetDirectoryName(into)));
    }

    [Fact]
    public void An_installed_font_it_names_is_worn_when_this_computer_has_it()
    {
        MakeADisc screen = TheScreen(Cinzel);
        KeepingALook keeping = Keeping(screen,new LooksThatHold(new AKeptLook(InstalledFont: "cinzel")), @"C:\looks");

        keeping.Use(@"C:\a.dwlook");

        Assert.Equal(Cinzel.Path, screen.Artwork.MenuFontFile);
    }

    [Fact]
    public void An_installed_font_this_computer_lacks_is_said_and_the_face_from_the_list_is_worn()
    {
        MakeADisc screen = TheScreen();
        screen.Artwork.MenuFontFile = @"C:\mine\old.ttf";
        KeepingALook keeping = Keeping(screen,new LooksThatHold(new AKeptLook(new MenuLook(Font: MenuFont.Georgia), InstalledFont: "Cinzel")), @"C:\looks");

        keeping.Use(@"C:\a.dwlook");

        Assert.Null(screen.Artwork.MenuFontFile);
        Assert.Equal(
            "Wearing the look from a.dwlook. It wants the font Cinzel, which this computer does not have, so the menu wears Georgia instead.",
            keeping.WhatHappened);
    }

    [Fact]
    public void A_look_with_no_font_of_its_own_takes_this_discs_off()
    {
        // The whole look: a font this disc wore is not part of the one put
        // on, which was kept wearing a face from the list.
        MakeADisc screen = TheScreen();
        screen.Artwork.MenuFontFile = @"C:\mine\old.ttf";

        Keeping(screen, new LooksThatHold(new AKeptLook(new MenuLook(Font: MenuFont.Georgia))), @"C:\looks").Use(@"C:\a.dwlook");

        Assert.Null(screen.Artwork.MenuFontFile);
        Assert.Equal(MenuFont.Georgia, screen.Options.LookOrPlain.Font);
    }

    [Fact]
    public void A_look_refused_changes_nothing_and_says_why()
    {
        MakeADisc screen = TheScreen();
        screen.Artwork.Background = @"C:\mine\sea.png";
        DiscOptions before = screen.Options;
        (string? background, string? font, BackgroundFit? fit) art = (screen.Artwork.Background, screen.Artwork.MenuFontFile, screen.Artwork.HowTheBackgroundFits?.How);

        KeepingALook keeping = Keeping(screen,new LooksThatHold(new Refusal("A picture of that look would not open", "x.png could not be read.")), @"C:\looks");
        keeping.Use(@"C:\a.dwlook");

        Assert.Equal(before, screen.Options);
        Assert.Equal(art, (screen.Artwork.Background, screen.Artwork.MenuFontFile, screen.Artwork.HowTheBackgroundFits?.How));
        Assert.Equal("A picture of that look would not open. x.png could not be read.", keeping.WhatHappened);
    }

    [Fact]
    public void What_is_kept_is_the_look_without_this_discs_heading()
    {
        MakeADisc screen = TheScreen();
        screen.Look.MenuHeading = "Emberfall";
        screen.Look.ListOnTheLeft = true;
        screen.Artwork.Background = @"C:\mine\sea.png";
        screen.Artwork.MenuFontFile = @"C:\mine\font.ttf";

        AKeptLook now = Keeping(screen,new LooksThatHold(AStonesLook), @"C:\looks").TheLookNow();

        Assert.Null(now.Look!.Heading);
        Assert.Equal(MenuSide.Left, now.Look.ListOn);
        Assert.Equal(@"C:\mine\sea.png", now.Background);
        Assert.Equal(@"C:\mine\font.ttf", now.FontFile);
        Assert.Null(now.InstalledFont);
    }

    [Fact]
    public void An_installed_font_is_kept_by_its_name_and_never_as_a_file()
    {
        MakeADisc screen = TheScreen(Cinzel);
        screen.Artwork.TheInstalledFont = Cinzel;

        AKeptLook now = Keeping(screen,new LooksThatHold(AStonesLook), @"C:\looks").TheLookNow();

        Assert.Equal("Cinzel", now.InstalledFont);
        Assert.Null(now.FontFile);
    }

    [Fact]
    public void Keeping_says_where_it_kept_or_why_it_did_not()
    {
        LooksThatHold looks = new(AStonesLook);
        KeepingALook keeping = Keeping(TheScreen(), looks,@"C:\looks");

        keeping.Keep(@"C:\Users\me\Stone.dwlook");
        Assert.Equal("Kept as Stone.dwlook.", keeping.WhatHappened);
        Assert.Equal(@"C:\Users\me\Stone.dwlook", Assert.Single(looks.Kept).File);

        looks.Refuses = new Refusal("A picture of that look would not open", "x.png could not be read.");
        keeping.Keep(@"C:\Users\me\Stone.dwlook");
        Assert.Equal("A picture of that look would not open. x.png could not be read.", keeping.WhatHappened);
    }

    [Fact]
    public void A_menu_as_it_comes_has_nothing_another_look_would_replace()
    {
        // Not even with a heading of its own, which no look touches.
        MakeADisc screen = TheScreen();
        screen.Look.MenuHeading = "Emberfall";

        Assert.False(Keeping(screen, new LooksThatHold(AStonesLook), @"C:\looks").WouldReplaceSomething);
    }

    public static TheoryData<string, Action<MakeADisc>> EverythingALookReplaces => new()
    {
        { "the background", screen => screen.Artwork.Background = @"C:\mine\sea.png" },
        { "a colour behind the menu", screen => ALookOnTheScreen.Of(screen).SetColour("#203040") },
        { "a font file", screen => screen.Artwork.MenuFontFile = @"C:\mine\old.ttf" },
        { "an installed font", screen => screen.Artwork.MenuFontFile = Cinzel.Path },
        { "how it was arranged", screen => ALookOnTheScreen.Of(screen).TakeDesign(new MenuDesign(Border: @"C:\mine\stone.png")) },
        { "a choice in the window", screen => ALookOnTheScreen.Of(screen).WearLook(new MenuLook(ListOn: MenuSide.Left)) },
    };

    [Theory]
    [MemberData(nameof(EverythingALookReplaces))]
    public void Anything_somebody_chose_is_something_another_look_would_replace(string which, Action<MakeADisc> choose)
    {
        Assert.NotNull(which);
        MakeADisc screen = TheScreen(Cinzel);
        KeepingALook keeping = Keeping(screen, new LooksThatHold(AStonesLook), @"C:\looks");
        Assert.False(keeping.WouldReplaceSomething);

        choose(screen);

        Assert.True(keeping.WouldReplaceSomething);
    }

    private static KeepingALook Keeping(MakeADisc screen, ILooksAsFiles looks, string whereLooksGo) =>
        new(looks, whereLooksGo, ALookOnTheScreen.Of(screen));

    private static MakeADisc TheScreen(params AnInstalledFont[] installed) =>
        AFontOfOnesOwn.TheScreen(new AFontOfOnesOwn.FontsThatSay(null), installed: new AFontOfOnesOwn.TheseFontsAreInstalled(installed));

    /// <summary>Looks kept and used without a disk: one look, or one refusal, for every file.</summary>
    private sealed class LooksThatHold : ILooksAsFiles
    {
        private readonly Outcome<AKeptLook> _holds;

        public LooksThatHold(AKeptLook look) => _holds = look;

        public LooksThatHold(Refusal refused) => _holds = refused;

        public List<string> Into { get; } = [];

        public List<(AKeptLook Look, string File)> Kept { get; } = [];

        public Refusal? Refuses { get; set; }

        public Refusal? Keep(AKeptLook look, string file)
        {
            Kept.Add((look, file));
            return Refuses;
        }

        public Outcome<AKeptLook> Use(string file, string into)
        {
            Into.Add(into);
            return _holds;
        }
    }
}
