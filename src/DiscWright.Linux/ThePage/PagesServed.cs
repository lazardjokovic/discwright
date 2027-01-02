using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DiscWright.Linux.ThePage;

/// <summary>
/// Hands a menu to the web engine that shows it, and answers what it asks.
/// </summary>
/// <remarks>
/// <para>
/// A web engine reads a page from an address and not from a disk, and it lets
/// a page wait for an answer, which the menu does all the time. So this
/// listens at 127.0.0.1, which no other computer can reach.
/// </para>
/// <para>
/// <strong>Every page has a key of its own in its address.</strong> Another
/// page in the same browser can guess where this listens and not the key, and
/// without it there is nothing here. The key is dead when the page's window
/// is shut. A request that calls this computer by another name is turned away
/// before it gets here, which is how a page somewhere else would try to be
/// taken for one of these.
/// </para>
/// </remarks>
/// <param name="log">Told what a page asked for and did not get, and what broke in it.</param>
public sealed class PagesServed(Action<string> log) : IDisposable
{
    private const int TriesForADoor = 50;

    /// <summary>How long a page waits for one answer before it is told to ask again. WebKitGTK hangs up after ten seconds.</summary>
    private static readonly TimeSpan NotYet = TimeSpan.FromSeconds(4);

    private static readonly Dictionary<string, string> Kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        [".hta"] = "text/html; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".json"] = "application/json; charset=utf-8",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".bmp"] = "image/bmp",
        [".webp"] = "image/webp",
        [".ico"] = "image/x-icon",
        [".mp4"] = "video/mp4",
        [".mp3"] = "audio/mpeg",
        [".wav"] = "audio/wav",
        [".wma"] = "audio/x-ms-wma",
        [".ttf"] = "font/ttf",
        [".otf"] = "font/otf",
    };

    private readonly ConcurrentDictionary<string, Shown> _pages = new(StringComparer.Ordinal);
    private readonly Lock _opening = new();
    private HttpListener? _door;
    private string _at = string.Empty;

    private sealed record Shown(string Page, WhatThePageMayTouch Touch, WhatThePageAsks Asks, ATab? Tab)
    {
        /// <summary>What it asked and has no answer to yet: a file window is open, or a box waits to be read.</summary>
        public ConcurrentDictionary<string, Task<object?>> Waiting { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>The address this page is at from now on, until it is let go.</summary>
    /// <param name="page">The page, as it was written for the disc.</param>
    /// <param name="touch">Which files it may have.</param>
    /// <param name="asks">What answers it.</param>
    /// <param name="tab">The browser's tab it is shown in, when it has no window of its own.</param>
    public Uri Show(string page, WhatThePageMayTouch touch, WhatThePageAsks asks, ATab? tab = null)
    {
        Open();

        string key = RandomNumberGenerator.GetHexString(32, lowercase: true);
        _pages[key] = new Shown(page, touch, asks, tab);

        return new Uri(tab is null ? $"{_at}{key}/file{InAnAddress(page)}" : $"{_at}{key}/tab");
    }

    /// <summary>Its window is shut: nothing at that address any more.</summary>
    public void LetGo(Uri address) => _pages.TryRemove(address.Segments[1].TrimEnd('/'), out _);

    public void Dispose()
    {
        _pages.Clear();
        _door?.Close();
    }

    private static string InAnAddress(string path) => string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

    private void Open()
    {
        lock (_opening)
        {
            for (int again = 0; _door is null; again++)
            {
                string at = $"http://127.0.0.1:{RandomNumberGenerator.GetInt32(20000, 60000)}/";
                HttpListener door = new();
                door.Prefixes.Add(at);

                try
                {
                    door.Start();
                }
                catch (HttpListenerException) when (again < TriesForADoor)
                {
                    // Somebody else listens there.
                    door.Close();
                    continue;
                }

                (_door, _at) = (door, at);
                _ = Task.Run(() => Listen(door));
            }
        }
    }

    private async Task Listen(HttpListener door)
    {
        while (door.IsListening)
        {
            HttpListenerContext asked;

            try
            {
                asked = await door.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception shut) when (shut is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                return;
            }

            // Beside each other: a page waiting for a file window must not
            // keep its own pictures, or another page, waiting with it.
            _ = Task.Factory.StartNew(() => Answer(asked), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
    }

    private void Answer(HttpListenerContext asked)
    {
        try
        {
            using HttpListenerResponse back = asked.Response;

            // One line for each question. Used again after a question with a
            // body, this listener now and then hung up instead of answering:
            // only 6 runs of 60 came through on a busy machine.
            back.KeepAlive = false;
            back.Headers["Cache-Control"] = "no-store";
            back.Headers["Referrer-Policy"] = "no-referrer";
            back.Headers["X-Content-Type-Options"] = "nosniff";
            back.Headers["Content-Security-Policy"] =
                "default-src 'self' 'unsafe-inline' 'unsafe-eval' data: blob:; frame-ancestors 'self'; form-action 'none'";

            string[] way = (asked.Request.Url?.AbsolutePath ?? "/").Split('/', 4);

            if (way.Length < 3 || !_pages.TryGetValue(way[1], out Shown? page) || page.Tab?.MayHave(asked.Request, way[2]) == false)
            {
                back.StatusCode = 404;
                return;
            }

            string rest = way.Length == 4 ? way[3] : string.Empty;

            switch (way[2], asked.Request.HttpMethod)
            {
                case ("tab", "GET") when page.Tab is not null:
                    Send(back, Kinds[".hta"], Encoding.UTF8.GetBytes(
                        page.Tab.Around(Encoding.UTF8.GetString(Ours("tab.html")!), $"/{way[1]}/file{InAnAddress(page.Page)}")));
                    break;
                case ("mine", "POST") when page.Tab is not null:
                    back.StatusCode = page.Tab.IsMine(asked.Request, back, way[1]) ? 204 : 404;
                    break;
                case ("here", "GET") when page.Tab is not null:
                    page.Tab.Hold(back);
                    break;
                case ("file", "GET"):
                    HandOver(asked.Request, back, page, '/' + Uri.UnescapeDataString(rest), way[1]);
                    break;
                case ("own", "GET"):
                    OneOfOurs(back, rest);
                    break;
                case ("ask", "POST"):
                    AnswerAQuestion(asked.Request, back, page, rest);
                    break;
                default:
                    back.StatusCode = 404;
                    break;
            }
        }
        catch (Exception gone) when (gone is HttpListenerException or IOException or ObjectDisposedException or InvalidOperationException)
        {
            // The engine hung up, which it does in the middle of every video.
        }
    }

    private void AnswerAQuestion(HttpListenerRequest asked, HttpListenerResponse back, Shown page, string what)
    {
        object answer;

        try
        {
            using StreamReader reading = new(asked.InputStream, Encoding.UTF8);
            using JsonDocument said = JsonDocument.Parse(reading.ReadToEnd());

            if (what == "broke")
            {
                log("The menu's page: " + said.RootElement[0]);
                answer = new { };
            }
            else
            {
                answer = AnsweredInTime(page, what, [.. said.RootElement.EnumerateArray().Select(each => each.Clone())]);
            }
        }
        catch (Exception cannot) when (cannot is WhatThePageAsks.CannotBeDoneException or JsonException or InvalidOperationException)
        {
            answer = new { wrong = cannot.Message };
        }

        Send(back, "application/json; charset=utf-8", JsonSerializer.SerializeToUtf8Bytes(answer));
    }

    /// <summary>The answer, or where to ask for it again when it is not there yet.</summary>
    private static object AnsweredInTime(Shown page, string what, JsonElement[] with)
    {
        string which = what == "again" && with.Length == 1 ? with[0].ToString() : string.Empty;

        if (!page.Waiting.TryRemove(which, out Task<object?>? answering))
        {
            answering = Task.Run(() => page.Asks.Answer(what, with));
        }

        if (Task.WaitAny([answering], NotYet) < 0)
        {
            which = Guid.NewGuid().ToString("N");
            page.Waiting[which] = answering;

            return new { later = which };
        }

        return new { answer = answering.GetAwaiter().GetResult() };
    }

    private static void OneOfOurs(HttpListenerResponse back, string name)
    {
        if (Path.GetExtension(name) != ".js" || Ours(name) is not byte[] whole)
        {
            back.StatusCode = 404;
            return;
        }

        Send(back, Kinds[".js"], whole);
    }

    private static byte[]? Ours(string name)
    {
        using Stream? ours = typeof(PagesServed).Assembly.GetManifestResourceStream("ThePage." + name);

        if (ours is null)
        {
            return null;
        }

        using MemoryStream whole = new();
        ours.CopyTo(whole);

        return whole.ToArray();
    }

    private void HandOver(HttpListenerRequest asked, HttpListenerResponse back, Shown page, string path, string key)
    {
        if (!page.Touch.MayRead(path) || !File.Exists(path))
        {
            log($"The menu's page asked for {path}, which is not there for it.");
            back.StatusCode = 404;
            return;
        }

        string kind = Kinds.GetValueOrDefault(Path.GetExtension(path), "application/octet-stream");

        if (Path.GetExtension(path).Equals(".hta", StringComparison.OrdinalIgnoreCase))
        {
            Send(back, kind, Encoding.UTF8.GetBytes(AMenuForThisEngine.Of(File.ReadAllText(path), $"/{key}/own/", page.Tab is not null)));
            return;
        }

        using FileStream file = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        (long from, long length) = ThePartWanted(asked.Headers["Range"], file.Length);

        if (length < 0)
        {
            back.StatusCode = 416;
            back.Headers["Content-Range"] = $"bytes */{file.Length}";
            return;
        }

        back.ContentType = kind;
        back.Headers["Accept-Ranges"] = "bytes";

        if (asked.Headers["Range"] is not null)
        {
            back.StatusCode = 206;
            back.Headers["Content-Range"] = $"bytes {from}-{from + length - 1}/{file.Length}";
        }

        back.ContentLength64 = length;
        file.Position = from;
        CopyAPart(file, back.OutputStream, length);
    }

    /// <summary>A video is asked for in pieces, "bytes=0-1" and then from wherever it is played.</summary>
    /// <returns>Where it begins and how long it is, or a length below nothing when there is no such part.</returns>
    internal static (long From, long Length) ThePartWanted(string? range, long all)
    {
        if (range is null || !range.StartsWith("bytes=", StringComparison.Ordinal) || range.Contains(','))
        {
            return (0, all);
        }

        string[] ends = range[6..].Split('-', 2);
        bool begins = long.TryParse(ends[0], out long from), stops = long.TryParse(ends[^1], out long to) && ends.Length == 2;

        (from, to) = (begins, stops) switch
        {
            (true, true) => (from, Math.Min(to, all - 1)),
            (true, false) => (from, all - 1),
            (false, true) => (Math.Max(0, all - to), all - 1),
            _ => (0, all - 1),
        };

        return from < all && from <= to ? (from, to - from + 1) : (0, -1);
    }

    private static void CopyAPart(FileStream file, Stream to, long length)
    {
        byte[] piece = new byte[81920];

        while (length > 0 && file.Read(piece, 0, (int)Math.Min(piece.Length, length)) is int read and > 0)
        {
            to.Write(piece, 0, read);
            length -= read;
        }
    }

    private static void Send(HttpListenerResponse back, string kind, byte[] whole)
    {
        back.ContentType = kind;
        back.ContentLength64 = whole.Length;
        back.OutputStream.Write(whole);
    }
}
