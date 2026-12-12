using System.Collections;
using DiscWright.Core;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// Planning a disc reads each game's files a fixed number of times, however
/// many files there are.
/// </summary>
/// <remarks>
/// <para>
/// The plan is made again on every tick and every change of setting. Where a
/// file goes on the disc was worked out once per file, and working it out read
/// every file of the game, so planning a folder of n files read n times n
/// files: a desktop of 16,000 small files took 36 seconds for each untick.
/// xniwo, discwright#98, 12 December 2026: the window hung for seconds with
/// hundreds of files on it.
/// </para>
/// <para>
/// Counted rather than timed, because a timing decides on the runner's mood.
/// </para>
/// </remarks>
public class PlanningAFolderOfManyFiles
{
    private const long MB = 1024 * 1024;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reads_the_files_as_often_for_two_thousand_as_for_twenty(bool twoGamesOnASet)
    {
        int few = ReadsToPlan(20, twoGamesOnASet);
        int many = ReadsToPlan(2000, twoGamesOnASet);

        Assert.Equal(few, many);
    }

    [Fact]
    public void Still_puts_every_file_where_it_was_put()
    {
        // Two games, so each has a folder of its own on the disc.
        GameFolder first = AFolder(@"C:\games\One", "One", 3);
        GameFolder second = AFolder(@"C:\games\Two", "Two", 2);
        DiscProject project = new("TWO", [first, second], new DiscOptions());

        PlannedBuild planned = Assert.IsType<Outcome<PlannedBuild>.Ok>(
            WhatWouldBeMade.For(project, new Medium("TEST", "a test disc", 100 * MB), _ => 0)).Value;

        string[] where = [.. planned.Outputs.Single().Layout.Discs.SelectMany(disc => disc.Files).Select(file => file.RelativePath).Order(StringComparer.Ordinal)];

        Assert.Equal(
            [
                OnTheDisc.FolderFor(1, first, 2) + (char)92 + "note 0.txt",
                OnTheDisc.FolderFor(1, first, 2) + (char)92 + "note 1.txt",
                OnTheDisc.FolderFor(1, first, 2) + (char)92 + "note 2.txt",
                OnTheDisc.FolderFor(2, second, 2) + (char)92 + "note 0.txt",
                OnTheDisc.FolderFor(2, second, 2) + (char)92 + "note 1.txt"
            ],
            where);
    }

    private static int ReadsToPlan(int files, bool twoGamesOnASet)
    {
        CountedFiles counted = new([.. Enumerable.Range(0, files).Select(at => new ListedFile($"note {at}.txt", MB))]);
        GameFolder game = new(@"C:\Desk", GameKind.FilesOnly, "Desk", "Desk", null, counted, [], null);

        // The cost was only ever on a disc of one game, because only a game
        // alone reads its own files to choose its folder: on a disc of
        // several, each game's folder is its name. The set is asked for
        // anyway, as a guard on the road it plans by: two games that will
        // not share one disc. It passed before the fix too.
        DiscProject project = twoGamesOnASet
            ? new("DESK", [game, game with { Path = @"C:\Desk2", Name = "Desk 2", MatchName = "Desk 2" }], new DiscOptions())
            : new("DESK", [game], new DiscOptions());
        long disc = twoGamesOnASet ? files * MB * 3 / 2 : files * MB * 4;

        counted.Reads = 0;
        PlannedBuild planned = Assert.IsType<Outcome<PlannedBuild>.Ok>(
            WhatWouldBeMade.For(project, new Medium("TEST", "a test disc", disc), _ => 0)).Value;

        // The road meant: one disc, or one set of two discs both games share.
        Assert.Equal(twoGamesOnASet ? 2 : 1, planned.Outputs.Single().Layout.Discs.Count);

        return counted.Reads;
    }

    private static GameFolder AFolder(string path, string name, int files) =>
        new(path, GameKind.FilesOnly, name, name, null, [.. Enumerable.Range(0, files).Select(at => new ListedFile($"note {at}.txt", 20))], [], null);

    /// <summary>A list of files that counts how often it is read from the start.</summary>
    private sealed class CountedFiles(List<ListedFile> files) : IReadOnlyList<ListedFile>
    {
        public int Reads { get; set; }

        public ListedFile this[int index] => files[index];

        public int Count => files.Count;

        public IEnumerator<ListedFile> GetEnumerator()
        {
            Reads++;
            return files.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
