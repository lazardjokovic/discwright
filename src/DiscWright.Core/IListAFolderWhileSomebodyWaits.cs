namespace DiscWright.Core;

/// <summary>
/// Lists a folder and everything under it, saying how far it has got as it
/// goes and stopping when told to.
/// </summary>
/// <remarks>
/// A folder of a game is listed before anybody could notice. A whole drive
/// somebody pointed at by mistake is not: every file on this machine's C:
/// took three minutes, on 14 December 2026, and for those minutes the window
/// did not answer and offered no way out. What lists a folder says how far
/// it is here, so whoever waits can be told and can stop it.
/// </remarks>
public interface IListAFolderWhileSomebodyWaits
{
    /// <param name="path">The folder.</param>
    /// <param name="filesSoFar">Told after every file how many have been found.</param>
    /// <param name="whenToStop">Asked before every file whether to go on.</param>
    /// <exception cref="OperationCanceledException">It was told to stop.</exception>
    FolderListing List(string path, Action<int> filesSoFar, CancellationToken whenToStop);
}
