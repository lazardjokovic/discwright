using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// Where the program is joined together for Linux, the twin of App.xaml.cs in
/// the Windows app, and the only place that knows the answers are Linux ones.
/// </summary>
public partial class App : Application
{
    public override void Initialize()
    {
        // Before any word is shown, because some of them name the system.
        TheSystemHere.RunsOn(TheSystemHere.Linux);

        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Under a test there is no desktop to put a window on, and the test
        // opens the window it wants to look at.
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Read back before any window exists, so that the first thing
            // anybody sees already wears the right look. Only here, because a
            // test must not be dressed by a note on the machine it runs on.
            ANoteAboutTheLook keptLook = ANoteAboutTheLook.ForThisUser();
            WearingTheTheme.Follow(this, new ChoosingTheLook(keptLook.Recalled(), keptLook.Keep));

            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
