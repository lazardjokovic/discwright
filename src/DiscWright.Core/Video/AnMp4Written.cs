using System.Buffers.Binary;
using System.Text;

namespace DiscWright.Core.Video;

/// <summary>An MP4 written with the pictures of a video and nothing else, its table first.</summary>
internal static class AnMp4Written
{
    public static void Write(Stream from, ThePicturesOfAnMp4 its, Stream onto, CancellationToken ct)
    {
        byte[] kind = Box("ftyp", Letters("isom"), Number(512), Letters("isomiso2avc1mp41"));

        // The table says where each picture is, so it is written once to
        // learn how long it is and again to say so.
        int table = TheTable(its, 0).Length;

        onto.Write(kind);
        onto.Write(TheTable(its, kind.Length + table + 8));
        onto.Write(Number(checked((uint)(8 + its.Sizes.Sum(size => (long)size)))));
        onto.Write(Letters("mdat"));

        byte[] some = new byte[1 << 20];

        for (int at = 0; at < its.Sizes.Length; at++)
        {
            ct.ThrowIfCancellationRequested();

            long left = its.Sizes[at];

            if (from.Position != its.At[at])
            {
                from.Position = its.At[at];
            }

            while (left > 0)
            {
                int take = (int)Math.Min(left, some.Length);

                from.ReadExactly(some, 0, take);
                onto.Write(some, 0, take);
                left -= take;
            }
        }
    }

    private static byte[] TheTable(ThePicturesOfAnMp4 its, long first)
    {
        // A film this program lets through is never so long that its ticks
        // need more than 32 bits, unless the file says nonsense.
        uint lasts = (uint)Math.Min(its.Lasts, uint.MaxValue);
        byte[] straight = [.. Number(0x10000), .. new byte[12], .. Number(0x10000), .. new byte[12], .. Number(0x40000000)];

        byte[] movie = Box("mvhd", new byte[12], Number(its.Ticks), Number(lasts), Number(0x10000), [1, 0], new byte[10], straight, new byte[24], Number(2));
        byte[] track = Box("tkhd", Number(3), new byte[8], Number(1), new byte[4], Number(lasts), new byte[16], straight, Number((uint)its.CodedWide << 16), Number((uint)its.CodedHigh << 16));

        // Where it begins is a shift and not a cut: the pictures are all still
        // shown, so the length is the whole one. Less by the shift, the last
        // two pictures of every round were left out.
        byte[] begins = its.Begins == 0 ? [] : Box("edts", Box("elst", new byte[4], Number(1), Number(lasts), Number((uint)its.Begins), Number(0x10000)));
        byte[] media = Box("mdhd", new byte[12], Number(its.Ticks), Number(lasts), [0x55, 0xC4, 0, 0]);
        byte[] what = Box("hdlr", new byte[8], Letters("vide"), new byte[12], [0]);
        byte[] about = Box("minf", Box("vmhd", Number(1), new byte[8]), Box("dinf", Box("dref", new byte[4], Number(1), Box("url ", Number(1)))), TheTablesOf(its, first));

        return Box("moov", movie, Box("trak", track, begins, Box("mdia", media, what, about)));
    }

    private static byte[] TheTablesOf(ThePicturesOfAnMp4 its, long first)
    {
        byte[] size = [(byte)(its.CodedWide >> 8), (byte)its.CodedWide, (byte)(its.CodedHigh >> 8), (byte)its.CodedHigh];
        byte[] kind = Box(
            "avc1",
            [0, 0, 0, 0, 0, 0, 0, 1], new byte[16], size, Number(0x480000), Number(0x480000), new byte[4], [0, 1], new byte[32], [0, 24, 255, 255],
            Box("avcC", its.Decoder),
            its.Colours is null ? [] : Box("colr", its.Colours),
            its.Pixel is null ? [] : Box("pasp", its.Pixel));
        byte[] sizes = new byte[its.Sizes.Length * 4], places = new byte[its.Sizes.Length * 4];
        long at = first;

        for (int one = 0; one < its.Sizes.Length; one++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(sizes.AsSpan(one * 4), its.Sizes[one]);
            BinaryPrimitives.WriteUInt32BigEndian(places.AsSpan(one * 4), checked((uint)at));
            at += its.Sizes[one];
        }

        uint many = (uint)its.Sizes.Length;

        return Box(
            "stbl",
            Box("stsd", new byte[4], Number(1), kind),
            Box("stts", its.Times),
            its.Shifts is null ? [] : Box("ctts", its.Shifts),
            its.Whole is null ? [] : Box("stss", its.Whole),
            Box("stsc", new byte[4], Number(1), Number(1), Number(1), Number(1)),
            Box("stsz", new byte[8], Number(many), sizes),
            Box("stco", new byte[4], Number(many), places));
    }

    private static byte[] Box(string called, params byte[][] holds) =>
        [.. Number((uint)(8 + holds.Sum(part => part.Length))), .. Letters(called), .. holds.SelectMany(part => part)];

    private static byte[] Number(uint number)
    {
        byte[] four = new byte[4];

        BinaryPrimitives.WriteUInt32BigEndian(four, number);

        return four;
    }

    private static byte[] Letters(string letters) => Encoding.Latin1.GetBytes(letters);
}
