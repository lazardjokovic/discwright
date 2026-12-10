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

    [Fact]
    public void A_look_kept_and_read_again_is_the_look_that_was_kept()
    {
        AKeptLook kept = new(SomeLook, SomeDesign, @"C:\Users\me\Videos\embers.webp", BackgroundFit.Fit, null, @"C:\fonts\Cinzel.ttf");

        (string text, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(kept);
        AKeptLook back = Read(text);

        Assert.Equal(SomeLook, back.Look);
        Assert.Equal(BackgroundFit.Fit, back.Fit);
        Assert.Equal(Path.Combine(Unpacked, "background.webp"), back.Background);
        Assert.Equal(Path.Combine(Unpacked, "font.ttf"), back.FontFile);
        Assert.Null(back.InstalledFont);

        // The arrangement is the one kept, every picture named inside.
        Assert.Equal(SomeDesign.Naming(from => Path.Combine(Unpacked, files.Single(each => each.From == from).Inside)), back.Design);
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

        Assert.Equal(Path.Combine(Unpacked, "font.ttf"), back.FontFile);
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
        Assert.Equal("That look was made by a newer DiscWright", Refused("""{"format": 2, "kind": "look"}""").Headline);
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

        Assert.All(asked, path => Assert.Equal(Unpacked, Path.GetDirectoryName(path)));
        Assert.Equal(7, asked.Count);
    }

    private static AKeptLook Read(string text) =>
        Assert.IsType<Outcome<AKeptLook>.Ok>(ALookFile.Read(text, Unpacked, _ => 10)).Value;

    private static Refusal Refused(string text, Func<string, long?>? sizeOf = null) =>
        Assert.IsType<Outcome<AKeptLook>.No>(ALookFile.Read(text, Unpacked, sizeOf ?? (_ => 10))).Refusal;
}
