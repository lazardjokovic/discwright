namespace DiscWright.Core.Video;

/// <summary>
/// How big an H.264 video is and whether its colour is of the ordinary kind,
/// from the settings its decoder is given.
/// </summary>
/// <remarks>
/// One with ten bits or with 4:4:4 colour gave the menu's engine error 3 and
/// left it black, measured on 31 December 2026. It is the only place in the
/// file that says so.
/// </remarks>
internal readonly record struct TheShapeOfH264(int Width, int Height, bool IsOrdinary)
{
    public static TheShapeOfH264 In(ReadOnlySpan<byte> decoder)
    {
        // Version, three of the kind it is, how long a length is, and then
        // how many sets of settings follow, each with its own length.
        if (decoder[0] != 1 || (decoder[5] & 31) == 0)
        {
            throw new InvalidDataException("That video does not say what it is, so the menu could not play it");
        }

        int length = (decoder[6] << 8) | decoder[7];

        return Of(new Bits(WithoutTheStuffing(decoder.Slice(9, length - 1))));
    }

    private static TheShapeOfH264 Of(Bits says)
    {
        int kind = says.Take(8);

        says.Take(16);
        says.Number();

        int colour = 1, brightness = 8, tint = 8;
        bool apart = false;

        if (kind is 100 or 110 or 122 or 244 or 44 or 83 or 86 or 118 or 128 or 138 or 139 or 134 or 135)
        {
            colour = says.Number();

            if (colour == 3)
            {
                apart = says.Take(1) == 1;
            }

            brightness = 8 + says.Number();
            tint = 8 + says.Number();
            says.Take(1);

            if (says.Take(1) == 1)
            {
                PassOverTheScales(says, colour == 3 ? 12 : 8);
            }
        }

        says.Number();

        switch (says.Number())
        {
            case 0:
                says.Number();
                break;

            case 1:
                says.Take(1);
                says.Number();
                says.Number();

                for (int left = says.Number(); left > 0; left--)
                {
                    says.Number();
                }

                break;
        }

        says.Number();
        says.Take(1);

        int wide = (says.Number() + 1) * 16, high = says.Number() + 1;
        bool whole = says.Take(1) == 1;

        if (!whole)
        {
            says.Take(1);
        }

        high *= whole ? 16 : 32;
        says.Take(1);

        if (says.Take(1) == 1)
        {
            int across = colour is 1 or 2 && !apart ? 2 : 1, down = (colour == 1 && !apart ? 2 : 1) * (whole ? 1 : 2);

            wide -= (says.Number() + says.Number()) * across;
            high -= (says.Number() + says.Number()) * down;
        }

        return wide is > 0 and <= ushort.MaxValue && high is > 0 and <= ushort.MaxValue
            ? new TheShapeOfH264(wide, high, colour == 1 && brightness == 8 && tint == 8)
            : throw new InvalidDataException("That video does not say how big it is, so the menu could not play it");
    }

    private static void PassOverTheScales(Bits says, int lists)
    {
        for (int list = 0; list < lists; list++)
        {
            if (says.Take(1) == 0)
            {
                continue;
            }

            int last = 8, next = 8;

            for (int at = 0; at < (list < 6 ? 16 : 64); at++)
            {
                if (next != 0)
                {
                    int coded = says.Number(), by = (coded & 1) == 1 ? (coded + 1) / 2 : -(coded / 2);

                    next = (last + by + 256) & 255;
                }

                last = next == 0 ? last : next;
            }
        }
    }

    // A three is put after two empty bytes so nothing inside looks like the
    // beginning of something else.
    private static byte[] WithoutTheStuffing(ReadOnlySpan<byte> given)
    {
        List<byte> kept = new(given.Length);
        int empty = 0;

        foreach (byte one in given)
        {
            if (empty >= 2 && one == 3)
            {
                empty = 0;
                continue;
            }

            empty = one == 0 ? empty + 1 : 0;
            kept.Add(one);
        }

        return [.. kept];
    }

    private sealed class Bits(byte[] of)
    {
        private int _at;

        public int Take(int many)
        {
            int taken = 0;

            for (; many > 0; many--, _at++)
            {
                taken = (taken << 1) | ((of[_at >> 3] >> (7 - (_at & 7))) & 1);
            }

            return taken;
        }

        // A number written with as many empty bits before it as it has after.
        public int Number()
        {
            int empty = 0;

            while (Take(1) == 0)
            {
                empty++;
            }

            return empty > 30 ? throw new OverflowException() : (1 << empty) - 1 + Take(empty);
        }
    }
}
