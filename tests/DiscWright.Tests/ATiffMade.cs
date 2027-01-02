namespace DiscWright.Tests;

/// <summary>A TIFF put together byte by byte, so that both systems can be handed the very same one.</summary>
internal static class ATiffMade
{
    public const int Grey = 1, Colour = 2, Inks = 5;

    /// <summary>One row of eight bits a colour, not squeezed.</summary>
    /// <param name="kind">What the numbers of a pixel are: grey, red green and blue, or the four inks.</param>
    /// <param name="each">How many numbers a pixel has.</param>
    /// <param name="seeThrough">What it says of the last number: 1 that the colours are darkened by it, 2 that they are not, nothing when it says nothing.</param>
    /// <param name="row">The numbers.</param>
    public static byte[] Of(int kind, int each, int? seeThrough, params byte[] row)
    {
        List<(int Tag, int Type, int Count, int Value)> says =
        [
            (256, 4, 1, row.Length / each), (257, 4, 1, 1),
            // Eight bits for each number: two fit beside the tag, more stand after the list.
            (258, 3, each, each == 2 ? 0x00080008 : 8 + 2 + (12 * (seeThrough is null ? 9 : 10)) + 4),
            (259, 3, 1, 1), (262, 3, 1, kind), (273, 4, 1, 0), (277, 3, 1, each), (278, 4, 1, 1), (279, 4, 1, row.Length),
        ];

        if (seeThrough is int said)
        {
            says.Add((338, 3, 1, said));
        }

        int bits = each > 2 ? each * 2 : 0;
        int pixels = 8 + 2 + (12 * says.Count) + 4 + bits;
        says[5] = (273, 4, 1, pixels);

        using MemoryStream file = new();
        using BinaryWriter into = new(file);
        into.Write([0x49, 0x49, 42, 0, 8, 0, 0, 0]);
        into.Write((short)says.Count);

        foreach ((int tag, int type, int count, int value) in says)
        {
            into.Write((short)tag);
            into.Write((short)type);
            into.Write(count);
            into.Write(value);
        }

        into.Write(0);

        for (int at = 0; at < bits; at += 2)
        {
            into.Write((short)8);
        }

        into.Write(row);

        return file.ToArray();
    }
}
