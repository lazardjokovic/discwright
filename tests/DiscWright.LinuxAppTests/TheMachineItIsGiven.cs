using System.Reflection;

using DiscWright.Core;
using DiscWright.LinuxApp;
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
        ["Updater"] = "Not built yet: a newer version offers its page.",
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
}
