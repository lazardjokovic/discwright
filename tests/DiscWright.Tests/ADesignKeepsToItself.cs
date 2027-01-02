using System.Text.RegularExpressions;

using DiscWright.Machine;
using DiscWright.Platform;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A menu's design is one feature, and it stays in the files that are about it.
/// </summary>
/// <remarks>
/// The owner, 6 December 2026: "it's really important that the code stays
/// clean and easily maintainable. parts like drag/dropping and creating the
/// actual menu and stuff like burning / disc splitting etc should not affect
/// each other when some of them are changed". These hold that to account.
/// </remarks>
public sealed class ADesignKeepsToItself : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwkeeps_" + Guid.NewGuid().ToString("N")[..8]);

    public ADesignKeepsToItself() => Directory.CreateDirectory(_folder);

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

    /// <summary>
    /// Every file of the program that may know what a design is. Adding one
    /// is a decision: say here why it has to know.
    /// </summary>
    private static readonly string[] WhoMayKnow =
    [
        // What a design is, and how it is written down.
        @"DiscWright.Core\MenuDesign.cs",

        // A project keeps one, and a project file reads and writes it.
        @"DiscWright.Core\DiscProject.cs",
        @"DiscWright.Core\AProjectFile.cs",
        @"DiscWright.Core\TheProjectAsJson.cs",

        // A whole menu kept as a file of its own is read into one, with the
        // arranging page's rules for what its pictures may be called.
        @"DiscWright.Core\ATemplateFile.cs",

        // A look kept as a file carries one, and puts it back on a disc
        // through the same door the arranging page's does.
        @"DiscWright.Core\ALookFile.cs",
        @"DiscWright.ViewModels\Areas\KeepingALook\KeepingALook.cs",
        @"DiscWright.ViewModels\ALookOnTheScreen.cs",

        // The look greys the layout choices that arranging took over.
        @"DiscWright.ViewModels\Areas\TheMenusLook\TheMenusLook.cs",

        // The settings of one row each, which the design is tidied, read and
        // written by.
        @"DiscWright.Core\DesignRow.cs",

        // One game's screen laid out for that game alone, which is part of one.
        @"DiscWright.Core\DesignOfAGame.cs",

        // Its pictures are copied onto the disc, and take room there.
        @"DiscWright.Core\Staging\CopyTheDesignStep.cs",
        @"DiscWright.Core\DiscOverhead.cs",

        // Asked whether every file is still there, its pictures are looked for.
        @"DiscWright.Core\WhatIsStillThere.cs",

        // The two lists of steps a disc and a preview are made by.
        @"DiscWright.Staging\DiscBuilder.cs",
        @"DiscWright.Staging\APreviewOfTheMenu.cs",

        // The menu's page is written with it.
        @"DiscWright.Menu\MenuWriter.cs",
        @"DiscWright.Menu\WriteTheMenuStep.cs",

        // The screen takes what was arranged, and the window names its file.
        @"DiscWright.ViewModels\MakeADisc.cs",
        @"DiscWright.App\MainWindow.xaml.cs",
        @"DiscWright.LinuxApp\SeeingAndArranging.cs"
    ];

    private static readonly Regex KnowsADesign = new(
        @"\bMenuDesign\b|\bDesign(Panel|Buttons|Corner|Place|Picture|Align)\b|\b(Options\.Design|DesignOnTheDisc)\b|\bCopyTheDesignStep\b",
        RegexOptions.Compiled);

    /// <summary>The list above is written with Windows' slashes.</summary>
    private static string AsWindowsWritesIt(string path) => path.Replace('/', '\\');

    private static IEnumerable<string> TheProgramsOwnFiles() =>
        Directory.EnumerateFiles(Repository.File("src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !AsWindowsWritesIt(file).Contains(@"\obj\", StringComparison.OrdinalIgnoreCase) && !AsWindowsWritesIt(file).Contains(@"\bin\", StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void Only_the_files_that_are_about_a_design_know_what_one_is()
    {
        string root = Repository.File("src") + Path.DirectorySeparatorChar;

        string[] know = [.. TheProgramsOwnFiles()
            .Where(file => KnowsADesign.IsMatch(File.ReadAllText(file)))
            .Select(file => AsWindowsWritesIt(file[root.Length..]))
            .Order(StringComparer.Ordinal)];

        Assert.Equal(WhoMayKnow.Order(StringComparer.Ordinal), know);
    }

    [Theory]
    [InlineData("DiscWright.Burning")]
    [InlineData("DiscWright.Imaging")]
    public void Burning_and_making_an_image_have_never_heard_of_a_design(string project)
    {
        // Not the types, and not the word either: a disc is burned and an
        // image made from a folder of files, whatever menu is in it.
        foreach (string file in TheProgramsOwnFiles().Where(file => file.Contains(@"\" + project + @"\", StringComparison.Ordinal)))
        {
            Assert.DoesNotMatch(new Regex(@"(?i)design"), File.ReadAllText(file));
        }
    }

    [Fact]
    public void What_splits_a_disc_across_a_set_has_never_heard_of_a_design()
    {
        foreach (string name in new[] { "DiscPlanner.cs", "DiscLayout.cs", "ImagePlan.cs", "PlanFile.cs", "PlanRequest.cs", "KeptPart.cs", "SetManifest.cs", "TheSetSoFar.cs" })
        {
            Assert.DoesNotMatch(new Regex(@"(?i)design"), File.ReadAllText(Repository.File("src", "DiscWright.Core", name)));
        }
    }

    [Fact]
    public void What_arranges_is_never_asked_for_by_the_menus_own_script_or_by_a_designs()
    {
        // editor.js is never on a disc, so nothing a disc carries may lean on it.
        string[] declared = [.. Regex.Matches(DiscWright.Menu.MenuWriter.TheScriptThatArranges(), @"(?m)^function (\w+)\(").Select(found => found.Groups[1].Value)];

        Assert.Contains("startArranging", declared);

        foreach (string script in new[] { DiscWright.Menu.MenuWriter.MenuScript(), DiscWright.Menu.MenuWriter.TheScriptOfADesign() })
        {
            foreach (string name in declared)
            {
                Assert.DoesNotMatch(new Regex(@"\b" + name + @"\("), script);
            }
        }
    }

    // ------------------------------------------------ following what is arranged

    [Fact]
    public void What_the_page_saved_is_handed_on_once_and_again_only_when_it_changes()
    {
        List<string> taken = [];
        WhatIsBeingArranged following = new(taken.Add);
        string file = Path.Combine(_folder, "design.json");

        following.Follow(file);
        following.Look();
        Assert.Empty(taken);

        File.WriteAllText(file, "one");
        following.Look();
        following.Look();
        Assert.Equal(["one"], taken);

        File.WriteAllText(file, "two");
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(5));
        following.Look();
        Assert.Equal(["one", "two"], taken);
    }

    [Fact]
    public void Stopping_takes_one_last_look_and_then_no_more()
    {
        List<string> taken = [];
        WhatIsBeingArranged following = new(taken.Add);
        string file = Path.Combine(_folder, "design.json");

        following.Follow(file);
        File.WriteAllText(file, "last");
        following.Stop();

        Assert.Equal(["last"], taken);
        Assert.False(following.IsFollowing);

        File.WriteAllText(file, "after");
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(5));
        following.Look();
        Assert.Equal(["last"], taken);
    }

    [Fact]
    public void Following_another_file_takes_what_the_first_held_before_it_is_let_go()
    {
        // The next preview empties the folder the first file is in.
        List<string> taken = [];
        WhatIsBeingArranged following = new(taken.Add);
        string first = Path.Combine(_folder, "first.json"), second = Path.Combine(_folder, "second.json");

        following.Follow(first);
        File.WriteAllText(first, "from the first");
        following.Follow(second);

        Assert.Equal(["from the first"], taken);

        File.WriteAllText(second, "from the second");
        following.Look();
        Assert.Equal(["from the first", "from the second"], taken);
    }

    [Fact]
    public void A_file_held_by_the_page_is_left_for_the_next_look()
    {
        List<string> taken = [];
        WhatIsBeingArranged following = new(taken.Add);
        string file = Path.Combine(_folder, "design.json");

        File.WriteAllText(file, "held");
        following.Follow(file);

        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            following.Look();
            Assert.Empty(taken);
        }

        following.Look();
        Assert.Equal(["held"], taken);
    }
}
