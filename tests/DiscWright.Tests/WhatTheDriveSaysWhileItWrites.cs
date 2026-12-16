using DiscWright.Burning;
using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The line the window shows while a disc is written, from the drive's own reports.
/// </summary>
/// <remarks>
/// Seen on 16 December 2026 while four DVDs were burned: the drive counted down
/// to nothing with the best part of a minute of writing and finishing still to
/// go, and the window dropped the time and said only "writing the disc".
/// </remarks>
public class WhatTheDriveSaysWhileItWrites
{
    /// <summary>What a drive hands over, with the names IMAPI gives the figures.</summary>
    public sealed class AReport(int action, int? remaining)
    {
        public int CurrentAction => action;

        public int LastWrittenLba { get; } = 50;

        public int StartLba { get; }

        public int SectorCount { get; } = 100;

        public int RemainingTime => remaining ?? throw new InvalidCastException("this drive gives no time");
    }

    private static List<string> Said(params AReport[] reports)
    {
        List<string> said = [];
        TheWriteSoFar hearing = new(step => said.Add(step.ToString()));

        foreach (AReport each in reports)
        {
            hearing.Update(new object(), each);
        }

        return said;
    }

    [Fact]
    public void Says_the_time_left_while_the_drive_has_one()
    {
        Assert.Equal(
            ["writing the disc, about 4 min 16 sec left", "writing the disc, about 40 sec left"],
            Said(new AReport(4, 256), new AReport(4, 40)));
    }

    [Fact]
    public void Says_it_is_taking_longer_once_a_drive_that_was_counting_has_run_out()
    {
        Assert.Equal(
            [
                "writing the disc, about 2 sec left",
                "writing the disc, taking a little longer than the drive said",
                "finishing the disc, taking a little longer than the drive said"
            ],
            Said(new AReport(4, 2), new AReport(4, 0), new AReport(5, 0)));
    }

    [Fact]
    public void Says_nothing_about_time_before_the_drive_has_given_any()
    {
        Assert.Equal(
            ["setting the laser power", "setting the laser power, about 5 min 30 sec left"],
            Said(new AReport(3, 0), new AReport(3, 330)));
    }

    [Fact]
    public void Says_nothing_about_time_for_a_drive_that_never_gives_one()
    {
        Assert.Equal(
            ["writing the disc", "finishing the disc"],
            Said(new AReport(4, null), new AReport(5, null)));
    }

    [Fact]
    public void Says_it_is_taking_longer_when_a_drive_that_was_counting_stops_answering()
    {
        Assert.Equal(
            ["writing the disc, about 9 sec left", "finishing the disc, taking a little longer than the drive said"],
            Said(new AReport(4, 9), new AReport(5, null)));
    }

    [Fact]
    public void A_report_made_by_hand_with_no_time_says_none()
    {
        Assert.Equal("closing the disc", new BurnProgress("closing the disc", 0.9, null).ToString());
        Assert.Equal("closing the disc", new BurnProgress("closing the disc", 0.9, -3).ToString());
    }
}
