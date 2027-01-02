using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace DiscWright.Linux.ThePage;

/// <summary>
/// A tab of somebody's own browser with a menu in it, for a computer that has
/// no web engine DiscWright could show one with.
/// </summary>
/// <remarks>
/// <para>
/// A tab is not DiscWright's: nothing says when it was closed, and nothing
/// shuts it. So <c>tab.html</c> around the menu holds one line open as long
/// as it is there, and is told over that line when the menu is to go.
/// </para>
/// <para>
/// <strong>The address works for one browser only.</strong> It is handed to
/// the browser on its command line, which everybody on this computer may
/// read. The first page that opens there asks for a word of its own, and from
/// then on nobody gets anything without it.
/// </para>
/// <para>
/// It has to ask, and is not given the word with the page. KDE can fetch an
/// address itself to see what kind of thing is there, and only then start a
/// browser, which found the word given away.
/// </para>
/// </remarks>
/// <param name="its">What the page says of its window.</param>
/// <param name="whenItHasGone">Told once, when somebody has closed the tab. From any thread.</param>
/// <param name="patience">How long a tab may be away, as it is while it loads again.</param>
public sealed class ATab(AMenuForThisEngine.ItsWindow its, Action whenItHasGone, TimeSpan? patience = null)
{
    private const string ItsWord = "menu";

    private static readonly TimeSpan NowAndThen = TimeSpan.FromSeconds(1);

    private readonly TimeSpan _patience = patience ?? TimeSpan.FromSeconds(4);
    private readonly object _line = new();
    private bool _isOver;
    private string? _word;
    private int _here;
    private int _wasTold;

    /// <summary>
    /// Whether whoever asks may have this: the browser it is open in may have
    /// everything, and until there is one, anybody the page around the menu.
    /// </summary>
    internal bool MayHave(HttpListenerRequest asked, string what) =>
        Volatile.Read(ref _word) is string word ? asked.Cookies[ItsWord]?.Value == word : what is "tab" or "mine";

    /// <summary>The page is open in a browser: that one has it from now on.</summary>
    /// <returns>Whether it was this one. Of two at once only the first gets it.</returns>
    internal bool IsMine(HttpListenerRequest asked, HttpListenerResponse back, string key)
    {
        string anew = RandomNumberGenerator.GetHexString(32, lowercase: true);

        if (Interlocked.CompareExchange(ref _word, anew, null) is string word)
        {
            // The same tab, loaded again.
            return asked.Cookies[ItsWord]?.Value == word;
        }

        back.Headers["Set-Cookie"] = $"{ItsWord}={anew}; Path=/{key}/; HttpOnly; SameSite=Strict";

        return true;
    }

    /// <summary>The page around the menu.</summary>
    /// <param name="around">The text of tab.html.</param>
    /// <param name="page">Where the menu itself is.</param>
    internal string Around(string around, string page) => around
        .Replace("{{page}}", page, StringComparison.Ordinal)
        .Replace("{{icon}}", page[..(page.LastIndexOf('/') + 1)] + "menu.ico", StringComparison.Ordinal)
        .Replace("{{fills}}", its.MayBeMadeBigger ? "true" : "false", StringComparison.Ordinal)
        .Replace("{{title}}", WebUtility.HtmlEncode(its.Title), StringComparison.Ordinal);

    /// <summary>Holds the line the tab keeps open, until one of the two ends goes.</summary>
    internal void Hold(HttpListenerResponse back)
    {
        Interlocked.Increment(ref _here);

        try
        {
            back.ContentType = "text/event-stream";
            back.SendChunked = true;

            while (true)
            {
                bool over = Volatile.Read(ref _isOver);

                // A line that begins with a colon is heard by nobody. It is
                // sent because only sending finds out that the tab has gone.
                back.OutputStream.Write(Encoding.ASCII.GetBytes(over ? "data: shut\n\n" : ": here\n\n"));
                back.OutputStream.Flush();

                if (over)
                {
                    return;
                }

                lock (_line)
                {
                    if (!_isOver)
                    {
                        Monitor.Wait(_line, NowAndThen);
                    }
                }
            }
        }
        finally
        {
            Interlocked.Decrement(ref _here);
            _ = SayItWent();
        }
    }

    /// <summary>The menu is to go: the tab says so and can be closed.</summary>
    public void Shut()
    {
        lock (_line)
        {
            _isOver = true;
            Monitor.PulseAll(_line);
        }
    }

    private async Task SayItWent()
    {
        await Task.Delay(_patience).ConfigureAwait(false);

        if (Volatile.Read(ref _here) == 0 && Interlocked.Exchange(ref _wasTold, 1) == 0)
        {
            whenItHasGone();
        }
    }
}
