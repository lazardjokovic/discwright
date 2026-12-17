using System.Security.Cryptography;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The menu's four big files are joined from parts, and what they join to is
/// held here to the byte.
/// </summary>
/// <remarks>
/// <para>
/// Since 17 December 2026 <c>menu.js</c>, <c>menu.hta.template</c>,
/// <c>editor.js</c> and <c>design.js</c> are each a folder of parts under
/// <c>src/DiscWright.Menu/Parts</c>, joined in the order
/// <c>in-this-order.txt</c> gives when the menu's project is built. The page
/// is drawn by the engine of Internet Explorer, which cannot ask for one
/// script from another, so a disc has to get whole files. Joined at the
/// build, it gets the same ones it always did.
/// </para>
/// <para>
/// <strong>What this is for.</strong> Cutting a file of five thousand lines
/// into parts is a move, and a move changes nothing. The proof is that the
/// joined file is the same bytes as before: a line lost between two parts, a
/// part left off the list or put in the wrong place, and a line ending
/// changed on the way all give a different checksum. The list is in
/// <c>tests/fixtures/the-menus-files-joined.txt</c>, and it began as the
/// checksums of the four files as 2.2.0 shipped them.
/// </para>
/// <para>
/// <strong>When a change is meant to change the menu,</strong> run the suite
/// once with <c>DISCWRIGHT_WRITE_THE_DISCS=1</c>, the same switch that writes
/// the discs again. The list is written again, this test fails to say so, and
/// the changed line is in the diff. A change that only moves code between
/// parts must leave the list as it was.
/// </para>
/// </remarks>
public sealed class TheMenusFilesAreJoined
{
    private static string Kept => Repository.File("tests", "fixtures", "the-menus-files-joined.txt");

    [Fact]
    public void What_the_parts_join_to_is_what_it_was_to_the_byte()
    {
        string now = string.Concat(TheMenusFiles.JoinedFromParts.Select(name =>
            name + "\t" + Convert.ToHexStringLower(SHA256.HashData(TheMenusFiles.Bytes(name))) + "\n"));

        if (Environment.GetEnvironmentVariable("DISCWRIGHT_WRITE_THE_DISCS") == "1")
        {
            File.WriteAllText(Kept, now, new UTF8Encoding(false));
            Assert.Fail($"Written again: {Kept}. A move must not change it, so read why it did before committing it.");
        }

        string before = File.Exists(Kept) ? File.ReadAllText(Kept) : "(nothing kept yet)";

        Assert.True(
            before.ReplaceLineEndings("\n") == now,
            "The menu's files no longer join to what they did. If code was only moved between parts, a line was lost, "
                + "doubled or put in another order. Before and now:" + Environment.NewLine + before + Environment.NewLine + now);
    }

    [Theory]
    [InlineData("menu.js")]
    [InlineData("menu.hta.template")]
    [InlineData("editor.js")]
    [InlineData("design.js")]
    public void The_joined_file_is_its_parts_end_to_end_in_the_order_the_list_gives(string name)
    {
        string folder = TheMenusFiles.PartsOf(name);
        string[] listed = TheOrderOf(folder);

        Assert.NotEmpty(listed);

        byte[] endToEnd = [.. listed.SelectMany(part => File.ReadAllBytes(Path.Combine(folder, part)))];

        Assert.True(
            endToEnd.AsSpan().SequenceEqual(TheMenusFiles.Bytes(name)),
            $"{name} inside the program is not the parts in {folder} joined in the order of in-this-order.txt.");
    }

    [Theory]
    [InlineData("menu.js")]
    [InlineData("menu.hta.template")]
    [InlineData("editor.js")]
    [InlineData("design.js")]
    public void Every_part_in_the_folder_is_on_the_list_once_and_nothing_else_is(string name)
    {
        // The build refuses these too. Said here as well, because a build
        // that refuses says so to whoever built it, and a test says so to
        // whoever reads the run.
        string folder = TheMenusFiles.PartsOf(name);
        string[] listed = TheOrderOf(folder);
        string[] there = [.. Directory.GetFiles(folder).Select(Path.GetFileName).OfType<string>().Where(each => each != TheList).Order(StringComparer.Ordinal)];

        Assert.Equal(there, listed.Order(StringComparer.Ordinal));
        Assert.Empty(Directory.GetDirectories(folder));
    }

    [Fact]
    public void Only_the_first_part_of_a_file_begins_with_the_mark_of_its_encoding()
    {
        // A byte order mark belongs at the top of a file. One at the top of a
        // later part would land in the middle of the joined file, where the
        // script engine reads it as a character that is not allowed there.
        foreach (string name in TheMenusFiles.JoinedFromParts)
        {
            string folder = TheMenusFiles.PartsOf(name);

            foreach (string part in TheOrderOf(folder).Skip(1))
            {
                byte[] bytes = File.ReadAllBytes(Path.Combine(folder, part));

                Assert.False(
                    bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF,
                    $"{part} of {name} begins with a byte order mark and is not the first part.");
            }
        }
    }

    [Fact]
    public void No_whole_copy_of_them_is_left_beside_the_parts()
    {
        // The file a disc gets is the joined one. A menu.js left in the
        // source tree would be read, edited and believed, and never built.
        foreach (string name in TheMenusFiles.JoinedFromParts)
        {
            Assert.False(File.Exists(Repository.File("src", "DiscWright.Menu", name)), $"There is a {name} beside the parts it is joined from.");
        }
    }

    [Theory]
    [InlineData("menu.js")]
    [InlineData("menu.hta.template")]
    [InlineData("editor.js")]
    [InlineData("design.js")]
    public void The_list_says_above_every_part_what_it_is_for(string name)
    {
        // The list is the map of its folder. A part added with nothing said
        // of it is a part somebody has to open to find out what it holds.
        string[] lines = File.ReadAllLines(Path.Combine(TheMenusFiles.PartsOf(name), TheList));

        for (int at = 0; at < lines.Length; at++)
        {
            string line = lines[at].Trim();

            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            // Every line of words directly above it, however many there are.
            string above = string.Concat(lines[..at].Reverse().Select(each => each.Trim()).TakeWhile(each => each.StartsWith('#')).Select(each => each.TrimStart('#').Trim()));

            Assert.True(
                above.Length >= 20,
                $"{line} of {name} has nothing above it in {TheList} saying what it is for.");
        }
    }

    [Theory]
    [InlineData("menu.js")]
    [InlineData("menu.hta.template")]
    [InlineData("editor.js")]
    [InlineData("design.js")]
    public void The_parts_are_joined_in_the_order_their_names_sort(string name)
    {
        // A part's name begins with its place, so a folder listed by name
        // reads in the order it is joined. A part put in the list where its
        // name does not sort would be read in one place and run in another.
        string[] listed = TheOrderOf(TheMenusFiles.PartsOf(name));

        Assert.Equal(listed.Order(StringComparer.Ordinal), listed);
        Assert.All(listed, part => Assert.Matches("^[0-9]{2}[a-z]?-[a-z0-9-]+\\.(js|html)$", part));
    }

    [Fact]
    public void The_map_names_every_part_and_no_part_that_is_not_there()
    {
        // READING-THE-CODE.md, "Where each part of the menu lives": the table
        // from a feature to the parts that hold it, by their numbers. A part
        // in none of its rows cannot be found from a feature, and a number
        // that names no part sends somebody to a file that is not there.
        string[] columns = ["menu.js", "menu.hta.template", "design.js", "editor.js"];
        string[] map = File.ReadAllLines(Repository.File("READING-THE-CODE.md"));
        int head = Array.FindIndex(map, line => line.StartsWith("| What it does |", StringComparison.Ordinal));

        Assert.True(head > 0, "The table \"What it does\" is gone from READING-THE-CODE.md.");
        Assert.Equal(["What it does", .. columns], Cells(map[head]).Select(cell => cell.Trim('`')));

        Dictionary<string, HashSet<string>> named = columns.ToDictionary(each => each, _ => new HashSet<string>(StringComparer.Ordinal));
        int rows = 0;

        for (int at = head + 2; at < map.Length && map[at].StartsWith('|'); at++, rows++)
        {
            string[] cells = Cells(map[at]);

            Assert.Equal(columns.Length + 1, cells.Length);

            for (int column = 0; column < columns.Length; column++)
            {
                foreach (string number in cells[column + 1].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    Assert.Matches("^[0-9]{2}[a-z]?$", number);
                    named[columns[column]].Add(number);
                }
            }
        }

        Assert.True(rows >= 10, "The table of the menu's parts has lost its rows.");

        foreach (string name in columns)
        {
            string[] there = [.. TheOrderOf(TheMenusFiles.PartsOf(name)).Select(part => part[..part.IndexOf('-', StringComparison.Ordinal)])];

            Assert.True(
                named[name].SetEquals(there),
                $"{name}: on the map and not in the folder: {string.Join(", ", named[name].Except(there).Order())}. "
                    + $"In the folder and in no row of the map: {string.Join(", ", there.Except(named[name]).Order())}.");
        }

        // And the count the map gives for each file is the count there is.
        foreach (string name in columns)
        {
            string row = Assert.Single(map, line => line.StartsWith($"| `{name}` |", StringComparison.Ordinal));

            Assert.Equal(TheOrderOf(TheMenusFiles.PartsOf(name)).Length.ToString(System.Globalization.CultureInfo.InvariantCulture), Cells(row)[^1]);
        }
    }

    [Fact]
    public void The_script_that_decides_never_reaches_for_the_page()
    {
        // menu.js is where the menu decides, and cscript runs it in the tests
        // with no page at all. A line of it that named the page would run on
        // a disc and fail in every test, or worse, be left out of the tests
        // because it could not run there. Drawing belongs in the page.
        string[] code = [.. File.ReadAllLines(TheMenusFiles.AsBuilt("menu.js")).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))];

        foreach (string ofThePage in new[] { "document.", "getElementById", ".innerHTML", "attachEvent" })
        {
            Assert.DoesNotContain(code, line => line.Contains(ofThePage, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void No_name_is_declared_twice_at_the_top_of_the_menus_scripts()
    {
        // The four are read into one page and share every name. A second
        // "var quiet" for a game installing quietly took the place of the one
        // that says the sound is off, on 17 December 2026, and only the
        // music button's tests noticed. Nothing compiles these scripts, so a
        // name used twice is two things answering to one word.
        string[] declared =
        [
            .. TheFourScripts
                .SelectMany(name => File.ReadAllLines(TheMenusFiles.AsBuilt(name)))
                .Select(line => System.Text.RegularExpressions.Regex.Match(line, "^(?:var|function) ([A-Za-z_$][A-Za-z0-9_$]*)"))
                .Where(found => found.Success)
                .Select(found => found.Groups[1].Value),
        ];

        Assert.True(declared.Length > 500, "This no longer finds what the scripts declare.");
        Assert.Empty(declared.GroupBy(name => name, StringComparer.Ordinal).Where(same => same.Count() > 1).Select(same => same.Key));
    }

    private static readonly string[] TheFourScripts = ["menu.js", "menu.hta.template", "design.js", "editor.js"];

    private static string[] Cells(string row) => [.. row.Trim().Trim('|').Split('|').Select(cell => cell.Trim())];

    private const string TheList = "in-this-order.txt";

    private static string[] TheOrderOf(string folder) =>
        [.. File.ReadAllLines(Path.Combine(folder, TheList))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))];
}
