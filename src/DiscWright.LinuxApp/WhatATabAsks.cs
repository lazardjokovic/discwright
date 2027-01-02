using Avalonia.Controls;
using Avalonia.Threading;

using DiscWright.Linux.ThePage;

namespace DiscWright.LinuxApp;

/// <summary>
/// Answers a page that is in a browser's tab. How big it is and where is the
/// browser's business, and <c>browser.js</c> answers that there. What is left
/// is asked over DiscWright's own window.
/// </summary>
internal sealed class WhatATabAsks(AMenuInATab tab, Window main, MenusShown shown, IAskTheDesktop desktop) : IAmThePagesWindow
{
    /// <summary>Only until browser.js says how big the tab is.</summary>
    public TheScreen Screen => new(1024, 768, 1024, 768, 1);

    public (int Left, int Top) Place => (0, 0);

    public void Resize(int wide, int high)
    {
    }

    public void Move(int left, int top)
    {
    }

    public void Shut() => Dispatcher.UIThread.Post(tab.Close);

    public void PutAway()
    {
    }

    public void Say(string words) => WhatAMenuAsks.Waited(async () =>
    {
        await SayingSo.Tell(main, "DiscWright", words);
        return true;
    });

    public void HasNoVideo() => Dispatcher.UIThread.Post(() => shown.SayItHasNoVideo(main, "The browser has to be able to play H.264 for that."));

    /// <remarks>DiscWright comes forward first, or its file window could open behind the browser.</remarks>
    public string? ChooseAFile(string endings) => WhatAMenuAsks.Waited(() =>
    {
        shown.BringForward(0);
        return desktop.ForAFile(main, WhatAMenuAsks.TitleFor(endings), [WhatAMenuAsks.KindOf(endings)]);
    });

    public string? ChooseAFolder(string title) => WhatAMenuAsks.Waited(() =>
    {
        shown.BringForward(0);
        return desktop.ForAFolder(main, title);
    });

    public int Open(string menu) => WhatAMenuAsks.Waited(() => shown.Open(menu));

    public bool IsOpen(int which) => WhatAMenuAsks.On(() => shown.IsOpen(which));

    public void Close(int which) => WhatAMenuAsks.On(() => shown.Close(which));

    public void BringForward(int which) => WhatAMenuAsks.On(() => shown.BringForward(which));

    public bool CutToShape(TheShapeOfAWindow shape) => false;

    public void OpenAFolder(string folder) => WhatAMenuAsks.Waited(() => desktop.Open(folder));
}
