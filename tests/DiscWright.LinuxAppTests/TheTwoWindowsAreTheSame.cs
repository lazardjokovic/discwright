using System.Xml.Linq;

using DiscWright.Tests;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The Linux window beside the Windows one, panel by panel: every control, its
/// name, its words, its tooltip, what it is bound to, and how it is laid out.
/// </summary>
/// <remarks>
/// Both are markup, so both are read as it. What is written differently only
/// because Avalonia spells it differently is turned into one spelling first.
/// Everything else that differs is in a list here with its reason, and a line
/// of a list that is not needed any more fails too.
/// </remarks>
public sealed class TheTwoWindowsAreTheSame
{
    /// <summary>The panels the Linux window has not got yet. It only gets shorter.</summary>
    private static readonly string[] StillToCome =
    [
        "BeforeItCloses",
        "BurnWithLink",
        "CheckTheFiles",
        "LooksThatComeWithIt",
        "MakeACoverLink",
        "NotWhereItWasLeft",
        "TheDiscItself",
        "TheFoot",
        "TheGuideBubble",
        "TheListOfGames",
        "ThePickedGamesOwn",
        "TheStickLine",
        "UndoAndRedo",
        "WhatElseGoesOnIt",
    ];

    /// <summary>Not panels: where the program starts, and its look, which TheLookOnLinux compares.</summary>
    private static readonly string[] NotPanels = ["App", "Look", "LookInTheDark"];

    /// <summary>What is on one of them only, and why. First which one has it.</summary>
    private static readonly Dictionary<string, (string OnlyOn, string What, string Why)[]> Different = new()
    {
        ["MainWindow"] =
        [
            ("Windows", "Window TheWindow: Loaded=ListenForDiscs", NotYet),
            .. OnlyOnWindows(NotYet, "TheListOfGames TheListOfGames", "", "Name=TheListOfGames", "Grid.Column=0"),
            .. OnlyOnWindows(NotYet, "TheDiscItself TheDiscItself", "", "Name=TheDiscItself", "Grid.Column=2"),
            .. OnlyOnWindows(NotYet, "TheFoot TheFoot", "", "Name=TheFoot", "Grid.Row=2", "Margin=0,18,0,0"),
        ],
        ["OneButtonForSeveralWindow"] =
        [
            ("Linux", "Button LeaveTheVersions: Click=LeaveThem", "In WPF a button that cancels shuts the window by itself."),
        ],
        ["TheTopLine"] =
        [
            ("Windows", "Button Appearance: ToolTip.Tip=Light, dark, or whatever Windows wears. Following Windows is the default.", ItsOwnName),
            ("Linux", "Button Appearance: ToolTip.Tip=Light, dark, or whatever the system wears. Following the system is the default.", ItsOwnName),
        ],
        ["WorthAsking"] =
        [
            .. OnlyOnWindows(EscInTheCode, "Window.CommandBindings", ""),
            .. OnlyOnWindows(EscInTheCode, "CommandBinding", "", "Command=Close", "Executed=ShutWithoutAnAnswer"),
            .. OnlyOnWindows(EscInTheCode, "Window.InputBindings", ""),
            .. OnlyOnWindows(EscInTheCode, "KeyBinding", "", "Key=Escape", "Command=Close"),
        ],
    };

    private const string NotYet = "Not built yet.";

    private const string ItsOwnName = "The look of the computer it runs on is meant, and that is not Windows here.";

    private const string EscInTheCode = "Avalonia has no command that closes a window. Esc is heard in the code beside it, and tested there.";

    private static IEnumerable<(string, string, string)> OnlyOnWindows(string why, string who, params string[] what) =>
        what.Select(each => ("Windows", each.Length == 0 ? who : $"{who}: {each}", why));

    public static TheoryData<string> ThePanels
    {
        get
        {
            return [.. Of("DiscWright.App", ".xaml").Except(NotPanels).Intersect(Of("DiscWright.LinuxApp", ".axaml")).Order()];
        }
    }

    [Fact]
    public void Every_panel_of_the_Windows_window_is_here_or_is_said_to_be_still_to_come()
    {
        Assert.Equal(
            StillToCome.Order(),
            Of("DiscWright.App", ".xaml").Except(NotPanels).Except(Of("DiscWright.LinuxApp", ".axaml")).Order());
    }

    [Theory]
    [MemberData(nameof(ThePanels))]
    public void A_panel_holds_the_same_on_both(string panel)
    {
        List<string> windows = Facts(Markup("DiscWright.App", panel + ".xaml"));
        List<string> linux = Facts(Markup("DiscWright.LinuxApp", panel + ".axaml"));
        Assert.NotEmpty(windows);

        string[] found = [.. Without(windows, linux).Select(each => "Windows | " + each), .. Without(linux, windows).Select(each => "Linux | " + each)];
        string[] known = [.. Different.GetValueOrDefault(panel, []).Select(each => $"{each.OnlyOn} | {each.What}")];

        string[] unknown = Without(found, known);
        string[] notNeeded = Without(known, found);

        Assert.True(
            unknown.Length == 0 && notNeeded.Length == 0,
            $"{panel} is not the same on both, and nothing says why:\n{string.Join("\n", unknown)}\n"
                + $"Listed as different and the same now:\n{string.Join("\n", notNeeded)}");
    }

    /// <summary>The order is the order Tab goes in and a screen reader reads in.</summary>
    [Theory]
    [MemberData(nameof(ThePanels))]
    public void Its_controls_come_in_the_same_order(string panel)
    {
        string[] windows = Names(Markup("DiscWright.App", panel + ".xaml"));
        string[] linux = Names(Markup("DiscWright.LinuxApp", panel + ".axaml"));

        Assert.Equal(windows.Where(linux.Contains), linux.Where(windows.Contains));
    }

    private static IEnumerable<string> Of(string project, string ending) =>
        Directory.EnumerateFiles(Path.GetDirectoryName(Repository.File("src", project, project + ".csproj"))!, "*" + ending)
            .Where(each => Path.GetExtension(each) == ending)
            .Select(each => Path.GetFileNameWithoutExtension(each));

    private static XElement Markup(string project, string file) => XDocument.Load(Repository.File("src", project, file)).Root!;

    private static string[] Names(XElement root) =>
        [.. root.DescendantsAndSelf().Select(each => (string?)each.Attribute("AutomationProperties.AutomationId")).OfType<string>()];

    /// <summary>One list less another, counting how often each is there.</summary>
    private static string[] Without(IEnumerable<string> these, IEnumerable<string> those)
    {
        List<string> left = [.. these];
        those.ToList().ForEach(each => left.Remove(each));

        return [.. left];
    }

    private static List<string> Facts(XElement root)
    {
        List<string> facts = [];
        Read(root, facts);

        return facts;
    }

    private static void Read(XElement element, List<string> facts)
    {
        // Another word for the same thing in Avalonia.
        string tag = element.Name.LocalName switch
        {
            "Style" => "ControlTheme",
            "HierarchicalDataTemplate" => "TreeDataTemplate",
            string other => other.Replace(".ItemContainerStyle", ".ItemContainerTheme", StringComparison.Ordinal),
        };
        string called = (string?)element.Attribute("AutomationProperties.AutomationId")
            ?? (string?)element.Attributes().FirstOrDefault(each => each.Name.LocalName == "Name")
            ?? string.Empty;
        string who = called.Length == 0 ? tag : $"{tag} {called}";
        facts.Add(who);

        facts.AddRange(element.Attributes()
            .Where(each => !each.IsNamespaceDeclaration && each.Name.LocalName is not ("Class" or "DataType"))

            // Only WPF keeps a list in step with another one unasked.
            .Where(each => each.Name.LocalName != "IsSynchronizedWithCurrentItem")

            // Said once for every window in Look.axaml, and an icon is the
            // owner's on Windows unless a window says otherwise. ResizeMode
            // says what is so anyway when it says CanResize.
            .Where(each => tag != "Window" || each.Name.LocalName is not ("Background" or "FontFamily" or "Icon") && each.Value != "CanResize")
            .Select(each => $"{who}: {InOneSpelling(each.Name.LocalName, each.Value)}"));

        foreach (XElement inside in element.Elements())
        {
            // Rows and columns are written out one by one or in one line.
            if (inside.Name.LocalName is "Grid.RowDefinitions" or "Grid.ColumnDefinitions")
            {
                string[] sizes = [.. inside.Elements().Select(each => (string?)each.Attribute("Width") ?? (string?)each.Attribute("Height") ?? "*")];
                facts.Add($"{who}: {inside.Name.LocalName[5..]}={string.Join(",", sizes)}");
            }
            else
            {
                Read(inside, facts);
            }
        }
    }

    private static string InOneSpelling(string name, string value) => (name, value) switch
    {
        ("Style" or "Theme", _) => "Wears=" + value.Replace("{StaticResource ", string.Empty, StringComparison.Ordinal).TrimEnd('}'),
        ("Classes", _) => "Wears=" + value,
        ("ToolTip", _) => "ToolTip.Tip=" + value,
        ("Visibility", "Collapsed") => "IsVisible=False",
        ("Visibility", _) => "IsVisible=" + value,
        ("MouseDoubleClick", _) => "DoubleTapped=" + value,
        ("InputGestureText", _) => "InputGesture=" + value,
        ("ResizeMode", "NoResize") => "CanResize=False",
        _ => $"{name}={value}",
    };
}
