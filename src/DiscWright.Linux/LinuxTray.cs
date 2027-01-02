using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>Shutting a tray, and reading the disc that comes back in it.</summary>
/// <param name="drives">Moves the tray and says what is in it.</param>
/// <param name="disc">Opens the disc, so that it can be read.</param>
public sealed class LinuxTray(IAskADrive drives, WhereADiscIsOpened disc) : IWorkTheTray
{
    public bool ShutIt(Recorder drive) => drives.Shut(drive.Id);

    /// <remarks>Asked as on Windows, by shutting a tray that is shut already: a slim drive refuses.</remarks>
    public bool CanShutItsOwnTray(Recorder drive) => ShutIt(drive);

    public Task<bool> HasReadTheDisc(Recorder drive, CancellationToken ct) =>
        Task.Run(
            () =>
            {
                // Before the disc is in there is nothing to open, and asking
                // would fill the log with a no every second.
                if (drives.WhatIsInIt(drive.Id).Inside is not (WhatIsIn.ADisc or WhatIsIn.NobodyKnows))
                {
                    return false;
                }

                try
                {
                    return disc.Open(drive.Id) is string folder && Directory.EnumerateFileSystemEntries(folder).Any();
                }
                catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
                {
                    return false;
                }
            },
            ct);

    public string WhereItIsRead(Recorder drive) => disc.Folder(drive.Id) ?? drive.Drive;
}
