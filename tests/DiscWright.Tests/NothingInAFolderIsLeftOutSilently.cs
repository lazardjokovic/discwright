using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;
using Step = DiscWright.ViewModels.TakingFoldersOn.WhatToDo;

namespace DiscWright.Tests;

/// <summary>
/// A folder of GOG downloads with other things in it: every one of them goes
/// on, is asked about, or is named as left off.
/// </summary>
/// <remarks>
/// Found on 25 December 2026, while going through xniwo's comment on
/// discwright#98: "That folder holds 3 games", and never a word about the
/// fourth beside them, a game that is only files.
/// </remarks>
public sealed class NothingInAFolderIsLeftOutSilently
{
    private const string Shelf = @"C:\Games";

    /// <summary>A folder, from its files: "Duke\setup_duke.exe; Paper\paper.exe".</summary>
    private static FolderListing Holding(string files, string at = Shelf) =>
        new(at, [.. files.Split("; ").Select(each => new ListedFile(each, 1000))]);

    private static string Beside(string files, string at = Shelf)
    {
        FolderListing listing = Holding(files, at);
        WhatIsBesideTheGames beside = WhatIsBesideTheGames.In(listing, GamesInside.Of(listing));

        return string.Join(", ", beside.WithAProgram) + " | " + string.Join(", ", beside.NoGames);
    }

    private const string Two = @"Duke\setup_duke.exe; Ion\setup_ion.exe; ";

    [Theory]
    // Nothing but the games.
    [InlineData(@"Duke\setup_duke.exe; Ion\setup_ion.exe", " | ")]
    // The fourth game, by whatever is in it that could be started.
    [InlineData(Two + @"Paper\paper.exe", "Paper | ")]
    [InlineData(Two + @"Paper\data\a.pak; Paper\bin\win64\Paper.EXE", "Paper | ")]
    [InlineData(Two + @"Paper\paper.exe; Paper\unins000.exe; Quake\quake.exe; Abe\abe.exe", "Abe, Paper, Quake | ")]
    // Another shop's installer: whether it is one is asked when it goes on.
    [InlineData(Two + @"Zork\Setup.exe", "Zork | ")]
    [InlineData(Two + @"Zork\Zork.msi", "Zork | ")]
    [InlineData(Two + @"Redist\PhysX_9.msi", " | Redist")]
    // No program, or only ones that are never a game.
    [InlineData(Two + @"Soundtrack\1.mp3; Soundtrack\2.mp3; Covers\duke.png", " | Covers, Soundtrack")]
    [InlineData(Two + @"Redist\vcredist_x64.exe; Redist\dxsetup.exe; Old\unins000.exe", " | Old, Redist")]
    [InlineData(Two + @"Patches\patch_duke_1.0_to_1.1.exe", " | Patches")]
    [InlineData(Two + @"Extra\duke_soundtrack.exe", " | Extra")]
    // What Windows keeps in a folder is nothing anybody put there.
    [InlineData(Two + @"Emptied\desktop.ini; Pictures\Thumbs.db", " | ")]
    [InlineData(Two + @"Emptied\desktop.ini; Emptied\Old\a.txt", " | Emptied")]
    // Loose in the folder itself: on the disc, and so not left off.
    [InlineData(Two + "readme.txt; cover.jpg", " | ")]
    // In a game's own folder: asked about when that game goes on.
    [InlineData(Two + @"Duke\Extras\eduke32.exe; Duke\manual.pdf", " | ")]
    // Games sorted into folders, and what is beside them there.
    [InlineData(@"Shooters\Duke\setup_duke.exe; Shooters\Ion\setup_ion.exe; Shooters\Paper\paper.exe", @"Shooters\Paper | ")]
    [InlineData(@"Shooters\Duke\setup_duke.exe; Old\Dos\Ion\setup_ion.exe; Old\Dos\Zork\z.exe; Old\Abe\a.exe; Myst\m.exe", @"Myst, Old\Abe, Old\Dos\Zork | ")]
    [InlineData(@"Shooters\Duke\setup_duke.exe; Shooters\Ion\setup_ion.exe; Shooters\a.txt; Shooters\b.txt; Shooters\c.txt", " | the 3 files in Shooters")]
    [InlineData(@"Old\Dos\Duke\setup_duke.exe; Ion\setup_ion.exe; Old\Dos\a.txt; Old\Dos\desktop.ini; Zines\1.pdf", @" | Zines, the file in Old\Dos")]
    // A folder with neither download in it is one thing, whatever is in it.
    [InlineData(Two + @"Portable\Abe\abe.exe; Portable\Myst\myst.exe", "Portable | ")]
    // The same name in two places is said with the way to it.
    [InlineData(@"A\Duke\setup_duke.exe; B\Ion\setup_ion.exe; A\Music\1.mp3; B\Music\1.mp3; A\Art\1.png", @" | Art, A\Music, B\Music")]
    // A disc DiscWright built there is a copy of games, and is emptied when it is built again.
    [InlineData(Two + @"MY DISC\disc\GAMES\Paper\paper.exe; MY DISC\MY DISC.iso", " | MY DISC")]
    [InlineData(Two + @"MY SET\disc D2\GAMES\Paper\paper.exe", " | MY SET")]
    [InlineData(Two + @"Paper\disc\paper.exe; Paper\paper.exe", "Paper | ")]
    // Names that begin alike are not inside one another.
    [InlineData(@"Duke\setup_duke.exe; Ion\setup_ion.exe; Duke 2\duke2.exe; Du\du.exe", "Du, Duke 2 | ")]
    [InlineData("Duke/setup_duke.exe; Ion/setup_ion.exe; Paper/paper.exe; Zines/a.pdf", "Paper | Zines")]
    [InlineData(@"DUKE\setup_duke.exe; Ion\setup_ion.exe; duke\eduke32.exe", " | ")]
    public void What_is_beside_the_games(string files, string expected) => Assert.Equal(expected, Beside(files));

    [Theory]
    // At the top of a drive are folders nobody kept a game in.
    [InlineData(@"D:\", "Paper | Zines")]
    [InlineData("D:", "Paper | Zines")]
    // Anywhere else the same names are somebody's own.
    [InlineData(@"D:\Games", "$RECYCLE.BIN, Paper, Program Files, Users, Windows | System Volume Information, Zines")]
    public void What_windows_keeps_on_a_drive_is_not_beside_the_games(string at, string expected) =>
        Assert.Equal(expected, Beside(
            Two + @"Paper\paper.exe; Zines\1.pdf; $RECYCLE.BIN\S-1-5\$R1.exe; Windows\explorer.exe; Users\me\a.exe; "
                + @"System Volume Information\x.dat; Program Files\Opera\opera.exe", at));

    // ------------------------------------------------- what is asked, and done

    private sealed class Answering
    {
        public List<string> Asked { get; } = [];
        public bool Separately { get; init; } = true;
        public bool TheOthersToo { get; init; }
        public string[] OnAlready { get; init; } = [];

        public List<Step> Adding(string files, string at = Shelf)
        {
            FolderListing listing = Holding(files, at);
            TheDiskOf disk = new(listing);
            TakingFoldersOn.TheQuestions asking = TakingFoldersOn.TheQuestions.NobodyIsAsked with
            {
                AddingThemSeparately = (folder, inside, loose, noGames) =>
                {
                    Asked.Add($"{string.Join(", ", inside)} separately, {loose} loose, not {string.Join(", ", noGames)}");
                    return Separately;
                },
                Which = question =>
                {
                    Asked.Add(question.Headline);
                    return TheOthersToo;
                }
            };

            return
            [
                .. new TakingFoldersOn(new TheListingsAlreadyMade(disk, [listing]), GameFolderReader.InTheUsualOrder(new NoFacts()))
                    .From([at], asking, folder => OnAlready.Contains(folder))
            ];
        }
    }

    private static string GoingOn(List<Step> steps) => string.Join(", ", steps.OfType<Step.PutItOn>().Select(each => each.Game.Path));

    private const string Mixed = @"Duke\setup_duke.exe; Ion\setup_ion.exe; Garlic\garlic.exe; Garlic\data\1.pak; Paper\paper.exe; Paper\data\1.pak; Zines\a.pdf; readme.txt; desktop.ini";

    [Fact]
    public void Games_that_are_only_files_go_on_with_the_others_in_the_folder_s_own_order_when_asked_to()
    {
        Answering answering = new() { TheOthersToo = true };
        List<Step> steps = answering.Adding(Mixed);

        Assert.Equal(["Duke, Ion separately, 1 loose, not Zines", "2 more folders in there may be games"], answering.Asked);
        Assert.Equal(@"C:\Games\Duke, C:\Games\Garlic, C:\Games\Ion, C:\Games\Paper", GoingOn(steps));
        Assert.Equal(
            [GameKind.GogInstaller, GameKind.FilesWithLauncher, GameKind.GogInstaller, GameKind.FilesWithLauncher],
            steps.OfType<Step.PutItOn>().Select(each => each.Game.Kind));

        // And the file loose in the folder, but not what Windows keeps there.
        Assert.Equal([@"C:\Games\readme.txt"], Assert.IsType<Step.AlsoOnTheDisc>(steps[^1]).Paths);
    }

    [Fact]
    public void They_stay_off_when_that_is_the_answer_and_the_downloads_go_on()
    {
        Answering answering = new() { TheOthersToo = false };

        Assert.Equal(@"C:\Games\Duke, C:\Games\Ion", GoingOn(answering.Adding(Mixed)));
        Assert.Equal(2, answering.Asked.Count);
    }

    [Theory]
    // Added as one, everything is in it, and there is nothing more to ask.
    [InlineData(Mixed, false, "", "Duke, Ion separately, 1 loose, not Zines", Shelf)]
    // Nothing that may be a game: one question, as it always was.
    [InlineData(@"Duke\setup_duke.exe; Ion\setup_ion.exe; Zines\a.pdf", true, "", "Duke, Ion separately, 0 loose, not Zines", @"C:\Games\Duke, C:\Games\Ion")]
    // On the list already, and so not left out.
    [InlineData(@"Duke\setup_duke.exe; Ion\setup_ion.exe; Paper\paper.exe", true, @"C:\Games\Paper", "Duke, Ion separately, 0 loose, not ", @"C:\Games\Duke, C:\Games\Ion")]
    [InlineData(Mixed, true, @"C:\Games\Paper", "Duke, Ion separately, 1 loose, not Zines; Garlic may be a game too", @"C:\Games\Duke, C:\Games\Garlic, C:\Games\Ion")]
    // One download and other things: those are its extras, which is said.
    [InlineData(@"Duke\setup_duke.exe; Paper\paper.exe", true, "", "Duke separately, 1 loose, not ", @"C:\Games\Duke")]
    public void It_asks_no_more_than_it_has_to(string files, bool separately, string onAlready, string asked, string goingOn)
    {
        Answering answering = new() { Separately = separately, TheOthersToo = true, OnAlready = [onAlready] };

        Assert.Equal(goingOn, GoingOn(answering.Adding(files)));
        Assert.Equal(asked, string.Join("; ", answering.Asked));
    }

    // With nobody to ask, what may be a game stays off, as closing the question does.
    [Fact]
    public void Nobody_to_ask_leaves_them_off()
    {
        FolderListing listing = Holding(Mixed);
        TakingFoldersOn.TheQuestions asking = TakingFoldersOn.TheQuestions.NobodyIsAsked with { AddingThemSeparately = (_, _, _, _) => true };

        Assert.Equal(@"C:\Games\Duke, C:\Games\Ion", GoingOn(
            [.. new TakingFoldersOn(new TheListingsAlreadyMade(new TheDiskOf(listing), [listing]), GameFolderReader.InTheUsualOrder(new NoFacts())).From([Shelf], asking)]));
        Assert.Equal(AnAnswer.TheOtherWay, TakingFoldersOn.AboutWhatMayBeAGame(["Paper"]).IfClosed);
    }

    // ------------------------------------------------------------ the words

    [Theory]
    [InlineData("", "")]
    [InlineData("Zines", " One thing in it is no game, and added separately it is left off: Zines.")]
    [InlineData("Covers|Zines|the 3 files in Old", " 3 things in it are no games, and added separately they are left off: Covers, Zines and the 3 files in Old.")]
    [InlineData("a|b|c|d|e", " 5 things in it are no games, and added separately they are left off: a, b, c, d and e.")]
    [InlineData("a|b|c|d|e|f|g", " 7 things in it are no games, and added separately they are left off: a, b, c, d and 3 more.")]
    public void What_is_left_off_is_named(string noGames, string said)
    {
        string[] off = noGames.Split('|', StringSplitOptions.RemoveEmptyEntries);
        AQuestion without = TakingFoldersOn.AboutTheGamesInside(Shelf, ["Duke", "Ion"], 1);
        AQuestion with = TakingFoldersOn.AboutTheGamesInside(Shelf, ["Duke", "Ion"], 1, off);

        Assert.Equal(without.Because + said, with.Because);
        Assert.Equal("That folder holds 2 games", with.Headline);
    }

    [Fact]
    public void The_question_about_the_others_names_them()
    {
        AQuestion one = TakingFoldersOn.AboutWhatMayBeAGame([@"Old\Paper"]);
        Assert.Equal("Paper may be a game too", one.Headline);
        Assert.Equal(
            "Paper is not a GOG download, and it has a program in it. Added, it goes on the disc as a game of its own, with all its files. Left off, it can still be added by itself.",
            one.Because);
        Assert.Equal(("Add it too", "Leave it off"), (one.TheLikelyOne, one.TheOtherWay));

        AQuestion three = TakingFoldersOn.AboutWhatMayBeAGame(["Garlic", @"New\Paper", @"Old\Paper"]);
        Assert.Equal("3 more folders in there may be games", three.Headline);
        Assert.StartsWith(@"Garlic, New\Paper and Old\Paper are not GOG downloads, and each has a program in it. Added, each goes on", three.Because, StringComparison.Ordinal);
        Assert.Equal(("Add all 3 too", "Leave them off"), (three.TheLikelyOne, three.TheOtherWay));
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }

    /// <summary>A disk with one folder on it. Anything else asked of it is a mistake.</summary>
    private sealed class TheDiskOf(FolderListing holds) : IFileSystem
    {
        public bool FolderExists(string path) => true;
        public bool FileExists(string path) => false;
        public string? ReadText(string path) => null;
        public long? RoomAt(string folder) => null;
        public FolderListing ListHere(string path) => List(path);
        public FolderListing List(string path) => path == holds.Path ? holds : throw new InvalidOperationException("Walked again: " + path);
    }
}
