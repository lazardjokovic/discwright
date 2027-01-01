using System.Globalization;
using System.Text.Json;
using DiscWright.Core;
using DiscWright.Core.Recognisers;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// Find it... and Find them all: each missing game known for what it is,
/// wherever in the folder somebody points at it is now.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 25 December 2026, moved the games of a project and
/// pointed at the empty folder they had been in: "It added the hidden desktop
/// file". At the folder that holds them all: "all games add again into a sub
/// directory". And: "Being able to point to the base of multiple game folders
/// and for DW finding everything that's missing would help."
/// </remarks>
public sealed class FindingGamesThatMoved : IDisposable
{
    private readonly string _root = APath.Combine(Path.GetTempPath(), "dw-moved-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    // -------------------------------------------------- where a game is

    [Theory]
    // Its installer, wherever it is and whatever the folder is called now.
    [InlineData("setup_duke_1.0_(123).exe", "", "setup_duke_1.0_(123).exe")]
    [InlineData("setup_duke_1.0_(123).exe", "Duke", @"Duke\setup_duke_1.0_(123).exe")]
    [InlineData("setup_duke_1.0_(123).exe", @"Shooters\Duke Nukem 3D", @"Shooters\Duke Nukem 3D\setup_duke_1.0_(123).exe")]
    [InlineData("setup_duke_1.0_(123).exe", "Duke", "Duke/SETUP_DUKE_1.0_(123).EXE")]
    // Another version of the same game, and the very file before that one.
    [InlineData("setup_duke_1.0_(123).exe", "Duke", @"Duke\setup_duke_1.1_(456).exe")]
    [InlineData("setup_duke_1.0_(123).exe", @"Old\Duke|Duke", @"Duke\setup_duke_1.1_(456).exe", @"Old\Duke\setup_duke_1.0_(123).exe")]
    // The nearest of two copies.
    [InlineData("setup_duke_1.0_(123).exe", @"Duke|Backup\Duke", @"Backup\Duke\setup_duke_1.0_(123).exe", @"Duke\setup_duke_1.0_(123).exe")]
    // Another game, its add-on, and a disc DiscWright built, are not it.
    [InlineData("setup_duke_1.0_(123).exe", null, @"Duke\setup_sam_1.0_(9).exe")]
    [InlineData("setup_duke_1.0_(123).exe", null, @"Duke\setup_duke_the_birth_1.0_(9).exe")]
    [InlineData("setup_duke_1.0_(123).exe", null, @"MY GAMES\disc\Duke\setup_duke_1.0_(123).exe")]
    [InlineData("setup_duke_1.0_(123).exe", null, @"MY GAMES\disc D2\Duke\setup_duke_1.0_(123).exe")]
    [InlineData("setup_duke_1.0_(123).exe", null, @"Duke\desktop.ini")]
    [InlineData("setup_duke_1.0_(123).exe", null)]
    // An older project keeps no installer, and then it is the folder's name.
    [InlineData(null, "Duke", @"Duke\setup_duke_1.0_(123).exe")]
    [InlineData(null, null, @"Duke Nukem\setup_duke_1.0_(123).exe")]
    public void A_gog_game_is_known_by_its_installer(string? installer, string? places, params string[] holds) =>
        Assert.Equal(places, Places(Missing("Duke", installer, gog: true), @"E:\Now", holds));

    [Theory]
    [InlineData("", @"E:\Stuff\Duke", "duke.exe")]
    [InlineData("Duke", @"E:\Stuff", @"Duke\duke.exe")]
    [InlineData("duke", @"E:\Stuff", "duke/GAME/duke.exe")]
    [InlineData(@"Old\Shooters\Duke", @"E:\Stuff", @"Old\Shooters\Duke\duke.exe")]
    [InlineData(@"Duke|Old\Duke", @"E:\", @"Old\Duke\duke.exe", @"Duke\duke.exe")]
    // Called something else, holding nothing but Windows' own, or part of a
    // GOG download, which this game was not.
    [InlineData(null, @"E:\Stuff", @"Duke Nukem\duke.exe")]
    [InlineData(null, @"E:\Stuff", @"Duke\desktop.ini", @"Duke\Thumbs.db")]
    [InlineData(null, @"E:\Stuff\Duke", "desktop.ini")]
    [InlineData(null, @"E:\Stuff", @"Sam\setup_sam_1.0.exe", @"Sam\Duke\map.dat")]
    [InlineData(null, @"E:\Stuff", @"Duke\setup_duke_1.0.exe")]
    public void A_game_that_is_only_files_is_known_by_its_folder(string? places, string at, params string[] holds) =>
        Assert.Equal(places, Places(Missing("Duke", null, gog: false), at, holds));

    private static string? Places(AGameNotFound missing, string at, string[] holds)
    {
        IReadOnlyList<string> places = new WhereTheGamesAreNow(new FolderListing(at, [.. holds.Select(each => new ListedFile(each, 9))]))
            .PlacesFor(missing);

        return places.Count == 0 ? null : string.Join('|', places);
    }

    [Theory]
    // The drive's letter changed, one folder above did, the folder itself was
    // renamed as well, or everything went one folder down.
    [InlineData(@"D:\Games\Duke", @"E:\Games\Duke", @"D:\Games\Ion", @"E:\Games\Ion")]
    [InlineData(@"D:\Games\Duke", @"E:\Games\Duke", @"D:\Music\Ion", @"E:\Music\Ion")]
    [InlineData(@"D:\Games\Duke", @"D:\Old\Duke", @"D:\Games\Shooters\Ion", @"D:\Old\Shooters\Ion")]
    [InlineData(@"D:\Games\Duke", @"E:\New\Duke 3D", @"D:\Games\Ion", @"E:\New\Ion")]
    [InlineData(@"D:\Games\Duke\", @"D:\Games\Old\Duke", @"D:\Games\Ion", @"D:\Games\Old\Ion")]
    [InlineData(@"\\server\games\Duke", @"E:\Duke", @"\\server\games\Ion", @"E:\Ion")]
    [InlineData("D:/Games/Duke", @"E:\Games\Duke", @"d:\games\Ion", @"E:\Games\Ion")]
    // Not beside it.
    [InlineData(@"D:\Games\Duke", @"E:\New\Duke", @"D:\Music\Ion", null)]
    [InlineData(@"D:\Games\Duke", @"E:\Games\Duke", @"C:\Games\Ion", null)]
    public void What_was_beside_a_game_is_looked_for_beside_it(string was, string now, string other, string? expected) =>
        Assert.Equal(expected, WhereTheGamesAreNow.HadItMovedTheSame(was, now, other), ignoreCase: true);

    // ----------------------------------------------- a folder of nothing

    [Theory]
    [InlineData(false, "desktop.ini")]
    [InlineData(false, "Thumbs.db", ".DS_Store", "DESKTOP.INI")]
    [InlineData(false)]
    [InlineData(true, "desktop.ini", "duke.dat")]
    [InlineData(true, @"Saves\duke.sav")]
    public void A_folder_of_what_windows_keeps_there_is_no_game(bool aGame, params string[] holds)
    {
        Outcome<GameFolder>? read = new GameFilesRecogniser().Recognise(
            new FolderListing(@"C:\Games\Duke", [.. holds.Select(each => new ListedFile(each, 9))]));

        Assert.Equal(aGame, read is Outcome<GameFolder>.Ok);

        if (read is Outcome<GameFolder>.No refused)
        {
            Assert.Equal("That folder is empty", refused.Refusal.Headline);
        }
    }

    // ---------------------------------------------- on the window's list

    /// <summary>
    /// Five games, each with a patch of its own, but for the fourth, which is
    /// a folder of files: Duke, Ion, Quake, Raptor and Sam. The folders they
    /// were in are made, unless they are said to have moved.
    /// </summary>
    private MakeADisc AProjectOfFive(params string[] moved)
    {
        MakeADisc screen = TheNewsAfterOpening.AScreenOnThisDisk();
        List<object> entries = [];

        foreach (string name in Five)
        {
            string folder = APath.Combine(_root, "was", name);

            entries.Add(name == "Raptor"
                ? new { Folder = folder, GameName = name + " as named", Source = "Files" }
                : new { Folder = folder, GameName = name + " as named", Source = "GOG", Setup = APath.Combine(folder, InstallerOf(name)) });

            if (!moved.Contains(name))
            {
                Make(name, folder);
            }
        }

        for (int at = 0; at < Five.Length; at++)
        {
            if (Five[at] != "Raptor")
            {
                string folder = APath.Combine(_root, "was", Five[at]);

                entries.Add(new { Folder = folder, GameName = Five[at] + " patch", Kind = "AddOn", Source = "GOG", Parent = at, Setup = APath.Combine(folder, PatchOf(Five[at])) });
            }
        }

        string json = JsonSerializer.Serialize(new { Label = "FIVE", Games = entries });
        WindowsFileSystem disk = new();

        screen.OpenThis(ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value,
            GameFolderReader.InTheUsualOrder(new NoFacts()),
            disk,
            path => new FileInfo(path).Length));

        Assert.Equal(moved.Select(each => each + " as named"), screen.Reopening.NotFound.Select(each => each.Name));
        return screen;
    }

    private static readonly string[] Five = ["Duke", "Ion", "Quake", "Raptor", "Sam"];

    private static string InstallerOf(string name) => $"setup_{name.ToLowerInvariant()}_1.0_(100).exe";

    private static string PatchOf(string name) => $"patch_{name.ToLowerInvariant()}_1.0_(100)_to_1.1_(200).exe";

    /// <summary>A game where it is now, with its patch.</summary>
    private static string Make(string name, string folder)
    {
        Directory.CreateDirectory(folder);

        if (name == "Raptor")
        {
            File.WriteAllText(APath.Combine(folder, "raptor.exe"), "the game");
            return folder;
        }

        File.WriteAllText(APath.Combine(folder, InstallerOf(name)), "an installer");
        File.WriteAllText(APath.Combine(folder, PatchOf(name)), "a patch");
        return folder;
    }

    private string Now(params string[] into) => APath.Combine([_root, "now", .. into]);

    private static AGameNotFound The(string name, MakeADisc screen) =>
        screen.Reopening.NotFound.Single(each => each.Name == name + " as named");

    /// <summary>The games on the disc in their order, and that each has its own patch and is where it says.</summary>
    private static string OnTheList(MakeADisc screen)
    {
        DiscProject project = screen.AsAProject();

        Assert.Equal(project.Games.Select(each => each.Name), screen.WhatGoesOnIt.Select(each => each.Name));

        for (int at = 0; at < project.Games.Count; at++)
        {
            string name = project.Games[at].Name.Replace(" as named", string.Empty, StringComparison.Ordinal);
            AddOn[] its = [.. project.AddOnsFor(at)];

            if (name == "Raptor")
            {
                Assert.Empty(its);
                continue;
            }

            Assert.Equal(APath.Combine(project.Games[at].Path, PatchOf(name)), Assert.Single(its).Path, ignoreCase: true);
        }

        return string.Join(' ', project.Games.Select(each => each.Name.Replace(" as named", string.Empty, StringComparison.Ordinal)));
    }

    // His own steps: every folder moved into one, and that one pointed at.
    [Theory]
    [InlineData("Duke Ion Quake Raptor Sam", "Duke")]
    [InlineData("Duke Ion Quake Raptor Sam", "Raptor")]
    [InlineData("Duke Ion Quake Raptor Sam", "Sam")]
    [InlineData("Ion Quake", "Quake")]
    [InlineData("Duke Sam", "Duke")]
    [InlineData("Quake", "Quake")]
    public void Pointed_at_the_folder_the_games_are_in_every_missing_one_comes_back_in_its_place(string moved, string pressed)
    {
        string[] gone = moved.Split(' ');
        MakeADisc screen = AProjectOfFive(gone);

        foreach (string each in gone)
        {
            Make(each, Now(each));
        }

        // And a game that was never on this disc, which stays off it.
        File.WriteAllText(APath.Combine(Directory.CreateDirectory(Now("Zork")).FullName, "setup_zork_1.0_(1).exe"), "another");

        Assert.Null(screen.Reopening.FindIt(The(pressed, screen), Now()));

        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal("Duke Ion Quake Raptor Sam", OnTheList(screen));
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Null(screen.Reopening.WhatFindingDid);
    }

    // "If only one game is missing and I point to the root where the folder
    // of multiple games are located, all games add again into a sub directory"
    [Fact]
    public void Pointed_at_a_folder_that_holds_the_games_already_on_the_list_only_the_missing_one_comes()
    {
        MakeADisc screen = AProjectOfFive("Ion");
        Make("Ion", APath.Combine(_root, "was", "Moved in here", "Ion Fury"));

        Assert.Null(screen.Reopening.FindIt(The("Ion", screen), APath.Combine(_root, "was")));

        Assert.Equal("Duke Ion Quake Raptor Sam", OnTheList(screen));
        Assert.Equal(APath.Combine(_root, "was", "Moved in here", "Ion Fury"), screen.AsAProject().Games[1].Path);
    }

    // "It added the hidden desktop file."
    [Theory]
    [InlineData("Duke")]
    [InlineData("Raptor")]
    public void The_empty_folder_they_were_moved_out_of_is_none_of_them(string pressed)
    {
        MakeADisc screen = AProjectOfFive(pressed);
        File.WriteAllText(APath.Combine(Directory.CreateDirectory(Now()).FullName, "desktop.ini"), "[.ShellClassInfo]");

        Refusal? refused = screen.Reopening.FindIt(The(pressed, screen), Now(), ask: _ => throw new InvalidOperationException("Nothing to ask."));

        Assert.Equal("That folder is empty", refused?.Headline);
        Assert.Single(screen.Reopening.NotFound);
        Assert.Equal(4, screen.WhatGoesOnIt.Count);
    }

    [Fact]
    public void Others_that_were_beside_the_one_pointed_at_come_back_with_it()
    {
        MakeADisc screen = AProjectOfFive("Duke", "Ion", "Raptor", "Sam");

        // Duke and Raptor went together; Sam went elsewhere; and what is
        // called Ion there now is another game.
        Make("Duke", Now("Duke"));
        Make("Raptor", Now("Raptor"));
        Make("Sam", APath.Combine(_root, "elsewhere", "Sam"));
        Make("Zork", Now("Ion"));

        Assert.Null(screen.Reopening.FindIt(The("Duke", screen), Now("Duke")));

        Assert.Equal("Duke Quake Raptor", OnTheList(screen));
        Assert.Equal(["Ion as named", "Sam as named"], screen.Reopening.NotFound.Select(each => each.Name));
        Assert.Equal("1 other was found there too, and is back on the list.", screen.Reopening.WhatFindingDid);

        // Found in the end, each goes back where it was.
        Assert.Null(screen.Reopening.FindIt(The("Sam", screen), APath.Combine(_root, "elsewhere", "Sam")));
        Assert.Null(screen.Reopening.WhatFindingDid);
        Assert.Null(screen.Reopening.FindIt(The("Ion", screen), Make("Ion", APath.Combine(_root, "third", "Ion"))));
        Assert.Equal("Duke Ion Quake Raptor Sam", OnTheList(screen));
    }

    [Fact]
    public void One_that_is_not_in_the_folder_says_so_and_the_others_that_are_come_back()
    {
        MakeADisc screen = AProjectOfFive("Duke", "Ion", "Raptor");
        Make("Ion", Now("Ion"));
        Make("Raptor", Now("Raptor"));

        Refusal? refused = screen.Reopening.FindIt(The("Duke", screen), Now());

        Assert.Equal("Duke as named is not in that folder", refused?.Headline);
        Assert.Contains($"Its installer, {InstallerOf("Duke")}, is not in {Now()}.", refused!.Because, StringComparison.Ordinal);
        Assert.Contains("2 other missing games are, and they are back on the list: Ion as named, Raptor as named.", refused.Because, StringComparison.Ordinal);
        Assert.Equal("Ion Quake Raptor Sam", OnTheList(screen));
        Assert.Equal("Duke as named", Assert.Single(screen.Reopening.NotFound).Name);
    }

    [Theory]
    [InlineData("Duke", "Its installer, setup_duke_1.0_(100).exe, is not in ")]
    [InlineData("Raptor", "No folder called Raptor, which is what it was in, is in ")]
    public void A_folder_of_other_games_is_refused_and_not_asked_about(string pressed, string why)
    {
        MakeADisc screen = AProjectOfFive(pressed);
        Make("Zork", Now("Zork"));
        Make("Myst", Now("Myst"));

        Refusal? refused = screen.Reopening.FindIt(The(pressed, screen), Now(), ask: _ => throw new InvalidOperationException("Nothing to ask."));

        Assert.Equal(pressed + " as named is not in that folder", refused?.Headline);
        Assert.StartsWith(why, refused!.Because, StringComparison.Ordinal);
        Assert.EndsWith("Choose the folder it is in now, or the folder your games are in.", refused.Because, StringComparison.Ordinal);
        Assert.Single(screen.Reopening.NotFound);
        Assert.Equal(4, screen.WhatGoesOnIt.Count);
    }

    // The game installed on this PC rather than its download: the disc would
    // hold a copy of the files under a game the project says is GOG's.
    [Theory]
    [InlineData("Duke")]
    [InlineData("Called this now")]
    public void A_gog_game_is_never_taken_from_a_folder_with_no_installer_in_it(string called)
    {
        MakeADisc screen = AProjectOfFive("Duke");
        string there = Make("Raptor", Now(called));

        Refusal? refused = screen.Reopening.FindIt(The("Duke", screen), there, ask: _ => throw new InvalidOperationException("Nothing to ask."));

        Assert.Equal("Duke as named is not in that folder", refused?.Headline);
        Assert.StartsWith("Its installer, setup_duke_1.0_(100).exe, is not in ", refused!.Because, StringComparison.Ordinal);
        Assert.Single(screen.Reopening.NotFound);
        Assert.Equal(4, screen.WhatGoesOnIt.Count);
    }

    [Theory]
    [InlineData("Duke", "Zork", "Its installer was setup_duke_1.0_(100).exe, and the one in this folder is setup_zork_1.0_(100).exe.")]
    [InlineData("Raptor", "Zork", "It was in a folder called Raptor, and this folder is called Called this now.")]
    [InlineData("Raptor", "Raptor", "It was in a folder called Raptor, and this folder is called Called this now.")]
    public void A_folder_with_a_game_in_it_that_may_be_another_is_asked_about(string pressed, string holds, string because)
    {
        MakeADisc screen = AProjectOfFive(pressed);
        string there = Make(holds, Now("Called this now"));
        List<AQuestion> asked = [];

        // No, or the question closed: it stays missing and nothing went on.
        Assert.Null(screen.Reopening.FindIt(The(pressed, screen), there, ask: question =>
        {
            asked.Add(question);
            return false;
        }));

        AQuestion was = Assert.Single(asked);
        Assert.Equal($"Is that {pressed} as named?", was.Headline);
        Assert.StartsWith(because, was.Because, StringComparison.Ordinal);
        Assert.Equal(AnAnswer.TheOtherWay, was.IfClosed);
        Assert.Single(screen.Reopening.NotFound);
        Assert.Equal(4, screen.WhatGoesOnIt.Count);

        // Yes: it is on the disc under the name the project has for it.
        Assert.Null(screen.Reopening.FindIt(The(pressed, screen), there, ask: _ => true));
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal(there, screen.AsAProject().Games.Single(each => each.Name == pressed + " as named").Path);
        Assert.Equal(Array.IndexOf(Five, pressed), screen.AsAProject().Games.ToList().FindIndex(each => each.Path == there));
    }

    [Fact]
    public void Several_installers_in_one_folder_are_one_game_and_only_that_one_is_known_there()
    {
        MakeADisc screen = AProjectOfFive("Duke", "Sam");
        string flat = Directory.CreateDirectory(Now()).FullName;
        File.WriteAllText(APath.Combine(flat, InstallerOf("Duke")), "small");
        File.WriteAllText(APath.Combine(flat, InstallerOf("Sam")), "the heaviest of the two by far");

        Refusal? refused = screen.Reopening.FindIt(The("Duke", screen), flat);

        Assert.Equal("Duke as named is not in that folder", refused?.Headline);
        Assert.Equal("Duke as named", Assert.Single(screen.Reopening.NotFound).Name);
    }

    [Fact]
    public void Two_copies_of_one_game_are_found_in_two_folders()
    {
        MakeADisc screen = TheNewsAfterOpening.AScreenOnThisDisk();
        string json = JsonSerializer.Serialize(new
        {
            Label = "TWICE",
            Games = "one two".Split(' ').Select(each => new
            {
                Folder = APath.Combine(_root, "was", each),
                GameName = each,
                Source = "GOG",
                Setup = APath.Combine(_root, "was", each, InstallerOf("Duke"))
            })
        });
        screen.OpenThis(ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value,
            GameFolderReader.InTheUsualOrder(new NoFacts()), new WindowsFileSystem(), path => new FileInfo(path).Length));
        Make("Duke", Now("one"));
        Make("Duke", Now("two"));

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], Now()));

        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal([Now("one"), Now("two")], screen.AsAProject().Games.Select(each => each.Path));
    }

    [Theory]
    [InlineData("Duke Ion Sam", null, null, "Duke Ion Quake Raptor Sam")]
    [InlineData("Ion Sam", null, "2 were found there, and are back on the list.", "Ion Quake Raptor Sam")]
    [InlineData("Sam", null, "1 was found there, and is back on the list.", "Quake Raptor Sam")]
    [InlineData("", "None of the missing games is in that folder", null, "Quake Raptor")]
    public void Find_them_all_takes_every_one_that_is_there_and_asks_nothing(string there, string? refused, string? line, string list)
    {
        MakeADisc screen = AProjectOfFive("Duke", "Ion", "Sam");
        Assert.True(screen.Reopening.SeveralNotFound);
        Make("Zork", Now("Zork"));

        foreach (string each in there.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            Make(each, Now("deep", "down", each));
        }

        Assert.Equal(refused, screen.Reopening.FindThemAll(Now())?.Headline);
        Assert.Equal(line, screen.Reopening.WhatFindingDid);
        Assert.Equal(list, OnTheList(screen));
        Assert.Equal(5 - list.Split(' ').Length, screen.Reopening.NotFound.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Stopped_while_the_folder_is_looked_through_nothing_changes(bool all)
    {
        MakeADisc screen = AProjectOfFive("Duke", "Sam");
        Make("Duke", Now("Duke"));
        List<string> looked = [];

        IFileSystem? Stopped(IFileSystem disk, IReadOnlyList<string> folders)
        {
            looked.AddRange(folders);
            return null;
        }

        Assert.Null(all ? screen.Reopening.FindThemAll(Now(), Stopped) : screen.Reopening.FindIt(The("Duke", screen), Now(), Stopped));

        Assert.Equal([Now()], looked);
        Assert.Equal(2, screen.Reopening.NotFound.Count);
        Assert.Equal(3, screen.WhatGoesOnIt.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_folder_that_is_not_there_is_said(bool all)
    {
        MakeADisc screen = AProjectOfFive("Duke", "Sam");
        Refusal? refused = all ? screen.Reopening.FindThemAll(Now("no")) : screen.Reopening.FindIt(The("Duke", screen), Now("no"));

        Assert.Equal("That folder is not there", refused?.Headline);
        Assert.Equal(2, screen.Reopening.NotFound.Count);
    }

    // Gone while they were on the list, some unticked, and moved twice: each
    // is back in its place every time, ticked as it was.
    [Fact]
    public void Games_that_went_while_on_the_list_come_back_in_their_places_ticked_as_they_were()
    {
        MakeADisc screen = AProjectOfFive();
        screen.WhatGoesOnIt[2].EveryThing().Single(row => row.ItsPath.EndsWith(PatchOf("Quake"), StringComparison.Ordinal)).IsOn = false;

        string was = APath.Combine(_root, "was");

        for (int time = 1; time <= 2; time++)
        {
            string now = APath.Combine(_root, "now " + time.ToString(CultureInfo.InvariantCulture));
            Directory.Move(was, now);
            Assert.NotNull(screen.Reopening.AGameHasGone());
            Assert.Equal(5, screen.Reopening.NotFound.Count);
            Assert.Empty(screen.WhatGoesOnIt);

            Assert.Null(screen.Reopening.FindThemAll(now));

            Assert.Empty(screen.Reopening.NotFound);
            Assert.Equal(Five.Select(each => each + " as named"), screen.AsAProject().Games.Select(each => each.Name));
            Assert.Equal("0 1 4", string.Join(' ', screen.AsAProject().AddOnsOrNone.Select(each => each.BelongsTo)));
            was = now;
        }

        // One of them alone, after two moves.
        Directory.Move(APath.Combine(was, "Ion"), APath.Combine(was, "Ion Fury"));
        Assert.NotNull(screen.Reopening.AGameHasGone());
        Assert.Null(screen.Reopening.FindIt(The("Ion", screen), was));
        Assert.Equal(Five.Select(each => each + " as named"), screen.AsAProject().Games.Select(each => each.Name));
    }

    [Fact]
    public void The_window_is_told_once_however_many_come_back()
    {
        MakeADisc screen = AProjectOfFive("Duke", "Ion", "Quake", "Raptor", "Sam");
        Make("Duke", Now("Duke"));
        Make("Ion", Now("Ion"));
        Make("Sam", Now("Sam"));
        List<string?> told = [];
        screen.Reopening.PropertyChanged += (_, what) => told.Add(what.PropertyName);

        Assert.Null(screen.Reopening.FindThemAll(Now()));

        Assert.Equal(1, told.Count(each => each == nameof(screen.Reopening.AnyNotFound)));
        Assert.Equal(1, told.Count(each => each == nameof(screen.Reopening.SeveralNotFound)));
        Assert.Equal(1, told.Count(each => each == nameof(screen.Reopening.WhatFindingDid)));
    }

    private static AGameNotFound Missing(string folder, string? installer, bool gog) =>
        new(new ProjectEntry(@"D:\Was\" + folder, folder, folder, installer is null ? null : $@"D:\Was\{folder}\{installer}", false, -1, gog), []);

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
