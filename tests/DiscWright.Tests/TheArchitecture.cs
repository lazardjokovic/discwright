using System.Text.RegularExpressions;
using System.Xml.Linq;

using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The one rule, guarded rather than remembered: arrows point inward, and the
/// middle points at nothing.
/// </summary>
/// <remarks>
/// These read the project files rather than the compiled assemblies, on
/// purpose. <c>Assembly.GetReferencedAssemblies</c> lists only the references
/// the compiler actually needed, so a project could reference another, use
/// nothing from it yet, and pass. A dependency that exists on paper is already
/// a dependency, and it is the one somebody will use next week.
/// </remarks>
public class TheArchitecture
{
    /// <summary>
    /// What each project under src is allowed to reference. The window is not
    /// in here because it may reference everything; it has its own test below.
    /// </summary>
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        ["DiscWright.Core"] = [],
        // Staging may reach the Menu, and only Staging may. It is the one
        // place that assembles a whole disc, and a menu is one of the things on
        // a disc. The alternative was the builder living in Core and Core
        // reaching for Menu, which is the rule this whole file exists to stop.
        // Written down here because the test is where somebody will meet it.
        ["DiscWright.Staging"] = ["DiscWright.Core", "DiscWright.Menu"],
        ["DiscWright.Menu"] = ["DiscWright.Core"],

        // What a machine answers the same on every system, and so what both
        // Platform and the Linux edges may lean on. Never the other way round.
        ["DiscWright.Machine"] = ["DiscWright.Core"],
        ["DiscWright.Platform"] = ["DiscWright.Core", "DiscWright.Machine"],
        ["DiscWright.Linux"] = ["DiscWright.Core", "DiscWright.Machine"],
        ["DiscWright.Imaging"] = ["DiscWright.Core", "DiscWright.Machine"],
        ["DiscWright.Burning"] = ["DiscWright.Core"],

        // The view models are everything the window knows and can do, with no
        // window in them. They reach Staging because that is what they ask
        // "what would this make", and nothing further: there is deliberately
        // no WPF, no Windows and no Platform here, so they can be tested with
        // no machine and so the choice of window framework stays cheap to
        // change.
        ["DiscWright.ViewModels"] = ["DiscWright.Staging"],

        // The Linux window, which could reach Platform by mistake and then be
        // no window for Linux at all.
        ["DiscWright.LinuxApp"] = ["DiscWright.Linux", "DiscWright.Machine", "DiscWright.ViewModels"]

        // The window reaches Imaging and Platform as well, which is the whole
        // of its job: it is the one place that knows the real answers are
        // Windows ones. It is not in this list because nothing may reference
        // IT, and that has a test of its own below.
    };

    [Fact]
    public void Core_references_nothing_of_ours()
    {
        string[] references = ReferencesOf(ProjectFile("DiscWright.Core"));

        Assert.True(
            references.Length == 0,
            "Core must reference nothing of ours, and now references: " + string.Join(", ", references));
    }

    [Fact]
    public void Core_is_not_tied_to_Windows()
    {
        string? framework = TargetFrameworkOf(ProjectFile("DiscWright.Core"));

        // Not merely a convention. On net10.0 the compiler cannot see a Windows
        // API at all, so the rule holds even when nobody is looking at the test.
        Assert.True(
            framework == "net10.0",
            $"Core must target net10.0 so a Windows API is out of its reach, and it targets {framework}.");
    }

    [Theory]
    [InlineData("DiscWright.Core")]
    [InlineData("DiscWright.Staging")]
    [InlineData("DiscWright.Menu")]
    [InlineData("DiscWright.ViewModels")]
    public void What_both_systems_share_takes_no_path_apart_the_way_this_machine_would(string project)
    {
        // .NET's Path answers for the machine it runs on, and these handle
        // paths of both: a project from Windows opened on Linux, and a place
        // on a disc, which is always Windows'. It is right on the system it
        // was written on and wrong on the other without a word, so it is not
        // for anybody to remember. APath reads each as its own system does.
        Regex theMachines = new(@"(?<![\w.])(System\.IO\.)?Path\.(Combine|Join|Get\w+|ChangeExtension|Is\w+|TrimEndingDirectorySeparator|EndsIn\w+|\w*SeparatorChar)\b");
        string[] files =
        [
            .. Directory
                .EnumerateFiles(Path.Combine(Repository.Root(), "src", project), "*.cs", SearchOption.AllDirectories)
                .Where(file => !Path.GetRelativePath(Repository.Root(), file).Split('/', '\\').Contains("obj"))
        ];

        Assert.True(files.Length > 3, $"Only {files.Length} files were read in {project}.");

        string[] wrong =
        [
            .. files.SelectMany(file => File.ReadAllLines(file)
                .Select((line, at) => (Line: line, Number: at + 1))
                .Where(each => !each.Line.TrimStart().StartsWith("//", StringComparison.Ordinal) && theMachines.IsMatch(each.Line))
                .Select(each => $"{Path.GetFileName(file)}:{each.Number}"))
        ];

        Assert.True(wrong.Length == 0, "These use .NET's Path where APath belongs: " + string.Join(", ", wrong));
    }

    [Fact]
    public void Every_project_references_only_what_it_is_allowed_to()
    {
        List<string> wrong = [];

        foreach ((string project, string[] references) in ProjectsUnderSource())
        {
            if (!Allowed.TryGetValue(project, out string[]? allowed))
            {
                continue;
            }

            foreach (string reference in references.Except(allowed))
            {
                wrong.Add($"{project} -> {reference}");
            }
        }

        Assert.True(
            wrong.Count == 0,
            "These dependencies are not allowed by ARCHITECTURE.md: " + string.Join("; ", wrong));
    }

    [Fact]
    public void Nothing_references_the_window()
    {
        string[] offenders =
        [
            .. ProjectsUnderSource()
                .Where(project => project.References.Intersect(["DiscWright.App", "DiscWright.LinuxApp"]).Any())
                .Select(project => project.Project)
        ];

        Assert.True(
            offenders.Length == 0,
            "The window must be referenced by nothing, and is referenced by: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Every_project_in_the_tree_is_in_the_solution()
    {
        string? solutionFile = Repository.SolutionFile(Repository.Root());
        Assert.NotNull(solutionFile);

        string solution = File.ReadAllText(solutionFile);

        string[] missing =
        [
            .. Directory
                .EnumerateFiles(Repository.Root(), "DiscWright.*.csproj", SearchOption.AllDirectories)
                .Select(APath.GetFileName)
                .Where(name => name is not null && !solution.Contains(name, StringComparison.OrdinalIgnoreCase))
                .Select(name => name!)
        ];

        // A project outside the solution still builds on this machine and is
        // invisible in Visual Studio and to dotnet test, which is the worst of
        // both: it compiles for whoever wrote it and nobody else runs it.
        Assert.True(
            missing.Length == 0,
            "These projects are not in DiscWright.slnx: " + string.Join(", ", missing));
    }

    private static IEnumerable<(string Project, string[] References)> ProjectsUnderSource()
    {
        string source = APath.Combine(Repository.Root(), "src");

        foreach (string file in Directory.EnumerateFiles(source, "*.csproj", SearchOption.AllDirectories))
        {
            yield return (APath.GetFileNameWithoutExtension(file), ReferencesOf(file));
        }
    }

    private static string ProjectFile(string project) =>
        APath.Combine(Repository.Root(), "src", project, project + ".csproj");

    private static string[] ReferencesOf(string projectFile) =>
    [
        .. XDocument
            .Load(projectFile)
            .Descendants("ProjectReference")
            .Select(reference => (string?)reference.Attribute("Include"))
            .Where(include => include is not null)
            .Select(include => APath.GetFileNameWithoutExtension(include!))
            .Order()
    ];

    private static string? TargetFrameworkOf(string projectFile) =>
        XDocument.Load(projectFile).Descendants("TargetFramework").FirstOrDefault()?.Value;
}
