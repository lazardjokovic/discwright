namespace DiscWright.Platform;

/// <summary>
/// The file a menu being arranged saves into, looked at now and then, and
/// handed on each time it has changed.
/// </summary>
/// <remarks>
/// <para>
/// The page a menu is arranged in keeps every change in a file beside itself
/// as it is made, and has no Save. Somebody arranges the menu, leaves that
/// window where it is and presses Build: the disc has to be the menu on their
/// screen. So the file is looked at while the page is open, not only when it
/// closes, and once more before anything empties the folder it is in.
/// </para>
/// <para>
/// Apart from the window so that what follows a file can be held to account
/// without one, and so that the window says only when to look. It knows
/// nothing of what a design is: what it read goes to whoever asked, as text.
/// </para>
/// <para>
/// Each look also answers the pictures the page has asked to see, when it is
/// handed something to answer them with: see <see cref="PicturesThePageAsksFor"/>.
/// </para>
/// </remarks>
public sealed class WhatIsBeingArranged(Action<string> take, PicturesThePageAsksFor? pictures = null)
{
    private string? _file;

    private DateTime _lastTaken;

    /// <summary>Whether a file is being followed.</summary>
    public bool IsFollowing => _file is not null;

    /// <summary>
    /// Follows this file from now on. Whatever an earlier one held is taken
    /// first, because its folder may be about to be emptied.
    /// </summary>
    public void Follow(string file)
    {
        Stop();

        _file = file;
        _lastTaken = default;
    }

    /// <summary>
    /// Hands on what the file holds, when it has been written since the last
    /// look. A file caught half written, or held by the page for a moment,
    /// is left for the next look.
    /// </summary>
    public void Look()
    {
        if (_file is not string file)
        {
            return;
        }

        // First, and whether or not the design has changed: the page is
        // waiting on these to show a part it has just been given.
        if (pictures is not null && Path.GetDirectoryName(file) is string folder)
        {
            pictures.Answer(folder);
        }

        try
        {
            if (!File.Exists(file))
            {
                return;
            }

            DateTime written = File.GetLastWriteTimeUtc(file);

            if (written == _lastTaken)
            {
                return;
            }

            string text = File.ReadAllText(file);

            _lastTaken = written;
            take(text);
        }
        catch (Exception busy) when (busy is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>One last look, and no more.</summary>
    public void Stop()
    {
        Look();
        _file = null;
    }
}
