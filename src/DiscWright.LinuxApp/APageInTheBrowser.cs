using Avalonia.Controls;

namespace DiscWright.LinuxApp;

/// <summary>
/// Opens a page in the browser, or says its address when no browser would
/// open: an address is not worth losing over that.
/// </summary>
internal static class APageInTheBrowser
{
    internal static async Task Open(Control from, IAskTheDesktop desktop, string page)
    {
        if (!await desktop.Open(page) && TopLevel.GetTopLevel(from) is Window window)
        {
            await SayingSo.Tell(window, "No browser would open. The page is:", page);
        }
    }
}
