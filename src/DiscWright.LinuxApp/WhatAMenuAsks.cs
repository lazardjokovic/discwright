using Avalonia.Controls;
using Avalonia.Threading;

using DiscWright.Linux.ThePage;

namespace DiscWright.LinuxApp;

/// <summary>Answers a page for the window it is in.</summary>
/// <remarks>
/// The page's questions come in on threads of their own and a window belongs
/// to one, so each is carried over there, and the page waits as long as it
/// takes. Nothing of the window's own stands still meanwhile.
/// </remarks>
internal sealed class WhatAMenuAsks(AMenusWindow window, MenusShown shown, IAskTheDesktop desktop) : IAmThePagesWindow
{
    public TheScreen Screen => On(window.ItsScreen);

    public (int Left, int Top) Place => On(() => window.Place);

    public void Resize(int wide, int high) => On(() => window.Resize(wide, high));

    public void Move(int left, int top) => On(() => window.MoveTo(left, top));

    /// <remarks>After the page has its answer. Shut before, it would be told that nobody is there.</remarks>
    public void Shut() => Dispatcher.UIThread.Post(window.Close);

    public void PutAway() => On(() => window.WindowState = WindowState.Minimized);

    public void Say(string words) => Waited(async () =>
    {
        await SayingSo.Tell(window, window.Title ?? "DiscWright", words);
        return true;
    });

    public string? ChooseAFile(string endings) => Waited(() => desktop.ForAFile(window, TitleFor(endings), [KindOf(endings)]));

    public string? ChooseAFolder(string title) => Waited(() => desktop.ForAFolder(window, title));

    public int Open(string menu) => Waited(() => shown.Open(menu));

    public bool IsOpen(int which) => On(() => shown.IsOpen(which));

    public void Close(int which) => On(() => shown.Close(which));

    public void BringForward(int which) => On(() => shown.BringForward(which));

    public bool CutToShape(TheShapeOfAWindow shape) => On(() => CutToAShape.Cut(window, shape));

    public void OpenAFolder(string folder) => Waited(() => desktop.Open(folder));

    private static bool IsAPart(string endings) => endings.Contains(".json", StringComparison.OrdinalIgnoreCase);

    internal static string TitleFor(string endings) => IsAPart(endings) ? "Which part?" : "Which picture?";

    /// <summary>The kinds a page on Windows says to its file box, as a file window here has them.</summary>
    internal static AKindOfFile KindOf(string endings) =>
        AKindOfFile.Of(IsAPart(endings) ? "A part of a menu|*.json;*.zip" : "A picture|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp")[0];

    internal static void On(Action does) => Dispatcher.UIThread.Invoke(does);

    internal static T On<T>(Func<T> does) => Dispatcher.UIThread.Invoke(does);

    internal static T Waited<T>(Func<Task<T>> does) => Dispatcher.UIThread.InvokeAsync(does).GetAwaiter().GetResult();
}
