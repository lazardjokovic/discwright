using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// A drive that offers a speed and then refuses it, which cost somebody discs
/// that the same drive wrote perfectly well by hand at 2.4x.
/// </summary>
public class WhenTheDriveRefusesASpeed
{
    // What an outside drive says of a DVD+R DL: 8x, 6x, 4x and 2.4x.
    private static readonly int[] OfADualLayerDisc = [5440, 4080, 2720, 1623];

    private readonly List<int?> _asked = [];
    private readonly Lines _log = new();

    [Theory]
    [InlineData(8, "4x")]
    [InlineData(11, "4x")]
    [InlineData(13, "4x")]
    [InlineData(6, "8x")]
    [InlineData(9, "8x")]
    [InlineData(18, "2.5x")] // a comma where the language has one
    public void Goes_easier_on_a_disc_with_two_layers(int mediaType, string expected)
    {
        int chosen = WriteSpeeds.Choose(OfADualLayerDisc, mediaType)!.Value;

        Assert.Equal(expected.Replace(".", Comma, StringComparison.Ordinal), WriteSpeeds.InWords(chosen, mediaType));
    }

    private static string Comma => System.Globalization.NumberFormatInfo.CurrentInfo.NumberDecimalSeparator;

    [Fact]
    public void Tries_every_slower_speed_once_and_never_a_faster_one()
    {
        Assert.Equal([2720, 1623], WriteSpeeds.ToTry([1623, 2720, 5440, 2720, 4080], 8));
        Assert.Equal([3000], WriteSpeeds.ToTry([4125, 3000], 3));
        Assert.Empty(WriteSpeeds.ToTry([], 8));
    }

    [Fact]
    public void Writes_once_when_the_drive_takes_the_first_speed()
    {
        Outcome<BurnedDisc> ended = Burn(OfADualLayerDisc, _ => Written);

        Assert.IsType<Outcome<BurnedDisc>.Ok>(ended);
        Assert.Equal([2720], _asked);
    }

    [Fact]
    public void Writes_it_slower_when_the_first_speed_is_refused_and_the_disc_is_still_blank()
    {
        Outcome<BurnedDisc> ended = Burn(OfADualLayerDisc, speed => speed == 1623 ? Written : SpeedRefused);

        Assert.IsType<Outcome<BurnedDisc>.Ok>(ended);
        Assert.Equal([2720, 1623], _asked);
    }

    [Fact]
    public void Never_starts_again_on_a_disc_that_has_been_written_to()
    {
        Outcome<BurnedDisc> ended = Burn(OfADualLayerDisc, _ => SpeedRefused, blank: false);

        Assert.Contains("may now be unusable", Said(ended), StringComparison.Ordinal);
        Assert.Equal([2720], _asked);
    }

    [Fact]
    public void Never_starts_again_when_it_was_not_the_speed()
    {
        Outcome<BurnedDisc> ended = Burn(
            OfADualLayerDisc,
            _ => new(Refusals.TheDriveCouldNotWriteIt("E:", "the laser needs cleaning")));

        Assert.Contains("the laser needs cleaning", Said(ended), StringComparison.Ordinal);
        Assert.Equal([2720], _asked);
    }

    [Fact]
    public void Says_the_disc_is_still_good_when_every_speed_was_refused()
    {
        string said = Said(Burn(OfADualLayerDisc, _ => SpeedRefused));

        Assert.Equal([2720, 1623], _asked);
        Assert.Contains("still blank", said, StringComparison.Ordinal);
        Assert.DoesNotContain("unusable", said, StringComparison.Ordinal);
    }

    [Fact]
    public void Leaves_it_to_the_drive_when_it_named_no_speeds()
    {
        Assert.IsType<Outcome<BurnedDisc>.Ok>(Burn([], _ => Written));
        Assert.Equal([null], _asked);
    }

    [Fact]
    public void Writes_every_speed_down_so_a_report_says_what_happened()
    {
        Burn(OfADualLayerDisc, speed => speed == 1623 ? Written : SpeedRefused);

        Assert.Equal(
            [
                $"The DVD+R DL in E: is offered at 8x, 6x, 4x, {2.4}x.",
                "Writing it at 4x.",
                "The drive refused that speed. The disc is still blank.",
                $"Writing it at {2.4}x."
            ],
            _log.Written);
    }

    private static OneSpeedAfterAnother.Attempt Written => new(new BurnedDisc("E:", 60, 3, true));

    private static OneSpeedAfterAnother.Attempt SpeedRefused =>
        new(Refusals.TheDriveCouldNotWriteIt("E:", "The media's speed is incompatible with the device."), true);

    private Outcome<BurnedDisc> Burn(
        int[] offered, Func<int?, OneSpeedAfterAnother.Attempt> drive, bool blank = true) =>
        OneSpeedAfterAnother.Burn(
            new Recorder("id", "E:", "An outside drive", 8, true, 4_000_000, offered),
            speed =>
            {
                _asked.Add(speed);
                return drive(speed);
            },
            () => blank,
            _log);

    private static string Said(Outcome<BurnedDisc> ended)
    {
        Refusal refusal = Assert.IsType<Outcome<BurnedDisc>.No>(ended).Refusal;

        return refusal.ToString();
    }

    private sealed class Lines : IKeepALog
    {
        public List<string> Written { get; } = [];

        public void Write(string line) => Written.Add(line);
    }
}
