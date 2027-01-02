using System.IO.Pipes;

using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>The name of the one DiscWright that is open, as Linux keeps it.</summary>
/// <remarks>
/// A file that is locked for as long as the program runs. The system lets go
/// of the lock however the program ends, so a crash leaves nothing behind that
/// would say one is open when none is. The file itself stays, and means
/// nothing.
/// </remarks>
public sealed class NamesLinuxKeeps : IKeepANameForOne
{
    /// <summary>
    /// What this person's is called, on this desktop. A whole path, which is
    /// then where the two talk to each other as well.
    /// </summary>
    /// <remarks>
    /// Linux gives everybody signed in a folder for just this, which is empty
    /// again after they sign out. Without one it is the folder everybody has,
    /// with the person's name. The desktop is part of it, because a window
    /// cannot come to the front of a screen it is not on.
    /// </remarks>
    public static string ForThisUser(Func<string, string?> variable)
    {
        ArgumentNullException.ThrowIfNull(variable);

        string screen = new([.. (variable("WAYLAND_DISPLAY") ?? variable("DISPLAY") ?? string.Empty)
            .Select(letter => char.IsAsciiLetterOrDigit(letter) ? letter : '-')]);

        return variable("XDG_RUNTIME_DIR") is string own && own.StartsWith('/')
            ? Path.Combine(own, $"DiscWright-{screen}")
            : $"/tmp/DiscWright-{variable("USER") ?? Environment.UserName}-{screen}";
    }

    public IDisposable? Claim(string called)
    {
        try
        {
            return new FileStream(
                Path.Combine(Path.GetTempPath(), called + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception kept) when (kept is IOException or UnauthorizedAccessException)
        {
            // Another has it.
            return null;
        }
    }

    /// <summary>Nothing to pass on: the desktop decides by itself who comes to the front.</summary>
    public void LetItComeForward(NamedPipeClientStream saying)
    {
    }

    /// <summary>Nothing to wait for: what was said is heard here after hanging up too.</summary>
    public void BeforeHangingUp(NamedPipeServerStream hearing)
    {
    }
}
