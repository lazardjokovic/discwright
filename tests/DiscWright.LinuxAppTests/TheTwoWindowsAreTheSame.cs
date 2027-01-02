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
        "LooksThatComeWithIt",
        "MakeACoverLink",
        "TheGuideBubble",
        "WhatElseGoesOnIt",
    ];

    /// <summary>
    /// On the Windows window and never shown there. TheFoot holds the one line
    /// that hides it, so the day it is shown this fails, and it is wanted here too.
    /// </summary>
    private static readonly string[] NotOffered = ["BurnWithLink"];

    /// <summary>Not panels: where the program starts, and its look, which TheLookOnLinux compares.</summary>
    private static readonly string[] NotPanels = ["App", "Look", "LookInTheDark"];

    /// <summary>What is on one of them only, and why. First which one has it.</summary>
    private static readonly Dictionary<string, (string OnlyOn, string What, string Why)[]> Different = new()
    {
        ["OneButtonForSeveralWindow"] =
        [
            ("Linux", "Button LeaveTheVersions: Click=LeaveThem", "In WPF a button that cancels shuts the window by itself."),
        ],
        ["TheFoot"] =
        [
            .. OnlyOnWindows("Hidden there, and never mentioned here.", "BurnWithLink", "", "Grid.Row=1", "Grid.Column=1", "Margin=0,6,10,0", "IsVisible=False"),
            ("Linux", "TextBlock HowTheBurnWent: Wears=Aside", ForASelector),
        ],
        ["TheStickLine"] = [("Linux", "TextBlock HowTheCopyWent: Wears=Aside", ForASelector)],
        ["TheDiscItself"] =
        [
            .. OnlyOnWindows(
                OlderComputers,
                "CheckBox LegacyFileSystems",
                "", "Content=Readable by Windows 98 and Mac OS 9", "IsChecked={Binding LegacyFileSystems}",
                "IsEnabled={Binding NothingIsRunning}", "AutomationProperties.AutomationId=LegacyFileSystems"),
            .. OnlyOnWindows(OlderComputers, "ToolTip.Tip", ""),
            .. OnlyOnWindows(OlderComputers, "TextBlock", "", "TextWrapping=Wrap", "MaxWidth=360"),
            ("Windows", "TextBlock says Adds the older ways of laying out a disc beside the modern one, for computers older than "
                + "Windows Vista. They cannot hold a file over 2 GB, so with one of those on the disc they are left off and it still "
                + "reads on anything from Windows 2000 on.", OlderComputers),
            ("Windows", "ItemsControl TheBlanks: IsTabStop=False", "Tab never stops at a list of boxes here, only at the boxes."),
            ("Linux", "TextBlock AboutTheDiscInTheDrive: Wears=Aside", ForASelector),
            ("Linux", "TextBlock WhatSplittingWouldDo: Wears=Aside", ForASelector),
            ("Linux", "TextBlock WhereEachGameGoes: Wears=Aside", ForASelector),
        ],
        ["TheListOfGames"] =
        [
            .. OnlyOnWindows(InTheCode, "Border", "DragOver=SayWhetherADropWouldLand", "Drop=SomethingWasDropped"),
            .. OnlyOnWindows(
                InTheCode, "TreeView Games", "DoubleTapped=RenameWhatIsPicked", "KeyDown=TheListKeys", "PreviewMouseLeftButtonDown=AGameMayBeTakenHoldOf", "PreviewMouseMove=AGameIsDragged"),
            .. OnlyOnWindows(
                "The panel the list is in takes the drop, once.",
                "TreeView Games", "DragDrop.AllowDrop=True", "DragOver=SayWhetherADropWouldLand", "Drop=SomethingWasDropped"),
            ("Windows", "TreeView Games: GiveFeedback=WearTheMovingPointer", "The pointer of a drag belongs to the desktop here, which shows whether it would land."),
            ("Windows", "TreeView Games: KeyUp=TheListKeysLetGo", AMenuAskedFor),
            ("Linux", "TreeView Games: ContextRequested=TheKeysAskForAMenu", AMenuAskedFor),
            ("Windows", "TreeView Games: SelectedItemChanged=WhatIsPickedChanged", "The same under another name."),
            ("Linux", "TreeView Games: SelectionChanged=WhatIsPickedChanged", "The same under another name."),
            ("Windows", "TextBox RenameBox: IsVisibleChanged=AwakenTheRenameBox", "Avalonia has one event for every property."),
            ("Linux", "TextBox RenameBox: PropertyChanged=AwakenTheRenameBox", "Avalonia has one event for every property."),
            ("Linux", "StackPanel: Wears=ARow", ForASelector),
            ("Linux", "StackPanel: Background=Transparent", "Without paper of its own a row is only pressed where there is a letter."),
            ("Linux", "Button TakeOffThisRow: Wears=OffTheRow", ForASelector),
            ("Linux", "TextBlock: Wears=Aside", ForASelector),
            ("Linux", "TextBlock WhatTheCheckFound: Wears=Aside", ForASelector),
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

    private const string OlderComputers = "Every disc made here is laid out that way already, so there is nothing to choose.";

    private const string InTheCode = "Joined in the code beside it, because it has to be heard on the way down, or after a row has heard it, or wherever it lands.";

    private const string AMenuAskedFor = "Avalonia says by itself when a key asks for a menu, whichever key that is.";

    private const string ForASelector = "What a style there is based on is a class here, which a selector finds.";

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
            StillToCome.Concat(NotOffered).Order(),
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
            "ABoxInCapitals" => "TextBox",
            string other when other.EndsWith(".ToolTip", StringComparison.Ordinal) => "ToolTip.Tip",
            string other => other.Replace(".ItemContainerStyle", ".ItemContainerTheme", StringComparison.Ordinal),
        };
        string called = (string?)element.Attribute("AutomationProperties.AutomationId")
            ?? (string?)element.Attributes().FirstOrDefault(each => each.Name.LocalName == "Name")
            ?? string.Empty;
        string who = called.Length == 0 ? tag : $"{tag} {called}";
        facts.Add(who);

        // Words written between the tags, as the long tooltips are.
        if (!element.HasElements && element.Value.Trim().Length > 0)
        {
            facts.Add($"{who} says {string.Join(' ', element.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))}");
        }

        if (element.Name.LocalName == "ABoxInCapitals")
        {
            facts.Add($"{who}: CharacterCasing=Upper");
        }

        facts.AddRange(element.Attributes()
            .Where(each => !each.IsNamespaceDeclaration && (each.Name.Namespace != ForTheCompiler || each.Name.LocalName == "Name")
                && !each.Name.LocalName.StartsWith("Classes.", StringComparison.Ordinal))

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
            else if (HowItReacts.Any(each => inside.Name.LocalName.EndsWith(each, StringComparison.Ordinal)))
            {
                // Triggers in one and selectors in the other, which say the
                // same in ways nobody can compare word by word. What they do
                // is pressed and looked at in the tests of each panel. The
                // menus of a right click are kept in there too, and are not
                // looks.
                inside.Descendants().Where(each => each.Name.LocalName == "ContextMenu").ToList().ForEach(each => Read(each, facts));
            }
            else
            {
                Read(inside, facts);
            }
        }
    }

    private static readonly string[] HowItReacts = [".Style", ".Styles", ".Resources", ".IsVisible"];

    /// <summary>Names, kinds and keys the markup compiler reads, and nobody using the program.</summary>
    private static readonly XNamespace ForTheCompiler = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string InOneSpelling(string name, string value) => (name, value) switch
    {
        ("Style" or "Theme", _) => "Wears=" + value.Replace("{StaticResource ", string.Empty, StringComparison.Ordinal).TrimEnd('}'),
        ("Classes", _) => "Wears=" + value,
        ("ToolTip", _) => "ToolTip.Tip=" + value,
        ("Visibility", "Collapsed") => "IsVisible=False",
        ("Visibility", _) => "IsVisible=" + value,
        ("MouseDoubleClick", _) => "DoubleTapped=" + value,
        ("AllowDrop", _) => "DragDrop.AllowDrop=" + value,
        ("DisplayMemberPath", _) => $"DisplayMemberBinding={{Binding {value}}}",
        ("InputGestureText", _) => "InputGesture=" + value,
        ("ToolTipService.ShowOnDisabled", _) => "ToolTip.ShowOnDisabled=" + value,
        ("ResizeMode", "NoResize") => "CanResize=False",
        ("Path", "ActualWidth") => "Path=Bounds.Width",

        // The brackets in front say that the text begins with one, which only
        // a quoted one needs here.
        _ => $"{name}={value.Replace(", UpdateSourceTrigger=PropertyChanged", string.Empty, StringComparison.Ordinal).Replace("StringFormat='{}{0}:'", "StringFormat={}{0}:", StringComparison.Ordinal)}",
    };
}
