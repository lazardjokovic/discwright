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
    /// <summary>Where the page puts what it asks the app to do: one file for each, named by what is wanted.</summary>
    public const string WantedFolder = "wanted";

    /// <summary>The page asks for Artwork, music and extras to be opened.</summary>
    public const string Artwork = "artwork";

    /// <summary>The page asks to be written and opened again, from the project as it is now.</summary>
    public const string Again = "again";

    /// <summary>The page asks for another picture behind the menu: its path is in the note, or nothing to take it off.</summary>
    public const string Background = "background";

    /// <summary>The page asks for the menu to be written in a font file of somebody's own: its path is in the note.</summary>
    public const string Font = "font";

    /// <summary>What the page asks for when another way for the background to fit was chosen on it.</summary>
    public const string Fit = "fit";

    /// <summary>Beside the page: something to say on it, once. The page takes it away.</summary>
    public const string SaidFile = "said.txt";

    /// <summary>Beside the page while the project is no longer what the page was written from, and gone when it is again.</summary>
    public const string MovedOnFile = "moved-on.txt";

    /// <summary>
    /// Beside the page: which program is following it, by its number. A
    /// window in the background may not put itself in front, and the page,
    /// which is in front when somebody presses its button, may put this one.
    /// </summary>
    public const string TheAppsFile = "app.txt";

    private string? _file;

    private DateTime _lastTaken;

    private string? _writtenFrom;

    /// <summary>
    /// What a page written now would be written from. Read when a page starts
    /// being followed and at every look, to tell the page when it has fallen
    /// behind. Nothing is told while this is nothing.
    /// </summary>
    public Func<string>? WrittenFrom { get; set; }

    /// <summary>What to do as a page starts being followed, before anything it saves is taken.</summary>
    public Action? Opened { get; set; }

    /// <summary>
    /// What to do when the page asks for something: <see cref="Artwork"/> or
    /// <see cref="Again"/>. Anything else in its folder is thrown away
    /// unanswered, so a page can ask for nothing this program does not offer.
    /// </summary>
    public Action<string>? Asked { get; set; }

    /// <summary>
    /// What to do with a file the page hands over: <see cref="Background"/>
    /// or <see cref="Font"/>, and its path, or nothing at all to take the
    /// background off.
    /// </summary>
    public Action<string, string>? Handed { get; set; }

    /// <summary>Has the page being followed say this.</summary>
    public void Say(string words)
    {
        if (Path.GetDirectoryName(_file) is not string folder)
        {
            return;
        }

        try
        {
            // Given its name once it is whole, so it is never read half written.
            string note = Path.Combine(folder, SaidFile);

            File.WriteAllText(note + ".tmp", words, System.Text.Encoding.Unicode);
            File.Move(note + ".tmp", note, overwrite: true);
        }
        catch (Exception busy) when (busy is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Whether the project is no longer what the page being followed was written from.</summary>
    public bool TheDiscHasMovedOn =>
        _file is not null && _writtenFrom is not null && WrittenFrom is not null && WrittenFrom() != _writtenFrom;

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

        // Told first: what the page was written from counts the letters'
        // colour as the page was opened with it.
        Opened?.Invoke();
        _writtenFrom = WrittenFrom?.Invoke();

        try
        {
            if (Path.GetDirectoryName(file) is string folder && Directory.Exists(folder))
            {
                File.Delete(Path.Combine(folder, MovedOnFile));
                File.WriteAllText(Path.Combine(folder, TheAppsFile), Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        catch (Exception busy) when (busy is IOException or UnauthorizedAccessException)
        {
            // The page then cannot put this window in front, and says so.
        }
    }

    /// <summary>
    /// Hands on what the file holds, when it has been written since the last
    /// look. A file caught half written, or held by the page for a moment,
    /// is left for the next look.
    /// </summary>
    public void Look() => Look(answering: true);

    /// <summary>
    /// The same, answering nothing it asks for. What is about to be asked or
    /// written down needs the page as it stands, and a change made there
    /// since the last look would be lost without a word: a disc closed
    /// within a second of the last part moved.
    /// </summary>
    public void TakeWhatItSaved() => Look(answering: false);

    private void Look(bool answering)
    {
        if (_file is not string file)
        {
            return;
        }

        string? folder = Path.GetDirectoryName(file);

        // First, and whether or not the design has changed: the page is
        // waiting on these to show a part it has just been given.
        if (pictures is not null && folder is not null)
        {
            pictures.Answer(folder);
        }

        TakeWhatWasSaved(file);

        if (folder is null)
        {
            return;
        }

        // After what the page saved has been taken, so nothing the page did
        // itself is ever counted as done behind its back.
        SayWhetherTheDiscMovedOn(folder);

        // Last, because what is asked for may open a window or write the page
        // again, and everything above is then finished with.
        if (answering)
        {
            AnswerWhatIsWanted(folder);
        }
    }

    /// <summary>
    /// Leaves a note beside the page while the project is not what the page
    /// was written from, and takes it away when it is again: somebody who
    /// changes a thing and changes it back is shown nothing stale.
    /// </summary>
    private void SayWhetherTheDiscMovedOn(string folder)
    {
        if (WrittenFrom is null || _writtenFrom is null)
        {
            return;
        }

        string note = Path.Combine(folder, MovedOnFile);

        try
        {
            bool moved = WrittenFrom() != _writtenFrom;

            if (moved && !File.Exists(note))
            {
                File.WriteAllText(note, "moved on");
            }
            else if (!moved && File.Exists(note))
            {
                File.Delete(note);
            }
        }
        catch (Exception busy) when (busy is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>
    /// Hands on what the page has asked the app to do since the last look.
    /// Each ask is taken away before it is answered, so one press is answered
    /// once however long the answer takes.
    /// </summary>
    private void AnswerWhatIsWanted(string folder)
    {
        string wanted = Path.Combine(folder, WantedFolder);

        if (Asked is null || !Directory.Exists(wanted))
        {
            return;
        }

        List<string> asked = [];
        List<(string What, string Path)> handed = [];

        try
        {
            foreach (string ask in Directory.GetFiles(wanted, "*.txt"))
            {
                string what = Path.GetFileNameWithoutExtension(ask);
                string says = what is Background or Font or Fit ? File.ReadAllText(ask) : string.Empty;

                File.Delete(ask);

                if (what is Background or Font or Fit)
                {
                    handed.Add((what, says));
                }

                if (what is Artwork or Again)
                {
                    asked.Add(what);
                }
            }
        }
        catch (Exception busy) when (busy is IOException or UnauthorizedAccessException)
        {
            // Still being written: the next look finds it.
        }

        foreach ((string what, string path) in handed)
        {
            Handed?.Invoke(what, path);
        }

        foreach (string what in asked)
        {
            Asked(what);
        }
    }

    private void TakeWhatWasSaved(string file)
    {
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

    /// <summary>
    /// One last look, and no more. What the page saved is taken; what it
    /// asked for is not answered, because whatever stops the following is
    /// already doing something else with the window.
    /// </summary>
    public void Stop()
    {
        Look(answering: false);
        _file = null;
    }
}
