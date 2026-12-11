using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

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
            File.Copy(Repository.File("src", "DiscWright.Menu", script), Path.Combine(_folder, script));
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
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml.cs"));

        Assert.Contains(
            "new WhatIsBeingArranged(ALookOnTheScreen.WhatTheArrangingPageSaves(_screen), new PicturesThePageAsksFor(new WindowsImages()))",
            window,
            StringComparison.Ordinal);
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
            getElementById: function (id) { made[id] = made[id] || thing(id); return made[id]; },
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
                + "var first = images.length + ' [' + images[0].src + ']';\n"
                + "copyReady(" + Js(logo) + ", 1);\n"
                + "var due = later; later = []; for (var at = 0; at < due.length; at++) { due[at](); }\n",
            "first + ' | ' + images[0].src",
            "standin.js");

        Assert.Equal("1 [] | " + Copy(1), said);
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
        string arranges = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));
        HashSet<string> declared = [.. TopLevelNames(arranges)];

        Assert.Contains("startArranging", declared);

        foreach (string other in new[] { "menu.js", "design.js", "menu.hta.template" })
        {
            string[] both = [.. TopLevelNames(File.ReadAllText(Repository.File("src", "DiscWright.Menu", other))).Where(declared.Contains)];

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
