using System.Diagnostics.CodeAnalysis;

namespace DiscWright.Core;

/// <summary>
/// Paths taken apart and put together the way the system that wrote them
/// would, whichever system this is running on.
/// </summary>
/// <remarks>
/// <para>
/// .NET's own <c>Path</c> answers for the machine it runs on. On Linux it does
/// not take <c>C:\Games\setup.exe</c> apart at all: the file's name comes back
/// as the whole path. That is not only a test's problem. A project saved on
/// Windows and opened on Linux is full of such paths, and every place on a
/// disc is written the way Windows writes it, because Windows reads it there.
/// </para>
/// <para>
/// So nothing here asks which system it is on. The path says it: one that
/// begins with a single forward slash is from Linux, and everything else is
/// read exactly as Windows reads it. Two slashes at the front are a share on a
/// network, which Windows takes either way round.
/// </para>
/// <para>
/// The methods carry the names .NET gives them, so that nobody has to learn
/// what they do. For every path Windows can hold they give the answer Windows
/// gives, to the letter, and <c>APathAsWindowsReadsIt</c> holds them
/// to it.
/// </para>
/// </remarks>
public static class APath
{
    private const char Backslash = '\\';

    /// <summary>Whether it is a whole path from Linux.</summary>
    public static bool IsFromLinux(string path) =>
        path.Length > 0 && path[0] == '/' && (path.Length == 1 || path[1] != '/');

    /// <summary>
    /// One path after another. What is added to a path from Linux gets that
    /// system's slashes, so a place on the disc, written with Windows' ones,
    /// can be put under a folder of either.
    /// </summary>
    public static string Combine(string path, params ReadOnlySpan<string> more)
    {
        foreach (string next in more)
        {
            path = Combined(path, next);
        }

        return path;
    }

    private static string Combined(string first, string second)
    {
        if (second.Length == 0)
        {
            return first;
        }

        if (first.Length == 0 || IsWhole(second, IsFromLinux(first)))
        {
            return second;
        }

        if (IsFromLinux(first))
        {
            // Put down whole it was one file with a backslash in its name, and
            // a disc with no AUTORUN folder on it. Measured on Ubuntu on
            // 15 November 2026.
            return first.TrimEnd('/') + '/' + second.Replace(Backslash, '/');
        }

        return IsASlash(first[^1]) ? first + second : first + Backslash + second;
    }

    /// <summary>
    /// Whether a path starts at a beginning of its own, and so replaces what
    /// it was to be put after.
    /// </summary>
    /// <remarks>
    /// On Windows <c>C:setup.exe</c> counts, as Windows has it. After a path
    /// from Linux it does not: there a file may be called <c>a:b</c>.
    /// </remarks>
    private static bool IsWhole(string path, bool afterOneFromLinux) =>
        IsASlash(path[0])
        || (BeginsWithADrive(path) && (!afterOneFromLinux || (path.Length > 2 && IsASlash(path[2]))));

    /// <summary>Whether it starts at a root rather than wherever somebody is.</summary>
    public static bool IsPathRooted(string path) => path.Length > 0 && IsWhole(path, afterOneFromLinux: false);

    /// <summary>The last piece of it, or nothing when it ends in a slash.</summary>
    [return: NotNullIfNotNull(nameof(path))]
    public static string? GetFileName(string? path)
    {
        if (path is null)
        {
            return null;
        }

        int root = LengthOfTheRoot(path);

        for (int at = path.Length - 1; at >= 0; at--)
        {
            if (at < root || Divides(path, at))
            {
                return path[(at + 1)..];
            }
        }

        return path;
    }

    /// <summary>What a file's name ends in, with its dot, or nothing.</summary>
    public static string GetExtension(string path)
    {
        int dot = WhereTheEndingStarts(path);

        return dot == path.Length || dot == path.Length - 1 ? string.Empty : path[dot..];
    }

    /// <summary>A file's name without what it ends in.</summary>
    public static string GetFileNameWithoutExtension(string path)
    {
        string name = GetFileName(path);
        int dot = name.LastIndexOf('.');

        return dot < 0 ? name : name[..dot];
    }

    /// <summary>The same path with another ending, given with its dot.</summary>
    [return: NotNullIfNotNull(nameof(path))]
    public static string? ChangeExtension(string? path, string ending)
    {
        if (path is null)
        {
            return null;
        }

        return path.Length == 0 ? path : path[..WhereTheEndingStarts(path)] + ending;
    }

    /// <summary>The last dot of the last piece, or the end when it has none.</summary>
    private static int WhereTheEndingStarts(string path)
    {
        for (int at = path.Length - 1; at >= 0 && !Divides(path, at); at--)
        {
            if (path[at] == '.')
            {
                return at;
            }
        }

        return path.Length;
    }

    /// <summary>
    /// The folder it is in: null for a root, which is in nothing, and empty
    /// for a bare name.
    /// </summary>
    public static string? GetDirectoryName(string path)
    {
        int root = LengthOfTheRoot(path);

        if (path.Length <= root || (!IsFromLinux(path) && path.Trim(' ').Length == 0))
        {
            return null;
        }

        int end = path.Length;

        while (end > root && !Divides(path, --end))
        {
        }

        while (end > root && Divides(path, end - 1))
        {
            end--;
        }

        return AsItsSystemWritesIt(path[..end]);
    }

    /// <summary>
    /// The drive, the share or the single slash it starts from. Empty when it
    /// starts nowhere in particular.
    /// </summary>
    public static string GetPathRoot(string path) => AsItsSystemWritesIt(path[..LengthOfTheRoot(path)]);

    /// <summary>
    /// Without the slashes at its end, unless they are all there is to it on
    /// Linux. A drive comes back as its letter and colon.
    /// </summary>
    public static string WithoutTheSlashAtTheEnd(string path) =>
        IsFromLinux(path)
            ? path.TrimEnd('/') is { Length: > 0 } trimmed ? trimmed : "/"
            : path.TrimEnd(Backslash, '/');

    /// <summary>
    /// With one slash at its end, for what a name is put straight after:
    /// <c>D:</c> is the drive, and only <c>D:\</c> is the top of it.
    /// </summary>
    public static string WithASlashAtTheEnd(string path) =>
        IsFromLinux(path) ? path.TrimEnd('/') + '/' : path.TrimEnd(Backslash) + Backslash;

    /// <summary>
    /// One way of writing it, so that two of the same place are the same
    /// letters: one slash between two pieces, and none at the end but a
    /// root's own.
    /// </summary>
    public static string InOneForm(string path)
    {
        string written = AsItsSystemWritesIt(path);

        return written.Length > LengthOfTheRoot(written) ? WithoutTheSlashAtTheEnd(written) : written;
    }

    /// <summary>
    /// How the system a path is from tells two names apart. To Windows
    /// <c>Game</c> and <c>game</c> are one folder, on Linux they are two.
    /// </summary>
    public static StringComparison HowNamesAreCompared(string path) =>
        IsFromLinux(path) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

    /// <summary>
    /// How the names in a folder are told apart, by where the folder is.
    /// </summary>
    public static StringComparer HowNamesAreToldApartIn(string folder) =>
        IsFromLinux(folder) ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// Tells paths apart as their own system does, for a list or a set of
    /// them. <c>/games/Duke</c> and <c>/games/duke</c> are two games, and
    /// adding the second used to be told that it was on already.
    /// </summary>
    public static IEqualityComparer<string> Comparer { get; } = new AsTheirOwnSystem();

    private sealed class AsTheirOwnSystem : IEqualityComparer<string>
    {
        public bool Equals(string? one, string? other) =>
            string.Equals(one, other, one is null ? StringComparison.Ordinal : HowNamesAreCompared(one));

        public int GetHashCode(string path) => StringComparer.OrdinalIgnoreCase.GetHashCode(path);
    }

    /// <summary>
    /// Whether two paths name one place, however they were typed: a slash at
    /// the end is not another folder, and neither are other capitals when
    /// the path is from Windows.
    /// </summary>
    public static bool AreTheSame(string one, string other) =>
        string.Equals(WithoutTheSlashAtTheEnd(one), WithoutTheSlashAtTheEnd(other), HowNamesAreCompared(one));

    /// <summary>
    /// Whether it is somewhere inside that folder, however deep. A folder is
    /// not inside itself.
    /// </summary>
    public static bool IsInside(string path, string folder)
    {
        string under = folder.TrimEnd(Backslash, '/') + (IsFromLinux(folder) ? '/' : Backslash);

        return path.StartsWith(under, HowNamesAreCompared(path));
    }

    private static bool IsASlash(char letter) => letter is '/' or Backslash;

    /// <summary>
    /// Whether the path is divided here. A file on Linux may have a backslash
    /// in its name, so there only its own slash divides.
    /// </summary>
    private static bool Divides(string path, int at) =>
        path[at] == '/' || (path[at] == Backslash && !IsFromLinux(path));

    private static bool BeginsWithADrive(string path) =>
        path.Length > 1 && path[1] == ':' && char.IsAsciiLetter(path[0]);

    private static int LengthOfTheRoot(string path)
    {
        if (BeginsWithADrive(path))
        {
            return path.Length > 2 && IsASlash(path[2]) ? 3 : 2;
        }

        if (path.Length == 0 || !IsASlash(path[0]))
        {
            return 0;
        }

        if (path.Length == 1 || !IsASlash(path[1]))
        {
            return 1;
        }

        // A share: the computer's name and the folder's are the root together.
        int at = path.AsSpan(2).IndexOfAny('/', Backslash);
        int next = at < 0 ? -1 : path.AsSpan(2 + at + 1).IndexOfAny('/', Backslash);

        return next < 0 ? path.Length : 2 + at + 1 + next;
    }

    /// <summary>
    /// With one slash between two pieces, and on Windows a backslash. The two
    /// at the front of a share stay.
    /// </summary>
    private static string AsItsSystemWritesIt(string path)
    {
        bool linux = IsFromLinux(path);
        System.Text.StringBuilder written = new(path.Length);

        for (int at = 0; at < path.Length; at++)
        {
            bool divides = Divides(path, at);

            if (divides && at > 0 && Divides(path, at - 1) && (linux || at > 1))
            {
                continue;
            }

            written.Append(divides ? (linux ? '/' : Backslash) : path[at]);
        }

        return written.ToString();
    }
}
