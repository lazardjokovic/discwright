using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.LinuxApp;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>The right side of the window: the name, the size, the drive, the folder and More options.</summary>
public sealed class TheDiscOnLinux
{
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly MakeADisc _screen = TheWindow.AScreen();
    private readonly MainWindow _window;

    public TheDiscOnLinux() => _window = TheWindow.Showing(_screen, _desktop);

    private TextBox Name => _window.Found<TextBox>("Label");

    /// <summary>What the box has drawn, which was not what was in it once.</summary>
    private string? Drawn => Name.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.TextPresenter>().Single().Text;

    private void Key(PhysicalKey key, RawInputModifiers held = RawInputModifiers.None)
    {
        _window.KeyPressQwerty(key, held);
        _window.KeyReleaseQwerty(key, held);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task What_is_typed_or_pasted_is_written_in_capitals_where_the_cursor_is()
    {
        _window.TheDiscItself.PutTheCursorOnTheName();
        _window.KeyTextInput("old game");
        Assert.Equal(("OLD GAME", "OLD GAME"), (_screen.Label, Drawn));

        // In the middle of it, and the cursor goes on from there.
        Key(PhysicalKey.Home);
        Key(PhysicalKey.ArrowRight);
        _window.KeyTextInput("x");
        _window.KeyTextInput("y");
        Assert.Equal(("OXYLD GAME", "OXYLD GAME"), (_screen.Label, Drawn));

        await _window.Clipboard!.SetTextAsync("pasted");
        Key(PhysicalKey.A, RawInputModifiers.Control);
        Key(PhysicalKey.V, RawInputModifiers.Control);
        Assert.Equal(("PASTED", "PASTED"), (_screen.Label, Drawn));

        _window.KeyTextInput(new string('w', 40));
        Assert.Equal(32, _screen.Label.Length);
    }

    [AvaloniaFact]
    public void A_name_that_was_saved_another_way_stands_as_it_was()
    {
        _screen.Label = "As It Was";

        Assert.Equal("As It Was", Name.Text);
        Assert.Equal("As It Was", _screen.Label);
    }

    [AvaloniaFact]
    public void The_sizes_are_there_each_with_a_name_a_screen_reader_can_say()
    {
        ComboBox sizes = _window.Found<ComboBox>("DiscSize");
        Assert.Equal(_screen.DiscSizes, sizes.Items.OfType<ASizeToAimAt>());

        sizes.IsDropDownOpen = true;
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(
            _screen.DiscSizes.Select(each => each.InWords),
            _screen.DiscSizes.Select(each => AutomationProperties.GetName(sizes.ContainerFromItem(each)!)));

        sizes.SelectedIndex = 0;
        Assert.Same(_screen.DiscSizes[0], _screen.TheSizeChosen);

        // The ticked box chooses, and then the list only shows which.
        _window.Found<CheckBox>("ChooseTheSizeForMe").IsChecked = true;
        Assert.True(_screen.ChooseTheSizeForMe);
        Assert.Equal(_screen.TheSizeCanBePicked, sizes.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void With_no_drive_chosen_it_says_what_it_will_do()
    {
        Assert.Equal("Whichever one is ready", _window.Found<TextBlock>("NoDriveChosen").Text);
        Assert.True(_window.Found<TextBlock>("NoDriveChosen").CanBeSeen());
    }

    [AvaloniaFact]
    public void The_folder_is_typed_or_looked_for_and_no_answer_changes_nothing()
    {
        string before = _screen.OutputFolder;
        _window.Press("ChooseWhereItGoes");
        Assert.Equal("Where should the discs go?", _desktop.AskedFor[^1].Title);
        Assert.Equal(before, _screen.OutputFolder);

        _desktop.WillPick = ["/somewhere/else"];
        _window.Press("ChooseWhereItGoes");
        Assert.Equal("/somewhere/else", _window.Found<TextBox>("OutputFolder").Text);

        _window.Found<TextBox>("OutputFolder").Text = "/typed";
        Assert.Equal("/typed", _screen.OutputFolder);
    }

    [AvaloniaFact]
    public void More_options_opens_and_every_tick_and_blank_in_it_reaches_the_disc()
    {
        Expander more = _window.Found<Expander>("MoreOptions");
        Assert.False(more.IsExpanded);
        more.IsExpanded = true;
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        foreach ((string id, Func<bool> now) in ((string, Func<bool>)[])[
            ("StartHere", () => _screen.StartHere), ("Checksums", () => _screen.Checksums), ("OnlyTheImage", () => _screen.OnlyTheImage),
            ("LinuxNameAndIcon", () => _screen.OnLinux.IsNamed)])
        {
            CheckBox tick = _window.Found<CheckBox>(id);
            bool was = now();
            Assert.Equal(was, tick.IsChecked);
            tick.IsChecked = !was;
            Assert.Equal(!was, now());
        }

        // A tick nobody needs here, because xorriso lays out every disc that way.
        Assert.DoesNotContain(_window.GetVisualDescendants().OfType<CheckBox>(), each => AutomationProperties.GetAutomationId(each) == "LegacyFileSystems");

        // Three boxes to a row, in columns, inside the column they are in.
        TextBox[] boxes = [.. _screen.Blanks.TheBlanks.Select(each => _window.Found<TextBox>(each.BoxId))];
        Assert.Equal(6, boxes.Length);
        double[] starts = [.. boxes.Select(each => Math.Round(each.TranslatePoint(default, _window)!.Value.X))];
        Assert.Equal(starts[..3], starts[3..]);
        Assert.Equal(3, starts.Distinct().Count());

        boxes[2].Text = "5";
        Assert.Equal("5", _screen.Blanks.TheBlanks[2].Typed);
    }

    [AvaloniaFact]
    public void Nothing_in_the_column_is_wider_than_it_also_with_everything_open()
    {
        _window.Found<Expander>("MoreOptions").IsExpanded = true;
        _window.Height = 560;
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();

        ScrollViewer column = _window.TheDiscItself.GetVisualDescendants().OfType<ScrollViewer>().First();
        Assert.True(column.Extent.Height > column.Viewport.Height);
        Assert.True(column.Extent.Width <= column.Viewport.Width);

        // And the scroll bar stands beside the boxes, not on them.
        Control bar = column.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ScrollBar>()
            .Single(each => each.Orientation == Avalonia.Layout.Orientation.Vertical && each.TemplatedParent == column);
        double Right(Control of) => of.TranslatePoint(new Point(of.Bounds.Width, 0), _window)!.Value.X;
        Assert.True(bar.CanBeSeen());
        Assert.Equal(Right(bar) - bar.Bounds.Width - 6, Right(Name), 1.0);
    }
}
