using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using DiscWright.LinuxApp;
using DiscWright.Machine;
using DiscWright.ViewModels;

using Xunit;

namespace DiscWright.LinuxAppTests;

/// <summary>DiscWright opened while it is open: the window that is there comes forward and takes the folders.</summary>
public sealed class OpenedWhileItIsOpen : IDisposable
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    private readonly string _folder = Directory.CreateTempSubdirectory("dw-again").FullName;
    private readonly ANameToTry _names = new();
    private readonly string _called = "DiscWright-test-" + Guid.NewGuid().ToString("N");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [AvaloniaFact]
    public async Task It_comes_forward_takes_the_folders_and_waits_while_a_question_is_open()
    {
        using OnlyOneOpen only = OnlyOneOpen.OrHandOver(_names, _called, [], Patience, _ => { })!;
        MakeADisc screen = TheWindow.AScreen();
        MainWindow window = TheWindow.Showing(screen);
        WhenItIsOpenedAgain.Watch(window, screen, only);
        window.WindowState = WindowState.Minimized;

        Assert.Null(await Again("Alpha"));
        Assert.Equal(WindowState.Normal, window.WindowState);
        await Until(() => screen.Games.Count == 1);

        Task asked = SayingSo.Explain(window, new Core.Refusal("A question", "is open"));
        Assert.False(ComingToTheFront.TakesClicks(window));
        Assert.Null(await Again("Beta"));
        await Task.Delay(1000);
        Dispatcher.UIThread.RunJobs();
        Assert.Single(screen.Games);

        window.OwnedWindows[0].Close();
        await asked;
        await Until(() => screen.Games.Count == 2);

        // On its way out it takes nothing, and the next one opens once it is gone.
        window.Close();
        Task<OnlyOneOpen?> next = Again("Gamma");
        await Task.Delay(300);
        Assert.False(next.IsCompleted);
        only.Dispose();
        using OnlyOneOpen? opened = await next;
        Assert.NotNull(opened);
    }

    private Task<OnlyOneOpen?> Again(string game)
    {
        string folder = Directory.CreateDirectory(Path.Combine(_folder, game)).FullName;
        File.WriteAllText(Path.Combine(folder, $"setup_{game}_1.0.exe"), "MZ" + new string('x', 5000));
        return Task.Run(() => OnlyOneOpen.OrHandOver(_names, _called, [folder], Patience, _ => { }));
    }

    private static async Task Until(Func<bool> so)
    {
        for (int tries = 0; tries < 1000 && !so(); tries++)
        {
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }

        Assert.True(so());
    }

    /// <summary>A name kept in this program alone, so that the test runs on any system.</summary>
    private sealed class ANameToTry : IKeepANameForOne
    {
        private readonly HashSet<string> _taken = [];

        public IDisposable? Claim(string called)
        {
            lock (_taken)
            {
                return _taken.Add(called) ? new Held(this, called) : null;
            }
        }

        public void LetItComeForward(System.IO.Pipes.NamedPipeClientStream saying)
        {
        }

        public void BeforeHangingUp(System.IO.Pipes.NamedPipeServerStream hearing)
        {
        }

        private sealed class Held(ANameToTry names, string called) : IDisposable
        {
            public void Dispose()
            {
                lock (names._taken)
                {
                    names._taken.Remove(called);
                }
            }
        }
    }
}
