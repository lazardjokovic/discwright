namespace DiscWright.Core;

/// <summary>
/// The eight things a data write reports it is doing, in words.
/// </summary>
/// <remarks>
/// The values of IMAPI's write action. An unknown code is reported as itself: a
/// drive that invents a ninth phase must not make the window claim it is
/// writing.
/// </remarks>
public static class WhatTheDriveIsDoing
{
    /// <summary>The number, in words.</summary>
    public static string InWords(int action) => action switch
    {
        0 => "checking the disc",
        1 => "formatting the disc",
        2 => "getting the drive ready",
        3 => "setting the laser power",
        4 => "writing the disc",
        5 => "finishing the disc",
        6 => "flushing the drive's buffer",
        7 => "checking what was written",
        _ => $"doing something it calls {action}"
    };
}
