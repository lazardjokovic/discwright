using Avalonia.Controls;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The main window as a test wants it: joined the way the program joins it,
/// with the real Linux machine behind it, and nothing written into the home
/// folder of whoever runs the tests.
/// </summary>
internal static class TheWindow
{
    public static MakeADisc AScreen() => new(TheLinuxMachine.Composed(new NothingIsLogged()));

    public static MainWindow Showing(MakeADisc? screen = null)
    {
        MainWindow window = new(screen ?? AScreen());
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    /// <summary>The one box standing in front of a window, or a failure that says how many there are.</summary>
    public static T TheBoxOver<T>(Window window)
        where T : Window
    {
        Dispatcher.UIThread.RunJobs();

        return window.OwnedWindows.Count == 1 && window.OwnedWindows[0] is T box
            ? box
            : throw new InvalidOperationException(
                $"Looked for one {typeof(T).Name} in front of the window and found: "
                + string.Join(", ", window.OwnedWindows.Select(each => each.GetType().Name)));
    }

    /// <summary>What a question or a press came to, once everything it set going has run.</summary>
    public static T ComesTo<T>(this Task<T> task)
    {
        Dispatcher.UIThread.RunJobs();

        return task.IsCompleted
            ? task.GetAwaiter().GetResult()
            : throw new InvalidOperationException("It is still waiting for an answer.");
    }
}

/// <summary>A log a test can read.</summary>
internal sealed class ALogToRead : IKeepALog
{
    public List<string> Lines { get; } = [];

    public void Write(string line) => Lines.Add(line);
}
