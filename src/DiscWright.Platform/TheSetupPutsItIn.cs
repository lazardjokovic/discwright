using System.Diagnostics;
using DiscWright.Machine;

namespace DiscWright.Platform;

/// <summary>
/// A new DiscWright put in by its own setup, the way an update ends on Windows.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Only a copy the installer put here.</strong> Inno writes its
/// uninstaller beside the program, <c>unins000.exe</c>, and a portable copy
/// or a build out of the repository has none. So that is the test, and a copy
/// without one is offered the release page instead.
/// </para>
/// <para>
/// The installer is started with <c>/SILENT</c>, which shows its progress and
/// asks nothing: on an upgrade Inno keeps the folder and the choices made the
/// first time. <c>/RELAUNCH</c> is this program's own switch, read by
/// <c>packaging/DiscWright.iss</c>, and opens the new copy once it is in.
/// </para>
/// </remarks>
/// <param name="here">The folder the running program is in.</param>
public sealed class TheSetupPutsItIn(string here) : IPutANewOneIn
{
    /// <summary>What the installer is started with.</summary>
    public const string Quietly = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH";

    /// <inheritdoc />
    public bool CanReplaceThisCopy =>
        Directory.Exists(here) && Directory.EnumerateFiles(here, "unins*.exe").Any();

    /// <inheritdoc />
    public string TheFileFor(string version) => $"DiscWright-{version}-setup.exe";

    /// <inheritdoc />
    public void Begin(string download)
    {
        using Process? started = Process.Start(new ProcessStartInfo(download, Quietly)
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(download) ?? string.Empty,
        });

        if (started is null)
        {
            throw new InvalidOperationException("The installer did not start.");
        }
    }
}
