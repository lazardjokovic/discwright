using DiscWright.Core;

using Microsoft.Win32;

namespace DiscWright.Platform;

/// <summary>
/// The fonts Windows says are installed, for everyone and for this user.
/// </summary>
/// <remarks>
/// Deliberately dull: it reads the two lists Windows keeps and hands them on.
/// Which of them a menu can wear, and in what order, is
/// <see cref="InstalledFonts"/>'s. Only the values of each key are read: a
/// key under the user's list belongs to a packaged app that brought fonts of
/// its own for itself, and is not somebody's font.
/// </remarks>
public sealed class WindowsInstalledFonts : IInstalledFonts
{
    private const string TheList = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts";

    public IReadOnlyList<AnInstalledFont> List() =>
        InstalledFonts.From(
            Read(Registry.CurrentUser),
            Read(Registry.LocalMachine),
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            File.Exists);

    private static List<(string Name, string File)> Read(RegistryKey hive)
    {
        List<(string Name, string File)> listed = [];

        try
        {
            using RegistryKey? fonts = hive.OpenSubKey(TheList);

            if (fonts is null)
            {
                return listed;
            }

            foreach (string name in fonts.GetValueNames())
            {
                if (fonts.GetValue(name) is string file)
                {
                    listed.Add((name, file));
                }
            }
        }
        catch (Exception cannotRead) when (cannotRead is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            // A list that cannot be read offers nothing, and the window
            // still has the six faces and the file of one's own.
        }

        return listed;
    }
}
