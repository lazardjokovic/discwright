using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>What only Windows has of <see cref="OnlyOneAtATime"/>: the administrator, and how people are numbered.</summary>
public sealed class OnlyOneAtATimeOnWindows
{
    private readonly string _called = "DiscWright-test-" + Guid.NewGuid().ToString("N");
    private readonly List<string> _log = [];

    private OnlyOneOpen? Open(params string[] folders) =>
        OnlyOneOpen.OrHandOver(new NamesWindowsKeeps(), _called, folders, TimeSpan.FromSeconds(120), _log.Add);

    // One run as an administrator cannot be spoken to, and waiting will not
    // change that. Windows says the same of a pipe nobody may write to.
    [Fact]
    public void One_that_may_not_be_asked_is_not_waited_for()
    {
        using OnlyOneOpen? first = Open([]);
        SecurityIdentifier me = WindowsIdentity.GetCurrent().User!;
        PipeSecurity nobody = new();
        nobody.AddAccessRule(new PipeAccessRule(me, PipeAccessRights.ReadWrite, AccessControlType.Deny));
        nobody.AddAccessRule(new PipeAccessRule(me, PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        using NamedPipeServerStream kept = NamedPipeServerStreamAcl.Create(
            _called, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, nobody);
        System.Diagnostics.Stopwatch waited = System.Diagnostics.Stopwatch.StartNew();

        using OnlyOneOpen? beside = Open(@"C:\Games\Duke");

        Assert.NotNull(beside);
        Assert.Equal(["DiscWright is open as an administrator, whom this one may not ask, so another is opened beside it."], _log);
        Assert.True(waited.Elapsed < TimeSpan.FromSeconds(60), $"It waited {waited.Elapsed}.");
    }

    [Fact]
    public void Everybody_signed_in_has_a_name_of_their_own_and_always_the_same()
    {
        string name = NamesWindowsKeeps.ForThisUser();

        Assert.Equal(name, NamesWindowsKeeps.ForThisUser());
        Assert.Matches(@"^DiscWright-\d+-S-1-[\d-]+$", name);
    }
}
