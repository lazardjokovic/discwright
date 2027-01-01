using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// A folder's files come in the order a Windows disk gives them, on a disk
/// that sorts nothing too, because that order is the order on the disc.
/// </summary>
public sealed class AFolderComesInOneOrder : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("dworder_").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void The_folders_own_files_come_first_then_a_level_at_a_time_each_by_name()
    {
        string[] wanted =
        [
            "a.bin", "B.bin", "ca.bin", "c_1.bin", "setup-1.bin", "setup-10.bin", "setup-2.bin", "setup.exe", "é.bin",
            @"Data\z.bin", @"maps\a.bin", @"maps\b.bin",
            @"Data\music\one.ogg", @"maps\deep\one.bin"
        ];

        // Every one of these orders is one a disk may hand back.
        for (int seed = 0; seed < 50; seed++)
        {
            List<ListedFile> files = [.. wanted.Select(path => new ListedFile(path, 1))];
            new Random(seed).Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(files));
            files.Sort(InWindowsOrder.Comparer);

            Assert.Equal(wanted, files.Select(file => file.RelativePath));
        }
    }

    [Fact]
    public void Two_names_that_differ_only_by_capitals_always_come_the_same_way_round()
    {
        ListedFile capital = new("Setup.exe", 1), small = new("setup.exe", 1);

        Assert.True(InWindowsOrder.Comparer.Compare(capital, small) < 0);
        Assert.True(InWindowsOrder.Comparer.Compare(small, capital) > 0);
        Assert.Equal(0, InWindowsOrder.Comparer.Compare(small, small));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_real_folder_comes_back_in_that_order_whatever_order_it_was_filled_in(bool forwards)
    {
        string[] names = [.. Enumerable.Range(0, 60).Select(number => $"{(char)('a' + (number * 7 % 26))}{number}.bin")];

        foreach (string name in forwards ? names : names.Reverse())
        {
            File.WriteAllText(Path.Combine(_root, name), name);
        }

        string[] listed = [.. new WindowsFileSystem().List(_root).Files.Select(file => file.Name)];

        Assert.Equal(names.Order(StringComparer.OrdinalIgnoreCase), listed);
    }
}
