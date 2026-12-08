using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The fonts Windows lists whose files are not there, every way round:
/// whichever of them have gone, the rest are offered, as they were and in
/// the order they were. See <see cref="TheFontsInstalledHere"/> for the one
/// that was reported.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 8 December 2026: "It cannot be read: Could not find
/// file 'C:\WINDOWS\Fonts\codicon-0.0.36.ttf'". One font gone is the report.
/// Which one, where it was listed and how many more is every case here.
/// </remarks>
public class TheFontsWhoseFilesHaveGone
{
    private const string WindowsFonts = @"C:\Windows\Fonts";
    private const string Own = @"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts";

    private static readonly (string Name, string File)[] ForThisUser =
    [
        ("Zephyr (TrueType)", Own + @"\zephyr.ttf"),
        ("Alien League (TrueType)", Own + @"\alien.ttf"),
        ("Mono Own (OpenType)", Own + @"\mono.otf"),
    ];

    private static readonly (string Name, string File)[] ForEveryone =
    [
        ("Tahoma (TrueType)", "tahoma.ttf"),
        ("Candara (TrueType)", "candara.ttf"),
        ("codicon (TrueType)", "codicon-0.0.36.ttf"),
        ("Elsewhere (TrueType)", @"D:\fonts\elsewhere.ttf"),
        ("Arial (TrueType)", "arial.ttf"),
    ];

    /// <summary>Where each of the eight is, in the order listed above.</summary>
    private static readonly string[] Paths =
    [
        Own + @"\zephyr.ttf",
        Own + @"\alien.ttf",
        Own + @"\mono.otf",
        WindowsFonts + @"\tahoma.ttf",
        WindowsFonts + @"\candara.ttf",
        WindowsFonts + @"\codicon-0.0.36.ttf",
        @"D:\fonts\elsewhere.ttf",
        WindowsFonts + @"\arial.ttf",
    ];

    private static readonly string[] Names = ["Zephyr", "Alien League", "Mono Own", "Tahoma", "Candara", "codicon", "Elsewhere", "Arial"];

    public static TheoryData<int> EveryWayTheyCanBeGone() => [.. Enumerable.Range(0, 256)];

    [Theory]
    [MemberData(nameof(EveryWayTheyCanBeGone))]
    public void Whichever_files_have_gone_the_rest_are_offered_in_their_order(int gone)
    {
        // Which of the eight are gone is the bits of a number.
        bool IsThere(string path) => (gone & (1 << Array.IndexOf(Paths, path))) == 0;

        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(ForThisUser, ForEveryone, WindowsFonts, IsThere);

        string[] own = [.. Enumerable.Range(0, 3).Where(at => IsThere(Paths[at])).Select(at => Names[at]).Order(StringComparer.OrdinalIgnoreCase)];
        string[] everyones = [.. Enumerable.Range(3, 5).Where(at => IsThere(Paths[at])).Select(at => Names[at]).Order(StringComparer.OrdinalIgnoreCase)];
        string[] expected = [.. own, .. everyones];

        Assert.Equal(expected, fonts.Select(each => each.Name));

        // Each as it would have been with nothing gone: its file, and whose it is.
        Assert.All(fonts, font =>
        {
            int at = Array.IndexOf(Names, font.Name);

            Assert.Equal(Paths[at], font.Path);
            Assert.Equal(at < 3, font.ForThisUserOnly);
        });
    }

    [Theory]
    [MemberData(nameof(EveryWayTheyCanBeGone))]
    public void No_font_offered_is_one_whose_file_was_said_to_be_gone(int gone)
    {
        HashSet<string> saidGone = new(StringComparer.OrdinalIgnoreCase);

        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(ForThisUser, ForEveryone, WindowsFonts, path =>
        {
            bool there = (gone & (1 << Array.IndexOf(Paths, path))) == 0;

            if (!there)
            {
                saidGone.Add(path);
            }

            return there;
        });

        Assert.DoesNotContain(fonts, font => saidGone.Contains(font.Path));
        Assert.Equal(8 - saidGone.Count, fonts.Count);
    }

    [Fact]
    public void Each_is_asked_about_where_it_would_be_and_once()
    {
        List<string> asked = [];

        InstalledFonts.From(ForThisUser, ForEveryone, WindowsFonts, path =>
        {
            asked.Add(path);

            return true;
        });

        Assert.Equal(Paths, asked);
    }

    [Fact]
    public void With_every_file_gone_nothing_is_offered()
    {
        Assert.Empty(InstalledFonts.From(ForThisUser, ForEveryone, WindowsFonts, _ => false));
    }

    [Fact]
    public void With_every_file_there_it_is_the_list_it_was_with_nobody_to_ask()
    {
        Assert.Equal(
            InstalledFonts.From(ForThisUser, ForEveryone, WindowsFonts),
            InstalledFonts.From(ForThisUser, ForEveryone, WindowsFonts, _ => true));
    }

    [Fact]
    public void What_would_never_be_offered_is_never_asked_about()
    {
        List<string> asked = [];

        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("A collection (TrueType)", "many.ttc"), ("", "nameless.ttf"), ("No file (TrueType)", "")],
            [("Bitmap", "old.fon"), ("Arial (TrueType)", "arial.ttf")],
            WindowsFonts,
            path =>
            {
                asked.Add(path);

                return true;
            });

        Assert.Equal(["Arial"], fonts.Select(each => each.Name));
        Assert.Equal([WindowsFonts + @"\arial.ttf"], asked);
    }

    [Fact]
    public void A_file_name_with_room_round_it_is_asked_about_without_the_room()
    {
        List<string> asked = [];

        InstalledFonts.From([], [("Arial (TrueType)", "  arial.ttf ")], WindowsFonts, path =>
        {
            asked.Add(path);

            return true;
        });

        Assert.Equal([WindowsFonts + @"\arial.ttf"], asked);
    }

    [Fact]
    public void A_font_gone_from_the_users_own_is_still_offered_where_everyone_has_it()
    {
        // Listed twice under two files: the user's copy was deleted, Windows' is there.
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("Candara (TrueType)", Own + @"\candara.ttf")],
            [("Candara (TrueType)", "candara.ttf")],
            WindowsFonts,
            path => path.StartsWith(WindowsFonts, StringComparison.OrdinalIgnoreCase));

        AnInstalledFont only = Assert.Single(fonts);

        Assert.Equal(WindowsFonts + @"\candara.ttf", only.Path);
        Assert.False(only.ForThisUserOnly);
    }

    [Fact]
    public void A_file_listed_for_both_that_has_gone_is_offered_for_neither()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("Candara (TrueType)", WindowsFonts + @"\candara.ttf")],
            [("Candara (TrueType)", "candara.ttf"), ("Arial (TrueType)", "arial.ttf")],
            WindowsFonts,
            path => !path.EndsWith("candara.ttf", StringComparison.OrdinalIgnoreCase));

        Assert.Equal(["Arial"], fonts.Select(each => each.Name));
    }

    [Fact]
    public void The_one_that_was_reported_by_the_name_and_file_in_the_picture()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [],
            [("codicon (TrueType)", "codicon-0.0.36.ttf")],
            @"C:\WINDOWS\Fonts",
            path => path != @"C:\WINDOWS\Fonts\codicon-0.0.36.ttf");

        Assert.Empty(fonts);
    }
}
