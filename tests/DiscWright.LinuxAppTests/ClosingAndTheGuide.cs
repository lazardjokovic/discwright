using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.LinuxApp;
using DiscWright.Tests;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxAppTests;

/// <summary>The question before the window closes, and the short guide laid over it.</summary>
public sealed class ClosingAndTheGuide : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-closing").FullName;
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly MakeADisc _screen = TheWindow.AScreen();
    private readonly MainWindow _window;

    private bool _isGone;
    private int _looked;

    public ClosingAndTheGuide()
    {
        _window = TheWindow.Showing(_screen, _desktop);
        _window.Closed += (_, _) => _isGone = true;
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void AddAGame()
    {
        string game = Directory.CreateDirectory(Path.Combine(_folder, "Alpha")).FullName;
        File.WriteAllText(Path.Combine(game, "setup_alpha_1.0.exe"), "MZ" + new string('x', 5000));
        _desktop.WillPick = [game];
        _window.Press("AddAGame");
    }

    private void Watched() => BeforeItCloses.Watch(_window, _screen, new ClosingDuringARun([]), () => _looked++);

    private void Shut()
    {
        _window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    private BeforeItCloses Asked => TheWindow.TheBoxOver<BeforeItCloses>(_window);

    // ------------------------------------------------------------ closing

    [AvaloniaFact]
    public void With_nothing_to_lose_it_closes_at_once()
    {
        Watched();
        Shut();
        Assert.Equal((true, 1), (_isGone, _looked));
    }

    [AvaloniaTheory]
    [InlineData("Stay", false, false)]
    [InlineData("CloseWithoutSaving", true, false)]
    [InlineData("SaveAndClose", true, true)]
    public void With_a_game_on_it_it_asks_and_does_what_is_answered(string answer, bool closes, bool saves)
    {
        string where = Directory.CreateDirectory(Path.Combine(_folder, "out")).FullName;
        AddAGame();
        _screen.OutputFolder = where;
        Watched();
        Shut();

        Assert.False(_isGone);
        Assert.True(Asked.Found<Button>("SaveAndClose").IsDefault);

        // From the taskbar, while it asks: one question is enough.
        _window.Close();
        Assert.Single(_window.OwnedWindows);

        Asked.Press(answer);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((closes, saves), (_isGone, Directory.GetFiles(where).Length > 0));

        if (!closes)
        {
            // And it asks again the next time.
            Shut();
            Asked.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(_window.OwnedWindows);
            Assert.False(_isGone);
        }
    }

    [AvaloniaFact]
    public void With_nowhere_to_save_it_offers_no_saving_and_Enter_stays()
    {
        AddAGame();
        _screen.OutputFolder = string.Empty;
        Watched();
        Shut();

        Assert.False(Asked.Found<Button>("SaveAndClose").CanBeSeen());
        Assert.True(Asked.Found<Button>("Stay").IsDefault);
        Asked.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.False(_isGone);
        Assert.Empty(_window.OwnedWindows);
    }

    [AvaloniaFact]
    public void A_save_that_fails_keeps_the_window_and_says_why()
    {
        AddAGame();

        // A file where the folder would be.
        string blocked = Path.Combine(_folder, "blocked");
        File.WriteAllText(blocked, "x");
        _screen.OutputFolder = Path.Combine(blocked, "in");
        Watched();
        Shut();
        Asked.Press("SaveAndClose");

        Assert.False(_isGone);
        Assert.Contains("could not be saved", _screen.Saving.HowTheSaveWent);
    }

    // ------------------------------------------------------------ the guide

    private TheShortGuide Guided()
    {
        TheShortGuide guide = new(null, wasHereBefore: false, _ => { });
        TheGuideOnTheWindow.Watch(_window, guide);
        guide.Open();
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();

        return guide;
    }

    private TheGuideBubble Bubble => _window.Found<TheGuideBubble>("TheGuide");

    private void Key(PhysicalKey key)
    {
        _window.KeyPressQwerty(key, RawInputModifiers.None);
        _window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private void Click(Control on)
    {
        _window.MouseDown(on.MiddleIn(_window), MouseButton.Left);
        _window.MouseUp(on.MiddleIn(_window), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_guide_lights_what_each_step_is_about_and_stands_beside_it()
    {
        Color before = _window.ColourAt(new Point(4, 4));
        TheShortGuide guide = Guided();
        int step = 0;

        while (guide.IsOpen)
        {
            Assert.Equal(guide.Heading, Bubble.Each<TextBlock>().Single(each => Avalonia.Automation.AutomationProperties.GetAutomationId(each) == "TheStepsHeading").Text);
            Assert.Equal(guide.ReadOut, Avalonia.Automation.AutomationProperties.GetName(Bubble));
            Assert.True(Bubble.IsFocused);
            Assert.NotEqual(before, _window.ColourAt(new Point(4, 4)));

            Control[] about = [.. guide.WhatItIsAbout().Select(id => _window.Each<Control>().First(each => Avalonia.Automation.AutomationProperties.GetAutomationId(each) == id))];
            Assert.NotEmpty(about);
            Rect bubble = new(Bubble.TranslatePoint(default, _window)!.Value, Bubble.Bounds.Size);
            Assert.True(new Rect(_window.ClientSize).Contains(bubble), $"The bubble is off the window in step {step}: {bubble}");

            foreach (Control each in about.Where(each => each.CanBeSeen()))
            {
                // What is lit is in sight, not under the bubble, and answers the mouse.
                Assert.False(bubble.Contains(each.MiddleIn(_window)));
                Visual? hit = _window.GetVisualAt(each.MiddleIn(_window));
                Assert.DoesNotContain(hit!.GetSelfAndVisualAncestors(), up => up is TheGuideOnTheWindow);
            }

            Keep($"guide-{step}.png");
            Assert.Equal(step > 0, Bubble.Each<Button>().Any(each => each.CanBeSeen() && Avalonia.Automation.AutomationProperties.GetAutomationId(each) == "TheStepBefore"));
            step++;
            Key(PhysicalKey.Enter);
        }

        Assert.Equal(TheShortGuide.TheSteps().Count, step);
        Assert.Equal(before, _window.ColourAt(new Point(4, 4)));
        Assert.Empty(_window.Each<TheGuideBubble>());
    }

    [AvaloniaFact]
    public void What_is_dimmed_cannot_be_pressed_and_what_is_lit_can()
    {
        TheShortGuide guide = Guided();
        Button dimmed = _window.Found<Button>("OpenADisc");
        Assert.True(dimmed.IsEffectivelyEnabled);
        bool pressed = false;
        dimmed.Click += (_, _) => pressed = true;
        Click(dimmed);
        Assert.False(pressed);
        Assert.True(guide.IsOpen);

        _desktop.WillPick = [];
        Click(_window.Found<Button>("AddAGame"));
        Assert.Single(_desktop.AskedFor);
    }

    [AvaloniaFact]
    public void Esc_and_its_own_button_close_it_and_the_keys_go_back_where_they_were()
    {
        TextBox name = _window.Found<TextBox>("Label");
        name.Focus();
        TheShortGuide guide = Guided();
        Key(PhysicalKey.Escape);
        Assert.False(guide.IsOpen);
        Assert.True(name.IsFocused);

        guide.Open();
        Dispatcher.UIThread.RunJobs();
        _window.Press("TheNextStep");
        _window.Press("TheStepBefore");
        _window.Press("CloseTheGuide");
        Assert.False(guide.IsOpen);
    }

    [AvaloniaFact]
    public void The_bubble_is_light_in_the_dark_and_follows_a_window_made_smaller()
    {
        WhatWasDrawn.Wearing(ThemeVariant.Dark, () =>
        {
            Guided();
            Color light = WhatWasDrawn.Of("Panel", ThemeVariant.Light);
            Point corner = Bubble.TranslatePoint(new Point(12, 6), _window)!.Value;
            Assert.Equal(light, _window.ColourAt(corner));
            Keep("guide-dark.png");

            _window.Height = 560;
            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
            Rect bubble = new(Bubble.TranslatePoint(default, _window)!.Value, Bubble.Bounds.Size);
            Assert.True(new Rect(_window.ClientSize).Contains(bubble));
        });
    }

    private void Keep(string name)
    {
        string folder = Path.GetDirectoryName(Repository.File("artifacts", "the-look", "x"))!;
        Directory.CreateDirectory(folder);
        using WriteableBitmap drawn = _window.CaptureRenderedFrame()!;
        drawn.Save(Path.Combine(folder, name), new PngBitmapEncoderOptions());
    }
}
