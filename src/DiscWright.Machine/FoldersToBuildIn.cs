using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// The folders of whoever is signed in, for <see cref="WhereDiscsWouldGo"/>.
/// </summary>
public static class FoldersToBuildIn
{
    /// <summary>
    /// The environment variables a sync client sets to say where it watches.
    /// </summary>
    private static readonly string[] TheSyncedOnes =
        ["OneDrive", "OneDriveCommercial", "OneDriveConsumer"];

    /// <summary>
    /// The folders to suggest a place to build in, as this machine has them.
    /// </summary>
    /// <remarks>
    /// Asked here because Core may not ask the machine anything. The rule about which of them to use is in Core,
    /// where a test can get at it.
    /// </remarks>
    /// <param name="alsoSynced">Folders a sync client watches that says so in another way, which is every one on Linux.</param>
    public static WhereDiscsWouldGo OnThisMachine(IEnumerable<string>? alsoSynced = null) =>
        new(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            [
                .. TheSyncedOnes
                    .Select(Environment.GetEnvironmentVariable)
                    .OfType<string>()
                    .Where(each => each.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase),
                .. alsoSynced ?? [],
            ]);
}
