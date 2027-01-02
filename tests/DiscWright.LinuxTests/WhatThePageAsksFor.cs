using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

using DiscWright.Linux.ThePage;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>A page served as the web engine gets it, and everything it asks, over the real door.</summary>
public sealed class WhatThePageAsksFor : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("dw-page").FullName;
    private readonly List<string> _log = [];
    private readonly AWindow _window = new();
    private readonly PagesServed _served;
    private readonly HttpClient _engine = new();
    private readonly WhatThePageMayTouch _touch;
    private readonly string _page;
    private readonly Uri _at;

    public WhatThePageAsksFor()
    {
        _served = new PagesServed(_log.Add);
        _page = InHome("preview/disc 1/AUTORUN/arrange.hta", "<html>\n<head>\n<title>x</title></head><body></body></html>");
        _touch = new WhatThePageMayTouch(Path.Combine(_home, "preview", "disc 1"), Path.Combine(_home, "data", "DiscWright"), Path.Combine(_home, "looks"));
        _at = _served.Show(_page, _touch, new WhatThePageAsks(_touch, _window, Path.Combine(_home, "data")));
    }

    public void Dispose()
    {
        _engine.Dispose();
        _served.Dispose();
        Directory.Delete(_home, recursive: true);
    }

    private string Key => _at.Segments[1].TrimEnd('/');

    private string InHome(string path, string text)
    {
        string whole = Path.Combine(_home, path);
        Directory.CreateDirectory(Path.GetDirectoryName(whole)!);
        File.WriteAllText(whole, text);
        return whole;
    }

    private async Task<JsonElement> Ask(string what, params object[] with)
    {
        using HttpResponseMessage back = await _engine.PostAsJsonAsync(new Uri(_at, $"/{Key}/ask/{what}"), with);
        Assert.Equal(HttpStatusCode.OK, back.StatusCode);
        return await back.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<JsonElement> Answer(string what, params object[] with)
    {
        JsonElement back = await Ask(what, with);
        Assert.False(back.TryGetProperty("wrong", out JsonElement wrong), wrong.ToString());
        return back.GetProperty("answer");
    }

    private async Task Refused(string what, params object[] with) =>
        Assert.True((await Ask(what, with)).TryGetProperty("wrong", out _), what + " was allowed");

    private Task<HttpResponseMessage> File_(string path) => _engine.GetAsync(new Uri(_at, $"/{Key}/file{Uri.EscapeDataString(path).Replace("%2F", "/", StringComparison.Ordinal)}"));

    private static string Said(string path) => PathsInThePage.Into(path);

    [Fact]
    public async Task The_page_comes_ready_and_brings_its_scripts()
    {
        string page = await _engine.GetStringAsync(_at);

        Assert.Contains($"/{Key}/own/windows.js", page, StringComparison.Ordinal);
        Assert.Contains("ActiveXObject", await _engine.GetStringAsync(new Uri(_at, $"/{Key}/own/windows.js")), StringComparison.Ordinal);
        Assert.Contains("edTheFileChosen", await _engine.GetStringAsync(new Uri(_at, $"/{Key}/own/hooks.js")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/0123456789abcdef0123456789abcdef/own/windows.js")]
    [InlineData("/KEY/own/other.js")]
    [InlineData("/KEY/ask/screen")]
    [InlineData("/KEY/nothing/x")]
    public async Task Without_the_key_or_for_anything_else_there_is_nothing(string way)
    {
        using HttpResponseMessage back = await _engine.GetAsync(new Uri(_at, way.Replace("KEY", Key, StringComparison.Ordinal)));
        Assert.Equal(HttpStatusCode.NotFound, back.StatusCode);
    }

    [Fact]
    public async Task A_page_let_go_is_not_there_any_more()
    {
        _served.LetGo(_at);
        using HttpResponseMessage back = await _engine.GetAsync(_at);
        Assert.Equal(HttpStatusCode.NotFound, back.StatusCode);
    }

    [Fact]
    public void Nobody_is_let_in_who_calls_this_computer_by_another_name()
    {
        using TcpClient line = new("127.0.0.1", _at.Port);
        line.GetStream().Write(Encoding.ASCII.GetBytes($"GET {_at.AbsolutePath} HTTP/1.1\r\nHost: somewhere.example:{_at.Port}\r\nConnection: close\r\n\r\n"));
        using StreamReader back = new(line.GetStream());

        Assert.DoesNotContain(" 200 ", back.ReadLine() ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task It_reads_its_own_folder_and_nothing_beside_it()
    {
        InHome("preview/disc 1/AUTORUN/design/a & b #1 100% ç.png", "picture");
        InHome("preview/disc 10/secret.png", "no");

        using HttpResponseMessage mine = await File_(Path.Combine(_home, "preview/disc 1/AUTORUN/design/a & b #1 100% ç.png"));
        Assert.Equal("picture", await mine.Content.ReadAsStringAsync());
        Assert.Equal("image/png", mine.Content.Headers.ContentType!.ToString());

        using HttpResponseMessage beside = await File_(Path.Combine(_home, "preview/disc 10/secret.png"));
        Assert.Equal(HttpStatusCode.NotFound, beside.StatusCode);

        string round = Path.Combine(_home, "preview/disc 1/../disc 10/secret.png");
        await Refused("read", Said(round));
        await Refused("delete", Said(round));
        await Refused("write", Said(round), "x", false);
        await Refused("copyAFile", Said(round), Said(Path.Combine(_home, "preview/disc 1/got.png")), true);
        Assert.False((await Answer("fileIsThere", Said(round))).GetBoolean());
        Assert.Equal("no", File.ReadAllText(Path.Combine(_home, "preview/disc 10/secret.png")));
    }

    [Fact]
    public async Task A_video_is_handed_over_in_the_pieces_it_is_asked_for()
    {
        InHome("preview/disc 1/AUTORUN/a.mp4", "0123456789");
        Uri video = new(_at, $"/{Key}/file{_home}/preview/disc%201/AUTORUN/a.mp4");

        async Task<(HttpStatusCode, string, string?)> Part(string range)
        {
            using HttpRequestMessage ask = new(HttpMethod.Get, video);
            ask.Headers.TryAddWithoutValidation("Range", range);
            using HttpResponseMessage back = await _engine.SendAsync(ask);
            return (back.StatusCode, await back.Content.ReadAsStringAsync(), back.Content.Headers.ContentRange?.ToString());
        }

        Assert.Equal((HttpStatusCode.PartialContent, "01", "bytes 0-1/10"), await Part("bytes=0-1"));
        Assert.Equal((HttpStatusCode.PartialContent, "456789", "bytes 4-9/10"), await Part("bytes=4-"));
        Assert.Equal((HttpStatusCode.PartialContent, "789", "bytes 7-9/10"), await Part("bytes=-3"));
        Assert.Equal((HttpStatusCode.PartialContent, "89", "bytes 8-9/10"), await Part("bytes=8-500"));
        Assert.Equal(HttpStatusCode.RequestedRangeNotSatisfiable, (await Part("bytes=10-")).Item1);
    }

    [Fact]
    public async Task A_picture_somebody_chose_may_be_read_and_nothing_else_there()
    {
        string chosen = InHome("Pictures/mine.png", "mine");
        InHome("Pictures/other.png", "other");
        await Refused("sizeOfAFile", Said(chosen));
        _window.Chosen = chosen;

        Assert.Equal(Said(chosen), (await Answer("chooseAFile", "image/png")).GetString());
        Assert.Equal("image/png", _window.Endings);
        Assert.Equal(4, (await Answer("sizeOfAFile", Said(chosen))).GetInt32());

        await Refused("write", Said(chosen), "x", false);
        await Refused("delete", Said(chosen));
        await Refused("read", Said(Path.Combine(_home, "Pictures/other.png")));
    }

    [Fact]
    public async Task A_part_brings_the_pictures_beside_it_and_nothing_else()
    {
        string part = InHome("Parts/border.json", """{"border": "a.png"}""");
        InHome("Parts/a.png", "a");
        InHome("Parts/letter.txt", "private");
        InHome("Parts/below/b.png", "b");
        _window.Chosen = part;
        await Answer("chooseAFile", ".json,.zip");

        Assert.Equal("""{"border": "a.png"}""", (await Answer("read", Said(part))).GetString());
        Assert.True((await Answer("fileIsThere", Said(Path.Combine(_home, "Parts/a.png")))).GetBoolean());
        await Refused("read", Said(Path.Combine(_home, "Parts/letter.txt")));
        await Refused("read", Said(Path.Combine(_home, "Parts/below/b.png")));
    }

    [Fact]
    public async Task What_DiscWright_took_out_of_a_ZIP_may_be_read_and_not_changed()
    {
        string part = InHome("looks/ab12/border.json", "{}");

        // As it says where the part is: the whole path, and the end of a line.
        string note = InHome("preview/disc 1/AUTORUN/checked/1.part", part + "\r\n");
        Assert.Equal(Said(part) + "\r\n", (await Answer("read", Said(note))).GetString());

        Assert.Equal("{}", (await Answer("read", Said(part))).GetString());
        await Refused("write", Said(part), "x", false);
        await Refused("delete", Said(part));
    }

    [Fact]
    public async Task A_part_is_kept_in_the_folder_that_was_chosen()
    {
        string keep = Directory.CreateDirectory(Path.Combine(_home, "Keep")).FullName;
        _window.Folder = keep;
        string into = (await Answer("chooseAFolder", "Where to keep it")).GetString()! + @"\My border";

        Assert.False((await Answer("folderIsThere", into)).GetBoolean());
        await Answer("makeAFolder", into);
        await Answer("write", into + @"\border.json", """{"file": "a.png"}""", false);
        Assert.Equal("""{"file": "a.png"}""", File.ReadAllText(Path.Combine(keep, "My border", "border.json")));

        // Nobody chose anything: nothing comes back.
        _window.Folder = null;
        Assert.Equal(JsonValueKind.Null, (await Answer("chooseAFolder", "x")).ValueKind);
    }

    [Fact]
    public async Task What_it_arranged_is_written_as_DiscWright_reads_it()
    {
        string design = Path.Combine(_home, "preview/disc 1/AUTORUN/design.json");
        await Answer("write", Said(design), """{"border": "\\\\linux\\home\\me\\ç.png"}""", true);

        Assert.Equal([0xFF, 0xFE], File.ReadAllBytes(design)[..2]);
        Assert.Equal("""{"border": "/home/me/ç.png"}""", File.ReadAllText(design));
        Assert.Equal("""{"border": "\\\\linux\\home\\me\\ç.png"}""", (await Answer("read", Said(design))).GetString());

        // The way it leaves a note: written under another name and then moved.
        await Answer("moveAFile", Said(design), Said(design + ".txt"));
        Assert.False((await Answer("fileIsThere", Said(design))).GetBoolean());
        await Answer("delete", Said(design + ".txt"));
        await Refused("read", Said(design + ".txt"));
        await Refused("delete", Said(design + ".txt"));
    }

    [Fact]
    public async Task Its_own_notes_are_kept_also_on_a_new_account()
    {
        Directory.CreateDirectory(Path.Combine(_home, "data"));
        string data = (await Answer("folder", "%LOCALAPPDATA%")).GetString()!;
        Assert.Equal(Said(Path.Combine(_home, "data")), data);

        Assert.True((await Answer("folderIsThere", data)).GetBoolean());
        Assert.False((await Answer("folderIsThere", data + @"\DiscWright")).GetBoolean());
        await Answer("makeAFolder", data + @"\DiscWright");
        await Answer("write", data + @"\DiscWright\Arranging.txt", "1400 720", false);
        Assert.Equal("1400 720", File.ReadAllText(Path.Combine(_home, "data/DiscWright/Arranging.txt")));

        InHome("data/DiscWright/Look.txt", "dark");
        await Refused("read", data + @"\DiscWright\Look.txt");
        await Refused("write", data + @"\DiscWright\Look.txt", "x", false);
        await Refused("makeAFolder", data + @"\Another");
    }

    [Fact]
    public async Task What_it_does_with_its_window_arrives_there()
    {
        JsonElement screen = await Answer("screen");
        Assert.Equal((1920, 1040, 1.5), (screen.GetProperty("wide").GetInt32(), screen.GetProperty("roomHigh").GetInt32(), screen.GetProperty("scaled").GetDouble()));
        Assert.Equal(-32000, (await Answer("place")).GetProperty("left").GetInt32());

        await Answer("resize", 760.4, 480);
        await Answer("move", -5, 7);
        await Answer("say", "a word");
        string border = InHome("preview/disc 1/AUTORUN/b.png", "x"), elsewhere = InHome("b.png", "x");
        string line = $"\"{Said(_page)}shape.exe\" \"t\" \"{{0}}\" 760 480";
        Assert.True((await Answer("cut", string.Format(null, line, "round:8"))).GetBoolean());
        Assert.True((await Answer("cut", string.Format(null, line, Said(border)))).GetBoolean());
        Assert.False((await Answer("cut", string.Format(null, line, Said(elsewhere)))).GetBoolean());
        Assert.False((await Answer("cut", "shape.exe x")).GetBoolean());
        Assert.Equal(7, (await Answer("open", Said(_page))).GetInt32());
        Assert.True((await Answer("isOpen", 7)).GetBoolean());
        await Answer("bringForward", 7);
        await Answer("close", 7);
        await Answer("putAway");
        await Answer("noVideo", Said(_page));
        await Answer("noVideo", Said(_page + "x"));
        await Answer("shut");

        Assert.Equal(["resize 760 480", "move -5 7", "say a word", "cut ", "cut " + border, "open " + _page, "forward 7", "close 7", "away", "no video", "shut"], _window.Done);

        await Refused("open", Said(InHome("other.hta", "x")));
        await Refused("format", "C:");
    }

    [Fact]
    public async Task What_broke_in_it_is_in_the_log()
    {
        await Ask("broke", "x is not defined (menu.js:5:1)");
        Assert.Contains("The menu's page: x is not defined (menu.js:5:1)", _log);
    }

    [Fact]
    public async Task A_page_waiting_for_a_file_window_does_not_hold_the_others_up()
    {
        using ManualResetEventSlim closed = new();
        _window.Waits = closed;
        Task<JsonElement> waiting = Answer("chooseAFile", "image/png");

        await Answer("screen").WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(waiting.IsCompleted);

        closed.Set();
        await waiting;
    }

    /// <remarks>WebKitGTK hangs up after ten seconds without an answer, and the file was lost.</remarks>
    [Fact]
    public async Task An_answer_that_takes_long_is_promised_in_time_and_asked_for_again()
    {
        using ManualResetEventSlim closed = new();
        _window.Waits = closed;

        JsonElement first = await Ask("chooseAFile", "image/png").WaitAsync(TimeSpan.FromSeconds(8));
        JsonElement second = await Ask("again", first.GetProperty("later").GetString()!).WaitAsync(TimeSpan.FromSeconds(8));
        closed.Set();
        JsonElement last = await Ask("again", second.GetProperty("later").GetString()!);

        Assert.True(last.TryGetProperty("answer", out _));

        // Given once, and to nobody who makes one up.
        await Refused("again", second.GetProperty("later").GetString()!);
        await Refused("again");
    }

    private sealed class AWindow : IAmThePagesWindow
    {
        public List<string> Done { get; } = [];

        public string? Chosen { get; set; }

        public string? Folder { get; set; }

        public string? Endings { get; private set; }

        public ManualResetEventSlim? Waits { get; set; }

        public TheScreen Screen => new(1920, 1080, 1920, 1040, 1.5);

        public (int Left, int Top) Place => (-32000, -32000);

        public void Resize(int wide, int high) => Done.Add($"resize {wide} {high}");

        public void Move(int left, int top) => Done.Add($"move {left} {top}");

        public void Shut() => Done.Add("shut");

        public void PutAway() => Done.Add("away");

        public void HasNoVideo() => Done.Add("no video");

        public void Say(string words) => Done.Add("say " + words);

        public string? ChooseAFile(string endings)
        {
            Endings = endings;
            Waits?.Wait();
            return Chosen;
        }

        public string? ChooseAFolder(string title) => Folder;

        public int Open(string menu)
        {
            Done.Add("open " + menu);
            return 7;
        }

        public bool IsOpen(int which) => which == 7;

        public void Close(int which) => Done.Add("close " + which);

        public void BringForward(int which) => Done.Add("forward " + which);

        public bool CutToShape(TheShapeOfAWindow shape)
        {
            Done.Add("cut " + shape.Picture);
            return true;
        }

        public void OpenAFolder(string folder) => Done.Add("folder " + folder);
    }
}
