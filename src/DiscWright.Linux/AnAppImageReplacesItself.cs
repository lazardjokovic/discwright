using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// A new DiscWright put in where this one is an AppImage: the one file takes
/// the other's place.
/// </summary>
/// <remarks>
/// <para>
/// The file keeps its name and its place, because what somebody put in their
/// dock or their menu points at it. That is why the download has no version
/// in its name.
/// </para>
/// <para>
/// <strong>Only the file this program runs out of.</strong> An AppImage tells
/// every program started from it where it is, and that is passed on: in a
/// terminal that is an AppImage, DiscWright hears of the terminal's file. So
/// it is believed only when this program lies inside what was opened there.
/// </para>
/// </remarks>
/// <param name="file">The AppImage, as the system says it in APPIMAGE.</param>
/// <param name="openedAt">The folder its inside is shown in, APPDIR.</param>
/// <param name="program">The file that runs.</param>
/// <param name="open">Opens the new one.</param>
public sealed class AnAppImageReplacesItself(string? file, string? openedAt, string? program, Action<string> open) : IPutANewOneIn
{
    public const string TheDownload = "DiscWright-x86_64.AppImage";

    /// <inheritdoc />
    public bool CanReplaceThisCopy =>
        IsTheOneThatRuns && File.Exists(file) && AFolder.TakesAFile(Path.GetDirectoryName(TheFileItself)!);

    /// <summary>Whether this program runs out of that AppImage.</summary>
    public bool IsTheOneThatRuns =>
        !string.IsNullOrEmpty(file) && !string.IsNullOrEmpty(openedAt) && program is not null
        && program.StartsWith(openedAt.TrimEnd('/') + "/", StringComparison.Ordinal);

    /// <summary>Not a link to it, which would be replaced and leave the old one where it is.</summary>
    private string TheFileItself => File.ResolveLinkTarget(file!, returnFinalTarget: true)?.FullName ?? Path.GetFullPath(file!);

    /// <inheritdoc />
    public string TheFileFor(string version) => TheDownload;

    /// <inheritdoc />
    /// <remarks>
    /// Copied beside it first, whole, and then given its name in one step. So
    /// there is a DiscWright there at every moment, and the one that runs
    /// keeps the file it was started from.
    /// </remarks>
    public void Begin(string download)
    {
        string old = TheFileItself;
        string next = Path.Combine(Path.GetDirectoryName(old)!, "." + Path.GetFileName(old) + ".new");

        try
        {
            File.Copy(download, next, overwrite: true);

            if (!OperatingSystem.IsWindows())
            {
                // Whoever may read the old one may run the new one, and nobody else.
                UnixFileMode may = File.GetUnixFileMode(old) | UnixFileMode.UserRead | UnixFileMode.UserExecute;
                File.SetUnixFileMode(next, may);
            }

            File.Move(next, old, overwrite: true);
        }
        catch
        {
            File.Delete(next);
            throw;
        }

        open(old);
    }
}
