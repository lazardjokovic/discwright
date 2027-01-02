using Avalonia;
using Avalonia.Threading;

using DiscWright.LinuxApp;

namespace DiscWright.LinuxPageTests;

/// <summary>The app's own toolkit on the screen there is, started once and run on a thread of its own.</summary>
public sealed class ARealScreen : IDisposable
{
    private readonly CancellationTokenSource _over = new();
    private readonly Thread? _runs;

    public ARealScreen()
    {
        WhyNot =
            !OperatingSystem.IsLinux() ? "Only Linux shows a menu with this engine."
            : string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) ? "There is no screen here. xvfb-run makes one."
            : !TheWebEngine.IsThere ? "The web engine is not installed: libwebkit2gtk-4.1-0."
            : null;

        if (WhyNot is not null)
        {
            Assert.True(
                string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISCWRIGHT_PAGES_MUST_RUN")), "These have to run here. " + WhyNot);

            return;
        }

        using ManualResetEventSlim begun = new();
        _runs = new Thread(() =>
        {
            Program.BuildAvaloniaApp().SetupWithoutStarting();
            begun.Set();
            Dispatcher.UIThread.MainLoop(_over.Token);
        });
        _runs.Start();
        begun.Wait();
    }

    /// <summary>Why nothing can be shown here, or nothing when it can.</summary>
    public string? WhyNot { get; }

    public void Dispose()
    {
        _over.Cancel();
        _runs?.Join(TimeSpan.FromSeconds(10));
        _over.Dispose();
    }
}
