using System.Reflection;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.Tests;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// Every door of the machine is answered, or is on a short list with its
/// reason: a door added for Windows and forgotten here fails.
/// </summary>
public sealed class TheMachineItIsGiven
{
    private static readonly Dictionary<string, string> Shut = new()
    {
        ["Patience"] = "Nothing means what a real drive needs.",
        ["Updater"] = "Handed in by the program as it starts too: what closes a program is its own, and a test is never replaced.",
        ["Blanks"] = "Handed in by the program as it starts, so that no test writes into a home folder.",
        ["StorePage"] = "The Microsoft Store has nothing for Linux.",
    };

    [Fact]
    public void Every_door_is_answered_or_says_why_not()
    {
        TheMachine machine = TheLinuxMachine.Composed(new NothingIsLogged());

        string[] empty =
        [
            .. typeof(TheMachine).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(door => door.GetValue(machine) is null)
                .Select(door => door.Name)
                .Order()
        ];

        Assert.Equal([.. Shut.Keys.Order()], empty);
    }

    /// <remarks>
    /// Read and not run, because the real one would begin by clearing away what
    /// an update left in the temporary folder of whoever runs the test.
    /// </remarks>
    [Fact]
    public void The_program_hands_in_what_closes_it_and_an_update_is_not_asked_about_an_unsaved_disc()
    {
        string app = File.ReadAllText(Repository.File("src/DiscWright.LinuxApp/App.axaml.cs"));
        string machine = File.ReadAllText(Repository.File("src/DiscWright.LinuxApp/TheLinuxMachine.cs"));

        int asked = app.IndexOf("BeforeItCloses.AnUpdateIsClosingIt();", StringComparison.Ordinal);
        int closed = app.IndexOf("desktop.Shutdown();", asked + 1, StringComparison.Ordinal);
        Assert.InRange(asked, app.IndexOf("TheLinuxMachine.Composed(", StringComparison.Ordinal) + 1, closed);

        // Through the log, so that every step of an update is written down.
        Assert.Contains("new TheUpdateWrittenDown(Updating(programs, closesIt), log)", machine, StringComparison.Ordinal);
        Assert.Contains("updating.ClearWhatAnEarlierUpdateLeft();", machine, StringComparison.Ordinal);
    }
}
