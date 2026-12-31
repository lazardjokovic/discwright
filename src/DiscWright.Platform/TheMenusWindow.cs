using System.Runtime.InteropServices;

namespace DiscWright.Platform;

/// <summary>Finds the window a menu is drawn in, among all its program has.</summary>
/// <remarks>
/// Windows' own answer to which of a program's windows is the main one is the
/// first it comes to. After a page had asked for a file, that was a window with
/// no name and nothing in it, so the page was never put back in front, and what
/// it had to say stood behind DiscWright: measured on the test machine, 31
/// December 2026. A menu's window has a name and is of one kind.
/// </remarks>
public static class TheMenusWindow
{
    /// <summary>What Windows calls the kind of window mshta draws a page in.</summary>
    public const string Kind = "HTML Application Host Window Class";

    /// <summary>The window, or 0 when that program shows none.</summary>
    public static nint Of(int program)
    {
        List<(string Kind, nint Window)> shown = [];

        _ = EnumWindows(
            (window, nothing) =>
            {
                _ = GetWindowThreadProcessId(window, out uint its);

                if (its == program && IsWindowVisible(window) && GetWindowTextLength(window) > 0)
                {
                    char[] kind = new char[256];
                    int length = GetClassName(window, kind, kind.Length);
                    shown.Add((new string(kind, 0, length), window));
                }

                return true;
            },
            0);

        return Choose(shown);
    }

    /// <summary>The menu's own kind first, and otherwise any that has a name.</summary>
    public static nint Choose(IReadOnlyList<(string Kind, nint Window)> named) =>
        named.OrderBy(each => each.Kind == Kind ? 0 : 1).Select(each => each.Window).FirstOrDefault();

    private delegate bool Each(nint window, nint nothing);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(Each each, nint nothing);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint program);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("user32.dll", EntryPoint = "GetWindowTextLengthW")]
    private static extern int GetWindowTextLength(nint window);

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint window, [Out] char[] kind, int room);
}
