using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>The one folder of DiscWright's own, and that nothing asks for it another way.</summary>
public class WhereTheNotesAreKept
{
    [Fact]
    public void One_folder_called_DiscWright_among_this_users_own_things()
    {
        string ofEveryProgram = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);

        Assert.True(Path.IsPathFullyQualified(WhatDiscWrightKeeps.Folder), WhatDiscWrightKeeps.Folder);
        Assert.Equal(Path.Combine(ofEveryProgram, "DiscWright"), WhatDiscWrightKeeps.Folder);
        Assert.Equal(Path.Combine(ofEveryProgram, "DiscWright", "Looks"), LooksAsFiles.WhereLooksAreUsed);
        Assert.Equal(Path.Combine(ofEveryProgram, "DiscWright", "logs"), TheLogOnDisk.ForThisUser());
    }

    /// <summary>The plain question has no answer where the folder is not there yet, and then a note goes anywhere.</summary>
    [Fact]
    public void Nothing_asks_for_that_folder_but_the_one_place_that_asks_rightly()
    {
        string[] asking = [.. Directory
            .EnumerateFiles(Repository.File("src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("SpecialFolder.LocalApplicationData", StringComparison.Ordinal))
            .Select(file => Path.GetFileName(file))];

        Assert.Equal(["WhatDiscWrightKeeps.cs"], asking);
    }

    [Fact]
    public void Each_note_is_a_file_of_its_own_and_comes_back_and_one_that_cannot_be_kept_is_only_forgotten()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dwnotes_" + Guid.NewGuid().ToString("N")[..8]);

        try
        {
            string made = Path.Combine(folder, "not", "there yet");
            new ANoteAboutTheBlanks(made).Keep("12 DVD");
            new ANoteAboutTheLook(made).Keep("dark");
            new ANoteOfBeingTold(made).Keep("yes");
            new ANoteOfTheGuide(made).Keep("answered");
            new ANoteOfTheVersion(made).Keep("2.6.0");

            Assert.Equal(5, Directory.GetFiles(made).Length);
            Assert.Equal("12 DVD", new ANoteAboutTheBlanks(made).Recalled());
            Assert.Equal("dark", new ANoteAboutTheLook(made).Recalled());
            Assert.Equal("yes", new ANoteOfBeingTold(made).Recalled());
            Assert.Equal("answered", new ANoteOfTheGuide(made).Recalled());
            Assert.Equal("2.6.0", new ANoteOfTheVersion(made).Recalled());

            // A file where the folder would be: nothing can be kept there.
            string blocked = Path.Combine(folder, "a file");
            File.WriteAllText(blocked, string.Empty);
            new ANoteAboutTheBlanks(blocked).Keep("12 DVD");
            new ANoteAboutTheLook(blocked).Keep("dark");
            new ANoteOfBeingTold(blocked).Keep("yes");
            new ANoteOfTheGuide(blocked).Keep("answered");
            new ANoteOfTheVersion(blocked).Keep("2.6.0");
            new TheLogOnDisk(Path.Combine(blocked, "logs")).Write("a line");

            Assert.Null(new ANoteAboutTheLook(blocked).Recalled());
            Assert.Equal(string.Empty, File.ReadAllText(blocked));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
