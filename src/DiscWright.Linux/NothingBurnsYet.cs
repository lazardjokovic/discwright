using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// The drives, the burner, the eraser and the tray until there is a real
/// one: no drives, and a plain no to everything else.
/// </summary>
/// <remarks>
/// The screen is given a machine whole or not at all. With no drives found it
/// offers nothing to burn to, so nobody is meant to meet the no.
/// </remarks>
public sealed class NothingBurnsYet : IFindRecorders, IBurnDiscs, IEraseDiscs, IWorkTheTray
{
    private static Refusal No { get; } = new(
        "This DiscWright does not write discs yet",
        "The image it makes can be burned with any program for that.");

    public IReadOnlyList<Recorder> All() => [];

    public Task<Outcome<BurnedDisc>> Burn(
        string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct) =>
        Task.FromResult<Outcome<BurnedDisc>>(new Outcome<BurnedDisc>.No(No));

    public Task<Outcome<string>> BlankIt(Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct) =>
        Task.FromResult<Outcome<string>>(new Outcome<string>.No(No));

    public bool ShutIt(Recorder drive) => false;

    public bool CanShutItsOwnTray(Recorder drive) => false;
}
