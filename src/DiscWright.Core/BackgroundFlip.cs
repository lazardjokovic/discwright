namespace DiscWright.Core;

/// <summary>
/// Whether the background picture is turned over before anything else is
/// done to it: across, so its left is on the right, down, so its top is at
/// the bottom, or both.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 20 December 2026: "Being able to flip the
/// background horizontal or vertical also". A picture's subject often faces
/// the side the menu's panel covers.
/// </para>
/// <para>
/// <strong>First, before fitting and before the part kept.</strong> The
/// window's small picture, its frame and the arranging page all show the
/// picture turned over, and the part somebody drags into the frame is a part
/// of what they see. Turned over after fitting instead, the part kept on the
/// disc would have been the mirror of the one chosen.
/// </para>
/// </remarks>
[System.Flags]
public enum BackgroundFlip
{
    /// <summary>As the picture comes.</summary>
    None = 0,

    /// <summary>Left to right: its left edge on the right.</summary>
    Across = 1,

    /// <summary>Upside down: its top at the bottom.</summary>
    Down = 2,
}

/// <summary>The flip as a project file and a look file write it.</summary>
public static class FlipsInWords
{
    /// <summary>"Across", "Down" or "Both", and nothing for as it comes.</summary>
    public static string? Written(BackgroundFlip flip) => flip switch
    {
        BackgroundFlip.Across => "Across",
        BackgroundFlip.Down => "Down",
        BackgroundFlip.Across | BackgroundFlip.Down => "Both",
        _ => null,
    };

    /// <summary>
    /// What a file says, read back. Anything else is as it comes, so a file
    /// somebody edited by hand cannot turn a picture over by accident.
    /// </summary>
    public static BackgroundFlip Read(string? written) => written?.Trim().ToUpperInvariant() switch
    {
        "ACROSS" => BackgroundFlip.Across,
        "DOWN" => BackgroundFlip.Down,
        "BOTH" => BackgroundFlip.Across | BackgroundFlip.Down,
        _ => BackgroundFlip.None,
    };
}
