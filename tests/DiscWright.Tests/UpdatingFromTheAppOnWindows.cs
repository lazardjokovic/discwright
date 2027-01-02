using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// The last step of an update on Windows, which is the setup's.
/// </summary>
/// <remarks>
/// Apart from <see cref="UpdatingFromTheApp"/>, which is about asking, fetching
/// and checking, and runs on both systems.
/// </remarks>
public sealed class UpdatingFromTheAppOnWindows : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    public UpdatingFromTheAppOnWindows() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Only_a_copy_with_the_installers_uninstaller_beside_it_can_update_itself()
    {
        TheSetupPutsItIn portable = new(_folder);
        Assert.False(portable.CanReplaceThisCopy);

        File.WriteAllText(Path.Combine(_folder, "unins000.exe"), "x");

        TheSetupPutsItIn installed = new(_folder);
        Assert.True(installed.CanReplaceThisCopy);

        TheSetupPutsItIn nowhere = new(Path.Combine(_folder, "not here"));
        Assert.False(nowhere.CanReplaceThisCopy);
    }

    [Fact]
    public void The_file_it_wants_is_the_one_the_release_workflow_makes() =>
        Assert.Equal("DiscWright-2.0.1-setup.exe", new TheSetupPutsItIn(_folder).TheFileFor("2.0.1"));

    [Fact]
    public void Starts_the_installer_quietly_and_asks_it_to_open_the_new_copy()
    {
        // These are Inno Setup's own switches, and RELAUNCH is ours, read by
        // the installer script. Interactive pages on an update would
        // ask questions the first install already answered.
        string[] switches = TheSetupPutsItIn.Quietly.Split(' ');

        Assert.Contains("/SILENT", switches);
        Assert.Contains("/SUPPRESSMSGBOXES", switches);
        Assert.Contains("/NORESTART", switches);
        Assert.Contains("/RELAUNCH", switches);
        Assert.DoesNotContain("/VERYSILENT", switches);
    }
}
