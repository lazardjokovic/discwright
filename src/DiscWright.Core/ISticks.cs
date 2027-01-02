namespace DiscWright.Core;

/// <summary>A USB stick, a memory card or a USB drive that a disc could be copied to.</summary>
/// <param name="Drive">The letter with its colon, "E:".</param>
/// <param name="Name">What This PC calls it, or nothing.</param>
/// <param name="Format">FAT32, exFAT or NTFS, as Windows says it.</param>
/// <param name="Bytes">How big it is.</param>
/// <param name="Free">How much room is left on it.</param>
/// <param name="Cluster">The least a file takes on it.</param>
public sealed record Stick(string Drive, string Name, string Format, long Bytes, long Free, int Cluster)
{
    /// <summary>How it is said in a question: "E:  KINGSTON, 14.2 GB free of 14.5 GB".</summary>
    public string InWords =>
        $"{Drive}  {(Name.Length > 0 ? Name : "no name")}, {ByteSize.Describe(Free)} free of {ByteSize.Describe(Bytes)}";
}

/// <summary>One file of a disc, by where it is on it.</summary>
public sealed record FileOnADisc(string RelativePath, long Bytes);

/// <summary>An image opened to be read, and shut again when it is let go of.</summary>
public interface IOpenedImage : IDisposable
{
    /// <summary>Every file on it.</summary>
    IReadOnlyList<FileOnADisc> Files { get; }

    /// <summary>
    /// One of them, opened to be read. Not a path, because only Windows gives
    /// a file inside an image one.
    /// </summary>
    Stream Read(FileOnADisc file);
}

/// <summary>Whatever opens an image so its files can be read.</summary>
public interface IOpenImages
{
    /// <summary>
    /// Opened, or why it could not be. No drive letter is given to it, so
    /// nothing appears in This PC and nothing offers to run what is on it.
    /// </summary>
    Outcome<IOpenedImage> Open(string image);
}

/// <summary>
/// The sticks on this machine, and the few things a copy does to one.
/// </summary>
/// <remarks>
/// <strong>Nothing here can format a stick or empty one.</strong> What is
/// taken away again is named file by file by whoever wrote it, and a file
/// that is there already is never opened for writing.
/// </remarks>
public interface ISticks
{
    /// <summary>Every stick, card and USB drive that is in and can be read.</summary>
    IReadOnlyList<Stick> All();

    /// <summary>Whether a file or a folder of that name is there.</summary>
    bool IsThere(string path);

    /// <summary>
    /// Copies one file onto a stick and hands back the SHA-256 of what was
    /// read. Fails when the file is there already.
    /// </summary>
    /// <param name="from">Opens what is copied, once its folder on the stick is made.</param>
    string Copy(Func<Stream> from, string onto, Action<long> read, CancellationToken ct);

    /// <summary>Writes a small file of text, as UTF-8 with no mark. Fails when it is there already.</summary>
    void Write(string path, string text);

    /// <summary>
    /// The SHA-256 of a file as the stick itself holds it, and not as Windows
    /// remembers it from writing it a moment ago.
    /// </summary>
    string ReadBack(string path, Action<long> read, CancellationToken ct);

    /// <summary>Deletes those files, and then those folders when they are empty.</summary>
    void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders);
}
