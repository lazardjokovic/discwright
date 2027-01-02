using System.Runtime.InteropServices;

using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// What was learned about each picture's movement, so the disc's plan,
/// which asks on every change in the window, reads each file once.
/// </summary>
public sealed class MotionsAlreadyRead
{
    private readonly Dictionary<(string Path, DateTime Written, long Bytes), PictureMotion?> _motions = [];

    public PictureMotion? Of(string path, Func<string, PictureMotion?> read)
    {
        FileInfo file = new(path);

        if (!file.Exists)
        {
            return null;
        }

        (string, DateTime, long) which = (file.FullName, file.LastWriteTimeUtc, file.Length);

        lock (_motions)
        {
            if (_motions.TryGetValue(which, out PictureMotion? known))
            {
                return known;
            }
        }

        PictureMotion? motion;

        try
        {
            motion = read(path);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException
            or ExternalException or OutOfMemoryException or ArgumentException or NotSupportedException
            or FormatException or InvalidOperationException or OverflowException)
        {
            // A picture that cannot be read is not a moving one. Whether it can
            // be read at all is said where it is chosen, in words.
            motion = null;
        }

        lock (_motions)
        {
            _motions[which] = motion;
        }

        return motion;
    }
}
