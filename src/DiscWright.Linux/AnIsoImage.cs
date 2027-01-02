using System.Buffers.Binary;
using System.Text;

namespace DiscWright.Linux;

/// <summary>
/// The files of an image in the older way, ISO 9660, which is what DiscWright
/// makes on Linux.
/// </summary>
/// <remarks>
/// Read with the names Windows reads, which are Joliet's. There are others
/// beside them for Linux, and they can be longer: a stick is for Windows, so
/// it gets the names the disc would have there.
/// </remarks>
public static class AnIsoImage
{
    private const int Sector = 2048;

    // As deep as nobody's folders go, so that an image whose folders hold each
    // other comes to an end.
    private const int Deepest = 100;

    /// <summary>Every file on it, or null when it is no such image.</summary>
    public static IReadOnlyList<AFileInAnImage>? Files(Stream image)
    {
        byte[]? volume = null;

        for (int at = 16; at < 16 + 64; at++)
        {
            byte[] sector = new byte[Sector];
            image.Position = (long)at * Sector;

            if (image.ReadAtLeast(sector, Sector, throwOnEndOfStream: false) < Sector
                || Encoding.ASCII.GetString(sector, 1, 5) != "CD001")
            {
                break;
            }

            if (sector[0] == 255)
            {
                break;
            }

            // The three signs Joliet has for its three sets of letters.
            if (sector[0] == 2 && sector[88] == '%' && sector[89] == '/' && sector[90] is (byte)'@' or (byte)'C' or (byte)'E')
            {
                volume = sector;
                break;
            }
        }

        // Without them it is not an image DiscWright made.
        if (volume is null)
        {
            return null;
        }

        List<AFileInAnImage> found = [];
        Folder(image, volume.AsSpan(156, 34).ToArray(), string.Empty, found, 0);
        return found;
    }

    private static void Folder(Stream image, byte[] record, string path, List<AFileInAnImage> found, int depth)
    {
        if (depth > Deepest)
        {
            throw new NotAnImage("The folders on the image go round in a circle.");
        }

        uint length = BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(10));

        if (length > image.Length)
        {
            throw new NotAnImage("A folder on the image is bigger than the image.");
        }

        byte[] entries = new byte[length];
        image.Position = (long)BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(2)) * Sector;
        image.ReadExactly(entries);

        List<APiece> pieces = [];

        for (int at = 0; at < entries.Length;)
        {
            int size = entries[at];

            // An entry never goes over the end of a sector, the rest of it is noughts.
            if (size == 0)
            {
                at = ((at / Sector) + 1) * Sector;
                continue;
            }

            if (size < 34 || at + size > entries.Length || 33 + entries[at + 32] > size)
            {
                throw new NotAnImage("A folder on the image is damaged.");
            }

            byte[] entry = entries[at..(at + size)];
            at += size;
            byte flags = entry[25];
            int named = entry[32];

            // The folder itself and the one above it.
            if (named == 1 && entry[33] <= 1)
            {
                continue;
            }

            string name = Without(Encoding.BigEndianUnicode.GetString(entry, 33, named));
            string whole = path + name;

            if ((flags & 2) != 0)
            {
                Folder(image, entry, whole + "/", found, depth + 1);
                continue;
            }

            pieces.Add(new(
                (long)BinaryPrimitives.ReadUInt32LittleEndian(entry.AsSpan(2)) * Sector,
                BinaryPrimitives.ReadUInt32LittleEndian(entry.AsSpan(10))));

            // A file over 4 GiB is several entries of one name, and each but
            // the last says that there is more.
            if ((flags & 0x80) == 0)
            {
                found.Add(new(whole, pieces.Sum(piece => piece.Bytes), [.. pieces]));
                pieces.Clear();
            }
        }
    }

    /// <summary>A name without the version the format puts behind it.</summary>
    private static string Without(string name)
    {
        int version = name.LastIndexOf(';');
        return version >= 0 ? name[..version] : name;
    }
}
