using System.Reflection;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The work is the one thing every part that runs something shares: whether
/// something is running, what it says it is doing, how far it has got and
/// what went wrong. The window shows one run at a time in one bar and one
/// line, so there is one of each, and it is the work's.
/// </summary>
/// <remarks>
/// Made on 9 December 2026, when everything left in <c>MakeADisc</c> turned
/// out to share these four and the owner chose to give them a place of their
/// own rather than hand each area half a dozen questions about the screen.
/// The danger it guards against is quiet: an area moved later that kept its
/// own <c>IsWorking</c> would compile, pass its own tests, and let a burn
/// start while a build ran.
/// </remarks>
public sealed class TheWorkIsShared
{
    private static readonly string[] TheFour = ["IsWorking", "Doing", "HowFar", "ItWentWrong"];

    [Fact]
    public void The_four_belong_to_the_work_and_to_nothing_else_the_window_reads()
    {
        Type[] everything = [typeof(MakeADisc), .. TheAreas()];
        List<string> twice = [];

        foreach (Type each in everything)
        {
            foreach (string named in TheFour)
            {
                if (each.GetProperty(named, BindingFlags.Public | BindingFlags.Instance) is not null)
                {
                    twice.Add($"{each.Name}.{named}");
                }
            }
        }

        Assert.True(
            twice.Count == 0,
            "These are the work's, and a second one is a second bar that can say nothing is running while something is: "
            + string.Join(", ", twice));

        foreach (string named in TheFour)
        {
            Assert.NotNull(typeof(TheWork).GetProperty(named, BindingFlags.Public | BindingFlags.Instance));
        }
    }

    [Fact]
    public void The_screen_has_one_and_hands_out_that_one()
    {
        PropertyInfo[] works = [.. typeof(MakeADisc).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(each => each.PropertyType == typeof(TheWork))];

        PropertyInfo work = Assert.Single(works);
        Assert.Null(work.SetMethod);
    }

    [Fact]
    public void Starts_with_nothing_running_and_nothing_wrong()
    {
        TheWork work = new();

        Assert.False(work.IsWorking);
        Assert.Equal(string.Empty, work.Doing);
        Assert.Equal(0, work.HowFar);
        Assert.Null(work.ItWentWrong);
    }

    private static IEnumerable<Type> TheAreas() =>
        typeof(MakeADisc).Assembly.GetTypes()
            .Where(each => each.Namespace == "DiscWright.ViewModels.Areas" && each.IsPublic);
}
