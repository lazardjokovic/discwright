using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using DiscWright.LinuxApp;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>A box that is answered while the code that asked stands in the middle of a line.</summary>
public sealed class AnAnswerOnTheSpot
{
    private static readonly AQuestion Plain = new("Headline?", "Because.", "Likely", "Other");

    [AvaloniaFact]
    public void The_answer_is_there_when_the_line_goes_on_also_twice_and_one_inside_another()
    {
        MainWindow window = TheWindow.Showing();
        List<string> heard = [];

        // Answered by somebody, later, while the line below is waiting.
        window.Soon<WorthAsking>(box =>
        {
            heard.Add("first open");
            window.Soon<WorthAsking>(second => second.Press("TheOtherWay"), besides: box);
            heard.Add("inside said " + WorthAsking.Ask(window, Plain).Now());
            box.Press("TheLikelyOne");
        });

        heard.Add("outside said " + WorthAsking.Ask(window, Plain).Now());

        Assert.Equal(["first open", "inside said False", "outside said True"], heard);
        Assert.Empty(window.OwnedWindows);
    }

    [AvaloniaFact]
    public void A_fault_while_asking_comes_out_where_it_was_asked()
    {
        static async Task<int> Fails()
        {
            await Task.Delay(30);
            throw new InvalidOperationException("planted");
        }

        Assert.Equal("planted", Assert.Throws<InvalidOperationException>(() => Fails().Now()).Message);
    }
}
