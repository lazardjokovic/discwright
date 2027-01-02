using System.Net;
using System.Net.Http.Json;
using System.Text;

using DiscWright.Linux.ThePage;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>A menu in a tab of somebody's own browser, over the real door, with the test as the browser.</summary>
public sealed class ATabOfABrowser : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan LongEnough = TimeSpan.FromSeconds(20);

    private readonly string _home = Directory.CreateTempSubdirectory("dw-tab").FullName;
    private readonly PagesServed _served = new(_ => { });
    private readonly HttpClient _browser = new() { Timeout = LongEnough };
    private readonly TaskCompletionSource _gone = new();
    private readonly WhatThePageMayTouch _touch;
    private readonly string _page;
    private int _timesGone;

    public ATabOfABrowser()
    {
        string folder = Directory.CreateDirectory(Path.Combine(_home, "disc 1", "AUTORUN")).FullName;
        _page = Path.Combine(folder, "a & b.hta");
        File.WriteAllText(_page, "<html>\n<head>\n<title>x</title></head><body></body></html>");
        _touch = new WhatThePageMayTouch(Path.Combine(_home, "disc 1"), Path.Combine(_home, "data", "DiscWright"), Path.Combine(_home, "looks"));
    }

    public void Dispose()
    {
        _browser.Dispose();
        _served.Dispose();
        Directory.Delete(_home, recursive: true);
    }

    private (ATab Tab, Uri At) Opened(bool fills = false)
    {
        ATab tab = new(
            new AMenuForThisEngine.ItsWindow("Tom & <Jerry>", true, fills),
            () => { Interlocked.Increment(ref _timesGone); _gone.TrySetResult(); },
            Patience);

        return (tab, _served.Show(_page, _touch, new WhatThePageAsks(_touch, null!, _home), tab));
    }

    /// <summary>What the page around the menu does first, in the browser it was opened in.</summary>
    private async Task ItIsOpen(Uri at)
    {
        using HttpResponseMessage back = await _browser.PostAsync(new Uri(at, "mine"), null);
        Assert.Equal(HttpStatusCode.NoContent, back.StatusCode);
    }

    [Theory]
    [InlineData(true, "fills = true")]
    [InlineData(false, "fills = false")]
    public async Task Around_the_menu_is_a_page_with_its_name_its_icon_and_the_menu(bool fills, string said)
    {
        string around = await _browser.GetStringAsync(Opened(fills).At);

        Assert.Contains("<title>Tom &amp; &lt;Jerry&gt;</title>", around, StringComparison.Ordinal);
        Assert.Contains("/disc%201/AUTORUN/menu.ico\"", around, StringComparison.Ordinal);
        Assert.Contains("/disc%201/AUTORUN/a%20%26%20b.hta\"", around, StringComparison.Ordinal);
        Assert.Contains(said, around, StringComparison.Ordinal);
        Assert.DoesNotContain("{{", around, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_menu_in_it_is_told_what_a_browser_does_in_its_own_way()
    {
        Uri at = Opened().At;
        string around = await _browser.GetStringAsync(at);
        await ItIsOpen(at);
        string menu = await _browser.GetStringAsync(new Uri(at, around.Split("menu.src = \"")[1].Split('"')[0]));

        Assert.True(menu.IndexOf("own/windows.js", StringComparison.Ordinal) < menu.IndexOf("own/browser.js", StringComparison.Ordinal));
        Assert.Contains("asBigAs", await _browser.GetStringAsync(new Uri(at, "own/browser.js")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Only_the_browser_that_opened_it_gets_anything()
    {
        Uri at = Opened().At;
        await ItIsOpen(at);
        using HttpClient another = new();

        foreach (string way in new[] { "tab", "here", "own/windows.js", "file" + new Uri(_page).AbsolutePath })
        {
            using HttpResponseMessage back = await another.GetAsync(new Uri(at, way));
            Assert.Equal(HttpStatusCode.NotFound, back.StatusCode);
        }

        using HttpResponseMessage asked = await another.PostAsJsonAsync(new Uri(at, "ask/fileIsThere"), new[] { _page });
        Assert.Equal(HttpStatusCode.NotFound, asked.StatusCode);

        using HttpResponseMessage wants = await another.PostAsync(new Uri(at, "mine"), null);
        Assert.Equal(HttpStatusCode.NotFound, wants.StatusCode);

        using HttpResponseMessage again = await _browser.GetAsync(at);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task A_desktop_that_only_looks_what_is_there_does_not_take_it_from_the_browser()
    {
        Uri at = Opened().At;

        using (HttpClient desktop = new())
        {
            Assert.Contains("iframe", await desktop.GetStringAsync(at), StringComparison.Ordinal);
            using HttpResponseMessage line = await desktop.GetAsync(new Uri(at, "here"));
            Assert.Equal(HttpStatusCode.NotFound, line.StatusCode);
        }

        await ItIsOpen(at);
        Assert.Contains("asBigAs", await _browser.GetStringAsync(new Uri(at, "own/browser.js")), StringComparison.Ordinal);

        // Loaded again in the same tab.
        await ItIsOpen(at);
    }

    [Fact]
    public async Task A_menu_in_a_window_has_no_tab()
    {
        Uri at = _served.Show(_page, _touch, new WhatThePageAsks(_touch, null!, _home));

        foreach (string way in new[] { "tab", "here" })
        {
            using HttpResponseMessage back = await _browser.GetAsync(new Uri(at, $"/{at.Segments[1]}{way}"));
            Assert.Equal(HttpStatusCode.NotFound, back.StatusCode);
        }
    }

    [Fact]
    public async Task A_tab_that_was_closed_is_missed_and_one_that_loads_again_is_not()
    {
        Uri at = Opened().At;
        await ItIsOpen(at);

        Stream first = await _browser.GetStreamAsync(new Uri(at, "here"));
        await first.DisposeAsync();
        Stream second = await _browser.GetStreamAsync(new Uri(at, "here"));

        // Long enough for the first to have been found out and given up.
        await Task.Delay(TimeSpan.FromSeconds(4));
        Assert.Equal(0, _timesGone);

        await second.DisposeAsync();
        await _gone.Task.WaitAsync(LongEnough);
        Assert.Equal(1, _timesGone);
    }

    [Fact]
    public async Task A_menu_that_is_to_go_says_so_to_its_tab_at_once()
    {
        (ATab tab, Uri at) = Opened();
        await ItIsOpen(at);
        using StreamReader line = new(await _browser.GetStreamAsync(new Uri(at, "here")), Encoding.UTF8);

        Assert.StartsWith(":", await line.ReadLineAsync(), StringComparison.Ordinal);
        tab.Shut();

        Assert.Contains("data: shut", await line.ReadToEndAsync().WaitAsync(LongEnough), StringComparison.Ordinal);
    }
}
