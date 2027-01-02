using System.Globalization;
using System.Text.RegularExpressions;

using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// Turning what xorriso prints about the disc in a drive into the numbers the
/// rest of DiscWright knows.
/// </summary>
/// <remarks>
/// <para>
/// Everything above this was written for Windows, whose drives answer with a
/// number for the kind of disc and with sectors a second for a speed. xorriso
/// has other numbers and other words for the same two things. They are turned
/// here, once, so that the plan, the speeds and every refusal stay one.
/// </para>
/// <para>
/// <strong>The kind is read from the profile, never from its name.</strong>
/// The profile is the drive's own number for it, the same for every drive
/// there is. The name beside it is xorriso's, and the next version may word
/// it differently.
/// </para>
/// </remarks>
public static partial class WhatADriveSaid
{
    /// <summary>The drives' own numbers for a kind of disc, and Windows' for the same.</summary>
    /// <remarks>
    /// The drives tell more kinds apart than Windows does: two ways a DVD-RW
    /// is laid out, two ways a two-layer DVD-R is written.
    /// </remarks>
    private static readonly Dictionary<int, int> AsWindowsNumbersThem = new()
    {
        [0x08] = 1,  // CD-ROM
        [0x09] = 2,  // CD-R
        [0x0A] = 3,  // CD-RW
        [0x10] = 4,  // DVD-ROM
        [0x11] = 9,  // DVD-R
        [0x12] = 5,  // DVD-RAM
        [0x13] = 10, // DVD-RW, written over in place
        [0x14] = 10, // DVD-RW, written from the start
        [0x15] = 11, // DVD-R DL, from the start
        [0x16] = 11, // DVD-R DL, a layer at a time
        [0x17] = 10, // DVD-RW DL
        [0x1A] = 7,  // DVD+RW
        [0x1B] = 6,  // DVD+R
        [0x2A] = 13, // DVD+RW DL
        [0x2B] = 8,  // DVD+R DL
        [0x40] = 17, // BD-ROM
        [0x41] = 18, // BD-R
        [0x42] = 18, // BD-R, written anywhere
        [0x43] = 19, // BD-RE
        [0x50] = 14, // HD DVD-ROM
        [0x51] = 15, // HD DVD-R
        [0x52] = 16  // HD DVD-RAM
    };

    /// <summary>What is in the drive, or null when xorriso could make nothing of it.</summary>
    public static (int MediaType, bool Blank, long FreeSectors, IReadOnlyList<int> Speeds)? AboutTheDisc(
        IReadOnlyList<string> lines)
    {
        int[] kinds =
        [
            .. lines.Select(line => TheKindInIt().Match(line))
                .Where(found => found.Success)
                .Select(found => int.Parse(found.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture))
                .Where(AsWindowsNumbersThem.ContainsKey)
                .Select(profile => AsWindowsNumbersThem[profile])
        ];

        if (kinds.Length == 0)
        {
            return null;
        }

        // A blank CD-R answers to CD-ROM as well, because it will be read as
        // one. What can be written is the truer name for it.
        int kind = kinds.Any(OpticalMedia.CanBeWritten) ? kinds.First(OpticalMedia.CanBeWritten) : kinds[0];
        bool blank = lines.Any(line => ABlank().IsMatch(line));

        long free = blank
            ? lines.Select(line => TheRoom().Match(line)).Where(found => found.Success)
                .Select(found => long.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture))
                .FirstOrDefault()
            : 0;

        int[] speeds =
        [
            .. lines.Select(line => ASpeed().Match(line))
                .Where(found => found.Success)
                .Select(found => WriteSpeeds.InSectors(
                    double.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture), kind))
                .Distinct()
        ];

        return (kind, blank, free, speeds);
    }

    /// <summary>A speed in sectors a second, as xorriso takes it: 8.0d is a DVD at 8x.</summary>
    public static string TheSpeed(int sectorsPerSecond, int mediaType)
    {
        char unit = OpticalMedia.FamilyOf(mediaType) switch
        {
            MediaFamily.Cd => 'c',
            MediaFamily.BluRay => 'b',
            _ => 'd'
        };

        return string.Create(
            CultureInfo.InvariantCulture, $"speed={WriteSpeeds.AsAMultiple(sectorsPerSecond, mediaType):0.0}{unit}");
    }

    /// <summary>
    /// Whether the drive turned the request itself down, which is what it does
    /// with a speed this disc will not take.
    /// </summary>
    /// <remarks>
    /// The three numbers are the drive's own answer, and a 5 in front means
    /// that what it was asked was not allowed. That is less sure than what
    /// Windows says, which has a word for the speed alone. Being wrong costs
    /// nothing: it is only tried again, slower, while the disc is still blank.
    /// </remarks>
    public static bool ItRefusedTheSpeed(string said) => NotAllowed().IsMatch(said);

    /// <summary>How far an erase is, from nought to one, or null where a line is not about that.</summary>
    public static double? HowFarTheEraseIs(string line)
    {
        Match found = Erasing().Match(line);

        return found.Success
            ? Math.Clamp(double.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture) / 100, 0, 1)
            : null;
    }

    /// <summary>
    /// Whether this xorriso is too old to be asked about a disc somebody has
    /// open. Debian 12 has one that is.
    /// </summary>
    public static bool ItDoesNotKnow(string command, IReadOnlyList<string> lines) =>
        lines.Any(line => line.Contains("Not a known command", StringComparison.Ordinal)
            && line.Contains(command, StringComparison.Ordinal));

    [GeneratedRegex(@"^Profile\s*:\s*0x([0-9A-Fa-f]{4}) .*\(current\)\s*$")]
    private static partial Regex TheKindInIt();

    [GeneratedRegex(@"^Media status\s*: is blank")]
    private static partial Regex ABlank();

    [GeneratedRegex(@"^Media blocks\s*:.*?([0-9]+) writable")]
    private static partial Regex TheRoom();

    [GeneratedRegex(@"\[5 [0-9A-F]{2} [0-9A-F]{2}\]")]
    private static partial Regex NotAllowed();

    [GeneratedRegex(@": UPDATE : (?:Blanking|Formatting)\s+\(\s*([0-9]+\.[0-9]+)% done")]
    private static partial Regex Erasing();

    // Not the two that say "L" and "H", which name the slowest and the
    // fastest of the others over again.
    [GeneratedRegex(@"^Write speed\s+:.*?([0-9]+\.[0-9]+)x")]
    private static partial Regex ASpeed();
}
