using System.Xml.Linq;

using DiscWright.Platform;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The short guide: offered once to somebody new, four steps, and a bubble
/// that is always whole on the window.
/// </summary>
/// <remarks>
/// What it looks like over the real window, in both looks, at the smallest
/// size and while the window is resized, was looked at on the test machine.
/// </remarks>
public sealed class TheShortGuideShowsAWayRound : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dw-guide-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Theory]
    [InlineData(null, false, true)]
    // Used here before the guide existed: the link is there, the line is not.
    [InlineData(null, true, false)]
    // Offered, and closed without an answer. By now DiscWright was here before.
    [InlineData("offered", true, true)]
    [InlineData("offered\r\n", true, true)]
    [InlineData("answered", true, false)]
    [InlineData("answered", false, false)]
    [InlineData("nonsense", false, false)]
    public void Is_offered_to_somebody_new_until_it_is_answered(string? recalled, bool wasHereBefore, bool offered)
    {
        Assert.Equal(offered, new TheShortGuide(recalled, wasHereBefore, _ => { }).IsOffered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Either_answer_and_the_line_never_comes_back(bool yes)
    {
        ANoteOfTheGuide note = new(_folder);
        Assert.True(new TheShortGuide(note.Recalled(), false, note.Keep).IsOffered);

        TheShortGuide guide = new(note.Recalled(), true, note.Keep);
        Assert.True(guide.IsOffered);

        if (yes)
        {
            guide.Open();
        }
        else
        {
            guide.NoThankYou();
        }

        Assert.False(guide.IsOffered);
        Assert.Equal(yes, guide.IsOpen);
        Assert.False(new TheShortGuide(note.Recalled(), true, note.Keep).IsOffered);
        Assert.False(new TheShortGuide(note.Recalled(), false, note.Keep).IsOffered);
    }

    [Fact]
    public void The_link_opens_it_for_somebody_who_was_never_offered_it_and_writes_nothing()
    {
        List<string> kept = [];
        TheShortGuide guide = new(null, true, kept.Add);

        guide.Open();
        guide.Close();
        guide.Open();

        Assert.Equal("1 of 4", guide.WhichOne);
        Assert.Empty(kept);
    }

    [Fact]
    public void Goes_through_its_four_steps_and_back_and_closes_after_the_last()
    {
        TheShortGuide guide = new(null, true, _ => { });
        List<string> said = [];
        guide.PropertyChanged += (_, _) => said.Add(guide.IsOpen ? guide.WhichOne + " " + guide.OnSays + (guide.HasOneBefore ? " Back" : "") : "closed");

        guide.GoOn();
        guide.GoBack();
        guide.Close();
        Assert.Empty(said);

        guide.Open();
        guide.GoBack();
        guide.GoOn();
        guide.GoOn();
        guide.GoBack();
        guide.GoOn();
        guide.GoOn();
        guide.GoOn();

        Assert.Equal(
            ["1 of 4 Next", "2 of 4 Next Back", "3 of 4 Next Back", "2 of 4 Next Back", "3 of 4 Next Back", "4 of 4 Done Back", "closed"],
            said);
    }

    [Fact]
    public void A_screen_reader_is_given_the_whole_step()
    {
        TheShortGuide guide = new(null, true, _ => { });
        guide.Open();

        Assert.Equal($"1 of 4. {guide.Heading}. {guide.Words}", guide.ReadOut);
    }

    [Fact]
    public void Every_step_is_about_controls_the_window_has()
    {
        HashSet<string> there =
        [
            .. Directory.GetFiles(Repository.File("src", "DiscWright.App"), "*.xaml")
                .SelectMany(file => XDocument.Load(file).Descendants().Attributes("AutomationProperties.AutomationId"))
                .Select(id => id.Value),
        ];

        Assert.Equal(4, TheShortGuide.TheSteps().Count);
        Assert.All(TheShortGuide.TheSteps(), step =>
        {
            Assert.NotEmpty(step.About);
            Assert.All(step.About, id => Assert.Contains(id, there));
        });
    }

    [Theory]
    // The smallest window, and one as wide as it gets, with what is lit in
    // each corner and in the middle.
    [InlineData(904, 520)]
    [InlineData(2560, 1400)]
    public void The_bubble_is_whole_on_the_window_and_never_over_what_it_is_about(double wide, double high)
    {
        foreach (double left in new[] { 0, wide / 2, wide - 90 })
        {
            foreach (double top in new[] { 0, high / 2, high - 40 })
            {
                (double Left, double Top, double Right, double Bottom) about = (left, top, left + 90, top + 40);

                WhereTheBubbleGoes at = WhereTheBubbleGoes.Beside(about, 420, 160, wide, high);

                Assert.InRange(at.Left, 12, wide - 420 - 12);
                Assert.InRange(at.Top, 12, high - 160 - 12);
                Assert.InRange(at.PointsAt, at.Left + 20, at.Left + 400);
                Assert.True(at.IsUnder ? at.Top >= about.Bottom + 14 : at.Top + 160 <= about.Top - 14, $"{at} covers {about}");
            }
        }
    }

    [Fact]
    public void A_folder_that_cannot_be_written_stops_nothing()
    {
        Directory.CreateDirectory(_folder);
        string inTheWay = Path.Combine(_folder, "a file");
        File.WriteAllText(inTheWay, "");
        ANoteOfTheGuide note = new(inTheWay);

        TheShortGuide guide = new(note.Recalled(), false, note.Keep);
        guide.NoThankYou();

        Assert.False(guide.IsOffered);
    }

    [Fact]
    public void The_program_joins_it_to_the_line_the_link_and_the_window()
    {
        string app = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));

        Assert.Contains("new(guideNote.Recalled(), wasHereBefore, guideNote.Keep)", app, StringComparison.Ordinal);
        Assert.Contains("window.TheTopLine.Guide = guide;", app, StringComparison.Ordinal);
        Assert.Contains("TheGuideOnTheWindow.Watch(window, guide);", app, StringComparison.Ordinal);
    }

    [Fact]
    public void Escape_closes_it_and_nothing_on_the_window_is_pressed_for_anybody()
    {
        string over = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheGuideOnTheWindow.cs"));

        Assert.Contains("e.Key == Key.Escape", over, StringComparison.Ordinal);
        Assert.DoesNotContain("ClickEvent", over, StringComparison.Ordinal);
        Assert.DoesNotContain("Invoke(", over, StringComparison.Ordinal);
    }
}
