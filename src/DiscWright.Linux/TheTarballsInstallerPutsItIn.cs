using System.Formats.Tar;
using System.IO.Compression;
using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// A new DiscWright put in by the script that came with it, where this one
/// was put in by that script too.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Only a copy the script put here.</strong> It writes an entry for the
/// application menu that starts the program by its whole path. Where there is
/// no such entry, or it starts another file, this copy was only unpacked, or
/// somebody else looks after it, and it is offered the page instead.
/// </para>
/// <para>
/// The new one's own script is run, not one of this copy's, so that whatever
/// a later version has to put where is that version's business.
/// </para>
/// </remarks>
/// <param name="program">The file that runs.</param>
/// <param name="menuEntry">Where the script writes the entry for the menu.</param>
/// <param name="programs">What runs the script.</param>
/// <param name="open">Opens the new one.</param>
public sealed class TheTarballsInstallerPutsItIn(
    string? program, string menuEntry, IRunPrograms programs, Action<string> open) : IPutANewOneIn
{
    public const string TheDownload = "DiscWright-linux-x64.tar.gz";

    /// <summary>The script, as it lies in what was downloaded.</summary>
    public const string TheScript = "DiscWright/install.sh";

    /// <inheritdoc />
    public bool CanReplaceThisCopy
    {
        get
        {
            try
            {
                return program is not null
                    && File.ReadLines(menuEntry).Any(line => line.StartsWith($"Exec=\"{program}\"", StringComparison.Ordinal))
                    && AFolder.TakesAFile(Path.GetDirectoryName(program)!);
            }
            catch (Exception cannot) when (cannot is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }

    /// <inheritdoc />
    public string TheFileFor(string version) => TheDownload;

    /// <inheritdoc />
    public void Begin(string download)
    {
        // Beside the download, in a folder that is this person's alone, and
        // gone with it at the next start.
        string unpacked = download + " unpacked";

        if (Directory.Exists(unpacked))
        {
            Directory.Delete(unpacked, recursive: true);
        }

        Directory.CreateDirectory(unpacked);

        using (FileStream packed = File.OpenRead(download))
        using (GZipStream unpacking = new(packed, CompressionMode.Decompress))
        {
            // Which refuses a name that would lead out of the folder.
            TarFile.ExtractToDirectory(unpacking, unpacked, overwriteFiles: false);
        }

        string script = Path.Combine(unpacked, TheScript);

        if (!File.Exists(script))
        {
            throw new FileNotFoundException("The download has no installer in it.", script);
        }

        List<string> said = [];
        int ended = programs.Run("/bin/sh", [script], said.Add, CancellationToken.None).GetAwaiter().GetResult();

        if (ended != 0)
        {
            throw new InvalidOperationException($"The installer ended with {ended}: {string.Join(" ", said.TakeLast(3))}");
        }

        open(program!);
    }
}
