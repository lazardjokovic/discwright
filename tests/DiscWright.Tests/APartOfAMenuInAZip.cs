using System.IO.Compression;
using System.Text;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A part of a menu that came as a ZIP, taken out by the app for the
/// arranging page: only the part's own file and the pictures beside it, and
/// nothing of a ZIP that is anything else.
/// </summary>
public sealed class APartOfAMenuInAZip : IDisposable
{
    private const string ABorder = """{ "format": 1, "kind": "border", "border": "stone.png" }""";

    private readonly string _folder = Directory.CreateTempSubdirectory("dwzip").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Into => Path.Combine(_folder, "into");

    [Theory]
    [InlineData("")]
    [InlineData("discwright-border-7/")]
    [InlineData("discwright-border-7\\")]
    public void The_part_and_the_pictures_beside_it_are_taken_out(string inside)
    {
        string zip = AZip((inside + "border.json", ABorder), (inside + "stone.png", "picture"));

        Assert.Equal(Path.Combine(Into, "border.json"), Taken(zip));
        Assert.Equal(["border.json", "stone.png"], WhatIsThere());
        Assert.Equal("picture", File.ReadAllText(Path.Combine(Into, "stone.png")));
    }

    [Fact]
    public void Nothing_else_in_it_is_taken_out()
    {
        string zip = AZip(
            ("part/border.json", ABorder), ("part/stone.png", "picture"),
            ("part/run me.exe", "x"), ("part/page.html", "x"), ("part/.hidden.png", "x"), ("part/deeper/other.png", "x"),
            ("other/stone2.png", "x"), ("../up.png", "x"), ("part/../../up2.png", "x"), ("C:/Windows/there.png", "x"),
            ("__MACOSX/part/._border.json", "x"), ("__MACOSX/more.json", "x"), ("part/STONE.PNG", "a second one"), ("part/what is this.png.", "x"));

        Assert.Equal(Path.Combine(Into, "border.json"), Taken(zip));
        Assert.Equal(["border.json", "stone.png"], WhatIsThere());
        Assert.Equal("picture", File.ReadAllText(Path.Combine(Into, "stone.png")));
        Assert.Equal(["a.zip", "into"], Directory.GetFileSystemEntries(_folder).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void A_zip_with_no_part_or_with_several_is_refused_by_what_is_wrong_with_it()
    {
        Assert.Equal("There is no part of a menu in that ZIP", Refused(AZip(("setup.exe", "x"), ("a/b/border.json", ABorder))));
        Assert.Equal("That ZIP holds more than one part of a menu", Refused(AZip(("one/border.json", ABorder), ("two/panel.json", "{}"))));
        Assert.Equal("There is no part of a menu in that ZIP", Refused(AZip(("border.json", new string(' ', (1024 * 1024) + 1)))));
    }

    [Fact]
    public void What_is_not_a_zip_is_said_to_be_damaged()
    {
        string file = Path.Combine(_folder, "a.zip");
        File.WriteAllText(file, "not a zip at all");

        Assert.Equal("That ZIP would not open", Refused(file));
    }

    [Fact]
    public void Far_more_than_a_part_holds_is_refused_before_anything_is_written()
    {
        (string, string)[] many = [.. Enumerable.Range(0, ALookFile.MostFiles + 1).Select(each => (each + ".png", "x"))];

        Assert.Equal("That ZIP holds far more than a part of a menu does", Refused(AZip([("border.json", ABorder), .. many])));
        Assert.Equal(Path.Combine(Into, "border.json"), Taken(AZip([("border.json", ABorder), .. many[1..]])));
    }

    [Fact]
    public void A_picture_bigger_than_a_menu_takes_is_named()
    {
        string zip = AZipOf(("border.json", Encoding.UTF8.GetBytes(ABorder)), ("stone.png", new byte[ATemplateFile.MostAPictureWeighs + 1]));

        Assert.Equal(new Refusal("A picture in that ZIP is too big for a menu", "stone.png weighs more than 200 MB."), APartInAZip.Unpack(zip, Into) is Outcome<string>.No no ? no.Refusal : null);
        Assert.False(Directory.Exists(Into));
    }

    [Fact]
    public void All_of_its_pictures_together_may_weigh_only_so_much()
    {
        byte[] picture = new byte[ATemplateFile.MostAPictureWeighs];
        (string, byte[])[] three = [.. Enumerable.Range(0, 3).Select(each => (each + ".png", picture))];

        Assert.Equal("That ZIP holds far more than a part of a menu does", Refused(AZipOf([("border.json", Encoding.UTF8.GetBytes(ABorder)), .. three])));
    }

    // A ZIP says how big each file is, and a stranger's may lie about it to
    // fill the disk.
    [Fact]
    public void A_file_that_is_bigger_inside_than_it_says_writes_no_more_than_it_says()
    {
        string zip = AZip(("border.json", ABorder), ("stone.png", new string('x', 5000)));
        byte[] bytes = File.ReadAllBytes(zip);
        byte[] really = BitConverter.GetBytes(5000), said = BitConverter.GetBytes(50);

        for (int at = 0; at < bytes.Length - 4; at++)
        {
            if (bytes.AsSpan(at, 4).SequenceEqual(really))
            {
                said.CopyTo(bytes, at);
            }
        }

        File.WriteAllBytes(zip, bytes);

        // Cut short or refused, whichever the reader of ZIPs does first.
        if (APartInAZip.Unpack(zip, Into) is Outcome<string>.Ok)
        {
            Assert.InRange(new FileInfo(Path.Combine(Into, "stone.png")).Length, 0, 50);
        }
        else
        {
            Assert.False(Directory.Exists(Into));
        }
    }

    // ------------------------------------------------------- asked by the page

    [Fact]
    public void The_page_is_told_where_the_part_is_accents_and_all()
    {
        string where = Path.Combine(_folder, "Čarobnjak é", "border.json");

        Assert.Equal(["1.part"], Answers(AZip(("border.json", ABorder)), _ => where));
        Assert.Equal(where, File.ReadAllText(Path.Combine(_folder, "page", "checked", "1.part"), Encoding.Unicode));
    }

    [Fact]
    public void The_page_is_told_why_a_zip_was_refused()
    {
        Assert.Equal(["1.no"], Answers(AZip(("setup.exe", "x")), zip => APartInAZip.Unpack(zip, Into)));
        Assert.Equal(
            "There is no part of a menu in that ZIP. A part has a small .json file that says what it is.",
            File.ReadAllText(Path.Combine(_folder, "page", "checked", "1.no")));
    }

    [Fact]
    public void A_zip_that_is_gone_or_named_from_nowhere_is_never_handed_on()
    {
        static Outcome<string> Never(string zip) => throw new InvalidOperationException(zip + " was opened");

        Assert.Equal(["1.no"], Answers(Path.Combine(_folder, "gone.zip"), Never));
        Assert.Equal("That ZIP is not where it was chosen from", File.ReadAllText(Path.Combine(_folder, "page", "checked", "1.no")));
        Assert.Equal(["1.no"], Answers("a.zip", Never));
        Assert.Equal("That is not a kind of picture a menu can show", File.ReadAllText(Path.Combine(_folder, "page", "checked", "1.no")));
        Assert.Equal(["1.no"], Answers(AZip(("border.json", ABorder)), null));
    }

    private string[] Answers(string wanted, Func<string, Outcome<string>>? takeOut)
    {
        string page = Path.Combine(_folder, "page");

        if (Directory.Exists(page))
        {
            Directory.Delete(page, recursive: true);
        }

        Directory.CreateDirectory(Path.Combine(page, "asked"));
        File.WriteAllText(Path.Combine(page, "asked", "1.txt"), wanted, Encoding.Unicode);
        new PicturesThePageAsksFor(new WindowsImages(), takeOut).Answer(page);

        Assert.Empty(Directory.GetFiles(Path.Combine(page, "asked")));

        return [.. Directory.GetFiles(Path.Combine(page, "checked")).Select(each => Path.GetFileName(each))];
    }

    private string Taken(string zip) => Assert.IsType<Outcome<string>.Ok>(APartInAZip.Unpack(zip, Into)).Value;

    private string Refused(string zip)
    {
        Outcome<string>.No no = Assert.IsType<Outcome<string>.No>(APartInAZip.Unpack(zip, Into));

        Assert.False(Directory.Exists(Into));

        return no.Refusal.Headline;
    }

    private string[] WhatIsThere() =>
        [.. Directory.GetFileSystemEntries(Into, "*", SearchOption.AllDirectories).Select(each => Path.GetFileName(each)).Order(StringComparer.Ordinal)];

    private string AZip(params (string Name, string Holds)[] files) =>
        AZipOf([.. files.Select(each => (each.Name, Encoding.UTF8.GetBytes(each.Holds)))]);

    private string AZipOf(params (string Name, byte[] Holds)[] files)
    {
        string zip = Path.Combine(_folder, "a.zip");
        File.Delete(zip);

        using ZipArchive writing = ZipFile.Open(zip, ZipArchiveMode.Create);

        foreach ((string name, byte[] holds) in files)
        {
            using Stream entry = writing.CreateEntry(name).Open();
            entry.Write(holds);
        }

        return zip;
    }
}
