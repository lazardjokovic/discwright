using DiscWright.Platform;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The tick that has DiscWright look for a newer version as it opens.
/// </summary>
/// <remarks>
/// What the look itself says is in <see cref="AskingIfThereIsANewerOne"/>.
/// How the tick stands on the real window was looked at on the test machine.
/// </remarks>
public sealed class BeingToldOfANewVersion : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dw-told-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("yes", true)]
    [InlineData("yes\r\n", true)]
    // Off for somebody who never touched it, and for a note that got damaged.
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("no", false)]
    [InlineData("what", false)]
    public async Task Looks_as_it_opens_only_when_it_was_ticked(string? recalled, bool looks)
    {
        int looked = 0;
        ToldOfANewVersion told = new(recalled, _ => { }, () => { looked++; return Task.CompletedTask; });

        await told.LookAsItOpens();

        Assert.Equal(looks, told.IsOn);
        Assert.Equal(looks ? 1 : 0, looked);
    }

    [Fact]
    public void Ticking_is_written_down_at_once_looks_at_nothing_and_comes_back()
    {
        ANoteOfBeingTold note = new(_folder);
        int looked = 0;
        ToldOfANewVersion Opened() => new(note.Recalled(), note.Keep, () => { looked++; return Task.CompletedTask; });

        Opened().IsOn = true;
        ToldOfANewVersion again = Opened();
        Assert.True(again.IsOn);

        again.IsOn = false;
        Assert.False(Opened().IsOn);
        Assert.Equal(0, looked);
    }

    [Fact]
    public void Opening_it_writes_nothing_down()
    {
        List<string> kept = [];
        ToldOfANewVersion told = new(null, kept.Add, () => Task.CompletedTask) { IsOn = false };

        Assert.False(told.IsOn);
        Assert.Empty(kept);
    }

    [Fact]
    public void A_note_that_cannot_be_written_or_read_stops_nothing()
    {
        // A file where the folder should be.
        Directory.CreateDirectory(_folder);
        string inTheWay = Path.Combine(_folder, "in-the-way");
        File.WriteAllText(inTheWay, "");

        ANoteOfBeingTold note = new(inTheWay);
        note.Keep("yes");
        Assert.Null(note.Recalled());
    }

    [Fact]
    public void The_program_hands_it_the_quiet_look_and_starts_it_once_the_window_is_there()
    {
        string app = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));

        Assert.Contains("new(toldNote.Recalled(), toldNote.Keep, () => screen.Updating.LookForOneAsItOpens())", app, StringComparison.Ordinal);
        Assert.Equal(2, app.Split("told.LookAsItOpens()")[0].Split("window.Show();").Length);
        Assert.Equal(2, app.Split("told.LookAsItOpens()").Length);
    }
}
