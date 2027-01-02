using System.Globalization;
using System.Text;

using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// The folder a disc is read from, which on Linux somebody has to open first.
/// </summary>
/// <remarks>
/// <para>
/// On Windows a disc is under its drive's letter the moment it is read in. On
/// Linux it is opened in a folder named after the disc. Ubuntu's desktop does
/// that by itself and KDE does it when asked, so it is looked for first and
/// asked for when it is not there.
/// </para>
/// <para>
/// It is asked of udisks, the same as the file managers ask, which both
/// desktops have. Somebody sitting at the computer needs no password for it.
/// </para>
/// </remarks>
/// <param name="programs">Starts udisks' own program.</param>
/// <param name="log">Where a disc that would not open is written down.</param>
/// <param name="table">The system's list of what is open where.</param>
public sealed class WhereADiscIsOpened(IRunPrograms programs, IKeepALog? log = null, string table = "/proc/self/mountinfo")
{
    private const string Udisks = "udisksctl";

    private readonly IKeepALog _log = log ?? new NothingIsLogged();

    /// <summary>The folder the disc in that drive is open in now, or nothing.</summary>
    public string? Folder(string device)
    {
        string[] lines;

        try
        {
            lines = File.ReadAllLines(table);
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        // The last one opened is the one on top.
        foreach (string line in lines.Reverse())
        {
            string[] parts = line.Split(' ');
            int then = Array.IndexOf(parts, "-");

            if (then > 4 && parts.Length > then + 2 && parts[then + 2] == device)
            {
                return AsItIsNamed(parts[4]);
            }
        }

        return null;
    }

    /// <summary>The folder it is open in, after asking for it to be opened when it is not.</summary>
    public string? Open(string device)
    {
        if (Folder(device) is string already)
        {
            return already;
        }

        Ask("mount", device);
        return Folder(device);
    }

    /// <summary>Lets go of the disc, so that it can be written to or put out.</summary>
    public void LetGoOf(string device)
    {
        if (Folder(device) is not null)
        {
            Ask("unmount", device);
        }
    }

    private void Ask(string what, string device)
    {
        if (!programs.Has(Udisks))
        {
            return;
        }

        List<string> said = [];

        try
        {
            int ended = programs.Run(
                Udisks, [what, "-b", device, "--no-user-interaction"], said.Add, CancellationToken.None).GetAwaiter().GetResult();

            if (ended != 0)
            {
                _log.Write($"{device} would not {what}: {string.Join(' ', said)}");
            }
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or IOException)
        {
            _log.Write($"{device} would not {what}: {wrong.Message}");
        }
    }

    /// <summary>A name out of the system's list, where a space is written \040.</summary>
    private static string AsItIsNamed(string written)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(written);
        List<byte> name = [];

        for (int at = 0; at < bytes.Length; at++)
        {
            if (bytes[at] == '\\' && at + 3 < bytes.Length
                && bytes[(at + 1)..(at + 4)].All(digit => digit is >= (byte)'0' and <= (byte)'7'))
            {
                name.Add(Convert.ToByte(string.Create(CultureInfo.InvariantCulture, $"{bytes[at + 1] - '0'}{bytes[at + 2] - '0'}{bytes[at + 3] - '0'}"), 8));
                at += 3;
            }
            else
            {
                name.Add(bytes[at]);
            }
        }

        return Encoding.UTF8.GetString([.. name]);
    }
}
