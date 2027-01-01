using System.Xml.Linq;
using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Xunit;

using Step = DiscWright.ViewModels.TakingFoldersOn.WhatToDo;

namespace DiscWright.Tests;

/// <summary>
/// A folder looked through away from the window: counted as it goes, able
/// to be stopped, and looked through once however it is then taken apart.
/// </summary>
/// <remarks>
/// The owner, 14 December 2026: does a drive folder with tons of subfolders
/// break the app? It froze the window for as long as the listing took, three
/// minutes for this machine's C:, with nothing said and no way out.
/// </remarks>
public sealed class LookingThroughWhatWasAdded : IDisposable
{
    private readonly string _folder = APath.Combine(Path.GetTempPath(), "dwlooking_" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // ------------------------------------------------------- the real disk

    private string ARealFolderOf(params string[] files)
    {
        foreach (string file in files)
        {
            string path = APath.Combine(_folder, file);

            Directory.CreateDirectory(APath.GetDirectoryName(path)!);
            File.WriteAllText(path, file);
        }

        return _folder;
    }

    [Fact]
    public void The_real_disk_says_how_far_it_is_after_every_file_and_finds_what_it_always_found()
    {
        string folder = ARealFolderOf("a.txt", @"one\b.txt", @"one\two\c.txt", @"one\two\three\four\five\d.txt");
        WindowsFileSystem disk = new();
        List<int> said = [];

        FolderListing watched = disk.List(folder, said.Add, CancellationToken.None);

        Assert.Equal([1, 2, 3, 4], said);
        Assert.Equal(disk.List(folder).Path, watched.Path);
        Assert.Equal(
            disk.List(folder).Files.OrderBy(file => file.RelativePath, StringComparer.Ordinal),
            watched.Files.OrderBy(file => file.RelativePath, StringComparer.Ordinal));
    }

    [Fact]
    public void The_real_disk_told_to_stop_lets_go_before_its_next_file()
    {
        string folder = ARealFolderOf("a.txt", "b.txt", "c.txt", "d.txt", "e.txt");
        WindowsFileSystem disk = new();

        // Told before it began: not one file is looked at.
        using CancellationTokenSource already = new();
        already.Cancel();
        List<int> said = [];

        Assert.ThrowsAny<OperationCanceledException>(() => disk.List(folder, said.Add, already.Token));
        Assert.Empty(said);

        // Told on the way: it finishes the file it is on and no other.
        using CancellationTokenSource onTheWay = new();

        Assert.ThrowsAny<OperationCanceledException>(() => disk.List(
            folder,
            files =>
            {
                said.Add(files);

                if (files == 2)
                {
                    onTheWay.Cancel();
                }
            },
            onTheWay.Token));
        Assert.Equal([1, 2], said);
    }

    // ------------------------------------------------- looking through them

    [Fact]
    public void Every_folder_is_looked_through_and_the_count_runs_on_from_one_to_the_next()
    {
        ADisk disk = new() { SaysHowFar = true };
        disk.Holds(@"C:\g\Celeste", ("setup_celeste.exe", 10), ("readme.txt", 1));
        disk.Holds(@"C:\g\Gothic", ("setup_gothic.exe", 10), ("a.bin", 1), ("b.bin", 1));

        LookingThroughAFolder looking = new(disk);
        List<(string Folder, int Files)> seen = [];
        disk.AfterEachFile = () => seen.Add((looking.Folder, looking.FilesSoFar));

        IFileSystem? looked = looking.Through([@"C:\g\Celeste", @"C:\g\Gothic"], CancellationToken.None);

        Assert.NotNull(looked);
        Assert.Equal(
            [(@"C:\g\Celeste", 1), (@"C:\g\Celeste", 2), (@"C:\g\Gothic", 3), (@"C:\g\Gothic", 4), (@"C:\g\Gothic", 5)],
            seen);
        Assert.Equal(5, looking.FilesSoFar);
        Assert.Equal([@"C:\g\Celeste", @"C:\g\Gothic"], disk.Walked);
    }

    [Fact]
    public void A_disk_that_cannot_say_how_far_it_is_is_still_looked_through()
    {
        ADisk disk = new();
        disk.Holds(@"C:\g\Celeste", ("setup_celeste.exe", 10), ("readme.txt", 1));

        LookingThroughAFolder looking = new(new ADiskThatOnlyLists(disk));
        IFileSystem? looked = looking.Through([@"C:\g\Celeste"], CancellationToken.None);

        Assert.Equal(2, looking.FilesSoFar);
        Assert.Equal(2, looked!.List(@"C:\g\Celeste").Files.Count);
    }

    [Fact]
    public void A_folder_that_is_not_there_is_left_for_whoever_takes_the_folders_on()
    {
        ADisk disk = new() { SaysHowFar = true };
        disk.Holds(@"C:\g\Celeste", ("setup_celeste.exe", 10));

        IFileSystem? looked = new LookingThroughAFolder(disk).Through([@"C:\g\Gone", @"C:\g\Celeste"], CancellationToken.None);

        Assert.NotNull(looked);
        Assert.Equal([@"C:\g\Celeste"], disk.Walked);
        Assert.False(looked.FolderExists(@"C:\g\Gone"));
    }

    [Fact]
    public void Stopped_it_hands_back_nothing_and_looks_no_further()
    {
        ADisk disk = new() { SaysHowFar = true };
        disk.Holds(@"C:\g\Celeste", ("setup_celeste.exe", 10), ("a.bin", 1), ("b.bin", 1));
        disk.Holds(@"C:\g\Gothic", ("setup_gothic.exe", 10));

        using CancellationTokenSource stop = new();
        LookingThroughAFolder looking = new(disk);
        disk.AfterEachFile = () =>
        {
            if (looking.FilesSoFar == 2)
            {
                stop.Cancel();
            }
        };

        Assert.Null(looking.Through([@"C:\g\Celeste", @"C:\g\Gothic"], stop.Token));
        Assert.Equal(2, looking.FilesSoFar);
        Assert.Equal([@"C:\g\Celeste"], disk.Walked);

        // And stopped before it began, between two folders as much as inside one.
        ADisk quiet = new();
        quiet.Holds(@"C:\g\Celeste", ("setup_celeste.exe", 10));

        Assert.Null(new LookingThroughAFolder(new ADiskThatOnlyLists(quiet)).Through([@"C:\g\Celeste"], stop.Token));
        Assert.Empty(quiet.Walked);
    }

    [Theory]
    [InlineData(@"C:\GOG Games", 0, 0, "Looking through GOG Games. 0 files so far.")]
    [InlineData(@"C:\GOG Games\", 1, 1, "Looking through GOG Games. 1 file so far.")]
    [InlineData(@"C:\GOG Games", 12345, 2, "Looking through GOG Games. 12,345 files so far, 2 seconds.")]
    [InlineData(@"D:\", 911949, 119, @"Looking through D:. 911,949 files so far, 119 seconds.")]
    [InlineData(@"D:\", 911949, 120, @"Looking through D:. 911,949 files so far, 2 minutes.")]
    [InlineData(@"D:\", 911949, 185, @"Looking through D:. 911,949 files so far, 3 minutes.")]
    [InlineData("", 3, 0, "Looking through the folder. 3 files so far.")]
    public void The_wait_is_said_by_the_folders_name_the_files_so_far_and_how_long(string folder, int files, int seconds, string said)
    {
        Assert.Equal(said, LookingThroughAFolder.InWords(folder, files, seconds));
    }

    // -------------------------------------------------- what was found, kept

    [Fact]
    public void What_was_looked_through_is_not_walked_again_and_nor_is_any_folder_inside_it()
    {
        ADisk disk = new() { SaysHowFar = true };
        disk.Holds(@"C:\downloads", ("notes.txt", 1));
        disk.Holds(@"C:\downloads\Gothic", ("setup_gothic.exe", 10), ("a.bin", 2));
        disk.Holds(@"C:\downloads\Gothic 2", ("setup_gothic_2.exe", 20));
        disk.Holds(@"C:\downloads\Gothic\Extras", ("map.pdf", 3));
        disk.Holds(@"C:\elsewhere", ("setup_other.exe", 5));

        IFileSystem looked = new LookingThroughAFolder(disk).Through([@"C:\downloads"], CancellationToken.None)!;
        disk.Walked.Clear();

        // The folder itself, however it is spelled.
        Assert.Equal(5, looked.List(@"C:\downloads").Files.Count);
        Assert.Equal(5, looked.List(@"c:\DOWNLOADS\").Files.Count);

        // A game inside it: only its own files, named from its own top, and
        // not those of the folder beside it whose name begins the same.
        FolderListing gothic = looked.List(@"C:\downloads\Gothic");

        Assert.Equal(@"C:\downloads\Gothic", gothic.Path);
        Assert.Equal(
            [@"Extras\map.pdf", "a.bin", "setup_gothic.exe"],
            gothic.Files.Select(file => file.RelativePath).OrderBy(each => each, StringComparer.Ordinal));
        Assert.Equal(15, gothic.Bytes);
        Assert.Equal(["setup_gothic_2.exe"], looked.List(@"C:\downloads\Gothic 2\").Files.Select(file => file.RelativePath));
        Assert.Equal(["map.pdf"], looked.List(@"C:\downloads\Gothic\Extras").Files.Select(file => file.RelativePath));

        Assert.Empty(disk.Walked);

        // Anything else is asked of the disk, as it always was.
        Assert.Equal(["setup_other.exe"], looked.List(@"C:\elsewhere").Files.Select(file => file.RelativePath));
        Assert.Equal([@"C:\elsewhere"], disk.Walked);
    }

    [Fact]
    public void A_whole_drive_looked_through_answers_for_every_folder_on_it()
    {
        // A root keeps its separator, and "D:" alone is somewhere else.
        TheListingsAlreadyMade looked = new(
            new ADisk(),
            [new FolderListing(@"D:\", [new ListedFile(@"Games\Gothic\setup_gothic.exe", 10), new ListedFile("pagefile.sys", 99)])]);

        Assert.Equal(2, looked.List(@"D:\").Files.Count);
        Assert.Equal([@"Gothic\setup_gothic.exe"], looked.List(@"D:\Games").Files.Select(file => file.RelativePath));
        Assert.Equal(["setup_gothic.exe"], looked.List(@"D:\Games\Gothic").Files.Select(file => file.RelativePath));
        Assert.Equal(@"D:\Games\Gothic", looked.List(@"D:\Games\Gothic\").Path);
    }

    [Fact]
    public void Everything_but_a_listing_is_the_real_disks_to_answer()
    {
        ADisk disk = new() { Text = "what the file says", Room = 123 };
        disk.Holds(@"C:\g\Celeste", ("setup_celeste.exe", 10));

        TheListingsAlreadyMade looked = new(disk, []);

        Assert.True(looked.FolderExists(@"C:\g\Celeste"));
        Assert.False(looked.FolderExists(@"C:\g\Gone"));
        Assert.False(looked.FileExists(@"C:\g\Celeste\gone.txt"));
        Assert.Equal("what the file says", looked.ReadText(@"C:\g\Celeste\readme.txt"));
        Assert.Equal(123, looked.RoomAt(@"C:\g"));
        Assert.Equal(@"C:\g\Celeste", looked.ListHere(@"C:\g\Celeste").Path);
        Assert.Equal(1, disk.ListedHere);
    }

    // ----------------------------------------------- and taken on from there

    [Fact]
    public void A_folder_of_games_is_walked_once_however_many_games_it_is_taken_apart_into()
    {
        ADisk disk = new() { SaysHowFar = true };
        disk.Holds(@"C:\downloads");
        disk.Holds(@"C:\downloads\Celeste", ("setup_celeste.exe", 10));
        disk.Holds(@"C:\downloads\Gothic", ("setup_gothic.exe", 10));
        disk.Holds(@"C:\downloads\Arcanum", ("setup_arcanum.exe", 10));

        // As it was: the folder, and then each game in it over again.
        List<Step> before = [.. Taking(disk).From([@"C:\downloads"], Separately)];
        Assert.Equal(4, disk.Walked.Count);
        disk.Walked.Clear();

        IFileSystem looked = new LookingThroughAFolder(disk).Through([@"C:\downloads"], CancellationToken.None)!;
        List<Step> after = [.. Taking(looked).From([@"C:\downloads"], Separately)];

        Assert.Equal([@"C:\downloads"], disk.Walked);
        Assert.Equal(
            before.OfType<Step.PutItOn>().Select(step => step.Game.Name),
            after.OfType<Step.PutItOn>().Select(step => step.Game.Name));
        Assert.Equal(3, after.OfType<Step.PutItOn>().Count());
    }

    [Fact]
    public void A_game_is_found_however_deep_it_sits_in_the_folder_somebody_chose()
    {
        // Three folders down was the limit until 14 December 2026, and a
        // game below it was left out without a word.
        ADisk disk = new();
        disk.Holds(@"C:\everything\old\gog\rpg\Gothic", ("setup_gothic.exe", 10));
        disk.Holds(@"C:\everything\new\Celeste", ("setup_celeste.exe", 10));

        List<Step> steps = [.. Taking(disk).From([@"C:\everything"], Separately)];

        Assert.Equal(
            ["Celeste", "Gothic"],
            steps.OfType<Step.PutItOn>().Select(step => step.Game.Name).OrderBy(each => each, StringComparer.Ordinal));
    }

    private static TakingFoldersOn.TheQuestions Separately { get; } =
        TakingFoldersOn.TheQuestions.NobodyIsAsked with { AddingThemSeparately = (folder, inside, loose, noGames) => true };

    private static TakingFoldersOn Taking(IFileSystem disk) =>
        new(disk, GameFolderReader.InTheUsualOrder(new NoFactsToRead()));

    private sealed class NoFactsToRead : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }

    // ------------------------------------------------------------ the window

    private static XElement Markup(string file) =>
        XDocument.Load(Repository.File("src", "DiscWright.App", file)).Root!;

    private static string Behind(string file) =>
        File.ReadAllText(Repository.File("src", "DiscWright.App", file)).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void The_main_window_looks_through_what_was_added_before_it_takes_any_of_it_on()
    {
        Assert.Contains(
            "in LookingThrough.Through(TheWindow, Disk, [.. folders]) is IFileSystem looked ? new TakingFoldersOn(looked, Reader).From(folders, asking, Screen.Adding.IsOnAlready) : [])",
            Behind("TheListOfGames.xaml.cs"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_looking_is_away_from_the_window_and_the_wait_is_shown_only_once_it_is_noticed()
    {
        string behind = Behind("LookingThrough.xaml.cs");

        Assert.Contains("Task<IFileSystem?> going = Task.Run(() => looking.Through(folders, stop.Token));", behind, StringComparison.Ordinal);
        Assert.Contains("TheWaitNobodyNotices = TimeSpan.FromMilliseconds(600);", behind, StringComparison.Ordinal);
        Assert.Contains("if (!going.Wait(TheWaitNobodyNotices))", behind, StringComparison.Ordinal);
        Assert.Contains("return going.GetAwaiter().GetResult();", behind, StringComparison.Ordinal);

        // Shut by itself the moment the looking is over, and saying how far until then.
        Assert.Contains("if (_going.IsCompleted)\n        {\n            _everySoOften.Stop();\n            Close();\n            return;\n        }", behind, StringComparison.Ordinal);
        Assert.Contains("HowFar.Text = _looking.InWords((int)_since.Elapsed.TotalSeconds);", behind, StringComparison.Ordinal);

        // A window not shown yet cannot own another.
        Assert.Contains("if (owner.IsVisible)\n            {\n                waiting.Owner = owner;\n            }", behind, StringComparison.Ordinal);
    }

    [Fact]
    public void Stop_the_cross_and_Esc_all_stop_it_and_none_leaves_it_looking_behind_the_window()
    {
        XElement window = Markup("LookingThrough.xaml");
        string behind = Behind("LookingThrough.xaml.cs");

        XElement stop = Assert.Single(window.Descendants(), each => each.Name.LocalName == "Button");

        Assert.Equal("Stop", (string?)stop.Attribute("Content"));
        Assert.Equal("Stop", (string?)stop.Attribute("Click"));
        Assert.Equal("True", (string?)stop.Attribute("IsCancel"));
        Assert.Equal("StopIfItIsStillLooking", (string?)window.Attribute("Closing"));

        Assert.Contains("private void Stop(object sender, RoutedEventArgs e) => _stop.Cancel();", behind, StringComparison.Ordinal);
        Assert.Contains("if (!_going.IsCompleted)\n        {\n            _stop.Cancel();\n        }", behind, StringComparison.Ordinal);

        // How far it is, read out when it changes, and what stopping costs.
        XElement howFar = Assert.Single(window.Descendants(), each => (string?)each.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")) == "HowFar");
        Assert.Equal("Polite", (string?)howFar.Attribute("AutomationProperties.LiveSetting"));
        Assert.Contains(window.Descendants(), each => ((string?)each.Attribute("Text") ?? string.Empty).Contains("Stopping adds nothing", StringComparison.Ordinal));
    }

    /// <summary>A disk that lists and cannot say how far it has got, as every disk in the other tests is.</summary>
    private sealed class ADiskThatOnlyLists(ADisk disk) : IFileSystem
    {
        public bool FolderExists(string path) => disk.FolderExists(path);

        public FolderListing List(string path) => disk.List(path);
    }

    /// <summary>A disk of folders, that writes down each one it walks and can say how far it is.</summary>
    private sealed class ADisk : IFileSystem, IListAFolderWhileSomebodyWaits
    {
        private readonly Dictionary<string, List<ListedFile>> _folders = new(StringComparer.OrdinalIgnoreCase);

        public bool SaysHowFar { get; init; }

        public string? Text { get; init; }

        public long? Room { get; init; }

        public Action? AfterEachFile { get; set; }

        public List<string> Walked { get; } = [];

        public int ListedHere { get; private set; }

        public void Holds(string path, params (string Name, long Bytes)[] files) =>
            _folders[path.TrimEnd('\\')] = [.. files.Select(each => new ListedFile(each.Name, each.Bytes))];

        public bool FolderExists(string path) => _folders.ContainsKey(path.TrimEnd('\\'));

        public bool FileExists(string path) => false;

        public string? ReadText(string path) => Text;

        public long? RoomAt(string folder) => Room;

        public FolderListing ListHere(string path)
        {
            ListedHere++;
            return new FolderListing(path, []);
        }

        public FolderListing List(string path)
        {
            path = path.TrimEnd('\\');
            Walked.Add(path);

            List<ListedFile> all = [.. _folders.TryGetValue(path, out List<ListedFile>? found) ? found : []];

            foreach ((string folder, List<ListedFile> files) in _folders)
            {
                if (folder.Length > path.Length && folder.StartsWith(path + @"\", StringComparison.OrdinalIgnoreCase))
                {
                    string under = folder[(path.Length + 1)..];

                    all.AddRange(files.Select(each => new ListedFile(APath.Combine(under, each.RelativePath), each.Bytes)));
                }
            }

            return new FolderListing(path, all);
        }

        public FolderListing List(string path, Action<int> filesSoFar, CancellationToken whenToStop)
        {
            if (!SaysHowFar)
            {
                throw new InvalidOperationException("This disk was not to be asked how far it is.");
            }

            whenToStop.ThrowIfCancellationRequested();

            FolderListing all = List(path);

            for (int at = 0; at < all.Files.Count; at++)
            {
                whenToStop.ThrowIfCancellationRequested();
                filesSoFar(at + 1);
                AfterEachFile?.Invoke();
            }

            return all;
        }
    }
}
