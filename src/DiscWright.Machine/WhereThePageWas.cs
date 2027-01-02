using System.Globalization;

namespace DiscWright.Machine;

/// <summary>
/// Tells the page a menu is arranged in whether a screen is where it last was.
/// </summary>
/// <remarks>
/// <para>
/// The page leaves a note of its place when it asks DiscWright for something,
/// and the page written next goes there. It can only ask how big the main
/// screen is, so on 29 December 2026 a page on a second screen came back on
/// the first every time. Windows knows every screen, and this program can ask
/// it, so a word is added to the note when a screen is there. A screen that
/// has been switched off since gets no word, and the page opens in the middle
/// of the main one, where somebody can see it.
/// </para>
/// </remarks>
public static class WhereThePageWas
{
    /// <summary>The word the page looks for, the same as in 13-where-the-page-was.js.</summary>
    public const string Seen = "seen";

    /// <summary>What a screen has room for: its corners, without the taskbar.</summary>
    public readonly record struct Room(int Left, int Top, int Right, int Bottom);

    /// <summary>The note the page keeps, beside the note of its size.</summary>
    public static string Kept { get; } = Path.Combine(WhatDiscWrightKeeps.Folder, "ArrangingAt.txt");

    /// <summary>Adds the word to the note at <paramref name="path"/>, if there is a note and a screen under it.</summary>
    public static void SayAScreenIsThere(string path, Func<int, int, Room?> screenAt)
    {
        try
        {
            if (File.Exists(path) && WithTheWord(File.ReadAllText(path), screenAt) is string said)
            {
                File.WriteAllText(path, said);
            }
        }
        catch (Exception cannot) when (cannot is IOException or UnauthorizedAccessException)
        {
            // The page opens in the middle, which costs one drag.
        }
    }

    /// <summary>
    /// The note with the word added, or null when it is not a note or no
    /// screen shows enough of the page to take hold of: two hundred across and
    /// a hundred down, which is what the page asks of the main screen.
    /// </summary>
    public static string? WithTheWord(string note, Func<int, int, Room?> screenAt)
    {
        string[] said = note.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        if (said.Length != 3 || !Whole(said[0], out int left) || !Whole(said[1], out int top))
        {
            return null;
        }

        return screenAt(left + 200, top) is Room room && top >= room.Top && top <= room.Bottom - 100
            ? string.Join(' ', said) + " " + Seen
            : null;
    }

    private static bool Whole(string text, out int number) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number)
            && Math.Abs((long)number) < 1_000_000;
}
