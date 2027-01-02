using DiscWright.Core;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// What the screen is told when it asks how big a folder is, over and over.
/// </summary>
public sealed class HowBigAThingIsToldToBe
{
    /// <summary>On Linux these are two folders, and the second was told the size of the first.</summary>
    [Fact]
    public void Two_folders_that_differ_only_in_their_capitals_are_two_and_each_is_looked_through_once()
    {
        ADiskOfFolders disk = new(new() { ["/games/Doom"] = 10, ["/games/DOOM"] = 700 });
        Func<string, long> howBig = HowBigAThingIs.On(disk);

        Assert.Equal([10, 700, 10, 700], disk.Twice.Select(howBig));
        Assert.Equal(["/games/Doom", "/games/DOOM"], disk.LookedThrough);
    }

    private sealed class ADiskOfFolders(Dictionary<string, long> folders) : IFileSystem
    {
        public IEnumerable<string> Twice => folders.Keys.Concat(folders.Keys);

        public List<string> LookedThrough { get; } = [];

        public bool FolderExists(string path) => folders.ContainsKey(path);

        public FolderListing List(string path)
        {
            LookedThrough.Add(path);

            return new FolderListing(path, [new ListedFile("a.bin", folders[path])]);
        }
    }
}
