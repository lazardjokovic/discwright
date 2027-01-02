using System.Text;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.Machine;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The top line of the window, pressed: each link and each button does what
/// the Windows one does, and says what it says.
/// </summary>
public sealed class TheTopLineOnLinux : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-top").FullName;
    private readonly ADesktopThatAnswers _desktop = new();

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class WhatIsReleased(string? tag) : IAskWhatIsReleased
    {
        public Task<WhatWasReleased> TheLatest(CancellationToken ct) =>
            Task.FromResult(new WhatWasReleased(tag, tag is null ? null : "https://example.org/" + tag, tag is null ? "No network." : null, []));
    }

    private static MakeADisc AScreenWhere(string? released) =>
        new(TheLinuxMachine.Composed(new NothingIsLogged()) with { Drives = new APretendMachine(), Releases = new WhatIsReleased(released), ThisBuild = "2.6.0" });

    private MakeADisc AScreenWithAGame()
    {
        string game = Directory.CreateDirectory(Path.Combine(_folder, "A Game")).FullName;
        File.WriteAllText(Path.Combine(game, "setup.exe"), "MZ");
        MakeADisc screen = TheWindow.AScreen();
        screen.Adding.Add(((Outcome<GameFolder>.Ok)TheLinuxMachine.TheReaderOfFolders().Read(new WindowsFileSystem().List(game))).Value);

        return screen;
    }

    [AvaloniaFact]
    public void Nothing_that_needs_something_on_the_disc_can_be_pressed_on_an_empty_one()
    {
        MainWindow window = TheWindow.Showing(AScreenWhere("v2.6.0"));

        Assert.Equal("2.6.0", window.Found<TextBlock>("ThisBuild").Text);
        Assert.False(window.Found<Button>("SaveItForLater").IsEffectivelyEnabled);
        Assert.True(window.Found<Button>("OpenADisc").IsEffectivelyEnabled);
        Assert.False(window.Found<TextBlock>("HowTheSaveWent").CanBeSeen());
        Assert.False(window.Found<Button>("WhatsNew").CanBeSeen());
    }

    [AvaloniaFact]
    public void Asking_for_a_new_version_answers_under_the_links_and_then_opens_its_page()
    {
        MakeADisc screen = AScreenWhere("v9.9.9");
        MainWindow window = TheWindow.Showing(screen, _desktop);

        Assert.False(window.TheTopLine.TheVersionTick.CanBeSeen());
        window.Press("CheckForANewVersion");

        TextBlock said = window.Found<TextBlock>("WhatTheVersionSays");
        Assert.True(said.CanBeSeen());
        Assert.Equal(screen.Updating.WhatTheVersionSays, said.Text);
        Assert.Equal("Get it", window.Found<Button>("CheckForANewVersion").Content);
        Assert.True(window.Found<CheckBox>("TellMeOfANewVersion").CanBeSeen());

        window.Press("CheckForANewVersion");
        Assert.Equal(["https://example.org/v9.9.9"], _desktop.Opened);
    }

    [AvaloniaFact]
    public void A_page_no_browser_opens_is_said_so_that_its_address_is_not_lost()
    {
        _desktop.OpensThings = false;
        MainWindow window = TheWindow.Showing(desktop: _desktop);

        window.Press("GetHelp");

        SayingSo box = TheWindow.TheBoxOver<SayingSo>(window);
        Assert.Equal("No browser would open. The page is:", box.Found<TextBlock>("Headline").Text);
        Assert.Equal(WhereHelpIs.Page, box.Found<SelectableTextBlock>("Because").Text);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_log_opens_at_today_or_at_its_folder_when_today_has_nothing(bool something)
    {
        TheLogOnDisk log = new(Path.Combine(_folder, "logs"));
        MainWindow window = TheWindow.Showing(desktop: _desktop);
        window.TheTopLine.Log = log;

        if (something)
        {
            log.Write("A line.");
        }

        window.Press("OpenTheLog");

        Assert.Equal([something ? log.Today : log.Folder], _desktop.Opened);
        Assert.True(Directory.Exists(log.Folder));
    }

    [AvaloniaFact]
    public void A_log_nothing_opens_says_where_it_is()
    {
        // A file stands where its folder would go.
        string inTheWay = Path.Combine(_folder, "logs");
        File.WriteAllText(inTheWay, string.Empty);
        MainWindow window = TheWindow.Showing(desktop: _desktop);
        window.TheTopLine.Log = new TheLogOnDisk(inTheWay);

        window.Press("OpenTheLog");

        SayingSo box = TheWindow.TheBoxOver<SayingSo>(window);
        Assert.Equal("Nothing would open the log. It is in:", box.Found<TextBlock>("Headline").Text);
        Assert.Equal(inTheWay, box.Found<SelectableTextBlock>("Because").Text);
        Assert.Empty(_desktop.Opened);
    }

    [AvaloniaFact]
    public void The_look_goes_round_and_says_which_it_is()
    {
        List<string> kept = [];
        MainWindow window = TheWindow.Showing(look: new ChoosingTheLook(null, kept.Add));
        List<object?> said = [];

        for (int i = 0; i < 3; i++)
        {
            window.Press("Appearance");
            said.Add(window.Found<Button>("Appearance").Content);
        }

        Assert.Equal(["Appearance: light", "Appearance: dark", "Appearance: following the system"], said);
        Assert.Equal(3, kept.Count);
    }

    [AvaloniaFact]
    public void The_guide_is_offered_once_and_the_link_is_always_there()
    {
        List<string> kept = [];
        TheShortGuide guide = new(null, false, kept.Add);
        MainWindow window = TheWindow.Showing();
        window.TheTopLine.Guide = guide;

        Assert.Equal(guide.Offer, window.Found<TextBlock>("TheGuideOffered").Text);
        Assert.True(window.Found<TextBlock>("TheGuideOffered").CanBeSeen());

        window.Press("NoGuide");
        Assert.False(window.Found<TextBlock>("TheGuideOffered").CanBeSeen());
        Assert.False(guide.IsOpen);

        window.Press("ShowMeRound");
        Assert.True(guide.IsOpen);
    }

    [AvaloniaFact]
    public void The_news_is_said_once_opens_its_page_and_goes_at_the_cross()
    {
        TheNewsSaidOnce news = new(TheNewsSaidOnce.Of, "1.0.0", true, _ => { });
        MainWindow window = TheWindow.Showing(desktop: _desktop);
        window.TheTopLine.News = news;

        Assert.Equal(news.Line, window.Found<TextBlock>("TheNews").Text);
        window.Press("SeeEverythingNew");
        Assert.Equal([news.Page], _desktop.Opened);

        window.Press("PutAsideTheNews");
        Assert.False(window.Found<TextBlock>("TheNews").CanBeSeen());
    }

    [AvaloniaFact]
    public void The_tick_to_be_told_is_kept()
    {
        List<string> kept = [];
        MainWindow window = TheWindow.Showing(AScreenWhere("v9.9.9"));
        window.TheTopLine.Told = new ToldOfANewVersion(null, kept.Add, () => Task.CompletedTask);
        window.Press("CheckForANewVersion");

        window.Found<CheckBox>("TellMeOfANewVersion").IsChecked = true;

        Assert.Equal(["yes"], kept);
    }

    [AvaloniaTheory]
    [InlineData("TheLikelyOne", "KEEP ME", 0)]
    [InlineData("TheOtherWay", "", 1)]
    public void A_new_disc_asks_first_when_something_is_there(string answer, string label, int toldOfAnother)
    {
        MakeADisc screen = TheWindow.AScreen();
        screen.Label = "KEEP ME";
        MainWindow window = TheWindow.Showing(screen);
        int told = 0;
        window.TheTopLine.AnotherDiscIsComing += (_, _) => told++;

        window.Press("StartANewDisc");
        TheWindow.TheBoxOver<WorthAsking>(window).Press(answer);

        Assert.Equal(label, screen.Label);
        Assert.Equal(toldOfAnother, told);
    }

    [AvaloniaFact]
    public void A_disc_saved_for_later_says_where_and_opens_again()
    {
        MakeADisc screen = AScreenWithAGame();
        screen.Label = "FOR LATER";
        screen.OutputFolder = _folder;
        MainWindow window = TheWindow.Showing(screen, _desktop);

        window.Press("SaveItForLater");
        Assert.Equal($"Saved. Open one you built finds it in {_folder}.", window.Found<TextBlock>("HowTheSaveWent").Text);
        Assert.True(window.Found<TextBlock>("HowTheSaveWent").CanBeSeen());

        string project = Path.Combine(_folder, "discproject.json");
        _desktop.WillPick = [project];
        screen.Label = "SOMETHING ELSE";

        window.Press("OpenADisc");
        WorthAsking box = TheWindow.TheBoxOver<WorthAsking>(window);
        Assert.Equal(WhatTheWindowAsks.ToReplaceWhatIsHere().Headline, box.Found<TextBlock>("Headline").Text);
        box.Press("TheOtherWay");
        Assert.Equal("SOMETHING ELSE", screen.Label);

        (string title, IReadOnlyList<AKindOfFile> kinds) = Assert.Single(_desktop.AskedFor);
        Assert.Equal("Which disc?", title);
        Assert.Equal(["discproject.json", "DISCPROJECT.JSON", "*.json", "*.JSON"], kinds.SelectMany(each => each.Patterns));
    }

    [AvaloniaFact]
    public void A_file_that_is_no_project_is_refused_and_nothing_is_asked()
    {
        MakeADisc screen = TheWindow.AScreen();
        screen.Label = "KEEP ME";
        string not = Path.Combine(_folder, "other.json");
        File.WriteAllText(not, "{ \"something\": 1", Encoding.UTF8);
        _desktop.WillPick = [not];
        MainWindow window = TheWindow.Showing(screen, _desktop);

        window.Press("OpenADisc");

        Assert.NotEmpty(TheWindow.TheBoxOver<SayingSo>(window).Found<TextBlock>("Headline").Text!);
        Assert.Equal("KEEP ME", screen.Label);
    }

    [AvaloniaFact]
    public void A_project_with_a_game_comes_back_on_the_window()
    {
        MakeADisc screen = AScreenWithAGame();
        screen.Label = "WITH A GAME";
        screen.OutputFolder = _folder;
        MainWindow window = TheWindow.Showing(screen, _desktop);
        window.Press("SaveItForLater");
        screen.StartAgain();
        Dispatcher.UIThread.RunJobs();

        _desktop.WillPick = [Path.Combine(_folder, "discproject.json")];
        window.Press("OpenADisc");

        Assert.Empty(window.OwnedWindows);
        Assert.Equal("WITH A GAME", screen.Label);
        Assert.Single(screen.Games);
    }
}
