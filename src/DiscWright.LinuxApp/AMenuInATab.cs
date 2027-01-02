using Avalonia.Threading;

using DiscWright.Linux.ThePage;

namespace DiscWright.LinuxApp;

/// <summary>A menu in a tab of somebody's own browser, where there is no web engine for a window.</summary>
internal sealed class AMenuInATab : IAMenuOnTheScreen
{
    private readonly IAskTheDesktop _desktop;
    private bool _hasGone;

    public AMenuInATab(AMenuForThisEngine.ItsWindow its, IAskTheDesktop desktop)
    {
        _desktop = desktop;
        Tab = new ATab(its, () => Dispatcher.UIThread.Post(Close));
    }

    public event EventHandler? Closed;

    /// <summary>The tab, as what hands it its pages knows it.</summary>
    public ATab Tab { get; }

    public Task<bool> Open(Uri page) => _desktop.Open(page.AbsoluteUri);

    public void Close()
    {
        if (_hasGone)
        {
            return;
        }

        _hasGone = true;
        Tab.Shut();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Nothing: no browser lets another program choose its tab.</summary>
    public void BringForward()
    {
    }
}
