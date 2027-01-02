using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

using DiscWright.Core;
using DiscWright.Platform;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The page a menu is arranged in shows a picture from anywhere on the machine
/// only as a copy DiscWright wrote of it, never as it was given.
/// </summary>
/// <remarks>
/// <para>
/// The open item of the write-up of 6 December 2026, "SECURITY - parts and
/// uploads": a disc and a preview were already handed only pictures DiscWright
/// had written again from their pixels, but the arranging page showed a part's
/// pictures as they came, to the old Internet Explorer engine, on the machine
/// of whoever used the part. Closed on 10 December 2026.
/// </para>
/// <para>
/// Two halves that meet in two folders beside the page: the page asks, in
/// <c>asked</c>, and the app answers, in <c>checked</c>. Each half is run for
/// real here, the page's under cscript and the app's in this process, and each
/// is held to what the other writes.
/// </para>
/// </remarks>
public sealed class TheArrangingPageSeesOnlyCheckedPictures : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwcheck_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _page;

    public TheArrangingPageSeesOnlyCheckedPictures()
    {
        _page = Path.Combine(_folder, "AUTORUN");
        Directory.CreateDirectory(_page);

        foreach (string script in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(script), Path.Combine(_folder, script));
        }
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    // ---------------------------------------------------------- the app's half

    [Fact]
    public void A_picture_asked_for_is_written_again_from_its_pixels_alone()
    {
        string given = APicture("stone border.png");

        // Something carried after the picture's end, which is where a file
        // made to do harm hides what a decoder should never be handed.
        using (FileStream adding = new(given, FileMode.Append))
        {
            adding.Write(Encoding.ASCII.GetBytes("NOT A PART OF ANY PICTURE"));
        }

        PageAsks("1", given);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        string copy = Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, "1.png");

        Assert.True(File.Exists(copy));
        Assert.False(File.Exists(Path.Combine(_page, PicturesThePageAsksFor.AskedFolder, "1.txt")));
        Assert.DoesNotContain("NOT A PART OF ANY PICTURE", Encoding.ASCII.GetString(File.ReadAllBytes(copy)), StringComparison.Ordinal);

        using Bitmap read = new(copy);

        Assert.Equal(4, read.Width);
        Assert.Equal(3, read.Height);
        Assert.Equal(Color.FromArgb(255, 200, 30, 60).ToArgb(), read.GetPixel(1, 1).ToArgb());
    }

    [Fact]
    public void A_file_that_only_says_it_is_a_picture_is_refused_and_nothing_of_it_is_kept()
    {
        string given = Path.Combine(_folder, "border.png");
        File.WriteAllText(given, "<script>this is not a picture</script>");

        PageAsks("1", given);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal(["1.no"], TheAnswers());
    }

    // xniwo, 20 December 2026, of GIFs added as pictures: "Some gifs also
    // just fail to import at all." On the test machine his kind of GIF, of
    // 39.7 MB, was refused with "That picture would not open as a picture",
    // which it would have: it was only over the 20 MB a picture may weigh,
    // and nothing said so. The answer now carries why.
    [Fact]
    public void A_picture_refused_for_its_weight_is_told_what_it_weighs_and_what_it_may()
    {
        string given = Path.Combine(_folder, "a long animation.gif");

        using (FileStream big = new(given, FileMode.Create))
        {
            big.SetLength(250L * 1024 * 1024);
        }

        PageAsks("1", given);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal(["1.no"], TheAnswers());
        Assert.Equal("That picture is 250.0 MB, and the most one can be is 200 MB", TheRefusal(1));
    }

    [Fact]
    public void A_picture_refused_for_its_size_is_told_what_it_measures_and_what_it_may()
    {
        // A BMP of 30,000 by 10,000 that is only its first bytes and its two colours: what it
        // measures is read, and nobody makes three hundred million pixels.
        string given = Path.Combine(_folder, "a banner.bmp");
        byte[] head = new byte[62];
        "BM"u8.CopyTo(head);
        BitConverter.GetBytes(62).CopyTo(head, 10);
        BitConverter.GetBytes(40).CopyTo(head, 14);
        BitConverter.GetBytes(30_000).CopyTo(head, 18);
        BitConverter.GetBytes(10_000).CopyTo(head, 22);
        head[26] = 1;
        head[28] = 1;

        using (FileStream sparse = new(given, FileMode.Create))
        {
            sparse.Write(head);
            sparse.SetLength(62 + (3752L * 10_000));
        }

        PageAsks("1", given);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal(["1.no"], TheAnswers());
        Assert.Equal("That picture is 30000 by 10000, and the most one can have is 200 million pixels", TheRefusal(1));
    }

    [Fact]
    public void A_picture_refused_for_anything_else_is_told_which()
    {
        string notOne = Path.Combine(_folder, "border.png");
        File.WriteAllText(notOne, "<script>this is not a picture</script>");

        PageAsks("1", notOne);
        PageAsks("2", Path.Combine(_folder, "gone.png"));
        PageAsks("3", @"C:\Windows\notepad.exe");
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal("That file would not open as a picture", TheRefusal(1));
        Assert.Equal("That picture is not where it was chosen from", TheRefusal(2));
        Assert.Equal("That is not a kind of picture a menu can show", TheRefusal(3));

        // Plain letters and nothing else, because the page reads it that way.
        for (int number = 1; number <= 3; number++)
        {
            Assert.All(TheRefusal(number), letter => Assert.InRange(letter, ' ', '~'));
        }
    }

    private string TheRefusal(int number) =>
        File.ReadAllText(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, number + ".no"));

    [Theory]
    [InlineData("border.png")]
    [InlineData(@"AUTORUN\..\border.png")]
    [InlineData(@"C:\Windows\notepad.exe")]
    [InlineData(@"C:\Windows\System32\mshta.exe")]
    [InlineData(@"C:\nowhere at all\border.png")]
    [InlineData("")]
    public void Only_a_picture_named_from_a_drive_is_ever_read(string given)
    {
        PageAsks("1", given);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal(["1.no"], TheAnswers());
    }

    [Fact]
    public void A_real_picture_named_without_its_drive_is_not_read()
    {
        // There, and a picture, but named from whatever drive the app happens
        // to be on: which file that is depends on where the app was started,
        // and the page has no business naming a file that way.
        // Made beside where the tests run, so it is on the drive a name
        // without one is read from, whichever that is: on a hosted runner
        // the temporary folder and the tests are on different drives.
        string beside = Path.Combine(Environment.CurrentDirectory, "driveless_" + Guid.NewGuid().ToString("N")[..8]);

        Directory.CreateDirectory(beside);

        try
        {
            string given = APicture(Path.Combine(beside, "border.png"));

            PageAsks("1", given[2..]);
            new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

            Assert.True(File.Exists(given[2..]), "The name without its drive does not name the picture, so this proves nothing.");
            Assert.Equal(["1.no"], TheAnswers());
        }
        finally
        {
            Directory.Delete(beside, recursive: true);
        }
    }

    [Fact]
    public void A_picture_with_a_page_in_its_name_is_not_a_picture()
    {
        // A real picture, named the way the page would run it.
        string given = APicture("border.hta");

        PageAsks("1", given);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal(["1.no"], TheAnswers());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1a")]
    [InlineData("1234567890")]
    [InlineData("-1")]
    public void An_ask_the_page_did_not_number_is_thrown_away_unanswered(string name)
    {
        PageAsks(name, APicture("border.png"));
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Empty(TheAnswers());
        Assert.Empty(Directory.GetFiles(Path.Combine(_page, PicturesThePageAsksFor.AskedFolder)));
    }

    [Fact]
    public void Following_the_page_answers_on_every_look_whether_or_not_the_design_changed()
    {
        List<string> taken = [];
        WhatIsBeingArranged following = new(taken.Add, new PicturesThePageAsksFor(new WindowsImages()));

        following.Follow(Path.Combine(_page, "design.json"));
        PageAsks("1", APicture("border.png"));
        following.Look();

        Assert.Equal(["1.png"], TheAnswers());
        Assert.Empty(taken);
    }

    [Fact]
    public void Following_with_nothing_to_answer_with_answers_nothing()
    {
        WhatIsBeingArranged following = new(_ => { });

        following.Follow(Path.Combine(_page, "design.json"));
        PageAsks("1", APicture("border.png"));
        following.Look();

        Assert.Empty(TheAnswers());
    }

    [Fact]
    public void The_window_hands_what_follows_the_page_something_to_answer_with()
    {
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "AnsweringThePage.cs"));

        Assert.Contains(
            "new(says.Take, new PicturesThePageAsksFor(new WindowsImages(), APartInAZip.Unpacked));",
            window,
            StringComparison.Ordinal);
    }

    // ------------------------------------------- asked to do, and told it is behind

    /// <summary>What follows a page, written from whatever this says, and everything it was asked.</summary>
    private (WhatIsBeingArranged Following, List<string> Asked) Followed(Func<string> writtenFrom)
    {
        List<string> asked = [];
        WhatIsBeingArranged following = new(_ => { }) { WrittenFrom = writtenFrom, Asked = asked.Add };

        following.Follow(Path.Combine(_page, "design.json"));

        return (following, asked);
    }

    [Fact]
    public void What_the_page_saved_last_is_taken_without_answering_what_it_asks()
    {
        List<string> told = [], asked = [];
        WhatIsBeingArranged following = new(saved => told.Add(saved)) { WrittenFrom = () => "a", Asked = asked.Add, Opened = () => told.Add("opened") };

        following.Follow(Path.Combine(_page, "design.json"));
        File.WriteAllText(Path.Combine(_page, "design.json"), "{ }");
        ThePageWants(WhatIsBeingArranged.Artwork + ".txt");

        following.TakeWhatItSaved();
        Assert.Equal(["opened", "{ }"], told);
        Assert.Empty(asked);

        following.Look();
        Assert.Equal([WhatIsBeingArranged.Artwork], asked);
    }

    private void ThePageWants(string name)
    {
        Directory.CreateDirectory(Path.Combine(_page, WhatIsBeingArranged.WantedFolder));
        File.WriteAllText(Path.Combine(_page, WhatIsBeingArranged.WantedFolder, name), "x");
    }

    private bool ThePageIsToldItIsBehind => File.Exists(Path.Combine(_page, WhatIsBeingArranged.MovedOnFile));

    [Fact]
    public void The_page_is_told_when_the_disc_moves_on_and_untold_when_it_moves_back()
    {
        // xniwo, 12 December 2026: another background chosen with the page
        // open, and the page went on showing the old one.
        string disc = "one";
        (WhatIsBeingArranged following, _) = Followed(() => disc);

        following.Look();
        Assert.False(ThePageIsToldItIsBehind);
        Assert.False(following.TheDiscHasMovedOn);

        disc = "two";
        Assert.True(following.TheDiscHasMovedOn);
        following.Look();
        Assert.True(ThePageIsToldItIsBehind);

        following.Look();
        Assert.True(ThePageIsToldItIsBehind);

        disc = "one";
        following.Look();
        Assert.False(ThePageIsToldItIsBehind);
        Assert.False(following.TheDiscHasMovedOn);
    }

    [Fact]
    public void A_page_followed_afresh_is_not_behind_whatever_the_last_one_was_told()
    {
        string disc = "one";
        (WhatIsBeingArranged following, _) = Followed(() => disc);

        disc = "two";
        following.Look();
        Assert.True(ThePageIsToldItIsBehind);

        // Written again from the disc as it is now, into the same folder.
        following.Follow(Path.Combine(_page, "design.json"));

        Assert.False(ThePageIsToldItIsBehind);
        Assert.False(following.TheDiscHasMovedOn);

        following.Look();
        Assert.False(ThePageIsToldItIsBehind);
    }

    [Fact]
    public void What_the_page_saved_is_taken_before_anybody_asks_whether_the_disc_moved_on()
    {
        // The page's own heading goes into the project when its file is
        // taken. Asked first, the page would be told it was behind itself.
        List<string> order = [];
        WhatIsBeingArranged following = new(_ => order.Add("taken"))
        {
            WrittenFrom = () => { order.Add("asked"); return "one"; }
        };

        following.Follow(Path.Combine(_page, "design.json"));
        order.Clear();
        File.WriteAllText(Path.Combine(_page, "design.json"), "{}");
        following.Look();

        Assert.Equal(["taken", "asked"], order);
    }

    [Fact]
    public void Nobody_is_told_anything_when_nothing_says_what_a_page_is_written_from()
    {
        WhatIsBeingArranged following = new(_ => { });

        following.Follow(Path.Combine(_page, "design.json"));
        following.Look();

        Assert.False(ThePageIsToldItIsBehind);
        Assert.False(following.TheDiscHasMovedOn);
    }

    [Fact]
    public void The_page_is_told_which_program_to_put_in_front()
    {
        // A window in the background may not put itself in front. The page
        // is in front when its button is pressed, and may put this one.
        Followed(() => "one");

        Assert.Equal(
            Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            File.ReadAllText(Path.Combine(_page, WhatIsBeingArranged.TheAppsFile)));
    }

    [Fact]
    public void What_the_page_asks_for_is_answered_once_and_taken_away()
    {
        (WhatIsBeingArranged following, List<string> asked) = Followed(() => "one");

        ThePageWants("artwork.txt");
        following.Look();
        following.Look();

        Assert.Equal(["artwork"], asked);
        Assert.Empty(Directory.GetFiles(Path.Combine(_page, WhatIsBeingArranged.WantedFolder)));

        ThePageWants("again.txt");
        following.Look();

        Assert.Equal(["artwork", "again"], asked);
    }

    [Theory]
    [InlineData("format-c.txt")]
    [InlineData("Artwork.txt")]
    [InlineData("artwork .txt")]
    [InlineData("1.txt")]
    public void Anything_else_a_page_asks_for_is_thrown_away_unanswered(string name)
    {
        (WhatIsBeingArranged following, List<string> asked) = Followed(() => "one");

        ThePageWants(name);
        following.Look();

        Assert.Empty(asked);
        Assert.Empty(Directory.GetFiles(Path.Combine(_page, WhatIsBeingArranged.WantedFolder)));
    }

    [Fact]
    public void An_ask_still_being_written_is_left_for_the_next_look()
    {
        (WhatIsBeingArranged following, List<string> asked) = Followed(() => "one");

        ThePageWants("artwork.tmp");
        following.Look();

        Assert.Empty(asked);
        Assert.Single(Directory.GetFiles(Path.Combine(_page, WhatIsBeingArranged.WantedFolder)));
    }

    [Fact]
    public void The_last_look_takes_what_was_saved_and_answers_nothing()
    {
        // Whatever stops the following is already doing something else with
        // the window: another disc is on it, or the page is being written again.
        List<string> taken = [];
        List<string> asked = [];
        WhatIsBeingArranged following = new(taken.Add) { WrittenFrom = () => "one", Asked = asked.Add };

        following.Follow(Path.Combine(_page, "design.json"));
        File.WriteAllText(Path.Combine(_page, "design.json"), "{}");
        ThePageWants("again.txt");
        following.Stop();

        Assert.Equal(["{}"], taken);
        Assert.Empty(asked);
    }

    [Theory]
    [InlineData("edOpenTheArtwork()", "artwork", "Artwork, music and extras is opening in DiscWright's window. Close it there to come back here, with whatever you changed.")]
    [InlineData("edShowItAsItIsNow()", "again", "Opening again, as the disc is now.")]
    public void What_the_page_asks_for_is_what_the_app_answers(string pressed, string wanted, string says)
    {
        (WhatIsBeingArranged following, List<string> asked) = Followed(() => "one");

        // No program has this number, so nothing on this machine is put in front.
        File.WriteAllText(Path.Combine(_page, WhatIsBeingArranged.TheAppsFile), "0");

        Assert.Equal(says, Ask(string.Empty, "(" + pressed + ", told.join('|'))"));

        // Twice before anybody looked is still once.
        Ask(string.Empty, pressed);
        following.Look();

        Assert.Equal([wanted], asked);
    }

    [Theory]
    [InlineData("", "The background is being taken off. This page opens again without it.")]
    [InlineData(@"D:\art\Četka 水.png", "DiscWright is getting the picture ready. This page opens again with it.")]
    public void A_background_is_asked_for_by_its_path_or_by_none(string path, string says)
    {
        (WhatIsBeingArranged following, List<string> asked) = Followed(() => "one");
        List<string> pictures = [];
        following.Handed = (what, given) => pictures.Add(what + "=" + given);
        File.WriteAllText(Path.Combine(_page, WhatIsBeingArranged.TheAppsFile), "0");

        Assert.Equal(says, Ask(string.Empty, "(edHandOverTheBackground(" + Js(path) + "), told.join('|'))"));
        following.Look();
        following.Look();

        Assert.Equal([WhatIsBeingArranged.Background + "=" + path], pictures);
        Assert.Empty(asked);
    }

    [Fact]
    public void A_font_file_is_handed_over_and_what_DiscWright_says_of_it_is_said_once()
    {
        (WhatIsBeingArranged following, _) = Followed(() => "one");
        List<string> handed = [];
        following.Handed = (what, given) => handed.Add(what + "=" + given);
        File.WriteAllText(Path.Combine(_page, WhatIsBeingArranged.TheAppsFile), "0");

        const string name = @"D:\fonts\Četka.ttf";
        Ask("edTheFileChosen = function () { return " + Js(name) + "; };\n", "(edChooseAFontFile(), 1)");
        following.Look();
        Assert.Equal([WhatIsBeingArranged.Font + "=" + name], handed);

        following.Say("Četka <b> is not a font.");
        const string look = "edDrawTools = function () {};\n";
        Assert.Equal("Četka &lt;b&gt; is not a font.", Said(Ask(look, "(edLookWhetherTheDiscMovedOn(), codes(told.join('|')))")));
        Assert.Equal(string.Empty, Said(Ask(look, "(edLookWhetherTheDiscMovedOn(), codes(told.join('|')))")));
        Assert.False(File.Exists(Path.Combine(_page, WhatIsBeingArranged.SaidFile)));
    }

    private static string Said(string codes) => string.Concat(codes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(each => (char)int.Parse(each, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void The_page_says_so_when_it_is_told_it_is_behind_and_stops_saying_so_when_it_is_not()
    {
        (WhatIsBeingArranged following, _) = Followed(() => "one");
        string disc = "one";

        following.WrittenFrom = () => disc;

        const string look = "var drawn = 0; edDrawTools = function () { drawn++; };\n";
        const string seen = "(edLookWhetherTheDiscMovedOn(), String(arranging.movedOn) + ' drawn ' + drawn + ' ' + (edTheDiscMovedOnSays().indexOf('edShowItAsItIsNow()') >= 0))";

        Assert.Equal("false drawn 0 false", Ask(look, seen));

        disc = "two";
        following.Look();

        Assert.Equal("true drawn 1 true", Ask(look, seen));
        Assert.Contains(
            "The disc has changed in DiscWright's window since this page was opened, so this is not how it looks now. What you arranged is kept.",
            Ask(look, "(edLookWhetherTheDiscMovedOn(), edTheDiscMovedOnSays())"),
            StringComparison.Ordinal);

        // Looked at again with nothing new, the tools are left as they are:
        // somebody may be typing in one of them.
        Assert.Equal("true drawn 1 true", Ask(look, "(edLookWhetherTheDiscMovedOn(), " + seen.TrimStart('(')));

        disc = "one";
        following.Look();

        Assert.Equal("false drawn 0 false", Ask(look, seen));
    }

    [Fact]
    public void The_tools_offer_the_artwork_and_the_page_looks_for_as_long_as_it_is_open()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).ReplaceLineEndings("\n");

        Assert.Contains("edB(\"Artwork, music and extras...\", \"edOpenTheArtwork()\")", page, StringComparison.Ordinal);
        Assert.Contains("function edWhatThePageSays() {\n    var html = edTheDiscMovedOnSays();\n", page, StringComparison.Ordinal);
        Assert.Contains("    window.setInterval(edKeepTheDeskFillingItsWindow, 1000);\n    edLookWhetherTheDiscMovedOn();\n", page, StringComparison.Ordinal);
        Assert.Contains("    window.setTimeout(edLookWhetherTheDiscMovedOn, 1500);\n}", page, StringComparison.Ordinal);

        // The names the two halves share.
        Assert.Contains("edCheckingFolder(\"" + WhatIsBeingArranged.WantedFolder + "\")", page, StringComparison.Ordinal);
        Assert.Contains("\"AUTORUN/" + WhatIsBeingArranged.MovedOnFile + "\"", page, StringComparison.Ordinal);
        Assert.Contains("\"AUTORUN/" + WhatIsBeingArranged.TheAppsFile + "\"", page, StringComparison.Ordinal);

        // DiscWright is put in front by the page, which alone may.
        Assert.Contains("(new ActiveXObject(\"WScript.Shell\")).AppActivate(which);", page, StringComparison.Ordinal);
    }

    // --------------------------------------------------------- the page's half

    [Fact]
    public void A_picture_from_a_drive_is_shown_as_nothing_until_its_copy_comes_and_then_as_the_copy()
    {
        string given = APicture("border.png");
        string copy = Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, "1.png");

        string said = Ask(
            "var first = asThePageAsksForAFile(" + Js(given) + ");\n"
                + "var files = new ActiveXObject(\"Scripting.FileSystemObject\");\n"
                + "var askedFor = files.FileExists(" + Js(Path.Combine(_page, PicturesThePageAsksFor.AskedFolder, "1.txt")) + ");\n"
                + "files.CreateFolder(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder)) + ");\n"
                + "files.CopyFile(" + Js(given) + ", " + Js(copy) + ");\n"
                + "edLookForTheChecks();\n",
            "\"[\" + first + \"]\" + askedFor + \"|\" + asThePageAsksForAFile(" + Js(given) + ") + \"|\" + redrawn");

        Assert.Equal("[]true|file:///" + copy.Replace('\\', '/') + "|1", said);
    }

    [Theory]
    [InlineData("1.gif")]
    [InlineData("1.png")]
    public void A_webp_is_shown_as_the_gif_or_the_png_it_was_answered_as(string answered)
    {
        // xniwo, discwright#98, 20 December 2026: WebP for Add a picture.
        // The page cannot draw one, so DiscWright answers with what a disc
        // will carry: a GIF when it moves, a PNG when it is still.
        string given = Path.Combine(_folder, "fire.webp");
        File.WriteAllBytes(given, [1, 2, 3]);
        string copy = Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, answered);

        string said = Ask(
            "var first = asThePageAsksForAFile(" + Js(given) + ");\n"
                + "var files = new ActiveXObject(\"Scripting.FileSystemObject\");\n"
                + "files.CreateFolder(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder)) + ");\n"
                + "files.CopyFile(" + Js(APicture("x.png")) + ", " + Js(copy) + ");\n"
                + "edLookForTheChecks();\n",
            "\"[\" + first + \"]\" + asThePageAsksForAFile(" + Js(given) + ")");

        Assert.Equal("[]file:///" + copy.Replace('\\', '/'), said);
    }

    [Fact]
    public void A_webp_answered_as_anything_else_is_not_shown()
    {
        string given = Path.Combine(_folder, "fire.webp");
        File.WriteAllBytes(given, [1, 2, 3]);

        string said = Ask(
            "asThePageAsksForAFile(" + Js(given) + ");\n"
                + "var files = new ActiveXObject(\"Scripting.FileSystemObject\");\n"
                + "files.CreateFolder(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder)) + ");\n"
                + "files.CopyFile(" + Js(APicture("x.png")) + ", " + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, "1.webp")) + ");\n"
                + "edLookForTheChecks();\n",
            "\"[\" + asThePageAsksForAFile(" + Js(given) + ") + \"]\"");

        Assert.Equal("[]", said);
    }

    [Fact]
    public void The_page_offers_a_webp_when_a_picture_is_added_and_takes_one_beside_a_part()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("accept=\\\"image/png,image/jpeg,image/gif,image/bmp,image/webp\\\"", editor, StringComparison.Ordinal);
        Assert.Contains("if (!/\\.(png|jpe?g|gif|bmp|webp)$/i.test(chosen)) {", editor, StringComparison.Ordinal);
        Assert.Contains("\"That is not a picture this menu can show. A PNG, a JPEG, a GIF, a BMP or a WebP.\"", editor, StringComparison.Ordinal);
        Assert.Equal("fire.webp|", Ask("", "aPictureBesideAPart(\"fire.webp\") + \"|\" + aPictureBesideAPart(\"fire.webm\")"));
    }

    // ---------------------------------------------------- the menu Try it opens

    [Fact]
    public void Try_it_is_handed_the_design_with_each_picture_as_its_checked_copy()
    {
        // Found on the test machine, 22 December 2026: the menu Try it opened
        // read the design the page saved, which names every picture where it
        // is, and showed each one as it was given, a WebP not at all.
        string given = Path.Combine(_folder, "fire.webp");
        File.WriteAllBytes(given, [1, 2, 3]);
        string border = APicture("stone border.png");
        string checkedFolder = Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder);

        string said = Ask(
            "DISC = { design: { border: " + Js(border) + ", pictures: [{ file: " + Js(given) + ", left: 10, top: 20, width: 64, height: 40 }] } };\n"
                + "theCheckedCopyOf(" + Js(border) + "); theCheckedCopyOf(" + Js(given) + ");\n"
                + "var files = new ActiveXObject(\"Scripting.FileSystemObject\");\n"
                + "files.CreateFolder(" + Js(checkedFolder) + ");\n"
                + "files.CopyFile(" + Js(border) + ", " + Js(Path.Combine(checkedFolder, "1.png")) + ");\n"
                + "files.CopyFile(" + Js(border) + ", " + Js(Path.Combine(checkedFolder, "2.gif")) + ");\n"
                + "edLookForTheChecks();\n"
                + "edSaveWhatIsTried();\n",
            "\"done\"");

        Assert.Equal("done", said);

        string tried = File.ReadAllText(Path.Combine(_page, "tried.json"));

        Assert.Contains(Js(Path.Combine(checkedFolder, "1.png")), tried, StringComparison.Ordinal);
        Assert.Contains(Js(Path.Combine(checkedFolder, "2.gif")), tried, StringComparison.Ordinal);
        Assert.DoesNotContain("fire.webp", tried, StringComparison.Ordinal);
        Assert.DoesNotContain("stone border", tried, StringComparison.Ordinal);

        // And the design DiscWright keeps still names them where they are.
        Assert.False(File.Exists(Path.Combine(_page, "design.json")));
    }

    [Fact]
    public void Only_the_files_of_a_design_are_named_as_copies_and_nothing_else_it_says()
    {
        string said = Ask(
            "theCheckedCopyOf = function (path) { return 'COPY OF ' + path; };\n"
                + "var t = edWithTheCheckedCopies({ border: 'C:\\\\a.png', heading: 'C:\\\\words', pictures: [{ file: 'D:\\\\b.webp', left: 3 }],"
                + " buttons: { picture: 'C:\\\\c.png', pictureLit: 'lit.png' }, icons: { manual: { picture: 'C:\\\\d.png', pictureOff: 'C:\\\\e.png', size: 30 } } }, '');\n",
            "[t.border, t.heading, t.pictures[0].file, t.pictures[0].left, t.buttons.picture, t.buttons.pictureLit, t.icons.manual.picture, t.icons.manual.pictureOff, t.icons.manual.size].join('|')");

        Assert.Equal(@"COPY OF C:\a.png|C:\words|COPY OF D:\b.webp|3|COPY OF C:\c.png|lit.png|COPY OF C:\d.png|COPY OF C:\e.png|30", said);
    }

    /// <remarks>
    /// The website's menu maker hands the page a design from a window of its
    /// own, and a list made there is no <c>Array</c> of this one: until 2
    /// January 2027 the pictures placed were gone from Try it there. One
    /// window under cscript cannot show that, so the words are held here and
    /// the website's own test, menu-try-it, tries it in three browsers.
    /// </remarks>
    [Theory]
    [InlineData("design.js")]
    [InlineData("editor.js")]
    public void A_list_is_known_as_one_whichever_window_made_it(string file) =>
        Assert.DoesNotContain("instanceof Array", File.ReadAllText(TheMenusFiles.AsBuilt(file)).Replace("\"instanceof Array\"", "", StringComparison.Ordinal), StringComparison.Ordinal);

    [Theory]
    [InlineData("true", "arranged")]
    [InlineData("false", "tried")]
    public void The_page_that_arranges_reads_what_it_saved_and_the_menu_tried_reads_what_was_saved_for_it(string arranging, string expected)
    {
        File.WriteAllText(Path.Combine(_page, "design.json"), "{\"format\": 1, \"border\": \"arranged.png\"}", Encoding.Unicode);
        File.WriteAllText(Path.Combine(_page, "tried.json"), "{\"format\": 1, \"border\": \"tried.png\"}", Encoding.Unicode);

        Assert.Equal(
            expected,
            Ask("var ARRANGING = " + arranging + "; DISC = {};\ntakeTheDesignSavedBesideThePage();\n", "DISC.design.border.replace('.png', '')"));
    }

    [Fact]
    public void Try_it_saves_what_it_will_be_handed_before_it_opens_the_menu()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("function edTryIt() {\n    edSave();\n    edSaveWhatIsTried();\n    edShutWhatWasTried();", editor, StringComparison.Ordinal);
    }

    /// <summary>
    /// A page stood in for the menu's, each thing remembering what was done
    /// to it, and a picture's copy made ready by hand, as the app makes it.
    /// </summary>
    private const string AStandInPage = """
        var made = {};
        function thing(id) {
            return {
                id: id, style: {}, offsetWidth: 240, children: [], said: {}, parentNode: null, firstChild: null, lastChild: null,
                getAttribute: function (name) { return this.said[name] === undefined ? null : this.said[name]; },
                setAttribute: function (name, value) { this.said[name] = value; },
                appendChild: function (child) { child.parentNode = this; this.children.push(child); this.lastChild = child; },
                insertBefore: function (child) { child.parentNode = this; },
                removeChild: function () { this.children.pop(); this.lastChild = this.children[this.children.length - 1] || null; }
            };
        }
        document = {
            // Every part of the page but the lines, which are not in it until a design has some.
            getElementById: function (id) { if (id === "lines") { return null; } made[id] = made[id] || thing(id); return made[id]; },
            createElement: function () { return thing(""); }
        };
        placeTheCornerButtons = function () {};
        placeTheWindowsButtons = function () {};
        document.getElementById("addOnNote").parentNode = document.getElementById("gameBelow");
        DISC = { onADisc: false, look: { buttonWidth: "196" }, design: null };

        var files = new ActiveXObject("Scripting.FileSystemObject");
        function copyReady(from, number) {
            var checked = edCheckingFolder("checked");
            if (!files.FolderExists(checked)) { files.CreateFolder(checked); }
            files.CopyFile(from, checked + "/" + number + ".png");
            edLookForTheChecks();
        }
        function wornNow() {
            wearTheDesign();
            var picture = made.pictures.children[0];
            return made.border.style.display + " " + (made.border.src || "-") + " " + picture.style.visibility + " " + (picture.src || "-");
        }
        var images = [];
        Image = function () { var image = { src: "" }; images.push(image); return image; };
        """;

    [Fact]
    public void The_menu_is_drawn_without_a_picture_until_its_copy_comes_and_then_with_each_copy_as_it_changes()
    {
        // The real wearTheDesign: a border and a picture from a drive are
        // nothing until checked, then their copies, and a border changed
        // to another picture is the other picture's copy, not the first's.
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string border = APicture("border.png"), logo = APicture("logo.png"), other = APicture("other.png");

        string said = Ask(
            "DISC.design = { border: " + Js(border) + ", pictures: [{ file: " + Js(logo) + ", left: 1, top: 2, width: 30, height: 40 }] };\n"
                + "var first = wornNow();\n"
                + "copyReady(" + Js(border) + ", 1); copyReady(" + Js(logo) + ", 2);\n"
                + "var second = wornNow();\n"
                + "DISC.design.border = " + Js(other) + "; wornNow(); copyReady(" + Js(other) + ", 3);\n"
                + "var third = wornNow();\n"
                + "DISC.design.border = " + Js(border) + ";\n",
            "first + \" | \" + second + \" | \" + third + \" | \" + wornNow()",
            "standin.js");

        // Last, straight back to a border whose copy is already there: the
        // one shown changes at once, with nothing in between.
        Assert.Equal(
            "none - hidden - | block " + Copy(1) + " visible " + Copy(2) + " | block " + Copy(3) + " visible " + Copy(2)
                + " | block " + Copy(1) + " visible " + Copy(2),
            said);
    }

    [Fact]
    public void The_outline_of_a_shaped_border_is_read_off_its_copy_and_not_before()
    {
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string border = APicture("border.png");

        string said = Ask(
            "var outside = thing('edOutside'); outside.getContext = function () { return {}; };\n"
                + "el = function (id) { return id === 'edOutside' ? outside : thing(id); };\n"
                + "theDesign = function () { return { shaped: true, border: " + Js(border) + " }; };\n"
                + "edDrawTools = function () {};\n"
                + "edDrawTheOutside();\n"
                + "var first = images.length + ' ' + (arranging.outsideOf ? 'read' : 'waits');\n"
                + "copyReady(" + Js(border) + ", 1);\n"
                + "edDrawTheOutside();\n",
            "first + ' | ' + images.length + ' ' + images[0].src",
            "standin.js");

        Assert.Equal("0 waits | 1 " + Copy(1), said);
    }

    [Fact]
    public void A_picture_added_by_hand_is_measured_off_its_copy_and_not_before()
    {
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string logo = APicture("logo.png");

        string said = Ask(
            "edAskForAPicture = function () { return " + Js(logo) + "; };\n"
                + "var later = []; window.setTimeout = function (then) { later.push(then); return 1; };\n"
                + "edAddPicture();\n"
                + "var first = images.length;\n"
                + "copyReady(" + Js(logo) + ", 1);\n"
                + "var due = later; later = []; for (var at = 0; at < due.length; at++) { due[at](); }\n",
            "first + ' | ' + images[0].src",
            "standin.js");

        Assert.Equal("0 | " + Copy(1), said);
    }

    // The page's half of the same: it says what the answer said, and a
    // picture refused is asked about afresh when it is chosen again. It was
    // remembered as refused for as long as the page was open, so choosing
    // it a second time said nothing at all, and one made smaller in the
    // meantime was still not taken: "the editor would add no more pictures
    // until it was started again" is what that looks like.
    [Fact]
    public void A_refused_picture_says_why_and_says_it_again_when_it_is_chosen_again()
    {
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string big = Path.Combine(_folder, "a long animation.gif");
        File.WriteAllText(big, "anything");

        string said = Ask(
            "edAskForAPicture = function () { return " + Js(big) + "; };\n"
                + "var later = []; window.setTimeout = function (then) { later.push(then); return 1; };\n"
                + "function refuse(number, why) {\n"
                + "    var checked = edCheckingFolder('checked');\n"
                + "    if (!files.FolderExists(checked)) { files.CreateFolder(checked); }\n"
                + "    var writing = files.CreateTextFile(checked + '/' + number + '.no', true, false); writing.Write(why); writing.Close();\n"
                + "    edLookForTheChecks();\n"
                + "}\n"
                + "edAddPicture();\n"
                + "refuse(1, 'That picture is 39.7 MB, and the most a picture on a menu can be is 20 MB');\n"
                + "edAddPicture();\n"
                + "var askedAgain = files.FileExists(edCheckingFolder('asked') + '/2.txt');\n"
                + "refuse(2, '');\n",
            "told.join(' | ') + ' | asked again: ' + askedAgain + ' | placed: ' + images.length",
            "standin.js");

        Assert.Equal(
            "That picture is 39.7 MB, and the most a picture on a menu can be is 20 MB, so it is not shown: a long animation.gif"
            + " | That picture would not open as a picture, so it is not shown: a long animation.gif"
            + " | asked again: true | placed: 0",
            said);
    }

    // The other way the editor "would add no more pictures until it was
    // started again". The one too many, twenty first then, went on the list of parts, was left
    // off the menu and off the disc, and nothing was said.
    [Theory]
    [InlineData(59, "asked for a file, placed 60, told ")]
    [InlineData(60, "asked for nothing, placed 60, told This menu has sixty pictures already, which is as many as one holds. Take one off to add another.")]
    public void The_sixty_first_picture_is_refused_in_words_before_a_file_is_chosen(int already, string expected)
    {
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string logo = APicture("logo.png");

        string said = Ask(
            HoldingSoMany(already, logo)
                + "var chose = 'nothing'; edAskForAPicture = function () { chose = 'a file'; return " + Js(logo) + "; };\n"
                + "edAddPicture(); due(); if (chose !== 'nothing') { copyReady(" + Js(logo) + ", pictureChecks.asked); due(); images[0].onload(); }\n",
            "'asked for ' + chose + ', placed ' + DISC.design.pictures.length + ', told ' + told.join(' | ')",
            "standin.js");

        Assert.Equal(expected.Trim(), said);
    }

    [Fact]
    public void One_more_added_while_a_picture_was_being_checked_does_not_make_sixty_one()
    {
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string logo = APicture("logo.png");

        string said = Ask(
            HoldingSoMany(59, logo)
                + "edAskForAPicture = function () { return " + Js(logo) + "; };\n"
                + "edAddPicture(); due(); copyReady(" + Js(logo) + ", pictureChecks.asked); due();\n"
                + "DISC.design.pictures.push({ file: " + Js(logo) + ", left: 1, top: 2, width: 30, height: 40 });\n"
                + "images[0].onload();\n",
            "DISC.design.pictures.length + ' ' + told.join(' | ')",
            "standin.js");

        Assert.Equal("60 This menu has sixty pictures already, which is as many as one holds. Take one off to add another.", said);
    }

    [Fact]
    public void The_page_and_the_app_agree_on_how_many_pictures_a_menu_holds()
    {
        string said = Ask(
            "var many = [], at; for (at = 0; at < 65; at++) { many.push({ file: 'a.png', left: at, top: 2, width: 30, height: 40 }); }\n",
            "MOST_PICTURES + ' ' + theDesignOf({ design: { pictures: many } }, true).pictures.length");

        Assert.Equal(MenuDesign.MostPictures + " " + MenuDesign.MostPictures, said);
    }

    private static string HoldingSoMany(int already, string file) =>
        "DISC.design = { pictures: [] };\n"
            + "for (var each = 0; each < " + already + "; each++) { DISC.design.pictures.push({ file: " + Js(file) + ", left: each, top: 2, width: 30, height: 40 }); }\n"
            + "edChange = function (then) { then(DISC.design); }; edChoose = function () {};\n"
            + "var later = []; window.setTimeout = function (then) { later.push(then); return 1; };\n"
            + "function due() { var now = later, at; later = []; for (at = 0; at < now.length; at++) { now[at](); } }\n";

    [Theory]
    [InlineData("edChooseBorder()", "border")]
    [InlineData("edChooseButtonPicture('picture')", "buttons.picture")]
    [InlineData("edChooseIconPicture('sound', 'picture')", "icons.sound.picture")]
    [InlineData("edChooseAnotherPicture(0)", "pictures[0].file")]
    public void A_picture_is_put_on_a_part_once_it_is_checked_and_one_refused_is_asked_about_again(string choose, string where)
    {
        // Put in before the check came back, one that was refused stayed in
        // the design: nothing on the page, and a picture the disc could not
        // take. And made right under the same name, it was never asked
        // about again.
        File.WriteAllText(Path.Combine(_folder, "standin.js"), AStandInPage, new UTF8Encoding(false));
        string before = APicture("before.png"), chosen = APicture("chosen.png");

        string said = Ask(
            "edAskForAPicture = function () { return " + Js(chosen) + "; }; edChoose = function () {}; edDrawTools = function () {}; edSave = function () {}; edSay = function () {}; edDrawChosen = function () {}; edDrawTheOutside = function () {}; wearTheDesign = function () {};\n"
                + "DISC.design = { border: " + Js(before) + ", buttons: { picture: " + Js(before) + " }, icons: { sound: { picture: " + Js(before) + " } }, pictures: [{ file: " + Js(before) + ", left: 1, top: 2, width: 30, height: 40 }] };\n"
                + "var later = []; window.setTimeout = function (then) { later.push(then); return 1; };\n"
                + "function due() { var now = later, at; later = []; for (at = 0; at < now.length; at++) { now[at](); } }\n"
                + "function has() { return theNameAlone(String(theDesign()." + where + ")); }\n"
                + "var out = [];\n"
                + choose + "; out.push('chosen: ' + has());\n"
                + "var asked = pictureChecks.asked, checked = edCheckingFolder('checked');\n"
                + "if (!files.FolderExists(checked)) { files.CreateFolder(checked); }\n"
                + "files.CreateTextFile(checked + '/' + asked + '.no', true, false).Close(); due(); due(); out.push('refused: ' + has());\n"
                + choose + "; out.push('asked again: ' + (pictureChecks.asked > asked));\n"
                + "copyReady(" + Js(chosen) + ", pictureChecks.asked); due(); out.push('checked: ' + has());\n",
            "out.join(' | ')",
            "standin.js");

        Assert.Equal("chosen: before.png | refused: before.png | asked again: true | checked: chosen.png", said);
    }

    /// <summary>How the page names the checked copy of the picture asked about with this number.</summary>
    private string Copy(int number) =>
        "file:///" + Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, number + ".png").Replace('\\', '/');

    [Fact]
    public void What_the_page_asks_is_what_the_app_reads_accents_and_all()
    {
        // Written by the page in Unicode, so a folder with letters outside
        // the machine's codepage reaches the app as it is.
        string folder = Path.Combine(_folder, "Čarobnjak é");
        Directory.CreateDirectory(folder);
        string given = APicture(Path.Combine(folder, "okvir.png"));

        Ask(string.Empty, "asThePageAsksForAFile(" + Js(given) + ")");
        new PicturesThePageAsksFor(new WindowsImages()).Answer(_page);

        Assert.Equal(["1.png"], TheAnswers());
    }

    // ------------------------------------------------------ a part in a ZIP

    private const string AZipChosen =
        "var later = []; window.setTimeout = function (then) { later.push(then); return 1; };\n"
            + "function due() { var now = later, at; later = []; for (at = 0; at < now.length; at++) { now[at](); } }\n"
            + "var used = []; edUseThePartIn = function (file, from) { used.push(file + ' from ' + from); };\n"
            + "var files = new ActiveXObject('Scripting.FileSystemObject');\n";

    [Fact]
    public void A_zip_chosen_is_asked_about_and_the_part_the_app_took_out_of_it_is_used()
    {
        string part = Path.Combine(_folder, "Čarobnjak é", "border.json");
        string zip = Path.Combine(_folder, "discwright-border-7.ZIP");
        File.WriteAllText(zip, "a zip");

        // The page's own half and the app's, each run for real: the page
        // asks, the app answers, and the page looks again.
        string asked = Ask(
            AZipChosen + "edAskForAPartsFile = function () { return " + Js(zip) + "; };\n" + "edUseAFile(); due();\n",
            "used.length + ' | ' + told.join('/') + ' | ' + later.length");

        Assert.Equal("0 | Opening discwright-border-7.ZIP... | 1", asked);

        new PicturesThePageAsksFor(new WindowsImages(), _ => part).Answer(_page);
        Assert.Equal(["1.part"], TheAnswers());

        string said = Ask(
            AZipChosen + "edAskForAPartsFile = function () { return " + Js(zip) + "; };\n" + "edUseAFile(); due();\n",
            "used.join('/') === " + Js(part + " from discwright-border-7.ZIP") + " ? 'used, and ' + later.length + ' looks to come' : used.join('/')");

        Assert.Equal("used, and 0 looks to come", said);
    }

    [Fact]
    public void A_zip_refused_says_why_and_one_never_answered_is_given_up()
    {
        string said = Ask(
            AZipChosen
                + "edAskForAPartsFile = function () { return 'C:\\\\a.zip'; };\n"
                + "edUseAFile(); files.CreateFolder(edCheckingFolder('checked'));\n"
                + "var no = files.CreateTextFile(edCheckingFolder('checked') + '/1.no', true, false); no.Write('That ZIP would not open. It is damaged.'); no.Close();\n"
                + "due(); var first = later.length;\n"
                + "A_ZIP_WAITS = -1; edUseAFile(); due();\n",
            "told.join(' | ') + ' | ' + used.length + ' ' + first + ' ' + later.length");

        Assert.Equal(
            "Opening a.zip... | That ZIP would not open. It is damaged. | Opening a.zip... | "
                + "DiscWright did not open that ZIP. Arrange the menu from DiscWright's window, or unpack it first and choose the .json file in it. | 0 0 0",
            said);
    }

    [Theory]
    [InlineData(@"C:\parts\DiscWright border 1\border.json", @"C:\parts\DiscWright border 1\border.json from DiscWright border 1", "")]
    [InlineData(@"C:\a\Stone.dwlook", "", "That is a whole look, with its background and font. Use it from Artwork, music and extras, or drop it on DiscWright's list of games.")]
    [InlineData(@"C:\a\notes.txt", "", "That is not a part of a menu. A part's file ends in .json or .zip.")]
    [InlineData("", "", "")]
    public void Anything_else_chosen_is_used_as_it_is_or_said_to_be_what_it_is(string file, string isUsed, string says)
    {
        string said = Ask(
            AZipChosen + "edAskForAPartsFile = function () { return " + Js(file) + "; }; edUseAFile();\n",
            "used.join('/') + '|' + told.join('/')");

        Assert.Equal(isUsed + "|" + says, said);
    }

    [Fact]
    public void A_refused_picture_is_never_shown_and_the_page_says_why()
    {
        string given = APicture("border.png");

        string said = Ask(
            "asThePageAsksForAFile(" + Js(given) + ");\n"
                + "var files = new ActiveXObject(\"Scripting.FileSystemObject\");\n"
                + "files.CreateFolder(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder)) + ");\n"
                + "files.CreateTextFile(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, "1.no")) + ", true).Close();\n"
                + "edLookForTheChecks();\n",
            "\"[\" + asThePageAsksForAFile(" + Js(given) + ") + \"]\" + told.join(\"/\")");

        Assert.Equal("[]That picture would not open as a picture, so it is not shown: border.png", said);
    }

    [Fact]
    public void A_check_that_never_comes_back_is_given_up_and_the_page_says_so()
    {
        string given = APicture("border.png");

        string said = Ask(
            "asThePageAsksForAFile(" + Js(given) + ");\n"
                + "pictureChecks.pictures[" + Js(given.ToLowerInvariant()) + "].since -= PICTURE_CHECK_WAITS + 1000;\n"
                + "edLookForTheChecks();\n",
            "\"[\" + asThePageAsksForAFile(" + Js(given) + ") + \"]\" + told.join(\"/\")");

        Assert.StartsWith("[]DiscWright did not check that picture", said, StringComparison.Ordinal);
    }

    /// <summary>
    /// A very big one takes seconds to make smaller. Past the first moments
    /// the page says what it waits for, once, and stops when it has come.
    /// </summary>
    [Fact]
    public void One_that_takes_long_is_said_to_be_on_its_way_and_no_longer_once_it_is_there()
    {
        string given = APicture("border.png");
        string its = "pictureChecks.pictures[" + Js(given.ToLowerInvariant()) + "]";

        string said = Ask(
            "asThePageAsksForAFile(" + Js(given) + ");\n"
                + "edTell = function (words) { told.push(words || 'nothing'); arranging.told = words; };\n"
                + "edLookForTheChecks(); told.push('|');\n"
                + its + ".since -= PICTURE_CHECK_IS_SAID_AFTER + 100; edLookForTheChecks(); edLookForTheChecks(); told.push('|');\n"
                + "var files = new ActiveXObject(\"Scripting.FileSystemObject\");\n"
                + "files.CreateFolder(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder)) + ");\n"
                + "files.CreateTextFile(" + Js(Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder, "1.png")) + ", true).Close();\n"
                + "edLookForTheChecks();\n",
            "told.join(\"/\")");

        Assert.Equal("|/DiscWright is getting that picture ready. A very big one takes a few seconds./|/nothing", said);
    }

    [Fact]
    public void A_picture_is_asked_about_once_however_often_it_is_drawn()
    {
        string given = APicture("border.png");

        string said = Ask(
            "asThePageAsksForAFile(" + Js(given) + ");\n"
                + "asThePageAsksForAFile(" + Js(given.ToUpperInvariant()) + ");\n"
                + "asThePageAsksForAFile(" + Js(given) + ");\n",
            "pictureChecks.asked");

        Assert.Equal("1", said);
        Assert.Single(Directory.GetFiles(Path.Combine(_page, PicturesThePageAsksFor.AskedFolder)));
    }

    [Fact]
    public void A_picture_beside_the_page_is_asked_for_by_its_name_and_nothing_is_checked()
    {
        // What a disc's menu and a preview's carry: DiscWright wrote them.
        Assert.Equal("design/1.png", Ask(string.Empty, "asThePageAsksForAFile(\"design/1.png\")"));
        Assert.False(Directory.Exists(Path.Combine(_page, PicturesThePageAsksFor.AskedFolder)));
    }

    [Fact]
    public void A_disc_menu_which_has_no_editor_asks_for_a_picture_by_its_address()
    {
        string given = APicture("border.png");

        Assert.Equal(
            "file:///" + given.Replace('\\', '/'),
            Ask("showAPictureFromADrive = null;\n", "asThePageAsksForAFile(" + Js(given) + ")"));
    }

    [Fact]
    public void Nothing_the_page_that_arranges_declares_is_already_a_name_of_the_menus()
    {
        // Found on the test machine on 10 December 2026, the first time this
        // ran inside the real page: what the page asks about was kept in a
        // "checking", and the menu's own page already had one, the flag that
        // says the disc is being checked. Every test above passed, because
        // none of them loads the menu's page, and the arranging page threw.
        // In one page, two scripts declaring one name share it.
        string arranges = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        HashSet<string> declared = [.. TopLevelNames(arranges)];

        Assert.Contains("startArranging", declared);

        foreach (string other in new[] { "menu.js", "design.js", "menu.hta.template" })
        {
            string[] both = [.. TopLevelNames(File.ReadAllText(TheMenusFiles.AsBuilt(other))).Where(declared.Contains)];

            Assert.True(both.Length == 0, other + " already declares " + string.Join(", ", both));
        }
    }

    // ---------------------------------------------------------- helpers

    /// <summary>What a script declares for the whole page: each var and function at the start of a line.</summary>
    private static IEnumerable<string> TopLevelNames(string script) =>
        System.Text.RegularExpressions.Regex.Matches(script, @"(?m)^(?:var|function)\s+(\w+)").Select(found => found.Groups[1].Value);

    /// <summary>A real four by three picture, at a path of the test's or a name in its folder.</summary>
    private string APicture(string where)
    {
        string path = Path.IsPathFullyQualified(where) ? where : Path.Combine(_folder, where);

        using Bitmap picture = new(4, 3, PixelFormat.Format32bppArgb);

        for (int x = 0; x < 4; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                picture.SetPixel(x, y, Color.FromArgb(255, 200, 30, 60));
            }
        }

        picture.Save(path, ImageFormat.Png);

        return path;
    }

    /// <summary>What the page writes when it asks: the path, in Unicode, in a numbered file.</summary>
    private void PageAsks(string number, string path)
    {
        string asked = Path.Combine(_page, PicturesThePageAsksFor.AskedFolder);
        Directory.CreateDirectory(asked);
        File.WriteAllText(Path.Combine(asked, number + ".txt"), path, Encoding.Unicode);
    }

    /// <summary>The names of what the app has answered, in order.</summary>
    private string[] TheAnswers()
    {
        string answers = Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder);

        return Directory.Exists(answers)
            ? [.. Directory.GetFiles(answers).Select(Path.GetFileName).Order(StringComparer.Ordinal)!]
            : [];
    }

    /// <summary>
    /// A string as JScript writes it, every letter outside plain ASCII as its
    /// code, because cscript reads a script in the machine's codepage.
    /// </summary>
    private static string Js(string text)
    {
        StringBuilder written = new("\"");
        char slash = (char)92;

        foreach (char each in text)
        {
            if (each == slash || each == '"')
            {
                written.Append(slash).Append(each);
            }
            else if (each < 32 || each > 126)
            {
                written.Append(slash).Append('u').Append(((int)each).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                written.Append(each);
            }
        }

        return written.Append('"').ToString();
    }

    /// <summary>What an expression comes to under cscript, the page's scripts loaded and the window stood in for.</summary>
    private string Ask(string before, string expression, string? standIn = null)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + (standIn is null ? string.Empty : "  <script language=\"JScript\" src=\"" + standIn + "\" />\n")
                + "  <script language=\"JScript\" src=\"asked.js\" />\n</job>\n",
            new UTF8Encoding(false));

        // The page's own folder is the disc's AUTORUN; what it tells and draws
        // is counted rather than drawn; and its timers never fire, so each
        // look is the test's to make.
        File.WriteAllText(
            Path.Combine(_folder, "asked.js"),
            "function theDisc() { return " + Js(_folder) + "; }\n"
                + "var told = [];\nfunction edTell(words, bad) { told.push(words); }\n"
                + "function codes(t) { var o = [], i; for (i = 0; i < t.length; i++) { o.push(t.charCodeAt(i)); } return o.join(','); }\n"
                + "var redrawn = 0;\nfunction edChanged() { redrawn++; }\n"
                + "var window = { setTimeout: function () { return 1; } };\n"
                + before
                + "WScript.Echo(" + expression + ");\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
