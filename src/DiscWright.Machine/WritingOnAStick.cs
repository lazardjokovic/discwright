using System.Security.Cryptography;
using System.Text;

namespace DiscWright.Machine;

/// <summary>
/// Putting files on a stick and taking them off again, which is the same on
/// Windows and on Linux.
/// </summary>
/// <remarks>
/// <strong>Written through, a few megabytes at a time.</strong> Left to itself
/// the system takes a file into memory in a moment and writes it to the stick
/// for minutes afterwards, so a bar would run to the end and then stand there.
/// </remarks>
public static class WritingOnAStick
{
    /// <summary>How much is read and written at once.</summary>
    public const int Bite = 4 * 1024 * 1024;

    /// <summary>
    /// Copies one file onto a stick, and hands back the SHA-256 of what was
    /// read. Fails when the file is there already.
    /// </summary>
    public static string Copy(Func<Stream> from, string onto, Action<long> read, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(onto)!);

        using IncrementalHash sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using Stream source = from();

        // CreateNew, which fails when a file is there. Nothing on a stick is
        // ever written over.
        using FileStream stick = new(onto, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.WriteThrough);

        byte[] bite = new byte[(int)Math.Min(Bite, Math.Max(1, source.Length))];
        int got;

        while ((got = source.Read(bite)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            sum.AppendData(bite, 0, got);
            stick.Write(bite, 0, got);
            read(got);
        }

        stick.Flush(flushToDisk: true);

        return Convert.ToHexStringLower(sum.GetHashAndReset());
    }

    /// <summary>Writes a small file of text, as UTF-8 with no mark. Fails when it is there already.</summary>
    public static void Write(string path, string text)
    {
        using FileStream onto = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        onto.Write(new UTF8Encoding(false).GetBytes(text));
        onto.Flush(flushToDisk: true);
    }

    /// <summary>Deletes those files, and then those folders when they are empty.</summary>
    public static void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders)
    {
        foreach (string file in files)
        {
            File.Delete(file);
        }

        // The deepest first, and only when empty: what somebody else put in
        // one meanwhile keeps it.
        foreach (string folder in folders.OrderByDescending(each => each.Length))
        {
            if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
    }
}
