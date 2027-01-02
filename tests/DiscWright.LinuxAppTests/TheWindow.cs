using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.LinuxApp;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The main window as a test wants it: joined the way the program joins it,
/// with the real Linux machine behind it, and nothing written into the home
/// folder of whoever runs the tests.
/// </summary>
internal static class TheWindow
{
    /// <summary>
    /// Without the drives of whoever runs the tests: a blank in one of them
    /// would decide the size of every disc here.
    /// </summary>
    public static MakeADisc AScreen() =>
        new(TheLinuxMachine.Composed(new NothingIsLogged()) with { Drives = new APretendMachine() });

    /// <param name="before">What the program joins to the window before it is on the screen.</param>
    public static MainWindow Showing(
        MakeADisc? screen = null, IAskTheDesktop? desktop = null, ChoosingTheLook? look = null, Action<MainWindow>? before = null)
    {
        MainWindow window = new(
            screen ?? AScreen(),
            TheLinuxMachine.TheReaderOfFolders(),
            new WindowsFileSystem(),
            new APretendMachine(),
            look ?? new ChoosingTheLook(null, _ => { }),
            desktop ?? new ADesktopThatAnswers());

        before?.Invoke(window);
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

    /// <summary>Presses a button the way a mouse does, and lets everything it set going run.</summary>
    public static void Press(this Window window, string id)
    {
        Button button = window.Found<Button>(id);

        if (!button.CanBeSeen() || !button.IsEffectivelyEnabled)
        {
            throw new InvalidOperationException($"{id} is not there to be pressed.");
        }

        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// Somebody in front of the box that is about to open: what they do once
    /// it is there. Said before the press that opens it, because that press
    /// comes back only when the box has been answered.
    /// </summary>
    public static void Soon<T>(this Window over, Action<T> does, Window? besides = null)
        where T : Window
    {
        DispatcherTimer looking = new() { Interval = TimeSpan.FromMilliseconds(5) };
        looking.Tick += (_, _) =>
        {
            if (over.OwnedWindows.OfType<T>().LastOrDefault(each => each != besides) is T box)
            {
                looking.Stop();
                does(box);
            }
        };
        looking.Start();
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

/// <summary>The desktop, answered by a test, which remembers what it was asked.</summary>
internal sealed class ADesktopThatAnswers : IAskTheDesktop
{
    /// <summary>What somebody will be said to have picked. Nothing, if they would rather not.</summary>
    public IReadOnlyList<string> WillPick { get; set; } = [];

    /// <summary>Whether anything on this desktop opens anything.</summary>
    public bool OpensThings { get; set; } = true;

    /// <summary>Every window for choosing that was asked for, by its title, and the kinds of file it offered.</summary>
    public List<(string Title, IReadOnlyList<AKindOfFile> Kinds)> AskedFor { get; } = [];

    public List<string> Opened { get; } = [];

    public async Task<string?> ForAFile(Window owner, string title, IReadOnlyList<AKindOfFile> kinds) =>
        await ForFiles(owner, title, kinds) is [string first, ..] ? first : null;

    /// <summary>How long somebody looks for it.</summary>
    public TimeSpan Looking { get; set; }

    public async Task<IReadOnlyList<string>> ForFiles(Window owner, string title, IReadOnlyList<AKindOfFile> kinds)
    {
        AskedFor.Add((title, kinds));

        if (Looking > TimeSpan.Zero)
        {
            await Task.Delay(Looking);
        }

        return WillPick;
    }

    public Task<IReadOnlyList<string>> ForFolders(Window owner, string title) => ForFiles(owner, title, []);

    public Task<string?> ForAFolder(Window owner, string title, string? near = null)
    {
        Near = near;

        return ForAFile(owner, title, []);
    }

    public Task<string?> ForWhereToSave(Window owner, string title, IReadOnlyList<AKindOfFile> kinds, string called) =>
        ForAFile(owner, title, kinds);

    /// <summary>Where the last window for a folder was asked to open.</summary>
    public string? Near { get; private set; }

    public Task<bool> Open(string what)
    {
        Opened.Add(what);

        return Task.FromResult(OpensThings);
    }
}
