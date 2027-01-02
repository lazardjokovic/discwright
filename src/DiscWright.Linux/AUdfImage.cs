using System.Buffers.Binary;
using System.Text;

namespace DiscWright.Linux;

/// <summary>
/// The files of an image in the newer way, UDF, which is what DiscWright makes
/// on Windows.
/// </summary>
/// <remarks>
/// <para>
/// A set made on Windows can be put on a stick on Linux, so these have to be
/// read as well. Linux could open one itself, and then it would be in the file
/// manager as a disc, and one desktop opens a window for it. Nothing of that
/// may happen for a copy, so the image is read here, file by file.
/// </para>
/// <para>
/// The numbers are out of the two standards, ECMA-167 and UDF 2.50, and were
/// held against images Windows really made. Only what such an image has is
/// read. One laid out in another way is said to be one this cannot read.
/// </para>
/// </remarks>
public sealed class AUdfImage
{
    private const int Sector = 2048;
    private const int Deepest = 100;

    // The mark in front of every block that says what it is.
    private const int WhereItBegins = 2, APartition = 5, TheVolume = 6, TheEnd = 8;
    private const int TheSetOfFiles = 256, ANameInAFolder = 257, MorePieces = 258, AFile = 261, ABiggerFile = 266;

    private readonly Stream _image;
    private readonly Dictionary<int, long> _partitions = [];

    /// <summary>How a number of a block becomes a place, for each partition the volume names.</summary>
    private readonly List<Func<uint, long>> _places = [];

    private AUdfImage(Stream image) => _image = image;

    /// <summary>Every file on it, or null when it is no such image.</summary>
    public static IReadOnlyList<AFileInAnImage>? Files(Stream image)
    {
        if (image.Length < 257L * Sector)
        {
            return null;
        }

        AUdfImage udf = new(image);
        byte[] anchor = udf.Read(256L * Sector, Sector);

        return Mark(anchor) == WhereItBegins && IsWhole(anchor) ? udf.Everything(anchor) : null;
    }

    private List<AFileInAnImage> Everything(byte[] anchor)
    {
        byte[]? volume = null;
        long sectors = Number(anchor, 16) / Sector;
        long first = Number(anchor, 20);

        for (long at = first; at < first + sectors; at++)
        {
            byte[] block = Read(at * Sector, Sector);

            switch (Mark(block))
            {
                case APartition:
                    _partitions[Small(block, 22)] = Number(block, 188);
                    break;

                case TheVolume:
                    volume = block;
                    break;

                case TheEnd:
                    at = first + sectors;
                    break;
            }
        }

        if (volume is null || Number(volume, 212) != Sector)
        {
            throw new NotAnImage("The image does not say what is on it.");
        }

        ThePartitionsOf(volume);

        byte[] files = Block(Number(volume, 252), Small(volume, 256));

        if (Mark(files) != TheSetOfFiles)
        {
            throw new NotAnImage("The image does not say where its files are.");
        }

        List<AFileInAnImage> found = [];
        Folder(Entry(files.AsSpan(400, 16)), string.Empty, found, 0);
        return found;
    }

    /// <summary>
    /// The partitions in the order the volume counts them. The second one
    /// Windows makes is not a place of its own: it is a file, in the first,
    /// that holds the names and the folders.
    /// </summary>
    private void ThePartitionsOf(byte[] volume)
    {
        uint many = Number(volume, 268);

        for (int at = 440; many > 0; many--)
        {
            int kind = volume[at], length = volume[at + 1];

            if (kind == 1 && _partitions.TryGetValue(Small(volume, at + 4), out long begins))
            {
                _places.Add(block => (begins + block) * Sector);
            }
            else if (kind == 2
                && Encoding.ASCII.GetString(volume, at + 5, 23) == "*UDF Metadata Partition"
                && _partitions.TryGetValue(Small(volume, at + 38), out long around))
            {
                byte[] itself = Read((around + Number(volume, at + 40)) * Sector, Sector);
                IReadOnlyList<APiece> pieces = Pieces(itself, block => (around + block) * Sector, _ => throw new NotAnImage("The names on the image are kept in a way that is not read here."));
                _places.Add(block => PlaceIn(pieces, (long)block * Sector));
            }
            else
            {
                throw new NotAnImage("The image is laid out in a way that is not read here.");
            }

            at += length;

            if (length < 6 || at > volume.Length - 64)
            {
                break;
            }
        }
    }

    private static long PlaceIn(IReadOnlyList<APiece> pieces, long at)
    {
        foreach (APiece piece in pieces)
        {
            if (at < piece.Bytes)
            {
                return piece.At + at ?? throw new NotAnImage("A name on the image was never written.");
            }

            at -= piece.Bytes;
        }

        throw new NotAnImage("The image names a place behind its end.");
    }

    private void Folder(byte[] entry, string path, List<AFileInAnImage> found, int depth)
    {
        if (depth > Deepest)
        {
            throw new NotAnImage("The folders on the image go round in a circle.");
        }

        byte[] names = Whole(entry);

        for (int at = 0; at + 38 <= names.Length;)
        {
            if (Mark(names.AsSpan(at)) != ANameInAFolder)
            {
                throw new NotAnImage("A folder on the image is damaged.");
            }

            int about = names[at + 18], length = names[at + 19], own = Small(names, at + 36);
            int ends = at + 38 + own + length;

            if (ends > names.Length)
            {
                throw new NotAnImage("A folder on the image is damaged.");
            }

            string name = Letters(names.AsSpan(at + 38 + own, length));
            byte[] where = names[(at + 20)..(at + 36)];

            // Each entry fills up to a multiple of four.
            at = (ends + 3) / 4 * 4;

            // One that was deleted, and the way back up.
            if ((about & (4 | 8)) != 0)
            {
                continue;
            }

            byte[] what = Entry(where);

            if ((about & 2) != 0)
            {
                Folder(what, path + name + "/", found, depth + 1);
            }
            else
            {
                found.Add(new(path + name, (long)Big(what, 56), ThePieces(what)));
            }
        }
    }

    /// <summary>A file or a folder, from the sixteen bytes that say where it is described.</summary>
    private byte[] Entry(ReadOnlySpan<byte> where)
    {
        byte[] block = Block(Number(where, 4), Small(where, 8));

        // A small file is inside the block that describes it, and then where
        // that block is has to be known too. It is kept behind it.
        if (Mark(block) is not (AFile or ABiggerFile))
        {
            throw new NotAnImage("A file on the image is not described.");
        }

        byte[] both = new byte[Sector + 8 + 2];
        block.CopyTo(both, 0);
        BinaryPrimitives.WriteInt64LittleEndian(both.AsSpan(Sector), Place(Number(where, 4), Small(where, 8)));
        BinaryPrimitives.WriteUInt16LittleEndian(both.AsSpan(Sector + 8), (ushort)Small(where, 8));
        return both;
    }

    private List<APiece> ThePieces(byte[] entry) =>
        Pieces(entry, block => Place(block, Small(entry, Sector + 8)), _ => BinaryPrimitives.ReadInt64LittleEndian(entry.AsSpan(Sector)));

    private List<APiece> Pieces(byte[] entry, Func<uint, long> near, Func<int, long> itself)
    {
        bool bigger = Mark(entry) == ABiggerFile;

        if (!bigger && Mark(entry) != AFile)
        {
            throw new NotAnImage("A file on the image is not described.");
        }

        int begins = (bigger ? 216 : 176) + (int)Number(entry, bigger ? 208 : 168);
        int length = (int)Number(entry, bigger ? 212 : 172);
        int how = Small(entry, 34) & 7;

        if (begins < 0 || length < 0 || begins + length > Sector)
        {
            throw new NotAnImage("A file on the image is not described rightly.");
        }

        if (how == 3)
        {
            return [new(itself(0) + begins, length)];
        }

        if (how > 1)
        {
            throw new NotAnImage("A file on the image is kept in a way that is not read here.");
        }

        List<APiece> pieces = [];
        byte[] list = entry[begins..(begins + length)];
        int one = how == 0 ? 8 : 16;

        // The list may go on in a block of its own, and there once more.
        for (int at = 0, blocks = 0; at + one <= list.Length; at += one)
        {
            uint said = Number(list, at);
            long bytes = said & 0x3FFFFFFF;
            uint kind = said >> 30;

            if (bytes == 0)
            {
                break;
            }

            long Where() => how == 0 ? near(Number(list, at + 4)) : Place(Number(list, at + 4), Small(list, at + 8));

            if (kind == 3)
            {
                byte[] more = Read(Where(), Sector);
                long many = Number(more, 20);

                if (Mark(more) != MorePieces || many > Sector - 24 || ++blocks > 1_000_000)
                {
                    throw new NotAnImage("A file on the image is not described rightly.");
                }

                list = more[24..(24 + (int)many)];
                at = -one;
                continue;
            }

            pieces.Add(new(kind == 0 ? Where() : null, bytes));
        }

        return pieces;
    }

    /// <summary>All of a folder's names at once.</summary>
    private byte[] Whole(byte[] entry)
    {
        long bytes = (long)Big(entry, 56);

        if (bytes > _image.Length)
        {
            throw new NotAnImage("A folder on the image is bigger than the image.");
        }

        byte[] whole = new byte[bytes];
        int at = 0;

        foreach (APiece piece in ThePieces(entry))
        {
            int some = (int)Math.Min(piece.Bytes, bytes - at);

            if (piece.At is long where)
            {
                Read(where, some).CopyTo(whole, at);
            }

            at += some;
        }

        return at == bytes ? whole : throw new NotAnImage("A folder on the image is damaged.");
    }

    private long Place(uint block, int partition) =>
        partition < _places.Count ? _places[partition](block) : throw new NotAnImage("The image names a partition it has not got.");

    private byte[] Block(uint block, int partition) => Read(Place(block, partition), Sector);

    private byte[] Read(long at, int bytes)
    {
        if (at < 0 || at + bytes > _image.Length)
        {
            throw new NotAnImage("The image names a place behind its end.");
        }

        byte[] read = new byte[bytes];
        _image.Position = at;
        _image.ReadExactly(read);
        return read;
    }

    private static int Mark(ReadOnlySpan<byte> block) => Small(block, 0);

    /// <summary>The mark's own sum over itself, without which anything beginning with a 2 would do.</summary>
    private static bool IsWhole(ReadOnlySpan<byte> block)
    {
        int sum = 0;

        for (int at = 0; at < 16; at++)
        {
            sum += at == 4 ? 0 : block[at];
        }

        return (byte)sum == block[4];
    }

    /// <summary>A name: the first byte says whether its letters take one byte or two.</summary>
    private static string Letters(ReadOnlySpan<byte> name) => name.Length == 0 ? string.Empty
        : name[0] == 16 ? Encoding.BigEndianUnicode.GetString(name[1..])
        : Encoding.Latin1.GetString(name[1..]);

    private static int Small(ReadOnlySpan<byte> from, int at) => BinaryPrimitives.ReadUInt16LittleEndian(from[at..]);

    private static uint Number(ReadOnlySpan<byte> from, int at) => BinaryPrimitives.ReadUInt32LittleEndian(from[at..]);

    private static ulong Big(ReadOnlySpan<byte> from, int at) => BinaryPrimitives.ReadUInt64LittleEndian(from[at..]);
}
