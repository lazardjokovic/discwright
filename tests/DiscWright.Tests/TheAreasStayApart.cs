using System.Text.RegularExpressions;

namespace DiscWright.Tests;

/// <summary>
/// The rule of 9 December 2026, guarded rather than remembered: every feature
/// is an area of its own, plugged into a main piece that only joins them.
/// </summary>
/// <remarks>
/// <para>
/// <strong>The big picture.</strong> The screen's half of every feature used
/// to be added to one class, <c>MakeADisc</c>, until it was 6,262 lines and 70
/// of the 187 merges since 1 November had touched it. The decision was to take
/// it apart into areas, one per feature, each in its own folder under
/// <c>src/DiscWright.ViewModels/Areas</c>, with <c>MakeADisc</c> left as the
/// main piece that makes the areas and joins them, and nothing more.
/// <c>ARCHITECTURE.md</c>, "The areas", says why and how.
/// </para>
/// <para>
/// <strong>What these tests hold.</strong> The main pieces may only get
/// smaller. An area never reaches into another area, nor into the main piece.
/// Every area is on the map in <c>READING-THE-CODE.md</c>, and opens by saying
/// in plain words what it is for, what it owns, what it reads and what it
/// never does.
/// </para>
/// <para>
/// <strong>Why a ratchet and not a limit.</strong> A limit set where the file
/// is today allows it to grow back to that size after every move out of it.
/// Here the kept number is lowered each time a main piece shrinks, in the same
/// pull request, so space freed by a move can never be filled again without a
/// test failing to say so.
/// </para>
/// </remarks>
public class TheAreasStayApart
{
    private const string TheSizesKept = "the-main-pieces.txt";

    private static readonly string[] Areas = ["src", "DiscWright.ViewModels", "Areas"];

    /// <summary>The four things every area says first, in this order, in its own words.</summary>
    private static readonly string[] TheFourThings =
        ["What it is for.", "What it owns.", "What it reads.", "What it never does."];

    // ------------------------------------------------------------- the ratchet

    [Fact]
    public void The_main_pieces_only_ever_get_smaller()
    {
        List<string> wrong = [];

        foreach ((string path, int kept) in TheMainPieces())
        {
            int now = File.ReadAllLines(Repository.File(path.Split('/'))).Length;

            if (now > kept)
            {
                wrong.Add($"{path} grew from {kept} to {now} lines. Nothing new goes into a main piece: "
                    + "put it in its area. ARCHITECTURE.md, \"The areas\", says where.");
            }
            else if (now < kept)
            {
                wrong.Add($"{path} is down from {kept} to {now} lines. Good. Lower its number in "
                    + $"tests/fixtures/{TheSizesKept} to {now}, in this same change, so it cannot grow back.");
            }
        }

        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    [Fact]
    public void The_screen_and_the_window_are_both_kept_small()
    {
        // Taking a row out of the list would be the quiet way round the test
        // above, so the rows themselves are held here.
        Assert.Equal(
            ["src/DiscWright.App/MainWindow.xaml", "src/DiscWright.App/MainWindow.xaml.cs", "src/DiscWright.ViewModels/MakeADisc.cs"],
            TheMainPieces().Select(each => each.Path).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("MainWindow.axaml", "MainWindow.xaml")]
    [InlineData("MainWindow.axaml.cs", "MainWindow.xaml.cs")]
    public void The_Linux_window_is_kept_as_small_as_the_Windows_one(string here, string itsTwin)
    {
        // Not a row of its own on the list, which would have to be raised with
        // every panel that goes in. The twin's size is what it may come to.
        int now = File.ReadAllLines(Repository.File("src", "DiscWright.LinuxApp", here)).Length;
        int twin = TheMainPieces().Single(each => each.Path == "src/DiscWright.App/" + itsTwin).Lines;

        Assert.True(now <= twin, $"{here} has {now} lines and {itsTwin} may have {twin}. What is new belongs in a panel.");
    }

    [Theory]
    [InlineData("MakeADisc", "src/DiscWright.ViewModels/MakeADisc.cs")]
    [InlineData("MainWindow", "src/DiscWright.App/MainWindow.xaml.cs", "src/DiscWright.LinuxApp/MainWindow.axaml.cs")]
    public void A_main_piece_is_not_carried_on_in_another_file(string type, params string[] itsOwnFile)
    {
        // The other quiet way round: a second "partial" file to put the new
        // code in. The compiler would join the two and the count above would
        // see only the first.
        string[] declaring =
        [
            .. SourceFiles(Repository.File("src"))
                .Where(file => Regex.IsMatch(WithoutComments(File.ReadAllText(file)), $@"\b(class|record|struct)\s+{type}\b"))
                .Select(file => Path.GetRelativePath(Repository.Root(), file).Replace('\\', '/')),
        ];

        Assert.Equal(itsOwnFile, declaring.Order(StringComparer.Ordinal));
    }

    // --------------------------------------------------------------- the areas

    [Fact]
    public void No_area_reaches_into_another_or_into_the_main_piece()
    {
        string wrong = WhatCrosses(TheAreasThereAre());

        Assert.True(wrong.Length == 0, wrong);
    }

    [Fact]
    public void Every_area_says_first_what_it_is_for_owns_reads_and_never_does()
    {
        string wrong = WhatIsNotSaid(TheAreasThereAre());

        Assert.True(wrong.Length == 0, wrong);
    }

    [Fact]
    public void Every_area_is_on_the_map_and_the_map_names_no_area_that_is_not_there()
    {
        string map = File.ReadAllText(Repository.File("READING-THE-CODE.md"));
        string wrong = WhatTheMapGetsWrong(map, [.. TheAreasThereAre().Keys]);

        Assert.True(wrong.Length == 0, wrong);
    }

    [Fact]
    public void The_map_says_where_every_feature_lives()
    {
        // The table is the map. While a feature is still in the main piece the
        // row says so, which is itself worth reading: it is the list of what
        // is left to move.
        string map = File.ReadAllText(Repository.File("READING-THE-CODE.md"));

        Assert.Contains("## Where each feature lives", map, StringComparison.Ordinal);
        Assert.True(TheRowsOfTheMap(map).Count >= 10, "The map has lost rows. It had ten when it was written, and a row only goes when its feature does.");
    }

    // ------------------------------------ the checks, shown that they can fail

    public static TheoryData<string, string, string, string> Crossings() => new()
    {
        { "TheLook", "public sealed class TheLook { }", "public sealed class TheBurning { TheLook? look; }", "TheBurning uses TheLook, which is TheLook's" },
        { "TheLook", "public enum AShade { Dark }", "public sealed class TheBurning { AShade shade; }", "TheBurning uses AShade, which is TheLook's" },
        { "TheLook", "namespace DiscWright.ViewModels.Areas.TheLook; public sealed class TheLook { }", "using DiscWright.ViewModels.Areas.TheLook; public sealed class TheBurning { }", "TheBurning uses DiscWright.ViewModels.Areas.TheLook" },
        { "TheLook", "public sealed class TheLook { }", "public sealed class TheBurning { MakeADisc screen; }", "TheBurning uses MakeADisc, the main piece" },
    };

    [Theory]
    [MemberData(nameof(Crossings))]
    public void A_reach_from_one_area_into_another_is_caught(string area, string itsCode, string otherCode, string said)
    {
        Dictionary<string, Dictionary<string, string>> areas = new()
        {
            [area] = new() { [area + ".cs"] = itsCode },
            ["TheBurning"] = new() { ["TheBurning.cs"] = otherCode },
        };

        Assert.Contains(said, WhatCrosses(areas), StringComparison.Ordinal);
    }

    [Fact]
    public void An_area_may_name_another_in_a_comment_and_use_what_Core_has()
    {
        // Saying what an area never touches is half of its header, so a name
        // in a comment is not a reach. A type from Core is shared by design.
        Dictionary<string, Dictionary<string, string>> areas = new()
        {
            ["TheLook"] = new() { ["TheLook.cs"] = "public sealed class TheLook { MenuLook look; }" },
            ["TheBurning"] = new()
            {
                ["TheBurning.cs"] = "/// <summary>Never touches TheLook.</summary>\npublic sealed class TheBurning { MenuLook look; /* not TheLook */ } // nor MakeADisc",
            },
        };

        Assert.Equal(string.Empty, WhatCrosses(areas));
    }

    [Fact]
    public void An_area_that_does_not_say_the_four_things_in_order_is_caught()
    {
        const string Said = "/// <remarks><para><strong>What it is for.</strong> a</para><para><strong>What it owns.</strong> b</para>"
            + "<para><strong>What it reads.</strong> c</para><para><strong>What it never does.</strong> d</para></remarks>";

        Dictionary<string, Dictionary<string, string>> areas = new()
        {
            ["TheLook"] = new() { ["TheLook.cs"] = Said + "\npublic sealed class TheLook { }", ["AShade.cs"] = "/// <summary>Why.</summary>\npublic enum AShade { }" },
            ["TheBurning"] = new() { ["TheBurning.cs"] = Said.Replace("What it reads.", "What it uses.", StringComparison.Ordinal) + "\npublic sealed class TheBurning { }" },
            ["TheSets"] = new() { ["TheSets.cs"] = Said + "\npublic sealed class TheSets { }", ["APart.cs"] = "public sealed record APart();" },
            ["TheDrives"] = new() { ["TheDrives.cs"] = Said.Replace("What it owns.", "@", StringComparison.Ordinal).Replace("What it is for.", "What it owns.", StringComparison.Ordinal).Replace("@", "What it is for.", StringComparison.Ordinal) + "\npublic sealed class TheDrives { }" },
            ["TheMusic"] = new() { ["Sounds.cs"] = "/// <summary>Why.</summary>\npublic sealed class Sounds { }" },
        };

        string wrong = WhatIsNotSaid(areas);

        Assert.DoesNotContain("TheLook", wrong, StringComparison.Ordinal);
        Assert.Contains("TheBurning/TheBurning.cs does not say \"What it reads.\"", wrong, StringComparison.Ordinal);
        Assert.Contains("TheSets/APart.cs says nothing about why it is there", wrong, StringComparison.Ordinal);
        Assert.Contains("TheDrives/TheDrives.cs says the four things out of order", wrong, StringComparison.Ordinal);
        Assert.Contains("TheMusic has no TheMusic.cs", wrong, StringComparison.Ordinal);
    }

    [Fact]
    public void A_map_that_misses_an_area_or_names_one_that_is_gone_is_caught()
    {
        const string Map = """
            ## Where each feature lives

            | Feature | Its area | Its panel | Its tests |
            |---|---|---|---|
            | the menu's look | `Areas/TheLook` | `HowItDresses` | `TheLookTests.cs` |
            | burning | `Areas/TheBurning` | | |
            | the games list | `MakeADisc`, until it moves | | |
            """;

        string wrong = WhatTheMapGetsWrong(Map, ["TheLook", "TheSets"]);

        Assert.Contains("TheSets is not on the map", wrong, StringComparison.Ordinal);
        Assert.Contains("The map names Areas/TheBurning, which is not there", wrong, StringComparison.Ordinal);
        Assert.DoesNotContain("TheLook", wrong, StringComparison.Ordinal);
    }

    // ----------------------------------------------------------------- helpers

    /// <summary>The main pieces and the size each is held to, from the kept list.</summary>
    private static List<(string Path, int Lines)> TheMainPieces() =>
    [
        .. File.ReadAllLines(Repository.File("tests", "fixtures", TheSizesKept))
            .Where(line => line.Trim().Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split('\t'))
            .Select(parts => (parts[0], int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))),
    ];

    /// <summary>Every area folder there is, each with its files' text by file name.</summary>
    private static Dictionary<string, Dictionary<string, string>> TheAreasThereAre()
    {
        string root = Repository.File(Areas);

        if (!Directory.Exists(root))
        {
            return [];
        }

        return Directory.GetDirectories(root).ToDictionary(
            folder => Path.GetFileName(folder),
            folder => SourceFiles(folder).ToDictionary(
                file => Path.GetRelativePath(folder, file).Replace('\\', '/'),
                File.ReadAllText));
    }

    private static IEnumerable<string> SourceFiles(string folder) =>
        Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    /// <summary>
    /// Each place an area uses a type another area declares, names another
    /// area's namespace, or names the main piece. Comments are taken out
    /// first: saying what an area never touches is meant to name it.
    /// </summary>
    private static string WhatCrosses(Dictionary<string, Dictionary<string, string>> areas)
    {
        Dictionary<string, string> owner = [];

        foreach ((string area, Dictionary<string, string> files) in areas)
        {
            foreach (string code in files.Values)
            {
                foreach (Match declared in Regex.Matches(WithoutComments(code), @"\b(?:class|record|struct|enum|interface)\s+(\w+)"))
                {
                    owner[declared.Groups[1].Value] = area;
                }
            }
        }

        List<string> wrong = [];

        foreach ((string area, Dictionary<string, string> files) in areas)
        {
            foreach ((string file, string code) in files)
            {
                string bare = WithoutComments(code);

                foreach ((string type, string itsArea) in owner.Where(each => each.Value != area))
                {
                    if (Regex.IsMatch(bare, $@"\b{type}\b"))
                    {
                        wrong.Add($"{area} uses {type}, which is {itsArea}'s ({area}/{file})");
                    }
                }

                foreach (string other in areas.Keys.Where(each => each != area))
                {
                    if (bare.Contains("Areas." + other, StringComparison.Ordinal))
                    {
                        wrong.Add($"{area} uses DiscWright.ViewModels.Areas.{other} ({area}/{file})");
                    }
                }

                if (Regex.IsMatch(bare, @"\bMakeADisc\b"))
                {
                    wrong.Add($"{area} uses MakeADisc, the main piece ({area}/{file}). The main piece hands an area what it needs; the area never reaches back.");
                }
            }
        }

        return string.Join(Environment.NewLine, wrong.Distinct());
    }

    /// <summary>
    /// What an area fails to say: its own file, named after its folder, opens
    /// with the four things in order; every other file says at least why it
    /// is there.
    /// </summary>
    private static string WhatIsNotSaid(Dictionary<string, Dictionary<string, string>> areas)
    {
        List<string> wrong = [];

        foreach ((string area, Dictionary<string, string> files) in areas)
        {
            if (!files.TryGetValue(area + ".cs", out string? its))
            {
                wrong.Add($"{area} has no {area}.cs, the file named after it that says what it is.");
            }
            else
            {
                int[] at = [.. TheFourThings.Select(thing => its.IndexOf(thing, StringComparison.Ordinal))];

                for (int each = 0; each < TheFourThings.Length; each++)
                {
                    if (at[each] < 0)
                    {
                        wrong.Add($"{area}/{area}.cs does not say \"{TheFourThings[each]}\"");
                    }
                }

                if (at.All(place => place >= 0) && !at.SequenceEqual(at.Order()))
                {
                    wrong.Add($"{area}/{area}.cs says the four things out of order: {string.Join(" ", TheFourThings)}");
                }
            }

            foreach ((string file, string code) in files.Where(each => each.Key != area + ".cs"))
            {
                if (!code.Contains("<summary>", StringComparison.Ordinal))
                {
                    wrong.Add($"{area}/{file} says nothing about why it is there: give its type a summary.");
                }
            }
        }

        return string.Join(Environment.NewLine, wrong);
    }

    /// <summary>The areas missing from the map, and the areas the map names that are gone.</summary>
    private static string WhatTheMapGetsWrong(string map, IReadOnlyCollection<string> areas)
    {
        HashSet<string> named = [];

        foreach (string row in TheRowsOfTheMap(map))
        {
            foreach (Match area in Regex.Matches(row, @"`Areas/(\w+)`"))
            {
                named.Add(area.Groups[1].Value);
            }
        }

        return string.Join(
            Environment.NewLine,
            [
                .. areas.Where(area => !named.Contains(area)).Select(area => $"{area} is not on the map in READING-THE-CODE.md, \"Where each feature lives\"."),
                .. named.Where(area => !areas.Contains(area)).Select(area => $"The map names Areas/{area}, which is not there."),
            ]);
    }

    /// <summary>The rows of the table under "Where each feature lives", headings left out.</summary>
    private static List<string> TheRowsOfTheMap(string map)
    {
        int start = map.IndexOf("## Where each feature lives", StringComparison.Ordinal);

        if (start < 0)
        {
            return [];
        }

        return
        [
            .. map[start..].Split('\n').Skip(1)
                .Select(line => line.Trim())
                .SkipWhile(line => !line.StartsWith('|'))
                .TakeWhile(line => line.StartsWith('|'))
                .Skip(2),
        ];
    }

    private static string WithoutComments(string code) =>
        Regex.Replace(code, @"//[^\n]*|/\*.*?\*/", string.Empty, RegexOptions.Singleline);
}
