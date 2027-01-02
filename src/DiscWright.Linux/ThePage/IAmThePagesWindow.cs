namespace DiscWright.Linux.ThePage;

/// <summary>The screen a page is on, in real points, which is how the page counts here.</summary>
/// <param name="Wide">All of it.</param>
/// <param name="High">All of it.</param>
/// <param name="RoomWide">Without the desktop's own bars.</param>
/// <param name="RoomHigh">Without the desktop's own bars.</param>
/// <param name="Scaled">1 for 100 percent, 1.5 for 150.</param>
public sealed record TheScreen(int Wide, int High, int RoomWide, int RoomHigh, double Scaled);

/// <summary>
/// What a page does with its own window and asks of whoever shows it. On
/// Windows that is mshta and Windows itself.
/// </summary>
/// <remarks>
/// Asked from whatever thread the page's question came in on, and the page
/// stands still until it has its answer, as it does on Windows.
/// </remarks>
public interface IAmThePagesWindow
{
    TheScreen Screen { get; }

    /// <summary>Where the window stands. Far off the screen while it is put away, as Windows says it.</summary>
    (int Left, int Top) Place { get; }

    /// <summary>
    /// The window as big as this inside its frame. On Windows the page means
    /// the frame too, then measures and asks for what is missing. Here nothing
    /// is missing.
    /// </summary>
    void Resize(int wide, int high);

    void Move(int left, int top);

    void Shut();

    void PutAway();

    /// <summary>A sentence the page wants read, in a box that waits.</summary>
    void Say(string words);

    /// <summary>The engine could not play the video behind the menu.</summary>
    void HasNoVideo();

    /// <summary>A file somebody chose, or nothing. The endings as the page has them: "image/png,.zip".</summary>
    string? ChooseAFile(string endings);

    string? ChooseAFolder(string title);

    /// <summary>Opens another menu and says which one it is, for asking about it later.</summary>
    int Open(string menu);

    bool IsOpen(int which);

    void Close(int which);

    /// <summary>One it opened in front of everything, or DiscWright's own window for any other number.</summary>
    void BringForward(int which);

    /// <summary>The window cut to a shape of its own. Says whether that was done.</summary>
    bool CutToShape(TheShapeOfAWindow shape);

    /// <summary>A folder in the desktop's own file manager.</summary>
    void OpenAFolder(string folder);
}
