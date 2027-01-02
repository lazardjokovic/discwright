namespace DiscWright.Linux;

/// <summary>
/// Gives this program a temporary folder nobody else has.
/// </summary>
/// <remarks>
/// <para>
/// On Windows everybody has one of their own. Here <c>/tmp</c> is everybody's:
/// the second person to preview a menu on a computer would find the folder
/// already there, the first one's, and be refused. And what is unpacked there
/// could be changed by somebody else before it is used.
/// </para>
/// <para>
/// Everything in the program asks the system where temporary files go, and
/// the system says what this variable says. Where the folder cannot be made it
/// stays as it is.
/// </para>
/// </remarks>
public static class ATemporaryFolderOfItsOwn
{
    public const string Variable = "TMPDIR";

    private static string? _before;
    private static bool _isTaken;

    /// <summary>
    /// For a program that is started and is somebody's own, a browser or a
    /// file manager: it gets what was there before. One in a snap may not even
    /// look into this folder.
    /// </summary>
    public static void IsNotFor(IDictionary<string, string?> anothersSurroundings)
    {
        if (!_isTaken)
        {
            return;
        }

        if (_before is null)
        {
            anothersSurroundings.Remove(Variable);
        }
        else
        {
            anothersSurroundings[Variable] = _before;
        }
    }

    public static void Take()
    {
        string folder = Path.Combine(WhereLinuxKeepsThings.WhatCanBeMadeAgain(Environment.GetEnvironmentVariable), "temporary");

        try
        {
            if (OperatingSystem.IsWindows())
            {
                return;
            }

            Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            _before = Environment.GetEnvironmentVariable(Variable);
            _isTaken = true;
            Environment.SetEnvironmentVariable(Variable, folder);
        }
        catch (Exception cannot) when (cannot is IOException or UnauthorizedAccessException)
        {
            // A home folder nobody may write to. Then as before.
        }
    }
}
