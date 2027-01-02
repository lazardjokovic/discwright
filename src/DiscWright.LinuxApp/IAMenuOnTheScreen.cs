namespace DiscWright.LinuxApp;

/// <summary>A menu somebody is looking at: a window of DiscWright's, or a tab of their browser.</summary>
internal interface IAMenuOnTheScreen
{
    /// <summary>It has gone, whoever shut it.</summary>
    event EventHandler? Closed;

    /// <summary>Shows what is at this address. Says whether there was anything to show it with.</summary>
    Task<bool> Open(Uri page);

    void Close();

    void BringForward();
}
