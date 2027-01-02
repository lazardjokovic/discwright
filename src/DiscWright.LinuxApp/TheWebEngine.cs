using System.Runtime.InteropServices;

using Avalonia.Controls;
using Avalonia.Platform;

namespace DiscWright.LinuxApp;

/// <summary>
/// The web engine a menu is shown with: whether this computer has it, and the
/// two things about it that are settled before it shows anything.
/// </summary>
/// <remarks>
/// It is WebKitGTK, which Ubuntu, Fedora and Debian have as a package and most
/// desktops bring along. It is the system's and is not carried in DiscWright:
/// with all it needs it is bigger than everything else together, and it wants
/// its security updates.
/// </remarks>
internal static class TheWebEngine
{
    private const string Library = "libwebkit2gtk-4.1.so.0";

    /// <summary>What has to be installed for an MP4, which is nearly always the system's to add and not there from the start.</summary>
    public const string WhatPlaysAVideo =
        "To see it here as well, install gstreamer1.0-libav on Ubuntu, Debian or Mint, or gstreamer1-plugin-libav on Fedora, and start DiscWright again.";

    private const int TheAnswerIsGiven = 1;
    private const int AskedToGoSomewhere = 0;
    private const int SoundToo = 0;

    // Held here because the engine keeps only its address.
    private static readonly ADecision Deciding = Decide;

    private static readonly Lazy<bool> Here = new(() => NativeLibrary.TryLoad(Library, out _));

    public static bool IsThere => Here.Value;

    /// <summary>A view with that engine in it, which keeps nothing of a menu after it is shut.</summary>
    /// <remarks>
    /// Left alone it takes another one, WPE, where that is installed. Then a
    /// menu would be drawn by whichever a computer happens to have, and only
    /// one of them was ever looked at.
    /// </remarks>
    public static NativeWebView View()
    {
        NativeWebView view = new() { AdapterPreference = [WebViewAdapterType.WebKitGtk] };

        view.EnvironmentRequested += (_, asked) =>
        {
            if (asked is GtkWebViewEnvironmentRequestedEventArgs ours)
            {
                ours.EphemeralDataManager = true;
            }
        };
        view.AdapterCreated += (_, _) => LetItBeHeard(view);

        return view;
    }

    /// <summary>
    /// A menu's music plays as it opens, as on Windows. A web engine lets
    /// nothing be heard before something on a page is pressed, which is right
    /// for a page from the web and wrong for this one.
    /// </summary>
    private static void LetItBeHeard(NativeWebView view)
    {
        if (view.TryGetPlatformHandle() is IGtkWebViewPlatformHandle { WebKitWebView: not 0 } engine)
        {
            _ = Listen(engine.WebKitWebView, "decide-policy", Deciding, 0, 0, 0);
        }
    }

    private static int Decide(nint view, nint decision, int about, nint nothing)
    {
        if (about != AskedToGoSomewhere)
        {
            return 0;
        }

        nint allowed = Policies("autoplay", SoundToo, 0);
        UseWith(decision, allowed);
        LetGo(allowed);

        return TheAnswerIsGiven;
    }

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ADecision(nint view, nint decision, int about, nint nothing);

    [DllImport("libgobject-2.0.so.0", EntryPoint = "g_signal_connect_data", CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern ulong Listen(nint to, string signal, ADecision does, nint nothing, nint whenDone, int how);

    [DllImport("libgobject-2.0.so.0", EntryPoint = "g_object_unref")]
    private static extern void LetGo(nint thing);

    [DllImport(Library, EntryPoint = "webkit_website_policies_new_with_policies", CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern nint Policies(string first, int value, nint end);

    [DllImport(Library, EntryPoint = "webkit_policy_decision_use_with_policies")]
    private static extern void UseWith(nint decision, nint policies);
}
