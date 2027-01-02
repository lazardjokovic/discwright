using System.Diagnostics;
using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// Which of the two downloads this copy came out of, and so how a new one
/// goes in.
/// </summary>
/// <remarks>
/// A copy that came neither way, unpacked and started where it lies, or built
/// from the source, is given the second answer, which then says that it cannot.
/// </remarks>
public static class HowThisCopyCameHere
{
    /// <summary>What the installer calls the entry it puts into the menu.</summary>
    public const string TheMenuEntry = "com.discwright.DiscWright.desktop";

    /// <summary>What an AppImage tells the programs in it, which is true of that one only.</summary>
    private static readonly string[] _whatAnAppImageSays = ["APPIMAGE", "APPDIR", "ARGV0", "OWD"];

    public static IPutANewOneIn Looked(Func<string, string?> variable, string? program, IRunPrograms programs)
    {
        AnAppImageReplacesItself image = new(variable("APPIMAGE"), variable("APPDIR"), program, Open);

        return image.IsTheOneThatRuns
            ? image
            : new TheTarballsInstallerPutsItIn(program, WhereLinuxKeepsThings.InTheMenu(variable, TheMenuEntry), programs, Open);
    }

    /// <summary>
    /// How the new one is started: as if from the menu, with nothing of this
    /// one's left in what it is told.
    /// </summary>
    public static ProcessStartInfo Started(string program)
    {
        ProcessStartInfo how = new(program)
        {
            UseShellExecute = false,
            WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        };

        foreach (string each in _whatAnAppImageSays)
        {
            how.Environment.Remove(each);
        }

        ATemporaryFolderOfItsOwn.IsNotFor(how.Environment);

        return how;
    }

    private static void Open(string program)
    {
        using Process? started = Process.Start(Started(program));

        if (started is null)
        {
            throw new InvalidOperationException("The new DiscWright did not start.");
        }
    }
}
