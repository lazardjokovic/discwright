using System.ComponentModel;
using System.Diagnostics;

using Avalonia.Controls;
using Avalonia.Platform.Storage;

using DiscWright.Linux;

namespace DiscWright.LinuxApp;

/// <summary>A kind of file somebody may be asked for: what it is called, and the names it goes by.</summary>
public sealed record AKindOfFile(string Name, IReadOnlyList<string> Patterns)
{
    /// <summary>
    /// The kinds a filter of the Windows app offers, such as
    /// "A manual|*.pdf;*.txt|Anything|*.*".
    /// </summary>
    /// <remarks>
    /// Those are written once, in Core, for both. Two things are different
    /// here: a file window tells capitals apart, so MANUAL.PDF is asked for as
    /// well, and *.* leaves out a file with no dot in its name.
    /// </remarks>
    public static IReadOnlyList<AKindOfFile> Of(string filter) =>
    [
        .. filter.Split('|').Chunk(2).Select(each => new AKindOfFile(each[0],
            [.. each[1].Split(';').SelectMany(InEitherCase).Distinct(StringComparer.Ordinal)]))
    ];

    private static IEnumerable<string> InEitherCase(string pattern) =>
        pattern == "*.*" ? ["*"] : [pattern, pattern.ToUpperInvariant()];
}

/// <summary>
/// What the window asks of the desktop it is on: a file from somebody, and a
/// thing opened in whatever opens it.
/// </summary>
/// <remarks>
/// <para>
/// Behind a door because a test cannot answer a file dialog. The real one
/// asks the desktop, and a test answers in its place.
/// </para>
/// <para>
/// It lives with the window and not in Core. Core has no idea there is a
/// desktop.
/// </para>
/// </remarks>
public interface IAskTheDesktop
{
    /// <summary>One file somebody picked, or nothing if they would rather not.</summary>
    Task<string?> ForAFile(Window owner, string title, IReadOnlyList<AKindOfFile> kinds);

    /// <summary>The files somebody picked, as many as they like, or none.</summary>
    Task<IReadOnlyList<string>> ForFiles(Window owner, string title, IReadOnlyList<AKindOfFile> kinds);

    /// <summary>The folders somebody picked, as many as they like, or none.</summary>
    Task<IReadOnlyList<string>> ForFolders(Window owner, string title);

    /// <summary>One folder somebody picked, or nothing if they would rather not.</summary>
    /// <param name="near">Where the window opens, when that is there.</param>
    Task<string?> ForAFolder(Window owner, string title, string? near = null);

    /// <summary>Where somebody wants a file to go, or nothing if they would rather not.</summary>
    Task<string?> ForWhereToSave(Window owner, string title, IReadOnlyList<AKindOfFile> kinds, string called);

    /// <summary>
    /// Opens a file, a folder or an address in whatever the desktop opens it
    /// with, and says whether anything took it.
    /// </summary>
    Task<bool> Open(string what);
}

/// <summary>
/// The real desktop: its own file dialog, through the portal where there is
/// one, and its own idea of what opens what.
/// </summary>
/// <remarks>
/// Measured on KDE on 2026-11-16: the dialog is Plasma's own, with the title
/// it was given, and comes back with the path picked.
/// </remarks>
public sealed class TheDesktop(string opener = "xdg-open") : IAskTheDesktop
{
    /// <summary>
    /// How long the opener gets to say it could not. It hands the thing on
    /// and is gone in a blink when it works, so this is only ever spent on
    /// one that is still busy, which is one that found something to do.
    /// </summary>
    private static readonly TimeSpan LongEnoughToFail = TimeSpan.FromSeconds(2);

    public async Task<string?> ForAFile(Window owner, string title, IReadOnlyList<AKindOfFile> kinds)
    {
        IReadOnlyList<string> picked = await Files(owner, title, kinds, several: false);

        return picked.Count == 0 ? null : picked[0];
    }

    public Task<IReadOnlyList<string>> ForFiles(Window owner, string title, IReadOnlyList<AKindOfFile> kinds) =>
        Files(owner, title, kinds, several: true);

    private static async Task<IReadOnlyList<string>> Files(
        Window owner, string title, IReadOnlyList<AKindOfFile> kinds, bool several)
    {
        IReadOnlyList<IStorageFile> picked = await owner.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = several,
                FileTypeFilter = Kinds(kinds),
            });

        // Files that are somewhere this machine can read by a path. One that
        // is not, a phone over a portal, say, is no file as far as a disc
        // is concerned.
        return [.. picked.Select(file => file.TryGetLocalPath()).OfType<string>()];
    }

    public Task<IReadOnlyList<string>> ForFolders(Window owner, string title) => Folders(owner, title, several: true);

    public async Task<string?> ForAFolder(Window owner, string title, string? near = null)
    {
        IReadOnlyList<string> picked = await Folders(owner, title, several: false, near);

        return picked.Count == 0 ? null : picked[0];
    }

    public async Task<string?> ForWhereToSave(Window owner, string title, IReadOnlyList<AKindOfFile> kinds, string called)
    {
        using IStorageFile? file = await owner.StorageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = title,
                SuggestedFileName = called,
                FileTypeChoices = Kinds(kinds),
            });

        return file?.TryGetLocalPath();
    }

    private static List<FilePickerFileType> Kinds(IReadOnlyList<AKindOfFile> kinds) =>
        [.. kinds.Select(kind => new FilePickerFileType(kind.Name) { Patterns = kind.Patterns })];

    private static async Task<IReadOnlyList<string>> Folders(Window owner, string title, bool several, string? near = null)
    {
        IReadOnlyList<IStorageFolder> picked = await owner.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = several,
                SuggestedStartLocation = near is null ? null : await owner.StorageProvider.TryGetFolderFromPathAsync(near),
            });

        // Only the ones this machine can read by a path, as with a file.
        return [.. picked.Select(folder => folder.TryGetLocalPath()).OfType<string>()];
    }

    /// <remarks>
    /// <para>
    /// Handed to the desktop's own opener, never to a program by name: on a
    /// Linux desktop that is xdg-open, which knows what this desktop uses.
    /// </para>
    /// <para>
    /// <strong>Starting it is not the same as it working.</strong> It starts
    /// whenever it is installed, and then may find nothing to hand the thing
    /// to, say so to nobody, and leave with a number. Seen on the test
    /// machine on 2026-11-16: "kfmclient: not found", and a window that had
    /// been told its log was open. So it is given a moment, and one that
    /// leaves in that moment with anything but nought has not opened it.
    /// </para>
    /// </remarks>
    public async Task<bool> Open(string what)
    {
        try
        {
            ProcessStartInfo asked = new(opener) { ArgumentList = { what }, UseShellExecute = false };
            ATemporaryFolderOfItsOwn.IsNotFor(asked.Environment);

            using Process? started = Process.Start(asked);

            if (started is null)
            {
                return false;
            }

            using CancellationTokenSource enough = new(LongEnoughToFail);

            try
            {
                await started.WaitForExitAsync(enough.Token);
            }
            catch (OperationCanceledException)
            {
                // Still busy, so it found something to do.
                return true;
            }

            return started.ExitCode == 0;
        }
        catch (Exception wrong) when (wrong is Win32Exception or InvalidOperationException)
        {
            // Not installed, or not something that can be run.
            return false;
        }
    }
}
