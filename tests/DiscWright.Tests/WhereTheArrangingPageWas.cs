using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// The note the arranging page leaves of its place gets a word when a screen
/// is there, on both systems.
/// </summary>
/// <remarks>
/// 29 December 2026, on a desktop of three screens: a page on the left or the
/// right one, written again by DiscWright, opened on the middle one every
/// time.
/// </remarks>
public sealed class WhereTheArrangingPageWas
{
    // Three screens of 1920 by 1080 as they stood that day, each with a taskbar.
    private static WhereThePageWas.Room? OnThree(int x, int y) => (x, y) switch
    {
        ( >= -1920 and < 0, >= 214 and < 1294) => new(-1920, 214, 0, 1246),
        ( >= 0 and < 1920, >= 0 and < 1080) => new(0, 0, 1920, 1032),
        ( >= 1920 and < 3840, >= 0 and < 1080) => new(1920, 0, 3840, 1032),
        _ => null
    };

    [Theory]
    [InlineData("-1802 285 1798535784534", true)]
    [InlineData("2038 71 1798535805513", true)]
    [InlineData("118 67 1798535805513", true)]
    [InlineData("  -1802   285 1798535784534\r\n", true)]
    // Two hundred across and a hundred down are left to take hold of.
    [InlineData("-2120 285 1", true)]
    [InlineData("-2121 285 1", false)]
    [InlineData("3639 71 1", true)]
    [InlineData("3640 71 1", false)]
    [InlineData("-1802 1146 1", true)]
    [InlineData("-1802 1147 1", false)]
    // Above the left screen, which stands lower than the others.
    [InlineData("-1802 213 1", false)]
    [InlineData("118 -1 1", false)]
    // Not a note, or one with a word already.
    [InlineData("", false)]
    [InlineData("-1802 285", false)]
    [InlineData("left top 1", false)]
    [InlineData("-1802 285 1 seen", false)]
    [InlineData("99999999999 285 1", false)]
    [InlineData("2147483647 285 1", false)]
    public void The_note_gets_the_word_only_when_a_screen_is_under_the_page(string note, bool there)
    {
        string? said = WhereThePageWas.WithTheWord(note, OnThree);

        Assert.Equal(there ? string.Join(' ', note.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) + " seen" : null, said);
    }

    [Fact]
    public void A_screen_switched_off_since_gets_no_word()
    {
        Assert.NotNull(WhereThePageWas.WithTheWord("-1802 285 1", OnThree));
        Assert.Null(WhereThePageWas.WithTheWord("-1802 285 1", (x, y) => x < 0 ? null : OnThree(x, y)));
    }

    [Fact]
    public void The_note_on_disk_is_added_to_and_a_missing_one_is_not_made()
    {
        string note = Path.Combine(Path.GetTempPath(), "discwright-note-" + Guid.NewGuid().ToString("N") + ".txt");

        WhereThePageWas.SayAScreenIsThere(note, OnThree);
        Assert.False(File.Exists(note));

        try
        {
            File.WriteAllText(note, "-1802 285 1798535784534");
            WhereThePageWas.SayAScreenIsThere(note, OnThree);

            // Byte for byte: a mark at the front would be no number to the page.
            Assert.Equal("-1802 285 1798535784534 seen"u8.ToArray(), File.ReadAllBytes(note));

            // Held by something else, it is left alone and nothing is thrown.
            using FileStream held = new(note, FileMode.Open, FileAccess.Read, FileShare.None);
            WhereThePageWas.SayAScreenIsThere(note, OnThree);
        }
        finally
        {
            File.Delete(note);
        }
    }
}
