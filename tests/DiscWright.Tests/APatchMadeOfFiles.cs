using System.Globalization;
using System.Text;

using DiscWright.Burning;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Imaging;
using DiscWright.Machine;
using DiscWright.Menu;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A patch with no installer: files copied over a game that is a folder of
/// files, several in a row, from the folder on this machine to the game on
/// somebody's own.
/// </summary>
/// <remarks>
/// The page's tests run the menu a real build wrote, on the disc it wrote,
/// with every file read-only as a disc has them. What the menu copies is
/// copied for real, into a folder of this test's own.
/// </remarks>
public sealed class APatchMadeOfFiles : IDisposable
{
    private const string Loose = "Loose Of This Test";

    private const long MB = 1024 * 1024;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "dwpatchfiles_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _key = "DiscWright-Test-" + Guid.NewGuid().ToString("N")[..8];

    private readonly string _game;

    private readonly string _hdd;

    public APatchMadeOfFiles()
    {
        _game = Path.Combine(_root, "games", Loose);
        _hdd = Path.Combine(_root, "hdd");
        Directory.CreateDirectory(_hdd);

        Put(_game, "game.exe", "the game 1.0");
        Put(_game, @"data\level.pak", "level 1.0");
        Put(_game, @"data\sound.pak", "sound 1.0");
    }

    public void Dispose()
    {
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + _key, throwOnMissingSubKey: false);

        try
        {
            foreach (string file in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_root, recursive: true);
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
        }
    }

    // ------------------------------------------------ which folder is the patch

    [Fact]
    public void Its_files_go_where_they_are_in_its_folder()
    {
        AddOn patch = Read(APatch("Patch 1.1", (@"data\level.pak", "x"), ("new.txt", "y")));

        Assert.True(patch.IsFiles);
        Assert.Equal("Patch 1.1", patch.Name);
        Assert.Equal([@"data\level.pak", "new.txt"], patch.PartsOrNone.Select(part => part.GoesTo).Order(StringComparer.Ordinal));
        Assert.Equal(2, patch.BytesWithItsParts);
    }

    [Fact]
    public void One_packed_inside_a_folder_named_after_the_game_is_taken_from_inside_it()
    {
        // Copied as it stands it made a second game inside the first.
        AddOn patch = Read(APatch(
            "Patch 1.1",
            (Loose + @"\game.exe", "x"),
            (Loose + @"\data\level.pak", "y"),
            (Loose + @"\data\extra\new.pak", "z"),
            ("READ ME.txt", "copy these over the game")));

        // And what is beside that folder is about the patch, not of the game.
        Assert.Equal(
            [@"data\extra\new.pak", @"data\level.pak", "game.exe"],
            patch.PartsOrNone.Select(part => part.GoesTo).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_outermost_folder_is_taken_when_the_game_repeats_itself()
    {
        Put(_game, "level.pak", "the same name at the top");

        AddOn patch = Read(APatch("Patch", (@"data\level.pak", "x")));

        // data\level.pak is the game's both as it stands and from inside data.
        Assert.Equal(@"data\level.pak", Assert.Single(patch.PartsOrNone).GoesTo);
    }

    [Theory]
    [InlineData(@"DATA\Level.PAK")]
    [InlineData("data/level.pak")]
    public void Case_and_slashes_make_no_difference(string file)
    {
        GameFolder game = AGame();

        Assert.Equal(string.Empty, APatchOfFiles.WhereItsFilesBegin([new ListedFile(file, 1), new ListedFile("other/x", 1)], game));
    }

    [Fact]
    public void What_Windows_leaves_in_a_folder_is_not_of_the_patch()
    {
        AddOn patch = Read(APatch("Patch", ("game.exe", "x"), ("Thumbs.db", "t"), (@"data\desktop.ini", "d"), (".DS_Store", "m")));

        Assert.Equal("game.exe", Assert.Single(patch.PartsOrNone).GoesTo);
    }

    [Theory]
    [InlineData("Patch 1.2", "Patch 1.2")]
    [InlineData("loose_update_v1.2_", "loose update v1.2")]
    [InlineData("___", "Patch")]
    public void It_is_called_what_its_folder_is_and_keeps_its_version(string folder, string name)
    {
        Assert.Equal(name, APatchOfFiles.NameFor(@"D:\patches\" + folder));
        Assert.Equal(name, APatchOfFiles.NameFor(@"D:\patches\" + folder + "\\"));
    }

    [Theory]
    [InlineData(1, 0, "Replaces 1 file of the game.")]
    [InlineData(2, 1, "Replaces 2 files of the game and adds 1.")]
    [InlineData(0, 2, "Adds 2 files to the game and replaces none. Is this the folder with the patch's files?")]
    public void Its_row_says_what_it_does_to_the_game(int replaces, int adds, string says)
    {
        string[] its = ["game.exe", @"data\level.pak"];
        string folder = APatch(
            "Patch",
            [.. its.Take(replaces).Select(file => (file, "x")), .. Enumerable.Range(0, adds).Select(at => ("new" + at, "y"))]);

        MakeADisc window = TheWindow();
        Assert.Null(window.Attaching.AddAPatchOfFiles(folder));

        AThingOnTheDisc row = Assert.Single(Rows(window), each => each.What == TheTreeOfWhatGoesOn.AnAddOn);
        Assert.Contains(says, row.OnHover, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------ in the window

    [Fact]
    public void The_link_is_there_only_for_a_game_that_is_a_folder_of_files()
    {
        MakeADisc window = TheWindow();
        window.Adding.Add(TheMainWindowWithoutAWindow.AGame("gogs", 1000, parts: 1));

        int told = 0;
        window.Attaching.PropertyChanged += (_, e) => told += e.PropertyName == "CanTakeAPatchOfFiles" ? 1 : 0;

        window.WhatIsSelected = window.WhatGoesOnIt[0];
        Assert.True(window.Attaching.CanTakeAPatchOfFiles);

        window.WhatIsSelected = window.WhatGoesOnIt[1];
        Assert.False(window.Attaching.CanTakeAPatchOfFiles);

        // Said each time, or the link would stay as it was first drawn.
        Assert.Equal(2, told);

        // Asked all the same, it says what to do instead and adds nothing.
        Refusal no = Assert.IsType<Refusal>(window.Attaching.AddAPatchOfFiles(APatch("Patch", ("x", "y"))));
        Assert.Contains("add-on", no.Because, StringComparison.Ordinal);
        Assert.Empty(window.AsAProject().AddOnsOrNone);

        window.WhatIsSelected = null;
        Assert.False(window.Attaching.CanTakeAPatchOfFiles);
        Assert.Null(window.Attaching.AddAPatchOfFiles(APatch("Patch 2", ("x", "y"))));
        Assert.Empty(window.AsAProject().AddOnsOrNone);
    }

    [Theory]
    [InlineData(new[] { "Patch 1.3", "Patch 1.1", "Patch 1.2" }, new[] { "Patch 1.1", "Patch 1.2", "Patch 1.3" })]
    [InlineData(new[] { "Patch 1.10", "Patch 1.9" }, new[] { "Patch 1.9", "Patch 1.10" })]
    [InlineData(new[] { "Patch 1.0 to 1.2", "Patch 1.0 to 1.1" }, new[] { "Patch 1.0 to 1.1", "Patch 1.0 to 1.2" })]
    // 1.1 and 1.1.0 are the same version, and the same version stays as added.
    [InlineData(new[] { "Patch 1.1.0", "Fix 1.1" }, new[] { "Patch 1.1.0", "Fix 1.1" })]
    [InlineData(new[] { "Patch 1.1.1", "Fix 1.1" }, new[] { "Fix 1.1", "Patch 1.1.1" })]
    // A name that says no version moves nothing and goes last.
    [InlineData(new[] { "Patch 1.2", "translation", "Patch 1.1" }, new[] { "Patch 1.1", "Patch 1.2", "translation" })]
    [InlineData(new[] { "second", "first" }, new[] { "second", "first" })]
    public void They_stand_in_the_order_of_their_versions_however_they_are_added(string[] added, string[] stand)
    {
        MakeADisc window = TheWindow();

        foreach (string name in added)
        {
            Assert.Null(window.Attaching.AddAPatchOfFiles(APatch(name, ("game.exe", name))));
        }

        Assert.Equal(stand, window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Name));
        Assert.Equal(stand, Rows(window).Where(row => row.What == TheTreeOfWhatGoesOn.AnAddOn).Select(row => row.Name));
    }

    [Fact]
    public void A_patch_of_another_game_is_not_stood_among_this_ones()
    {
        AddOn others = new(1, @"D:\p\Patch 9.0", "Patch 9.0", 0) { IsFiles = true };
        AddOn installer = new(0, @"D:\p\patch_9.0.exe", "Update 9.0", 5);
        AddOn mine = new(0, @"D:\p\Patch 1.0", "Patch 1.0", 0) { IsFiles = true };

        Assert.Equal([others, installer, mine], APatchOfFiles.WithOneMore([others, installer], mine));
    }

    [Fact]
    public void The_same_folder_twice_is_one_patch()
    {
        MakeADisc window = TheWindow();
        string folder = APatch("Patch 1.1", ("game.exe", "x"));

        Assert.Null(window.Attaching.AddAPatchOfFiles(folder));
        Assert.Null(window.Attaching.AddAPatchOfFiles(folder.ToUpperInvariant() + "\\"));

        Assert.Single(window.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void An_empty_folder_and_the_games_own_are_refused_in_words()
    {
        MakeADisc window = TheWindow();
        string empty = Path.Combine(_root, "patches", "empty");
        Directory.CreateDirectory(empty);

        Assert.Equal("There are no files in that folder", window.Attaching.AddAPatchOfFiles(empty)?.Headline);
        Assert.Contains(".zip", window.Attaching.AddAPatchOfFiles(empty)!.Because, StringComparison.Ordinal);

        // The game's folder, and the one the game is in.
        Assert.Equal("That is the game and not a patch for it", window.Attaching.AddAPatchOfFiles(_game)?.Headline);
        Assert.Equal("That is the game and not a patch for it", window.Attaching.AddAPatchOfFiles(Path.GetDirectoryName(_game)!)?.Headline);
        Assert.Empty(window.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void A_folder_beside_the_game_whose_name_begins_the_same_is_not_the_game()
    {
        MakeADisc window = TheWindow();
        string beside = Path.Combine(_root, "games", Loose[..5]);
        Put(beside, "game.exe", "x");

        Assert.Null(window.Attaching.AddAPatchOfFiles(beside));
        Assert.Single(window.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void One_unticked_does_not_go_on_and_one_taken_off_is_gone()
    {
        MakeADisc window = TheWindow();
        window.Attaching.AddAPatchOfFiles(APatch("Patch 1.1", ("game.exe", "x")));
        window.Attaching.AddAPatchOfFiles(APatch("Patch 1.2", ("game.exe", "y")));

        Rows(window).Single(row => row.Name == "Patch 1.1").IsOn = false;

        Assert.Equal(["Patch 1.2"], window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Name));

        // And no patch of files comes back with its files gone from it.
        Assert.True(window.AsAProject().AddOnsOrNone[0].IsFiles);
        Assert.Single(window.AsAProject().AddOnsOrNone[0].PartsOrNone);
    }

    // -------------------------------------------------------- saved and opened

    [Fact]
    public void A_project_saved_and_opened_has_them_again_in_their_order_under_their_names()
    {
        MakeADisc window = TheWindow();
        window.Attaching.AddAPatchOfFiles(APatch("Patch 1.2", (Loose + @"\game.exe", "y")));
        window.Attaching.AddAPatchOfFiles(APatch("Patch 1.1", ("game.exe", "x")));

        DiscProject was = window.AsAProject();
        was = was with { AddOns = [was.AddOnsOrNone[0] with { Name = "The first fix" }, was.AddOnsOrNone[1]] };

        DiscProject back = Opened(was).Project;

        Assert.Equal(["The first fix", "Patch 1.2"], back.AddOnsOrNone.Select(addOn => addOn.Name));
        Assert.All(back.AddOnsOrNone, addOn => Assert.True(addOn.IsFiles));
        Assert.Equal(["game.exe", "game.exe"], back.AddOnsOrNone.Select(addOn => Assert.Single(addOn.PartsOrNone).GoesTo));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void One_whose_folder_or_files_have_gone_is_named_as_gone(bool theFolderToo)
    {
        MakeADisc window = TheWindow();
        string folder = APatch("Patch 1.1", ("game.exe", "x"));
        window.Attaching.AddAPatchOfFiles(folder);
        DiscProject was = window.AsAProject();

        File.Delete(Path.Combine(folder, "game.exe"));

        if (theFolderToo)
        {
            Directory.Delete(folder);
        }

        Reopened back = Opened(was);

        Assert.Empty(back.Project.AddOnsOrNone);
        Assert.Contains(folder, back.Gone);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nothing_is_built_without_a_file_it_had(bool theFolderToo)
    {
        MakeADisc window = TheWindow();
        string folder = APatch("Patch 1.1", ("game.exe", "x"));
        window.Attaching.AddAPatchOfFiles(folder);

        Assert.Null(WhatHasGoneSinceItWasAdded.From(window.AsAProject(), new WindowsFileSystem()));

        File.Delete(Path.Combine(folder, "game.exe"));

        if (theFolderToo)
        {
            Directory.Delete(folder);
        }

        string because = WhatHasGoneSinceItWasAdded.From(window.AsAProject(), new WindowsFileSystem())!.Because;

        // The folder when it is the folder that went, and not a file of it.
        Assert.Contains(folder, because, StringComparison.Ordinal);
        Assert.Equal(!theFolderToo, because.Contains("game.exe", StringComparison.Ordinal));
    }

    // ------------------------------------------------------------- on the disc

    [Fact]
    public async Task Each_goes_in_a_numbered_folder_of_its_own_and_two_of_one_name_stay_apart()
    {
        string one = Path.Combine(_root, "patches", "a", "patch");
        string two = Path.Combine(_root, "patches", "b", "patch");
        Put(one, "game.exe", "first");
        Put(two, Loose + @"\data\level.pak", "second");

        MakeADisc window = TheWindow();
        window.Attaching.AddAPatchOfFiles(one);
        window.Attaching.AddAPatchOfFiles(two);

        BuiltDisc disc = Assert.Single(await Built(window.AsAProject(), 200 * MB));

        Assert.Equal("first", File.ReadAllText(Path.Combine(disc.Folder, "Add-ons", "1 - patch", "game.exe")));
        Assert.Equal("second", File.ReadAllText(Path.Combine(disc.Folder, "Add-ons", "2 - patch", "data", "level.pak")));

        // The game itself is as it was, and the menu is told of the folders.
        Assert.Equal("the game 1.0", File.ReadAllText(Path.Combine(disc.Folder, "game.exe")));

        string page = File.ReadAllText(Path.Combine(disc.Folder, "AUTORUN", "menu.hta"));
        Assert.Contains("addOns: [{name: \"patch\", runs: \"Add-ons/1 - patch\", files: 1}, {name: \"patch\", runs: \"Add-ons/2 - patch\", files: 1}]", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_name_Windows_cannot_keep_makes_a_folder_it_can()
    {
        MakeADisc window = TheWindow();
        window.Attaching.AddAPatchOfFiles(APatch("Patch", ("game.exe", "x")));
        DiscProject project = window.AsAProject();
        project = project with { AddOns = [project.AddOnsOrNone[0] with { Name = "What: a \"fix\"? " + new string('x', 90) + "..." }] };

        BuiltDisc disc = Assert.Single(await Built(project, 200 * MB));
        string folder = Assert.Single(Directory.GetDirectories(Path.Combine(disc.Folder, "Add-ons")));

        Assert.True(Path.GetFileName(folder).Length <= 4 + OnTheDisc.MostOfANameInAFolder);
        Assert.StartsWith("1 - What", Path.GetFileName(folder), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(folder, "game.exe")));
    }

    // ------------------------------------------------- what the button says

    [Theory]
    [InlineData("['Patch 1.1', 'Patch 1.2']", "Update to 1.2")]
    [InlineData("['loose update v1.2b']", "Update to 1.2b")]
    [InlineData("['Hotfix 1.0 to 1.0.3']", "Update to 1.0.3")]
    // Only what calls itself a patch goes to a version.
    [InlineData("['French translation 1.0']", "French translation 1.0")]
    [InlineData("['Dispatch 1.0']", "Dispatch 1.0")]
    [InlineData("['Patch 1.1', 'French translation']", "Install 2 patches")]
    [InlineData("['Patch 2']", "Patch 2")]
    public void The_one_button_says_where_the_last_of_them_goes(string names, string says)
    {
        string[] went = OnlyTheRules(
            "var names = " + names + ", all = []; for (var i = 0; i < names.length; i++) { all.push({ name: names[i], runs: 'p/' + i, files: 1 }); }\n"
            + "out.push(whatThePatchesButtonSays(all));\n"

            // Through the shortening every add-on's button goes through, whole.
            + "out.push(whatTheAddOnButtonsSay([whatThePatchesButtonSays(all)], 'Some Game')[0].indexOf('Update to') === 0 ? whatTheAddOnButtonsSay([whatThePatchesButtonSays(all)], 'Some Game')[0] : 'not an update');\n");

        Assert.Equal(says, went[0]);
        Assert.Equal(says.StartsWith("Update to", StringComparison.Ordinal) ? says : "not an update", went[1]);
    }

    [Fact]
    public void They_are_one_button_where_the_first_was_beside_GOGs_own_updates_and_the_others()
    {
        string[] went = OnlyTheRules(
            "var all = [{ name: 'DLC', runs: 'a.exe' }, { name: 'Update 1.9', runs: 'p1', files: 1 }, { name: 'Update 1.5 (7)', runs: 'g.exe' }, { name: 'Update 1.2', runs: 'p2', files: 1 }, { name: 'Map', runs: 'm.exe' }];\n"
            + "var others = theOtherAddOns(all), i, said = [];\n"
            + "for (i = 0; i < others.length; i++) { said.push(others[i].name); }\n"
            + "out.push(said.join(' + '));\n"

            // In the order the disc has them, whatever the names say: the window put them in it.
            + "out.push(whatThePatchesAre(others[1].patches));\n"
            + "out.push(theUpdateChain(all).length + ' ' + theUpdateChain(all)[0].name);\n"
            + "out.push(whatTheUpdateButtonSays(all));\n");

        Assert.Equal(["DLC + Update to 1.2 + Map", "Update 1.9, then Update 1.2", "1 Update 1.5 (7)", "Update to 1.5"], went);
    }

    [Theory]
    [InlineData("'Big Game', true, 5, 100, 1000", "")]
    [InlineData("'Big Game', true, 5, 100, -1", "")]
    [InlineData("'Big Game', true, 5, 100, 100", "")]
    [InlineData("'Big Game', true, 5, 2097152, 1048576", "The drive Big Game is on has 1 MB free, and this needs 2 MB.")]
    [InlineData("'Big Game', true, 0, 0, 1000", "None of the files of this patch are on the disc.")]
    [InlineData("'Big Game', false, 5, 100, 1000",
        "The Big Game on this PC was not installed from a disc like this one, so these files are not copied over it. Uninstall it and install it from this disc first.")]
    public void It_says_why_they_cannot_go_on(string asked, string says)
    {
        Assert.Equal("[" + says + "]", Assert.Single(OnlyTheRules("out.push('[' + whyThePatchesCannotGo(" + asked + ") + ']');\n")));
    }

    [Theory]
    [InlineData("1, 0, null, false, 0", "Big Game is not updated all the way, so it may not start. data/x of Patch 1.2 did not arrive. Press Update to 1.2 again.")]
    [InlineData("1, 1, 'x', false, 0", "Big Game is not updated all the way, so it may not start. 1 file of Patch 1.2 would not copy. Press Update to 1.2 again.")]
    [InlineData("0, 4, 'x', false, 0", "Big Game is not updated all the way, so it may not start. 4 files of Patch 1.1 would not copy. Press Update to 1.2 again.")]
    [InlineData("0, 4, 'x', true, 0", "Big Game is not updated all the way, so it may not start. The disc was taken out. Put it back in and press Update to 1.2 again.")]
    [InlineData("2, 0, null, false, 0", "Big Game is updated to 1.2.")]
    [InlineData("2, 0, null, false, 1", "Big Game is updated to 1.2. 1 of its files is still read-only, so it may not be able to save.")]
    [InlineData("2, 0, null, false, 3", "Big Game is updated to 1.2. 3 of its files are still read-only, so it may not be able to save.")]
    public void It_says_what_they_left(string left, string says)
    {
        Assert.Equal(says, Assert.Single(OnlyTheRules(
            "out.push(whatCopyingPatchesLeft('Big Game', [{ name: 'Patch 1.1' }, { name: 'Patch 1.2' }], " + left.Replace("1, 0, null", "1, 0, 'data/x'", StringComparison.Ordinal) + "));\n")));
    }

    // -------------------------------------------- the menu of a disc really made

    [Fact]
    public async Task Pressed_after_the_game_is_installed_they_are_copied_over_it_in_their_order()
    {
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            "showGame(0); out.push(addOnButtonsAre() + ' | ' + el('addOnNote').innerText);\n"

            // Pressed before the game is there, nothing comes of it.
            + "runTheAddOn(0); out.push('before: ' + patching.running + ' alerts=' + alerts.length);\n"
            + "install(); out.push(addOnButtonsAre() + ' | ' + el('addOnNote').innerText + ' | ' + el('addOn0').parentNode.title);\n"
            + "runTheAddOn(0);\n"
            + "out.push(addOnButtonsAre() + ' | ' + now() + ' | exit: ' + whyTheMenuStaysNow());\n"
            + "patched(); out.push(addOnButtonsAre() + ' | ' + now() + ' | exit: ' + whyTheMenuStaysNow() + ' | alerts=' + alerts.length + ' started=' + started.length);\n"

            // And over again they change nothing and are not refused.
            + "runTheAddOn(0); patched(); out.push(now());\n");

        Assert.Equal(
            [
                "Update to 1.2 (dead) | This adds to the game, so install the game\u00a0first.",
                "before: false alerts=0",
                "Update to 1.2 |  | Patch 1.1, then Patch 1.2",
                "Installing... (dead) | Play (dead) | 0% | Updating " + Loose + ". Patch 1 of 2. 0%. | exit: " + Loose + " is still being updated. The menu stays until it is done.",
                "Update to 1.2 | Play | no bar | " + Loose + " is updated to 1.2. | exit:  | alerts=0 started=0",
                "Play | no bar | " + Loose + " is updated to 1.2.",
            ],
            went);

        Assert.Equal("the game 1.2", TheInstalled("game.exe"));
        Assert.Equal("level 1.1", TheInstalled(@"data\level.pak"));
        Assert.Equal("sound 1.0", TheInstalled(@"data\sound.pak"));
        Assert.Equal("new in 1.2", TheInstalled(@"data\extra\new.pak"));

        // No game inside the game, no Add-ons beside it, and all of it can be written to.
        Assert.Equal(4, Directory.GetFiles(WhereItWent, "*", SearchOption.AllDirectories).Length);
        Assert.All(Directory.GetFiles(WhereItWent, "*", SearchOption.AllDirectories), file => Assert.False(File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly), file));
    }

    [Fact]
    public async Task A_file_of_the_same_size_and_date_is_replaced_all_the_same()
    {
        // Windows' own copying takes a file of the same size and date for the
        // same file and leaves it. A patch is often a byte changed, out of an
        // archive that dates everything alike, and the menu would have said
        // the game was updated.
        string folder = APatch("Patch 1.1", ("game.exe", "the game 1.1"));
        DateTime alike = new(2001, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(Path.Combine(folder, "game.exe"), alike);
        File.SetLastWriteTimeUtc(Path.Combine(_game, "game.exe"), alike);

        string disc = await ADiscWith(folder);
        File.SetLastWriteTimeUtc(Writable(Path.Combine(disc, "game.exe")), alike);
        File.SetLastWriteTimeUtc(Writable(Path.Combine(disc, "Add-ons", "1 - Patch 1.1", "game.exe")), alike);

        string[] went = OnThePage(disc, "showGame(0); install(); runTheAddOn(0); patched(); out.push(now());\n");

        Assert.Equal(["Play | no bar | " + Loose + " is updated to 1.1."], went);
        Assert.Equal("the game 1.1", TheInstalled("game.exe"));
    }

    [Fact]
    public async Task One_that_would_not_copy_stops_the_rest_and_says_so_and_pressing_again_finishes_it()
    {
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            "showGame(0); install();\n"
            + "var forReal = copyAGameOff, went = 0;\n"
            + "copyAGameOff = function (work) { went++; work.after(1, 0); };\n"
            + "runTheAddOn(0); patched(); out.push(now() + ' | patches begun ' + went);\n"
            + "copyAGameOff = forReal; runTheAddOn(0); patched(); out.push(now());\n");

        Assert.Equal(
            [
                "Play | no bar | " + Loose + " is not updated all the way, so it may not start. 1 file of Patch 1.1 would not copy. Press Update to 1.2 again. | patches begun 1",
                "Play | no bar | " + Loose + " is updated to 1.2.",
            ],
            went);
        Assert.Equal("the game 1.2", TheInstalled("game.exe"));
    }

    [Fact]
    public async Task A_file_something_else_holds_open_is_said_not_to_have_copied()
    {
        // The same size and date again, so that what is left there would
        // have passed for what was copied.
        string disc = await ADiscWith(APatch("Patch 1.1", ("game.exe", "the game 1.1"), (@"data\level.pak", "level 1.1")));

        OnThePage(disc, "showGame(0); install(); out.push('in');\n");

        string[] went;

        using (File.Open(Path.Combine(WhereItWent, "game.exe"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            went = OnThePage(disc, "showGame(0); runTheAddOn(0); patched(); out.push(now());\n");
        }

        Assert.Equal(["Play | no bar | " + Loose + " is not updated all the way, so it may not start. 1 file of Patch 1.1 would not copy. Press Update to 1.1 again."], went);
        Assert.Equal("the game 1.0", TheInstalled("game.exe"));
        Assert.Equal("level 1.1", TheInstalled(@"data\level.pak"));

        // Let go of, the next press finishes it.
        Assert.Equal(["Play | no bar | " + Loose + " is updated to 1.1."], OnThePage(disc, "showGame(0); runTheAddOn(0); patched(); out.push(now());\n"));
        Assert.Equal("the game 1.1", TheInstalled("game.exe"));
    }

    // Reading a file keeps it from being moved, as whatever is looking at one
    // does. tries counts how often each was asked to make way.
    private const string AHeldFile =
        "var files = new ActiveXObject('Scripting.FileSystemObject'), tries = {}, held = {}, aside = setTheOldOneAside;\n"
        + "function hold(path) { held[path] = files.OpenTextFile(path, 1); }\n"
        + "function letGo(path) { held[path].Close(); held[path] = null; }\n"
        + "function named(path) { return path.substring(path.lastIndexOf(BACKSLASH) + 1); }\n"
        + "setTheOldOneAside = function (f, path) { tries[named(path)] = (tries[named(path)] || 0) + 1; asked(path); return aside(f, path); };\n"
        + "function asked(path) { }\n";

    [Fact]
    public async Task A_file_held_for_a_moment_is_waited_for()
    {
        // The second patch moves a file the first wrote a moment ago, and
        // something may still be looking at it.
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            AHeldFile + "showGame(0); install();\n"
            + "asked = function (path) { if (named(path) !== 'game.exe') { return; } if (tries['game.exe'] === 2) { hold(path); } if (tries['game.exe'] === 6) { letGo(path); } };\n"
            + "var settle = settleTheOldOne, settled = 0; settleTheOldOne = function (f, path, arrived) { settled++; return settle(f, path, arrived); };\n"
            + "runTheAddOn(0); patched(); out.push(now() + ' | asked ' + tries['game.exe'] + ' times, settled ' + settled);\n");

        // And each of the four files is seen to once and not waited for again.
        Assert.Equal(["Play | no bar | " + Loose + " is updated to 1.2. | asked 6 times, settled 4"], went);
        Assert.Equal("the game 1.2", TheInstalled("game.exe"));
    }

    [Fact]
    public async Task However_many_are_held_the_waiting_is_over_after_a_while()
    {
        string disc = await ADiscWith(APatch("Patch 1.1", ("game.exe", "the game 1.1"), (@"data\level.pak", "level 1.1"), (@"data\new.pak", "new in 1.1")));

        string[] went = OnThePage(
            disc,
            AHeldFile + "showGame(0); install();\n"
            + "hold(whereTheGameIs('" + Loose + "').dir + BACKSLASH + 'game.exe'); hold(whereTheGameIs('" + Loose + "').dir + BACKSLASH + 'data' + BACKSLASH + 'level.pak');\n"
            + "runTheAddOn(0); patched(); out.push(now()); out.push((tries['game.exe'] + tries['level.pak']) + ' and ' + tries['new.pak'] + ', one of them ' + Math.min(tries['game.exe'], tries['level.pak']));\n");

        // Twenty times more than it takes, over the whole patch and not for
        // each, or a game with a hundred files held would take minutes to
        // say so. What is not held goes on all the same.
        Assert.Equal(
            [
                "Play | no bar | " + Loose + " is not updated all the way, so it may not start. 2 files of Patch 1.1 would not copy. Press Update to 1.1 again.",
                "22 and 1, one of them 1",
            ],
            went);
        Assert.Equal("the game 1.0", TheInstalled("game.exe"));
        Assert.Equal("new in 1.1", TheInstalled(@"data\new.pak"));
    }

    [Theory]
    [InlineData(false, " is updated to 1.1.", "the game 1.1")]
    [InlineData(true, " is not updated all the way, so it may not start. 1 file of Patch 1.1 would not copy. Press Update to 1.1 again.", "the game 1.0")]
    public async Task An_old_one_held_when_it_should_go_or_come_back_does_so_at_the_end(bool theNewOneFails, string says, string holds)
    {
        // Left as it was, one that would not go is a file too many in the
        // game's folder, and one that would not come back is a game with
        // nothing to start it.
        string disc = await ADiscWith(APatch("Patch 1.1", ("game.exe", "the game 1.1"), (@"data\level.pak", "level 1.1")));

        string[] went = OnThePage(
            disc,
            AHeldFile + "showGame(0); install();\n"
            + "var settle = settleTheOldOne, command = setCopyCommand, settled = [];\n"
            + (theNewOneFails ? "setCopyCommand = function (from, to, what) { return what === 'game.exe' ? 'cmd /c exit 8' : command(from, to, what); };\n" : string.Empty)
            + "settleTheOldOne = function (f, path, arrived) { var old = theOldOneOf(path), first = named(path) === 'game.exe' && settled.length === 0; settled.push(named(path)); if (first) { hold(old); } else if (held[old]) { if (settled.length > 4) { letGo(old); } } return settle(f, path, arrived); };\n"
            + "runTheAddOn(0); patched(); out.push(now()); out.push(settled.slice(0, 3).join(' '));\n");

        Assert.Equal(["Play | no bar | " + Loose + says, "game.exe level.pak game.exe"], went);
        Assert.Equal(holds, TheInstalled("game.exe"));
        Assert.Equal("level 1.1", TheInstalled(@"data\level.pak"));
    }

    [Fact]
    public async Task The_disc_taken_out_part_way_is_said_to_be_out()
    {
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            "showGame(0); install();\n"
            + "var forReal = copyAGameOff, went = 0, files = new ActiveXObject('Scripting.FileSystemObject');\n"
            + "copyAGameOff = function (work) { went++; if (went === 2) { files.MoveFolder(DISCROOT + BACKSLASH + 'Add-ons', DISCROOT + BACKSLASH + 'out'); } forReal(work); };\n"
            + "runTheAddOn(0); patched(); out.push(now() + ' | patches begun ' + went);\n");

        Assert.Equal(
            ["Play | no bar | " + Loose + " is not updated all the way, so it may not start. The disc was taken out. Put it back in and press Update to 1.2 again. | patches begun 2"],
            went);
        Assert.Equal("the game 1.1", TheInstalled("game.exe"));
    }

    [Fact]
    public async Task A_copy_of_the_game_the_menu_did_not_put_there_and_one_that_is_running_are_left_alone()
    {
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            "showGame(0);\n"
            + "var forReal = whereTheGameIs;\n"
            + "whereTheGameIs = function () { return { exe: 'x', dir: HDD, from: HDD, args: '' }; };\n"
            + "runTheAddOn(0); out.push(alerts.pop() + ' | ' + patching.running);\n"
            + "whereTheGameIs = forReal; install();\n"
            + "aGameIsRunningFrom = function () { return true; };\n"
            + "runTheAddOn(0); out.push(alerts.pop() + ' | ' + patching.running);\n"

            // Nor in a preview, where nothing may happen to this machine.
            + "aGameIsRunningFrom = function () { return false; };\n"
            + "whyNothingRuns = function () { return 'This is a preview.'; };\n"
            + "runTheAddOn(0); out.push(alerts.pop() + ' | ' + patching.running);\n");

        Assert.Equal(
            [
                "The " + Loose + " on this PC was not installed from a disc like this one, so these files are not copied over it. Uninstall it and install it from this disc first. | false",
                Loose + " is running. Close it, then press Update to 1.2 again. | false",
                "This is a preview. | false",
            ],
            went);
        Assert.Equal("the game 1.0", TheInstalled("game.exe"));
    }

    [Fact]
    public async Task A_game_with_nothing_picked_to_start_it_is_patched_as_well()
    {
        string disc = await ADiscWith(false, APatch("Patch 1.1", ("game.exe", "the game 1.1")));

        string[] went = OnThePage(disc, "showGame(0); install(); runTheAddOn(0); patched(); out.push(now());\n");

        Assert.Equal(["Open | no bar | " + Loose + " is updated to 1.1."], went);
        Assert.Equal("the game 1.1", TheInstalled("game.exe"));
    }

    [Fact]
    public async Task While_they_are_copied_the_bar_is_one_for_all_of_them_and_nothing_else_is_begun()
    {
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            "showGame(0); install();\n"
            + "var theWork = null; copyAGameOff = function (work) { theWork = work; };\n"
            + "function line() { return el('restoreBarIn').style.width + ' ' + lineIs(); }\n"
            + "runTheAddOn(0);\n"
            + "var one = howMuchInAll(patching.items[0]), all = patching.all;\n"
            + "theWork.say({ copying: '1 of 2', done: 0, all: one, read: one, bytes: one, startedAt: 1, rate: 100 }); tick(); out.push(line());\n"
            + "out.push(Math.floor(100 * one / all) + '%');\n"

            // Pressed again, and Uninstall pressed, while it runs.
            + "var before = theWork; runTheAddOn(0); out.push('same work: ' + (before === theWork)); uninstallIt(); out.push('uninstalling: ' + uninstalling.asking);\n");

        Assert.Equal(went[1] + " Updating " + Loose + ". Patch 1 of 2. " + went[1] + ".", went[0]);
        Assert.Equal(["same work: true", "uninstalling: false"], went.Skip(2));
    }

    [Fact]
    public async Task The_bar_never_goes_back_and_a_cut_file_is_asked_for_once()
    {
        string disc = await ADiscWithTwoPatches();

        string[] went = OnThePage(
            disc,
            "out.push(whatCopyingPatchesSays('X', 1, 2, 20, 50, '').bar + ' ' + whatCopyingPatchesSays('X', 1, 2, 60, 50, '').bar);\n"

            // Its pieces asked for as well as itself would count its bytes twice.
            + "out.push(theFilesOfPatchesInASet([{ runs: 'Add-ons/1 - P' }], [{ path: 'Add-ons/1 - P/a' }, { path: 'Add-ons/1 - P/big.001' }, { path: 'add-ons/1 - p/BIG.002' }, { path: 'Add-ons/1 - Pother/x' }], [{ path: 'Add-ons/1 - P/big', pieces: ['Add-ons/1 - P/big.001', 'Add-ons/1 - P/big.002'] }]).join(' + '));\n");

        Assert.Equal(["50 60", "Add-ons/1 - P/a + Add-ons/1 - P/big"], went);
    }

    [Fact]
    public async Task On_a_set_they_are_asked_for_on_their_disc_fetched_and_copied_over_the_game()
    {
        // Big enough for three discs, with a patch file cut between two.
        File.WriteAllBytes(Path.Combine(_game, "data", "big.pak"), Of('g', 15 * MB));
        string first = APatch("Patch 1.1", ("game.exe", "the game 1.1"));
        string second = APatch("Patch 1.2", (Loose + @"\game.exe", "the game 1.2"));
        File.WriteAllBytes(Path.Combine(second, Loose, "data.big"), Of('p', 14 * MB));

        MakeADisc window = TheWindow();
        window.Attaching.AddAPatchOfFiles(first);
        window.Attaching.AddAPatchOfFiles(second);

        IReadOnlyList<BuiltDisc> discs = await Built(window.AsAProject() with { Options = new DiscOptions() { CutFiles = true } }, 12 * MB);
        Assert.True(discs.Count > 2, string.Create(CultureInfo.InvariantCulture, $"{discs.Count} discs is not a set to swap through."));

        foreach (BuiltDisc disc in discs)
        {
            ReadOnly(disc.Folder);
        }

        string urls = "[" + string.Join(", ", discs.Select(disc => ThePageOnADiscOfASet.AsJScript(UrlOf(disc.Folder)))) + "]";

        string[] went = OnThePage(
            discs[0].Folder,
            "var urls = " + urls + ", swaps = [];\n"
            + "otherPlacesToLook = function () { return []; };\n"
            + "ejectTheDisc = function () { return false; };\n"
            + "function discIn(n) { document.URL = urls[n - 1]; WHERE = null; }\n"
            + "SET = loadTheSet(); showGame(0); showTheSet(gameAt(DISC.games, 0));\n"

            // Whichever disc is asked for goes in, until this is true.
            + "function swapUntil(done) { pump(function () { if (restoring.wanting > 0 && document.URL !== urls[restoring.wanting - 1]) { swaps.push(restoring.wanting); discIn(restoring.wanting); } return done(); }); }\n"
            + "theShare().dir = HDD + BACKSLASH + 'proposed';\n"
            + "doTheThing(); whereGo(); swapUntil(function () { return whereTheGameIs('" + Loose + "') !== null && !restoring.busy; });\n"
            + "out.push(buttonIs() + ' | ' + addOnButtonsAre());\n"
            + "discIn(1); swaps = [];\n"
            + "runTheAddOn(0);\n"
            + "out.push(el('whereScreen').style.display === 'block' ? 'asks where to fetch them' : 'did not ask: ' + alerts.join(' + '));\n"
            + "theGathering().dir = HDD + BACKSLASH + 'fetched'; whereGo();\n"
            + "swapUntil(function () { return patching.name !== '' && !patching.running; });\n"
            + "out.push(lineIs() + ' | swapped discs: ' + (swaps.length > 0) + ' | alerts ' + alerts.length);\n");

        string all = string.Join("\n", went);

        // Said whole: two that differ are cut short, and on 25 December 2026
        // that hid why it had failed on another machine.
        if (all != "Play | Update to 1.2\nasks where to fetch them\n" + Loose + " is updated to 1.2. | swapped discs: true | alerts 0")
        {
            Assert.Fail(all);
        }
        Assert.Equal("the game 1.2", TheInstalled("game.exe"));
        Assert.Equal(Of('p', 14 * MB), File.ReadAllBytes(Path.Combine(WhereItWent, "data.big")));
        Assert.Equal(15 * MB, new FileInfo(Path.Combine(WhereItWent, "data", "big.pak")).Length);
    }

    // ----------------------------------------------------------------- helpers

    private string WhereItWent => Path.Combine(_hdd, "home", "Games", Loose);

    private string TheInstalled(string file)
    {
        // Whatever is asked, no old file set aside may still be lying there.
        Assert.Empty(Directory.GetFiles(WhereItWent, "*.before-the-patch", SearchOption.AllDirectories));

        return File.ReadAllText(Path.Combine(WhereItWent, file));
    }

    private static byte[] Of(char what, long many) => Encoding.ASCII.GetBytes(new string(what, (int)many));

    private static void Put(string folder, string file, string holding)
    {
        string path = Path.Combine(folder, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, holding);
    }

    private string APatch(string name, params (string File, string Holding)[] files)
    {
        string folder = Path.Combine(_root, "patches", name);

        foreach ((string file, string holding) in files)
        {
            Put(folder, file, holding);
        }

        return folder;
    }

    private GameFolder AGame(bool plays = true)
    {
        ListedFile[] files = [.. new WindowsFileSystem().List(_game).Files];

        return new GameFolder(
            _game, plays ? GameKind.FilesWithLauncher : GameKind.FilesOnly, Loose, Loose, null, files,
            plays ? [.. files.Where(file => file.Name == "game.exe")] : [], null);
    }

    private AddOn Read(string folder) =>
        Assert.IsType<Outcome<AddOn>.Ok>(APatchOfFiles.From(folder, 0, AGame(), new WindowsFileSystem())).Value;

    private MakeADisc TheWindow(bool plays = true)
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New(disk: new WindowsFileSystem());
        window.Adding.Add(AGame(plays));
        window.WhatIsSelected = window.WhatGoesOnIt[0];

        return window;
    }

    private static IEnumerable<AThingOnTheDisc> Rows(MakeADisc window) => window.WhatGoesOnIt.SelectMany(root => root.EveryThing());

    private static Reopened Opened(DiscProject project)
    {
        string json = TheProjectAsJson.Of(project, "2.4.0", "CD", string.Empty, DateTimeOffset.UnixEpoch);
        OpenedProject opened = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value;
        WindowsFileSystem files = new();

        return ReopenAProject.From(opened, GameFolderReader.InTheUsualOrder(new NothingIsKnownOfAFile()), files, path => File.Exists(path) ? new FileInfo(path).Length : 0);
    }

    private async Task<IReadOnlyList<BuiltDisc>> Built(DiscProject project, long bytes)
    {
        Outcome<BuiltDiscs> built = await new DiscBuilder(new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher()).Build(
            project with { Label = "LOOSE" }, new Medium("TEST", "a test disc", bytes), Path.Combine(_root, "out"), null, CancellationToken.None);

        Assert.False(built is Outcome<BuiltDiscs>.No, (built as Outcome<BuiltDiscs>.No)?.Refusal.ToString());

        return Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs;
    }

    private Task<string> ADiscWithTwoPatches() => ADiscWith(
        APatch("Patch 1.1", ("game.exe", "the game 1.1"), (@"data\level.pak", "level 1.1")),
        APatch("Patch 1.2", (Loose + @"\game.exe", "the game 1.2"), (Loose + @"\data\extra\new.pak", "new in 1.2")));

    private Task<string> ADiscWith(params string[] patches) => ADiscWith(true, patches);

    private async Task<string> ADiscWith(bool plays, params string[] patches)
    {
        MakeADisc window = TheWindow(plays);

        foreach (string patch in patches)
        {
            Assert.Null(window.Attaching.AddAPatchOfFiles(patch));
        }

        string disc = Assert.Single(await Built(window.AsAProject(), 200 * MB)).Folder;
        ReadOnly(disc);

        return disc;
    }

    /// <summary>As a disc has them.</summary>
    private static void ReadOnly(string folder)
    {
        foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.ReadOnly);
        }
    }

    /// <summary>A date cannot be put on a read-only file.</summary>
    private static string Writable(string file)
    {
        File.SetAttributes(file, FileAttributes.Normal);

        return file;
    }

    private static string UrlOf(string disc) => new Uri(Path.Combine(disc, "AUTORUN", "menu.hta")).AbsoluteUri;

    private string[] OnlyTheRules(string test) =>
        Lines(ThePageOnADiscOfASet.RunIn(_root, string.Empty, "file:///D:/AUTORUN/menu.hta", test + "WScript.Echo(out.join('\\n'));\n"));

    private string[] OnThePage(string disc, string test) =>
        Lines(ThePageOnADiscOfASet.RunIn(
            _root,
            ThePageOnADiscOfASet.PageScriptOf(File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"))),
            UrlOf(disc),
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(disc) + ", HDD = " + ThePageOnADiscOfASet.AsJScript(_hdd) + ";\n"
            + "WHERE_FOLDER_GAMES_ARE_WRITTEN = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH + 'Games';\n"
            + "var started = [];\n"
            + "function el(id) { return document.getElementById(id); }\n"
            + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
            + "thePersonsOwnFolder = function () { return HDD + BACKSLASH + 'home'; };\n"
            + "theFoldersGogKeeps = function () { return []; };\n"
            + "pickAFolder = function () { return null; };\n"
            + "openTheFolder = function () { return null; };\n"
            + "startIt = function (what) { started.push(what); return null; };\n"
            + "function dots(t) { return String(t).split(String.fromCharCode(8230)).join('...'); }\n"
            + "function dead(b) { return b.parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : ''; }\n"
            + "function buttonIs() { return dots(el('doIt').innerText) + dead(el('doIt')); }\n"
            + "function addOnButtonsAre() { var said = [], i; for (i = 0; i < addOnButtons.length; i++) { said.push(dots(el(addOnButtons[i]).innerText) + (el('addOns').innerHTML.indexOf('btn dead') >= 0 ? ' (dead)' : '')); } return said.join(' + '); }\n"
            + "function lineIs() { return el('stillWanted').innerText; }\n"
            + "function now() { return buttonIs() + ' | ' + (el('restoreBar').style.display === 'block' ? el('restoreBarIn').style.width : 'no bar') + ' | ' + lineIs(); }\n"
            + "function install() { doTheThing(); whereGo(); pump(function () { return !putting.running; }); }\n"
            + "function patched() { pump(function () { return !patching.running; }); }\n"
            + test + "WScript.Echo(out.join('\\n'));\n"));

    private static string[] Lines(string went) =>
        [.. went.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0)];

    private sealed class NothingIsKnownOfAFile : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
