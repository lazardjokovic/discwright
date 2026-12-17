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

    private const string TheList = "in-this-order.txt";

    private static string[] TheOrderOf(string folder) =>
        [.. File.ReadAllLines(Path.Combine(folder, TheList))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))];
}
