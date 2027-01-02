using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.Linux.ThePage;
using DiscWright.LinuxApp;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The two buttons that show the menu, with no web engine: the test asks for
/// the page and answers in its place, over the same address an engine would.
/// </summary>
public sealed class TheMenuSeenAndArranged : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-seen").FullName;
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly HttpClient _engine = new();
    private MakeADisc _screen = null!;
    private MainWindow? _opened;

    public void Dispose()
    {
        _opened?.Menus.Shown.Dispose();
        _engine.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private MainWindow TheMain => _opened!;

    private IReadOnlyList<AMenusWindow> Menus => TheMain.Menus.Shown.Windows;

    private void Opened(params string[] games)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The page is asked for files by their names on Linux.");

        _screen = new APretendMachine().Screen();
        _opened = TheWindow.Showing(_screen, _desktop);
        TheMain.CanShowAMenu = () => true;

        foreach (string name in games)
        {
            string game = Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;
            File.WriteAllText(Path.Combine(game, $"setup_{name}_1.0.exe"), "MZ" + new string('x', 5000));
            _desktop.WillPick = [game];
            TheMain.Press("AddAGame");
        }

        _screen.OutputFolder = Path.Combine(_folder, "out");
    }

    private static async Task Until(Func<bool> so, string what)
    {
        for (int tries = 0; tries < 1000; tries++)
        {
            Dispatcher.UIThread.RunJobs();

            if (so())
            {
                return;
            }

            await Task.Delay(10);
        }

        Assert.Fail("Waited ten seconds for " + what);
    }

    /// <summary>Asks as the page would, while the window goes on running, as it has to.</summary>
    private async Task<JsonElement> Asked(AMenusWindow menu, string what, params object[] with)
    {
        Uri at = menu.Page!;
        Task<JsonElement> asking = Task.Run(async () =>
        {
            using HttpResponseMessage back = await _engine.PostAsJsonAsync(new Uri(at, $"/{at.Segments[1]}ask/{what}"), with);
            back.EnsureSuccessStatusCode();
            return await back.Content.ReadFromJsonAsync<JsonElement>();
        });

        await Until(() => asking.IsCompleted, "the answer to " + what);

        JsonElement answer = await asking;
        Assert.False(answer.TryGetProperty("wrong", out JsonElement wrong), $"{what}: {wrong}");

        return answer;
    }

    private static string FolderOf(AMenusWindow menu) =>
        Path.GetDirectoryName(Uri.UnescapeDataString(string.Join(string.Empty, menu.Page!.Segments.Skip(3)).Insert(0, "/")))!;

    private async Task<AMenusWindow> Arranging()
    {
        TheMain.Press("ArrangeTheMenu");
        await Until(() => Menus.Count == 1 && TheMain.Menus.Arranged.IsFollowing, "the arranging page");

        return Menus[0];
    }

    [AvaloniaFact]
    public async Task The_menu_opens_in_a_window_of_its_own_and_the_next_one_takes_its_place()
    {
        Opened("Alpha", "Beta");
        TheMain.Press("PreviewTheMenu");
        await Until(() => Menus.Count == 1, "the menu");

        AMenusWindow first = Menus[0];
        Assert.Equal(_screen.Label, first.Title);
        Assert.Equal((760, 480), (first.Width, first.Height));
        Assert.False(first.CanResize);
        Uri old = first.Page!;
        Assert.Contains("Alpha", await Task.Run(() => _engine.GetStringAsync(old)), StringComparison.Ordinal);

        TheMain.Press("PreviewTheMenu");
        await Until(() => Menus.Count == 1 && Menus[0] != first, "the next menu");
        Assert.False(first.IsVisible);

        using HttpResponseMessage gone = await Task.Run(() => _engine.GetAsync(old));
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        Assert.Null(TheMain.Cursor);
    }

    [AvaloniaTheory]
    [InlineData("TheLikelyOne", 1)]
    [InlineData("TheOtherWay", 2)]
    public async Task Of_several_discs_it_asks_whether_to_show_one_menu_or_all(string answer, int menus)
    {
        Opened("Alpha", "Beta");
        _screen.ADiscForEachGame = true;
        TheMain.Soon<WorthAsking>(box => box.Press(answer));
        TheMain.Press("PreviewTheMenu");

        await Until(() => Menus.Count > 0 && TheMain.OwnedWindows.Count == 0, "the menus");
        Assert.Equal(menus, Menus.Count);
    }

    [AvaloniaTheory]
    [InlineData("PreviewTheMenu")]
    [InlineData("ArrangeTheMenu")]
    public async Task With_nothing_to_show_it_says_where_the_menu_is(string button)
    {
        Opened("Alpha");
        TheMain.CanShowAMenu = () => false;
        _desktop.OpensThings = false;
        string? said = null;
        TheMain.Soon<SayingSo>(box => { said = box.Headline + "|" + box.Because; box.Close(); });
        TheMain.Press(button);
        await Until(() => said is not null, "the box");

        Assert.Contains("nothing would open it", said, StringComparison.Ordinal);
        Assert.True(Directory.Exists(said!.Split('\n')[^1].Trim()));
        Assert.False(TheMain.Menus.Arranged.IsFollowing);
        Assert.Equal(0, TheMain.Menus.Shown.StillOpen);
    }

    [AvaloniaFact]
    public async Task Without_a_web_engine_the_persons_own_browser_shows_it_and_is_followed()
    {
        Opened("Alpha");
        TheMain.CanShowAMenu = () => false;
        TheMain.Press("ArrangeTheMenu");
        await Until(() => TheMain.Menus.Arranged.IsFollowing && _desktop.Opened.Count == 1, "the browser");

        Assert.Empty(Menus);
        Uri tab = new(_desktop.Opened[0]);
        string around = await Task.Run(() => _engine.GetStringAsync(tab));
        Assert.Contains("arrange.hta", around, StringComparison.Ordinal);

        // The tab is there, and then somebody closes it.
        (await Task.Run(() => _engine.PostAsync(new Uri(tab, "mine"), null))).Dispose();
        Stream line = await Task.Run(() => _engine.GetStreamAsync(new Uri(tab, "here")));
        Assert.Equal(1, TheMain.Menus.Shown.StillOpen);
        await line.DisposeAsync();
        await Until(() => TheMain.Menus.Shown.StillOpen == 0, "the tab to be missed");

        Assert.False(TheMain.Menus.Arranged.IsFollowing);
    }

    [AvaloniaFact]
    public async Task A_video_this_computer_cannot_play_is_said_once()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();
        string video = PathsInThePage.Into(Path.Combine(FolderOf(page), "arrange.hta"));
        List<string> said = [];
        page.Soon<SayingSo>(box => { said.Add(box.Headline + "|" + box.Because); box.Close(); });

        await Asked(page, "noVideo", video);
        await Until(() => said.Count > 0, "the box");
        await Asked(page, "noVideo", video);
        await Asked(page, "place");

        Assert.Empty(page.OwnedWindows);
        Assert.Contains("cannot play the video", Assert.Single(said), StringComparison.Ordinal);
        Assert.Contains("gstreamer1.0-libav", said[0], StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public async Task What_the_page_does_with_its_window_happens()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();

        Assert.True(page.CanResize);
        await Asked(page, "resize", 900, 500);
        Assert.Equal((900, 500), (page.Width, page.Height));

        await Asked(page, "putAway");
        Assert.Equal(WindowState.Minimized, page.WindowState);
        Assert.True((await Asked(page, "place")).GetProperty("answer").GetProperty("left").GetInt32() < -30000);

        // Try it: one more, told apart, and shut by the page.
        string menu = Path.Combine(FolderOf(page), "menu.hta");
        int which = (await Asked(page, "open", menu)).GetProperty("answer").GetInt32();
        Assert.Equal(2, Menus.Count);
        Assert.True((await Asked(page, "isOpen", which)).GetProperty("answer").GetBoolean());
        await Asked(page, "close", which);
        Assert.False((await Asked(page, "isOpen", which)).GetProperty("answer").GetBoolean());

        await Asked(page, "shut");
        await Until(() => Menus.Count == 0, "the page to shut");
        Assert.False(TheMain.Menus.Arranged.IsFollowing);
    }

    [AvaloniaFact]
    public async Task A_file_it_wants_is_asked_for_over_its_own_window()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();
        _desktop.AskedFor.Clear();
        string picture = Path.Combine(_folder, "a.png");
        File.WriteAllText(picture, "x");
        _desktop.WillPick = [picture];

        Assert.Equal(@"\\linux" + picture.Replace('/', '\\'), (await Asked(page, "chooseAFile", "image/png,image/webp")).GetProperty("answer").GetString());
        await Asked(page, "chooseAFile", ".json,.zip");
        await Asked(page, "chooseAFolder", "Where to keep it");

        Assert.Equal(["Which picture?", "Which part?", "Where to keep it"], _desktop.AskedFor.Select(each => each.Title));
        Assert.Contains("*.webp", _desktop.AskedFor[0].Kinds[0].Patterns);
        Assert.Contains("*.json", _desktop.AskedFor[1].Kinds[0].Patterns);

        page.Soon<SayingSo>(box => { Assert.Equal("Too big.", box.Because); box.Close(); });
        await Asked(page, "say", "Too big.");
    }

    /// <remarks>
    /// Read from the page, so that a question it gets one day for another kind
    /// of file is not answered with a window full of pictures, as it was for
    /// fonts and videos.
    /// </remarks>
    [Fact]
    public void Every_kind_of_file_the_page_asks_for_can_be_seen_in_the_window()
    {
        string[] asked =
        [
            .. System.Text.RegularExpressions.Regex
                .Matches(DiscWright.Menu.MenuWriter.TheScriptThatArranges(), "edTheFileChosen\\(\"([^\"]+)\"\\)")
                .Select(each => each.Groups[1].Value)
        ];

        Assert.True(asked.Length >= 2, "The page asks for fewer files than it did.");

        foreach (string endings in asked)
        {
            IReadOnlyList<string> shown = WhatAMenuAsks.KindOf(endings).Patterns;
            Assert.All(endings.Split(',').Where(each => each[0] == '.'), each => Assert.Contains("*" + each, shown));
        }

        Assert.Equal("Which font?", WhatAMenuAsks.TitleFor(".ttf,.otf,.woff"));
        Assert.Equal("Which video?", WhatAMenuAsks.TitleFor("video/mp4,.mp4"));
    }

    [AvaloniaFact]
    public async Task What_is_arranged_is_on_the_disc_at_once_and_when_the_page_shuts()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();
        string design = Path.Combine(FolderOf(page), MenuDesign.FileName);

        await Asked(page, "write", design, """{"format": 1, "panel": {"left": 245, "top": 0, "width": 240, "height": 480}}""", true);
        await Until(() => _screen.Options.Design?.Panel?.Left == 245, "what was dragged");

        // Saved in the last moment, and the window shut before anybody looked.
        await Asked(page, "write", design, """{"format": 1, "panel": {"left": 100, "top": 0, "width": 240, "height": 480}}""", true);
        page.Close();
        await Until(() => _screen.Options.Design?.Panel?.Left == 100, "the last of it");
    }

    [AvaloniaFact]
    public async Task Sent_to_the_artwork_it_comes_back_as_the_disc_is_now()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();

        // Nothing changed there: the same page again.
        bool wasThere = false;
        await Asked(page, "makeAFolder", Path.Combine(FolderOf(page), "wanted"));
        TheMain.Soon<WhatElseGoesOnIt>(box => { wasThere = true; box.Close(); });
        await Asked(page, "write", Path.Combine(FolderOf(page), "wanted", "artwork.txt"), "artwork", true);
        await Until(() => wasThere && TheMain.OwnedWindows.Count == 0, "the artwork and back");
        Assert.Same(page, Menus[0]);

        // Changed there: written again, with what was changed.
        wasThere = false;
        TheMain.Soon<WhatElseGoesOnIt>(box => { _screen.Look.MenuInkText = "#AB12CD"; wasThere = true; box.Close(); });
        await Asked(page, "write", Path.Combine(FolderOf(page), "wanted", "artwork.txt"), "artwork", true);
        await Until(() => wasThere && Menus.Count == 1 && Menus[0] != page, "the page written again");
        Uri anew = Menus[0].Page!;
        Assert.Contains("AB12CD", await Task.Run(() => _engine.GetStringAsync(anew)), StringComparison.OrdinalIgnoreCase);
    }

    [AvaloniaFact]
    public async Task Another_disc_shuts_the_page_and_takes_nothing_of_it()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();

        TheMain.Soon<WorthAsking>(box => box.Press("TheOtherWay"));
        TheMain.Press("StartANewDisc");
        await Until(() => Menus.Count == 0, "the page to shut");

        Assert.False(page.IsVisible);
        Assert.Null(_screen.Options.Design);
    }

    [AvaloniaFact]
    public async Task With_DiscWright_its_menus_go()
    {
        Opened("Alpha");
        AMenusWindow page = await Arranging();

        TheMain.Close();
        await Until(() => !page.IsVisible, "the page to go");
        Assert.Empty(Menus);
    }

    [AvaloniaFact]
    public async Task A_page_with_no_bar_has_none_and_wears_the_discs_icon()
    {
        Opened("Alpha");
        _screen.Look.MenuWithoutAFrame = true;
        TheMain.Press("PreviewTheMenu");
        await Until(() => Menus.Count == 1, "the menu");

        Assert.Equal(WindowDecorations.None, Menus[0].WindowDecorations);
        Assert.NotNull(Menus[0].Icon);
    }
}
