using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The window still joined to what it shows: every binding finds what it
/// binds to, and every control keeps the name the window tests know it by.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What this is for.</strong> These two tests exist for the split of
/// <see cref="MakeADisc"/> into one part per area, decided on 9 December 2026.
/// That split moves what the window binds to, a property at a time, and moves
/// the window's markup into one panel per area. Both moves can break the window
/// without a word.
/// </para>
/// <para>
/// <strong>A binding that points at nothing fails in silence.</strong> WPF does
/// not refuse it, does not throw, and does not fail the build: the box is
/// simply empty, the tick never ticks, the button is never enabled, and the
/// only sign is a line in a debugger's output that nobody is reading. So every
/// binding in the two windows that show the screen is followed here, segment
/// by segment, to a real property of whatever it is bound to.
/// </para>
/// <para>
/// <strong>A control that loses its name is lost to every window test.</strong>
/// The scripts that drive the real window, here and on the test machine, find
/// each control by its AutomationId. The names are kept in a list beside the
/// tests, so a name that goes missing fails here rather than as a test machine
/// pressing nothing.
/// </para>
/// <para>
/// What a binding is bound to is decided the way WPF decides it: the window's
/// own <c>DataContext</c> is the screen; a list's row template and the style of
/// its rows are bound to one item of the list; and a panel the code-behind
/// gives a <c>DataContext</c> of its own is bound to that.
/// </para>
/// </remarks>
public class TheWindowStaysJoinedUp
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The windows whose <c>DataContext</c> is the screen.</summary>
    /// <remarks>
    /// And the controls the main window places, which read its context.
    /// </remarks>
    public static TheoryData<string> TheScreensWindows() => ["BurnWithLink.xaml", "CheckTheFiles.xaml", "MainWindow.xaml", "NotWhereItWasLeft.xaml", "TheDiscItself.xaml", "TheFoot.xaml", "TheGuideBubble.xaml", "TheGuideLine.xaml", "TheListOfGames.xaml", "TheNewsLine.xaml", "TheStickLine.xaml", "ThePickedGamesOwn.xaml", "TheTopLine.xaml", "TheVersionTick.xaml", "WhatElseGoesOnIt.xaml"];

    /// <summary>
    /// The panels the code-behind gives a <c>DataContext</c> of their own, by
    /// name, and what it gives them. Checked against the code-behind below, so
    /// a new one cannot be added there without being added here.
    /// </summary>
    private static readonly Dictionary<string, Type> SetInCode = new(StringComparer.Ordinal)
    {
        // CheckTheFiles.xaml.cs: TheCheck.DataContext = checking.
        ["TheCheck"] = typeof(DiscWright.ViewModels.Areas.CheckingTheFiles),

        // TheListOfGames.xaml.cs: WhatTheCheckSays.DataContext = checking.
        ["WhatTheCheckSays"] = typeof(DiscWright.ViewModels.Areas.CheckingTheFiles),

        // TheTopLine.xaml.cs: HowItDresses.DataContext = value.
        ["HowItDresses"] = typeof(ChoosingTheLook),

        // TheNewsLine.xaml.cs: TheNews.DataContext = news.
        ["TheNews"] = typeof(DiscWright.ViewModels.Areas.TheNewsSaidOnce),

        // TheGuideLine.xaml.cs: TheOffer.DataContext = guide.
        ["TheOffer"] = typeof(DiscWright.ViewModels.Areas.TheShortGuide),

        // TheGuideBubble.xaml.cs: TheStep.DataContext = guide.
        ["TheStep"] = typeof(DiscWright.ViewModels.Areas.TheShortGuide),

        // TheStickLine.xaml.cs: TheStick.DataContext = copying.
        ["TheStick"] = typeof(DiscWright.ViewModels.Areas.CopyingToAStick),

        // TheVersionTick.xaml.cs: TheTick.DataContext = told.
        ["TheTick"] = typeof(DiscWright.ViewModels.Areas.ToldOfANewVersion),

        // WhatElseGoesOnIt.xaml.cs: WhatBecameOfTheLook.DataContext = _keeping.
        ["WhatBecameOfTheLook"] = typeof(DiscWright.ViewModels.Areas.KeepingALook),
    };

    // ------------------------------------------------------------ the bindings

    [Theory]
    [MemberData(nameof(TheScreensWindows))]
    public void Every_binding_finds_what_it_binds_to(string window)
    {
        string[] wrong = [.. BindingsIn(Markup(window), typeof(MakeADisc)).Where(b => b.Wrong is not null).Select(b => b.Said())];

        Assert.True(
            wrong.Length == 0,
            $"In {window}, these bindings point at nothing, and WPF would show them empty without a word:"
                + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Theory]
    [MemberData(nameof(TheScreensWindows))]
    public void Every_binding_in_the_window_is_looked_at(string window)
    {
        // The guard on the guard. A walk that stopped short, or a binding
        // written in a form the reading here does not know, would leave
        // bindings unchecked and the test above green. So the bindings looked
        // at are counted against a plain count of the text.
        string text = File.ReadAllText(Repository.File("src", "DiscWright.App", window));
        int written = Regex.Count(text, @"\{Binding\b");

        int followed = BindingsIn(Markup(window), typeof(MakeADisc)).Count(b => b.Text.StartsWith("{Binding", StringComparison.Ordinal));

        Assert.Equal(written, followed);

        // A control is small on purpose, and its floor is what it has. The
        // window has none: it only says where its panels go.
        int floor = window switch { "TheNewsLine.xaml" or "BurnWithLink.xaml" or "TheGuideLine.xaml" => 0, "TheStickLine.xaml" or "TheGuideBubble.xaml" => 4, "CheckTheFiles.xaml" => 1, "NotWhereItWasLeft.xaml" or "ThePickedGamesOwn.xaml" or "TheVersionTick.xaml" => 1, "TheFoot.xaml" or "TheDiscItself.xaml" => 40, "TheTopLine.xaml" => 10, "MainWindow.xaml" => -1, _ => 50 };
        Assert.True(written > floor, string.Create(CultureInfo.InvariantCulture, $"Only {written} bindings were found in {window}, which is not the window it was."));
    }

    /// <summary>
    /// A control placed on a window answers to its x:Name when nothing else is
    /// said, so one called as a button inside it hides that button from every
    /// script and every screen reader. Found on the test machine: Check the
    /// files could be seen and could not be pressed by name.
    /// </summary>
    [Fact]
    public void No_part_of_the_window_answers_to_the_name_of_a_control_inside_it()
    {
        string[] files = Directory.GetFiles(Path.GetDirectoryName(Repository.File("src", "DiscWright.App", "App.xaml"))!, "*.xaml");
        System.Xml.Linq.XDocument[] all = [.. files.Select(System.Xml.Linq.XDocument.Load)];
        System.Xml.Linq.XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";

        HashSet<string> ids = [.. all.SelectMany(each => each.Descendants()).Attributes("AutomationProperties.AutomationId").Select(each => each.Value)];
        string[] parts =
        [
            .. all.SelectMany(each => each.Descendants())
                .Where(each => each.Name.NamespaceName.StartsWith("clr-namespace:DiscWright.App", StringComparison.Ordinal)
                    && each.Attribute("AutomationProperties.AutomationId") is null)
                .Attributes(x + "Name").Select(each => each.Value)
        ];

        Assert.Contains("TheListOfGames", parts);
        Assert.Empty(parts.Intersect(ids));
    }

    /// <summary>
    /// A quiet button draws its content as text and nothing else, so one with
    /// a control inside it was drawn with no words at all. It was live, it
    /// could be pressed, and nobody could see it.
    /// </summary>
    [Fact]
    public void Every_quiet_button_has_its_words_as_plain_text()
    {
        string[] quiet = ["{StaticResource Quietly}", "{StaticResource AsALink}"];
        string[] all = Directory.GetFiles(Path.GetDirectoryName(Repository.File("src", "DiscWright.App", "TheFoot.xaml"))!, "*.xaml");
        XElement[] buttons = [.. all.SelectMany(file => XDocument.Load(file).Descendants())
            .Where(each => each.Name.LocalName == "Button" && quiet.Contains((string?)each.Attribute("Style")))];

        Assert.True(buttons.Length > 10, $"Only {buttons.Length} quiet buttons were found.");
        Assert.All(buttons, each => Assert.False(
            string.IsNullOrWhiteSpace((string?)each.Attribute("Content")),
            "This one would be drawn with no words: " + each));
    }

    [Theory]
    [MemberData(nameof(TheScreensWindows))]
    public void Every_panel_the_code_binds_to_something_else_is_known_here(string window)
    {
        // A panel given a DataContext in the code-behind binds to that, not
        // to the screen, and nothing in the markup says so. Not knowing it
        // here would mean its bindings were followed on the wrong thing.
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", window + ".cs"));
        string[] unknown = [.. PanelsGivenAContext(code).Where(panel => !SetInCode.ContainsKey(panel))];

        Assert.True(
            unknown.Length == 0,
            $"{window}.cs gives these a DataContext of their own, and this test does not know what: "
                + string.Join(", ", unknown));
    }

    [Theory]
    [InlineData("<TextBlock Text=\"{Binding NoSuchThing}\"/>", "MakeADisc has no NoSuchThing")]
    [InlineData("<TextBlock Text=\"{Binding Label.NoSuchThing}\"/>", "String has no NoSuchThing")]
    [InlineData("<TextBlock Text=\"{Binding Path=NoSuchThing, Mode=OneWay}\"/>", "MakeADisc has no NoSuchThing")]
    [InlineData("<TextBlock Text=\"{Binding InFull}\"/>", "MakeADisc has no InFull")]
    [InlineData("<TextBlock Text=\"{Binding Notices[NoSuchNotice]}\"/>", "TheNotices knows nothing called NoSuchNotice")]
    [InlineData("<TextBlock Text=\"{Binding CanMakeIt[0]}\"/>", "CanMakeIt[0]: is neither a list nor looked up by a key")]
    [InlineData(
        "<TreeView ItemsSource=\"{Binding WhatGoesOnIt}\"><TreeView.ItemTemplate><HierarchicalDataTemplate ItemsSource=\"{Binding WhatOpensUnderIt}\">"
            + "<TextBlock Text=\"{Binding Label}\"/></HierarchicalDataTemplate></TreeView.ItemTemplate></TreeView>",
        "AThingOnTheDisc has no Label")]
    [InlineData(
        "<TreeView ItemsSource=\"{Binding WhatGoesOnIt}\"><TreeView.ItemContainerStyle><Style><Style.Triggers>"
            + "<DataTrigger Binding=\"{Binding IsSomethingElse}\" Value=\"True\"/></Style.Triggers></Style></TreeView.ItemContainerStyle></TreeView>",
        "AThingOnTheDisc has no IsSomethingElse")]
    [InlineData("<ComboBox ItemsSource=\"{Binding Order.TheWaysToSort}\" DisplayMemberPath=\"InSentences\"/>", "AWayToSort has no InSentences")]
    [InlineData("<ComboBox><ComboBox.ItemTemplate><DataTemplate><TextBlock Text=\"{Binding InWords}\"/></DataTemplate></ComboBox.ItemTemplate></ComboBox>", "cannot tell what it is bound to")]
    [InlineData("<Grid><Grid.Resources><Style x:Key=\"S\"><Setter Property=\"Tag\" Value=\"{Binding Label}\"/></Style></Grid.Resources></Grid>", "cannot tell what it is bound to")]
    [InlineData("<TextBlock Text=\"{Binding SelectedItem, ElementName=NoSuchBox}\"/>", "nothing here is named NoSuchBox")]
    [InlineData("<StackPanel x:Name=\"HowItDresses\"><TextBlock Text=\"{Binding Label}\"/></StackPanel>", "ChoosingTheLook has no Label")]
    [InlineData("<StackPanel DataContext=\"{Binding WhyNot}\"><TextBlock Text=\"{Binding Label}\"/></StackPanel>", "Refusal has no Label")]
    public void A_binding_that_points_at_nothing_is_caught_wherever_it_is(string markup, string said)
    {
        ABinding[] wrong = [.. BindingsIn(AWindowOf(markup), typeof(MakeADisc)).Where(b => b.Wrong is not null)];

        Assert.Single(wrong);
        Assert.Contains(said, wrong[0].Wrong, StringComparison.Ordinal);
    }

    [Fact]
    public void Bindings_that_do_point_at_something_are_left_alone()
    {
        // The other half of the guard: a test that called everything wrong
        // would catch every case above as well.
        string markup =
            "<StackPanel><TextBlock Text=\"{Binding Label}\"/><TextBlock Text=\"{Binding WhatGoesOnIt.Count, Converter={StaticResource WhenSome}}\"/>"
            + "<TreeView x:Name=\"Tree\" ItemsSource=\"{Binding WhatGoesOnIt}\"><TreeView.ItemTemplate><HierarchicalDataTemplate ItemsSource=\"{Binding WhatOpensUnderIt}\">"
            + "<TextBlock Text=\"{Binding InFull}\" ToolTip=\"{Binding OnHover}\"/></HierarchicalDataTemplate></TreeView.ItemTemplate></TreeView>"
            + "<ComboBox ItemsSource=\"{Binding Order.TheWaysToSort}\" DisplayMemberPath=\"InWords\"/>"
            + "<TextBlock Text=\"{Binding SelectedItem, ElementName=Tree}\"/><TextBlock Text=\"{Binding}\"/>"
            + "<TextBlock Visibility=\"{Binding Notices[Worry], Converter={StaticResource WhenSo}}\"/></StackPanel>";

        ABinding[] all = [.. BindingsIn(AWindowOf(markup), typeof(MakeADisc))];

        Assert.Equal(11, all.Length);
        Assert.All(all, b => Assert.Null(b.Wrong));
    }

    [Fact]
    public void A_panel_given_a_context_in_the_code_is_found_there()
    {
        Assert.Equal(TwoPanels, PanelsGivenAContext("HowItDresses.DataContext = look;\nSwatches.DataContext=colours;\nDataContext = screen;\nif (box.DataContext == row) { }"));
    }

    private static readonly string[] TwoPanels = ["HowItDresses", "Swatches"];

    // --------------------------------------------------------------- the names

    [Theory]
    [MemberData(nameof(EveryWindow))]
    public void Every_control_keeps_the_name_the_window_tests_know_it_by(string window)
    {
        HashSet<string> now = [.. NamesIn(Markup(window))];
        HashSet<string> kept = [.. TheNamesKept().Where(line => line.Window == window).Select(line => line.Name)];

        string[] lost = [.. kept.Where(name => !now.Contains(name)).Order(StringComparer.Ordinal)];
        string[] added = [.. now.Where(name => !kept.Contains(name)).Order(StringComparer.Ordinal)];

        Assert.True(
            lost.Length == 0 && added.Length == 0,
            $"The names of the controls in {window} are not the ones in {NamesFile}. "
                + (lost.Length > 0 ? "Gone, so every window test that finds them will find nothing: " + string.Join(", ", lost) + ". " : "")
                + (added.Length > 0 ? "New, so add them there on purpose: " + string.Join(", ", added) + "." : ""));
    }

    [Fact]
    public void The_list_of_names_names_no_window_that_is_not_there()
    {
        string[] windows = [.. Windows()];
        string[] stale = [.. TheNamesKept().Select(line => line.Window).Distinct(StringComparer.Ordinal).Where(w => !windows.Contains(w, StringComparer.Ordinal))];

        Assert.Empty(stale);
        Assert.True(TheNamesKept().Count > 100, "The list of names has fewer than a hundred in it, which is not the window it was.");
    }

    /// <summary>Every window in the program, found as the other markup tests find them.</summary>
    public static TheoryData<string> EveryWindow()
    {
        TheoryData<string> windows = [];

        foreach (string window in Windows())
        {
            windows.Add(window);
        }

        return windows;
    }

    private static IEnumerable<string> Windows() =>
        Directory.GetFiles(Repository.File("src", "DiscWright.App"), "*.xaml")
            .Where(file => XDocument.Load(file).Root?.Name.LocalName is "Window" or "UserControl")
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order(StringComparer.Ordinal);

    // ------------------------------------------------------------- the reading

    /// <summary>One binding, where it is, and what is wrong with it if anything.</summary>
    private sealed record ABinding(int Line, string Text, string? Wrong)
    {
        public string Said() => string.Create(CultureInfo.InvariantCulture, $"line {Line}: {Text}: {Wrong}");
    }

    /// <summary>
    /// Every binding under <paramref name="root"/>, each followed on what WPF
    /// would follow it on.
    /// </summary>
    private static List<ABinding> BindingsIn(XElement root, Type screen)
    {
        HashSet<string> named = [.. root.DescendantsAndSelf().Select(e => (string?)e.Attribute(X + "Name")).OfType<string>()];
        List<ABinding> found = [];

        Walk(root, screen, named, found);
        return found;
    }

    /// <summary>
    /// Goes through the markup the way WPF does when it shows the window,
    /// carrying what each part is bound to: the screen at the top, one row of
    /// a list inside that list's row template and row style, and whatever a
    /// panel is given when the code or the markup gives it something of its
    /// own. Every binding met on the way is followed on what is being carried
    /// at that point. Inside resources nothing is carried, because a style
    /// kept there is bound to whatever later wears it, which the markup alone
    /// does not say.
    /// </summary>
    private static void Walk(XElement element, Type? against, HashSet<string> named, List<ABinding> found)
    {
        // A panel the code-behind binds to something of its own.
        if ((string?)element.Attribute(X + "Name") is string name && SetInCode.TryGetValue(name, out Type? set))
        {
            against = set;
        }

        // A DataContext bound in the markup is read against what is outside
        // it, and everything else on the element against what it gives.
        if ((string?)element.Attribute("DataContext") is string context && context.StartsWith("{Binding", StringComparison.Ordinal))
        {
            ABinding it = Follow(element, context, against, named, out Type? gives);
            found.Add(it);
            against = it.Wrong is null ? gives : null;
        }

        Type? row = null;

        foreach (XAttribute attribute in element.Attributes())
        {
            if (attribute.Name.LocalName == "DataContext" || !attribute.Value.StartsWith("{Binding", StringComparison.Ordinal))
            {
                continue;
            }

            ABinding it = Follow(element, attribute.Value, against, named, out Type? gives);
            found.Add(it);

            if (attribute.Name.LocalName == "ItemsSource" && it.Wrong is null)
            {
                row = gives is null ? null : ElementOf(gives);

                // The tree's rows open into rows, each drawn by the same
                // template, so what opens under a row must be rows again.
                if (element.Name.LocalName == "HierarchicalDataTemplate" && row != against)
                {
                    found[^1] = it with { Wrong = $"what opens under a {against?.Name} is not more of them but {row?.Name}" };
                }
            }
        }

        // DisplayMemberPath and SelectedValuePath name a property of a row.
        foreach (string member in new[] { "DisplayMemberPath", "SelectedValuePath" })
        {
            if ((string?)element.Attribute(member) is string path)
            {
                found.Add(new ABinding(LineOf(element), $"{member}=\"{path}\"", row is null ? "cannot tell what its rows are" : WhatIsWrong(path, row, out _)));
            }
        }

        foreach (XElement child in element.Elements())
        {
            string local = child.Name.LocalName;
            Type? inside =
                local.EndsWith(".ItemTemplate", StringComparison.Ordinal) || local.EndsWith(".ItemContainerStyle", StringComparison.Ordinal) ? row
                : local.EndsWith(".Resources", StringComparison.Ordinal) ? null
                : against;

            Walk(child, inside, named, found);
        }
    }

    /// <summary>One binding, followed on <paramref name="against"/>.</summary>
    private static ABinding Follow(XElement element, string text, Type? against, HashSet<string> named, out Type? gives)
    {
        gives = null;
        Dictionary<string, string> said = ReadBinding(text, out string? path);
        int line = LineOf(element);

        if (said.TryGetValue("ElementName", out string? other))
        {
            return new ABinding(line, text, named.Contains(other) ? null : $"nothing here is named {other}");
        }

        if (said.ContainsKey("RelativeSource") || said.ContainsKey("Source"))
        {
            // Bound to something other than the DataContext. None of these
            // windows has one; one that does needs reading here first.
            return new ABinding(line, text, "is bound to a source this test does not follow yet");
        }

        if (against is null)
        {
            return new ABinding(line, text, "cannot tell what it is bound to: it is in resources, or in a list whose rows are not bound here");
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            gives = against;
            return new ABinding(line, text, null);
        }

        return new ABinding(line, text, WhatIsWrong(path, against, out gives));
    }

    /// <summary>
    /// Follows a path such as <c>WhyNot.Figures.Count</c> a segment at a time,
    /// and says where it stops finding anything.
    /// </summary>
    private static string? WhatIsWrong(string path, Type against, out Type? gives)
    {
        gives = against;

        foreach (string segment in path.Split('.'))
        {
            Match parts = Regex.Match(segment.Trim(), @"^(\w+)(\[[^\]]*\])?$");

            if (!parts.Success)
            {
                gives = null;
                return $"the path {path} is in a form this test does not read";
            }

            PropertyInfo? property = PropertyOf(gives!, parts.Groups[1].Value);

            if (property is null)
            {
                string wrong = $"{gives!.Name} has no {parts.Groups[1].Value}";
                gives = null;
                return wrong;
            }

            gives = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            if (parts.Groups[2].Success)
            {
                string key = parts.Groups[2].Value[1..^1];
                string? wrong = LookUp(ref gives, key);

                if (wrong is not null)
                {
                    gives = null;
                    return $"{segment}: {wrong}";
                }
            }
        }

        return null;
    }

    /// <summary>
    /// What <c>[key]</c> gives on <paramref name="type"/>: its indexer's answer,
    /// or one row of a list. A thing looked up by a word that keeps the list of
    /// the words it knows, as <see cref="TheNotices"/> does in <c>Names</c>, has
    /// the word checked against that list, because a misspelt one would fail
    /// as silently as a misspelt property.
    /// </summary>
    private static string? LookUp(ref Type type, string key)
    {
        PropertyInfo? indexer = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(property => property.GetIndexParameters().Length == 1);

        if (indexer is null)
        {
            Type? row = ElementOf(type);

            if (row is null)
            {
                return "is neither a list nor looked up by a key";
            }

            type = row;
            return null;
        }

        // Names is a field on TheNotices. Either is read, so that changing
        // which it is cannot turn this check off without a word: that is how
        // it was first written, reading only a property, and it checked
        // nothing until the guard's own case below said so.
        object? words =
            type.GetField("Names", BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
            ?? type.GetProperty("Names", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        if (words is IEnumerable<string> known && !known.Contains(key, StringComparer.Ordinal))
        {
            return $"{type.Name} knows nothing called {key}";
        }

        type = indexer.PropertyType;
        return null;
    }

    private static PropertyInfo? PropertyOf(Type type, string name)
    {
        PropertyInfo[] all =
        [
            .. type.GetProperties(BindingFlags.Public | BindingFlags.Instance),
            .. type.GetInterfaces().SelectMany(each => each.GetProperties(BindingFlags.Public | BindingFlags.Instance)),
        ];

        return all.FirstOrDefault(property => property.Name == name);
    }

    /// <summary>What one row of a list is, or nothing when it cannot be told.</summary>
    private static Type? ElementOf(Type list)
    {
        if (list == typeof(string))
        {
            return null;
        }

        Type? enumerable = list.IsGenericType && list.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ? list
            : list.GetInterfaces().FirstOrDefault(each => each.IsGenericType && each.GetGenericTypeDefinition() == typeof(IEnumerable<>));

        return enumerable?.GetGenericArguments()[0];
    }

    /// <summary>
    /// The named parts of <c>{Binding Path, Name=Value, ...}</c>, and its path,
    /// whether written first or as <c>Path=</c>.
    /// </summary>
    private static Dictionary<string, string> ReadBinding(string text, out string? path)
    {
        string inside = text.Trim();
        inside = inside["{Binding".Length..^1];

        Dictionary<string, string> said = new(StringComparer.Ordinal);
        path = null;

        foreach (string part in TopLevelParts(inside))
        {
            int equals = part.IndexOf('=', StringComparison.Ordinal);
            int brace = part.IndexOf('{', StringComparison.Ordinal);

            if (equals < 0 || (brace >= 0 && brace < equals))
            {
                path = part;
            }
            else
            {
                said[part[..equals].Trim()] = part[(equals + 1)..].Trim();
            }
        }

        if (said.TryGetValue("Path", out string? named))
        {
            path = named;
        }

        return said;
    }

    /// <summary>Splits on commas that are not inside a nested <c>{...}</c>.</summary>
    private static List<string> TopLevelParts(string text)
    {
        List<string> parts = [];
        int depth = 0, from = 0;

        for (int at = 0; at < text.Length; at++)
        {
            depth += text[at] == '{' ? 1 : text[at] == '}' ? -1 : 0;

            if (text[at] == ',' && depth == 0)
            {
                parts.Add(text[from..at].Trim());
                from = at + 1;
            }
        }

        parts.Add(text[from..].Trim());
        return [.. parts.Where(part => part.Length > 0)];
    }

    /// <summary>Who the code-behind gives a <c>DataContext</c> of its own.</summary>
    private static List<string> PanelsGivenAContext(string code) =>
        [.. Regex.Matches(code, @"\b(\w+)\.DataContext\s*=(?!=)").Select(m => m.Groups[1].Value)];

    /// <summary>
    /// The name every control a window test can find answers to. A name bound
    /// to a row, one per row, is not a name a script can look for, and its
    /// binding is followed with the others.
    /// </summary>
    private static IEnumerable<string> NamesIn(XElement window) =>
        window.DescendantsAndSelf()
            .Select(element => (string?)element.Attribute("AutomationProperties.AutomationId"))
            .OfType<string>()
            .Where(name => !name.StartsWith('{'));

    private const string NamesFile = "tests/fixtures/the-names-of-the-controls.txt";

    /// <summary>
    /// The list beside the tests: one line a control, <c>Window.xaml: Name</c>,
    /// with lines starting <c>#</c> saying what the file is.
    /// </summary>
    private static List<(string Window, string Name)> TheNamesKept() =>
        [
            .. File.ReadAllLines(Repository.File("tests", "fixtures", "the-names-of-the-controls.txt"))
                .Where(line => line.Length > 0 && !line.StartsWith('#'))
                .Select(line => line.Split(':', 2))
                .Select(parts => (parts[0].Trim(), parts[1].Trim())),
        ];

    private static XElement Markup(string window) =>
        XDocument.Load(Repository.File("src", "DiscWright.App", window), LoadOptions.SetLineInfo).Root!;

    /// <summary>A window around a piece of markup, for the guard's own cases.</summary>
    private static XElement AWindowOf(string markup) =>
        XDocument.Parse(
            "<Window xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
                + "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + markup + "</Window>",
            LoadOptions.SetLineInfo).Root!;

    private static int LineOf(XElement element) => ((IXmlLineInfo)element).LineNumber;
}
