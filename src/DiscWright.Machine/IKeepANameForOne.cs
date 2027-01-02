using System.IO.Pipes;

namespace DiscWright.Machine;

/// <summary>What <see cref="OnlyOneOpen"/> needs of the system it runs on.</summary>
public interface IKeepANameForOne
{
    /// <summary>
    /// Takes the name, until what comes back is let go of or the program ends,
    /// however it ends. Nothing when another has it.
    /// </summary>
    IDisposable? Claim(string called);

    /// <summary>
    /// Passes on the right to come to the front, which is with the program
    /// somebody has just used, to the one at the other end.
    /// </summary>
    void LetItComeForward(NamedPipeClientStream saying);

    /// <summary>Waits for what was said last to be heard, where hanging up would lose it.</summary>
    void BeforeHangingUp(NamedPipeServerStream hearing);
}
