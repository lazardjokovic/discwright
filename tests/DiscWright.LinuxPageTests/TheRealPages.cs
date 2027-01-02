using System.Diagnostics;

using Avalonia.Threading;

using DiscWright.Linux;
using DiscWright.Linux.ThePage;
using DiscWright.LinuxApp;
using DiscWright.LinuxAppTests;
using DiscWright.ViewModels;

namespace DiscWright.LinuxPageTests;

/// <summary>
/// The menu and the page it is arranged in, as the app writes them, in the
/// engine that shows them.
/// </summary>
public sealed class TheRealPages(ARealScreen on) : IClassFixture<ARealScreen>, IAsyncLifetime
{
    private static readonly TimeSpan LongEnough = TimeSpan.FromSeconds(60);

    private readonly string _folder = Directory.CreateTempSubdirectory("dw-pages").FullName;
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly ALogToRead _log = new();
    private MakeADisc _screen = null!;
    private MainWindow _window = null!;

    public async ValueTask InitializeAsync()
    {
        Assert.SkipWhen(on.WhyNot is not null, on.WhyNot ?? string.Empty);

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            WorthAsking.Log = _log;
            _screen = new APretendMachine().Screen();
            _window = new MainWindow(
                _screen, TheLinuxMachine.TheReaderOfFolders(), new DiscWright.Machine.WindowsFileSystem(),
                new APretendMachine(), new ChoosingTheLook(null, _ => { }), _desktop);
            _window.Show();
        });

        foreach (string name in new[] { "Alpha Quest", "Beta Two" })
        {
            string game = Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;
            File.WriteAllText(Path.Combine(game, $"setup_{name.Replace(' ', '_')}_1.0.exe"), "MZ" + new string('x', 5000));
            _desktop.WillPick = [game];
            await Dispatcher.UIThread.InvokeAsync(() => _window.Press("AddAGame"));
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (on.WhyNot is null)
        {
            await Dispatcher.UIThread.InvokeAsync(_window.Close);
        }

        Directory.Delete(_folder, recursive: true);
    }

    private static async Task Until(Func<Task<bool>> so, Func<string> what)
    {
        long began = Stopwatch.GetTimestamp();

        while (!await so())
        {
            Assert.True(Stopwatch.GetElapsedTime(began) < LongEnough, "Waited a minute for " + what());
            await Task.Delay(50);
        }
    }

    private static Task UntilHere(Func<bool> so, string what) =>
        Until(async () => await Dispatcher.UIThread.InvokeAsync(so), () => what);

    /// <summary>What the page says to a line of script.</summary>
    private static async Task<string> Says(AMenusWindow menu, string script)
    {
        try
        {
            return await Dispatcher.UIThread.InvokeAsync(() => menu.Says(script)) ?? string.Empty;
        }
        catch (InvalidOperationException early) when (early.Message.Contains("before any page was loaded", StringComparison.Ordinal))
        {
            // The window is there before its page: a menu with a picture takes
            // a moment longer to be written. Whoever waits asks again.
            return string.Empty;
        }
    }

    private async Task Until(AMenusWindow menu, string script, string what)
    {
        string last = string.Empty;
        await Until(async () => (last = await Says(menu, script)) == "true", () => $"{what}. It said {last}. {string.Join("; ", _log.Lines)}");
    }

    private async Task<AMenusWindow> Shown(string button, int which = 0)
    {
        await Dispatcher.UIThread.InvokeAsync(() => _window.Press(button));
        await UntilHere(() => _window.Menus.Shown.StillOpen > which, "the window");
        AMenusWindow menu = await Dispatcher.UIThread.InvokeAsync(() => _window.Menus.Shown.Windows[which]);
        await Until(menu, "String(document.readyState === 'complete' && document.title.length > 0)", "the page");

        return menu;
    }

    private void NothingBroke()
    {
        string broke = string.Join("; ", _log.Lines.Where(line => line.Contains("The menu's page", StringComparison.Ordinal)));
        Assert.True(broke.Length == 0, broke);
    }

    [Fact]
    public async Task The_menu_is_drawn_as_big_as_its_window_and_nothing_breaks_in_it()
    {
        AMenusWindow menu = await Shown("PreviewTheMenu");

        await Until(menu, "String(document.getElementById('panel').offsetWidth > 100)", "the panel");
        await Until(menu, "(function () { var t = [].slice.call(document.querySelectorAll('#panel a, #panel button, #panel span')).map(function (e) { return e.textContent; }); return t.indexOf('Beta Two') >= 0 ? 'true' : t.join('|'); }())", "the games");
        await Until(menu, "String(innerWidth === 760 && innerHeight === 480 && DRAWN_AT === 1)", "its size");
        NothingBroke();
    }

    [Fact]
    public async Task Music_is_heard_before_anything_is_pressed()
    {
        // A second of a tone: a WAV, which needs nothing but the engine.
        string tune = Path.Combine(_folder, "tune.wav");
        File.WriteAllBytes(tune, ATone());
        await Dispatcher.UIThread.InvokeAsync(() => _screen.MusicAndExtras.Music = tune);
        AMenusWindow menu = await Shown("PreviewTheMenu");

        await Says(menu, "window.heard = ''; (function () { var a = new Audio(whereThatFileIsHere('file:' + onTheDisc(theDisc(), DISC.music).split('\\\\').map(encodeURIComponent).join('/'))); a.play().then(function () { heard = 'played'; }, function (e) { heard = e.name; }); }()); ''");
        string heard = string.Empty;
        await Until(async () => (heard = await Says(menu, "window.heard")).Length > 0, () => "the tune");

        Assert.Equal("played", heard);
        NothingBroke();
    }

    [Fact]
    public async Task What_is_dragged_on_the_page_is_on_the_disc_and_can_be_tried()
    {
        AMenusWindow page = await Shown("ArrangeTheMenu");
        await Until(page, "String(typeof edTell === 'function' && !!arranging && document.getElementById('panel').offsetWidth > 100)", "the page to begin");

        await Says(page, """
            (function () {
                var panel = document.getElementById('panel'), at = panel.getBoundingClientRect(), x = at.left + 8, y = at.bottom - 8;
                function mouse(kind, left, held) {
                    var on = document.elementFromPoint(left, y) || document.body;
                    on.dispatchEvent(new MouseEvent(kind, { bubbles: true, cancelable: true, clientX: left, clientY: y, button: 0, buttons: held }));
                }
                mouse('mousedown', x, 1); mouse('mousemove', x - 50, 1); mouse('mousemove', x - 200, 1); mouse('mouseup', x - 200, 0);
            }()); ''
            """);
        await UntilHere(() => _screen.Options.Design?.Panel is { Left: < 400 }, "the panel on the disc");

        await Says(page, "(function () { [].slice.call(document.querySelectorAll('button, a, div, span')).filter(function (e) { return e.children.length === 0 && e.textContent === 'Try it'; })[0].click(); }()); ''");
        await UntilHere(() => _window.Menus.Shown.StillOpen == 2, "the menu being tried");
        AMenusWindow tried = await Dispatcher.UIThread.InvokeAsync(() => _window.Menus.Shown.Windows[1]);
        await Until(tried, "String(document.readyState === 'complete' && !!document.getElementById('panel') && document.getElementById('panel').offsetLeft < 400)", "the menu as it was arranged");
        NothingBroke();
    }

    /// <summary>
    /// Every part of the menu chosen, every tool it has pressed, and every
    /// change taken back: nobody can find a tool this engine cannot do.
    /// </summary>
    [Fact]
    public async Task Every_tool_of_every_part_can_be_pressed_and_taken_back()
    {
        string picture = APicture();
        await Dispatcher.UIThread.InvokeAsync(() => _screen.Artwork.Background = picture);
        AMenusWindow page = await Shown("ArrangeTheMenu");
        await Until(page, "String(typeof edTell === 'function' && !!arranging && document.getElementById('panel').offsetWidth > 100)", "the page to begin");
        _desktop.WillPick = [picture];

        // A picture of its own and a picture round the edge, chosen as somebody
        // would: DiscWright checks each before the page may show it.
        await Says(page, "setTimeout(edAddPicture, 0); ''");
        await Until(page, "String(theDesign().pictures.length === 1)", "the picture to be on the menu");
        await Says(page, "setTimeout(edChooseBorder, 0); ''");
        await Until(page, "String(!!theDesign().border)", "the border to be on the menu");

        // Every part with a place of its own has more tools than one as it comes.
        await Says(page, "edListOnItsOwn(); edDo(function (d) { edBarOf(d); }); ''");

        // Left out: what opens another window, what has DiscWright write the
        // page again, see the test under this one, and Undo and Redo, which
        // the sweep does itself.
        await Says(page, """
            window.swept = { at: '', pressed: 0, changed: 0, wrong: [], done: false, names: [] };
            (function () {
                var leftOut = /^(edUndo|edRedo|edTryIt|edKeepAsAFile|edKeepThisPart|edUseAFile|edOpenTheArtwork|edHandOverTheBackground|edFitTheBackground|edChooseTheBackground|edChooseThisGamesBackground|edChooseTheVideo)[(]/;
                var all = document.createElement('div'), part = 0, tool = 0;
                all.innerHTML = edThePartsTools();
                var parts = [].slice.call(all.querySelectorAll('.edPart')).map(function (e) { return e.getAttribute('data-part'); });
                parts.push('THE STRIP', 'THE PARTS');
                function tools() {
                    if (parts[part] === 'THE STRIP') { return [].slice.call(document.querySelectorAll('#edAlways a.edB:not(.off)')); }
                    edShowTheTab(parts[part] === 'THE PARTS' ? 'parts' : 'part');
                    return [].slice.call(document.querySelectorAll('#edTools a.edB:not(.off)'));
                }
                function next() {
                    if (part >= parts.length) { swept.done = true; return; }
                    if (parts[part].indexOf('THE ') !== 0) { edChoose(parts[part]); }
                    var one = tools()[tool], before, deep, name, does;
                    if (!one) { part++; tool = 0; setTimeout(next, 0); return; }
                    tool++;
                    does = one.getAttribute('onclick');
                    if (leftOut.test(does)) { setTimeout(next, 0); return; }
                    name = parts[part] + ': ' + one.textContent + ' (' + does + ')';
                    swept.at = name;
                    swept.names.push(name);
                    before = theDesignWritten(theDesign());
                    deep = arranging.undo.length;
                    try {
                        one.click();
                        swept.pressed++;
                        if (theDesignWritten(theDesign()) !== before) { swept.changed++; }
                        while (arranging.undo.length > deep) { edUndo(); }
                        if (theDesignWritten(theDesign()) !== before) { swept.wrong.push(name + ' was not taken back'); }
                    } catch (e) { swept.wrong.push(name + ': ' + e.message); }
                    setTimeout(next, 0);
                }
                setTimeout(next, 0);
            }());
            ''
            """);
        await Until(page, "swept.done ? 'true' : swept.at", "every tool to be pressed");
        Assert.Equal(string.Empty, await Says(page, "swept.wrong.join('; ')"));

        // A sweep that found nothing would be as quiet as one that found no fault.
        string swept = await Says(page, "swept.pressed + ' pressed, ' + swept.changed + ' changed something'");
        TestContext.Current.TestOutputHelper?.WriteLine(swept);
        Assert.Equal("true", await Says(page, "String(swept.pressed >= 180 && swept.changed >= 80 && swept.names.join().indexOf('background:') >= 0 && swept.names.join().indexOf('picture0:') >= 0)"));
        NothingBroke();
    }

    [Fact]
    public async Task A_background_handed_to_DiscWright_opens_the_page_again_with_it_and_without_it()
    {
        string picture = APicture();
        AMenusWindow page = await Shown("ArrangeTheMenu");
        await Until(page, "String(typeof edTell === 'function' && !!arranging && !edHasABackground())", "the page to begin");
        _desktop.WillPick = [picture];

        await Says(page, "setTimeout(edChooseTheBackground, 0); ''");
        await UntilHere(() => _screen.Artwork.Background == picture && _window.Menus.Shown.StillOpen == 1 && _window.Menus.Shown.Windows[0] != page, "the page to open again");
        page = await Dispatcher.UIThread.InvokeAsync(() => _window.Menus.Shown.Windows[0]);
        await Until(page, "String(typeof edTell === 'function' && !!arranging && edHasABackground())", "the page with its background");

        AMenusWindow before = page;
        await Says(page, "setTimeout(function () { edFitTheBackground('Fit'); }, 0); ''");
        await UntilHere(() => _window.Menus.Shown.StillOpen == 1 && _window.Menus.Shown.Windows[0] != before, "the page to open with all of the picture in sight");
        page = await Dispatcher.UIThread.InvokeAsync(() => _window.Menus.Shown.Windows[0]);
        await Until(page, "String(typeof edTell === 'function' && !!arranging && DISC.backgroundFits === 'Fit')", "the picture shown whole");

        await Says(page, "setTimeout(function () { edHandOverTheBackground(''); }, 0); ''");
        await UntilHere(() => _screen.Artwork.Background is null && _window.Menus.Shown.StillOpen == 1 && _window.Menus.Shown.Windows[0] != page, "the page to open once more");
        page = await Dispatcher.UIThread.InvokeAsync(() => _window.Menus.Shown.Windows[0]);
        await Until(page, "String(typeof edTell === 'function' && !!arranging && !edHasABackground())", "the page without it");
        NothingBroke();
    }

    /// <summary>A small picture anything can read.</summary>
    private string APicture()
    {
        string picture = Path.Combine(_folder, "a.png");
        File.WriteAllBytes(picture, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAACgAAAAeCAIAAADRv8uKAAAAK0lEQVR42u3NMQ0AAAgDsElBCtKRhgw4mvRvputExGKxWCwWi8VisVj8N153RkZMTWy+WAAAAABJRU5ErkJggg=="));

        return picture;
    }

    [Fact]
    public async Task Somebody_may_take_their_time_to_choose_a_file()
    {
        string picture = Path.Combine(_folder, "a.png");
        File.WriteAllText(picture, "x");
        AMenusWindow page = await Shown("ArrangeTheMenu");
        _desktop.WillPick = [picture];
        _desktop.Looking = TimeSpan.FromSeconds(45);

        await Says(page, "window.took = ''; setTimeout(function () { var began = Date.now(); try { took = String(askDiscWrightHere('chooseAFile', 'image/png')); } catch (e) { took = e.message + ' after ' + (Date.now() - began); } }, 0); ''");
        string took = string.Empty;
        await Until(async () => (took = await Says(page, "window.took")).Length > 0, () => "the file");

        Assert.EndsWith("a.png", took, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_video_plays_or_it_is_said_that_this_computer_cannot()
    {
        string video = Path.Combine(AppContext.BaseDirectory, "plain.mp4");
        await Dispatcher.UIThread.InvokeAsync(() =>
            _screen.TakeTheDesign($$"""{ "format": 1, "video": {{System.Text.Json.JsonSerializer.Serialize(video)}} }"""));
        AMenusWindow menu = await Shown("PreviewTheMenu");

        if (await Says(menu, """document.createElement('video').canPlayType('video/mp4; codecs="avc1.42E01E"')""") == string.Empty)
        {
            await UntilHere(() => menu.OwnedWindows.OfType<SayingSo>().Any(box => box.Headline.Contains("video", StringComparison.Ordinal)), "the word about the video");
            await Dispatcher.UIThread.InvokeAsync(() => menu.OwnedWindows[0].Close());
        }
        else
        {
            await Until(menu, "(function () { var v = document.querySelector('#videoUnder video'); return String(!!v && !v.paused && v.currentTime > 0 && document.getElementById('videoUnder').style.visibility === 'visible'); }())", "the video to play");
            Assert.Empty(await Dispatcher.UIThread.InvokeAsync(() => menu.OwnedWindows));
        }

        NothingBroke();
    }

    [Fact]
    public async Task A_menu_with_round_corners_is_in_a_window_with_round_corners()
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            _screen.TakeTheDesign("""{ "format": 1, "rounded": 30 }""");
            _screen.Look.MenuWithoutAFrame = true;
        });
        AMenusWindow menu = await Shown("PreviewTheMenu");
        int pieces = 0;

        await Until(
            async () =>
            {
                nint window = await Dispatcher.UIThread.InvokeAsync(() => menu.TryGetPlatformHandle()!.Handle);
                nint display = XOpenDisplay(0);
                nint those = XShapeGetRectangles(display, window, 0, out pieces, out _);
                _ = XFree(those);
                _ = XCloseDisplay(display);
                return pieces > 1;
            },
            () => $"the corners. The window is {pieces} piece");

        // One for every row that is not as wide as the window, top and bottom, and the middle.
        Assert.InRange(pieces, 20, 61);
        NothingBroke();
    }

    [System.Runtime.InteropServices.DllImport("libX11.so.6")]
    private static extern nint XOpenDisplay(nint which);

    [System.Runtime.InteropServices.DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(nint display);

    [System.Runtime.InteropServices.DllImport("libX11.so.6")]
    private static extern int XFree(nint what);

    [System.Runtime.InteropServices.DllImport("libXext.so.6")]
    private static extern nint XShapeGetRectangles(nint display, nint window, int kind, out int count, out int order);

    /// <summary>The address handed to the browser, opened here in the engine in its place.</summary>
    private async Task<AMenusWindow> InABrowser(string button)
    {
        await Dispatcher.UIThread.InvokeAsync(() => { _window.CanShowAMenu = () => false; _window.Press(button); });
        await UntilHere(() => _desktop.Opened.Count == 1, "the browser to be asked");

        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            AMenusWindow browser = new(new AMenuForThisEngine.ItsWindow("A browser", true, true), null) { Width = 1000, Height = 620 };
            await browser.Open(new Uri(_desktop.Opened[0]));
            return browser;
        });
    }

    [Fact]
    public async Task In_a_browsers_tab_the_menu_is_as_big_as_it_wants_and_says_when_it_was_closed()
    {
        AMenusWindow browser = await InABrowser("PreviewTheMenu");

        try
        {
            await Until(browser, "(function () { var m = document.getElementById('menu'), p = m && m.contentWindow; return String(!!p && !!p.document.getElementById('panel') && p.document.getElementById('panel').offsetWidth > 100 && p.innerWidth === 760 && p.innerHeight === 480); }())", "the menu in the tab");
            NothingBroke();

            await Dispatcher.UIThread.InvokeAsync(_window.Menus.Shown.CloseTheLast);
            await Until(browser, "String(document.body.textContent.indexOf('The menu is closed.') >= 0 && !document.getElementById('menu'))", "the word that it is closed");
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(browser.Close);
        }
    }

    [Fact]
    public async Task In_a_browsers_tab_the_arranging_page_is_as_big_as_the_tab()
    {
        AMenusWindow browser = await InABrowser("ArrangeTheMenu");

        try
        {
            await Until(browser, "(function () { var m = document.getElementById('menu'), p = m && m.contentWindow; return String(!!p && !!p.arranging && !!p.arranging.desk && innerWidth > 900 && p.arranging.desk.wide === innerWidth && p.arranging.desk.high === innerHeight); }())", "the page to fill the tab");
            NothingBroke();
        }
        finally
        {
            await Dispatcher.UIThread.InvokeAsync(browser.Close);
        }
    }

    private static byte[] ATone()
    {
        using MemoryStream wave = new();
        using BinaryWriter to = new(wave);
        const int Rate = 8000;
        to.Write("RIFF"u8);
        to.Write(36 + (Rate * 2));
        to.Write("WAVEfmt "u8);
        to.Write(16);
        to.Write((short)1);
        to.Write((short)1);
        to.Write(Rate);
        to.Write(Rate * 2);
        to.Write((short)2);
        to.Write((short)16);
        to.Write("data"u8);
        to.Write(Rate * 2);

        for (int at = 0; at < Rate; at++)
        {
            to.Write((short)(8000 * Math.Sin(at * 2 * Math.PI * 440 / Rate)));
        }

        return wave.ToArray();
    }
}
