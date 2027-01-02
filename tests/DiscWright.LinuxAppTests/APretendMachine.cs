using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// A Linux machine with everything real about it but the image maker and the
/// burner, which a test answers for: an image is a small file, and a disc is a
/// line in a list.
/// </summary>
internal sealed class APretendMachine : IMakeImages, IFindRecorders, IBurnDiscs, IEraseDiscs, IWorkTheTray
{
    public List<Recorder> Drives { get; } = [];

    public List<string> Did { get; } = [];

    /// <summary>Makes the image wait until it is stopped.</summary>
    public bool NeverFinishes { get; set; }

    /// <summary>What writing, erasing and making an image wait for. Nothing stops the first two, like the real ones.</summary>
    public Task Takes { get; set; } = Task.CompletedTask;

    /// <summary>What goes wrong instead of writing.</summary>
    public Exception? Fails { get; set; }

    public bool ShutsItsTray { get; set; } = true;

    /// <summary>CD-RW, which can be erased, and DVD+R, as the number Core knows them by.</summary>
    public static Recorder ADrive(string drive, bool blank, int kind) =>
        new("id-" + drive, drive, "Pretend " + drive.TrimStart('/'), kind, blank, blank ? 2_000_000 : 0, [16]);

    public MakeADisc Screen() => new(TheLinuxMachine.Composed(new NothingIsLogged()) with
    {
        Images = this,
        Drives = this,
        Burner = this,
        Eraser = this,
        Tray = this,
    });

    public IReadOnlyList<Recorder> All() => [.. Drives];

    public async Task<Outcome<MadeImage>> Make(
        string stagedFolder, string imagePath, string label, bool wantsLegacyFileSystems, int discNumber, int ofDiscs,
        IProgress<ImageProgress>? progress, CancellationToken ct)
    {
        if (NeverFinishes)
        {
            Did.Add("waiting");
            await Task.Delay(Timeout.Infinite, ct);
        }

        await Takes.WaitAsync(ct);

        if (Fails is { } wrong)
        {
            throw wrong;
        }

        await File.WriteAllTextAsync(imagePath, "an image", ct);
        Did.Add("image of " + label);

        return new Outcome<MadeImage>.Ok(new MadeImage(imagePath, 8, null));
    }

    public async Task<Outcome<BurnedDisc>> Burn(string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct)
    {
        Did.Add($"burned {Path.GetFileName(imagePath)} in {onto.Drive}");
        await Takes;

        return Fails is { } wrong
            ? throw wrong
            : new Outcome<BurnedDisc>.Ok(new BurnedDisc(onto.Drive, 1, 1, true));
    }

    public async Task<Outcome<string>> BlankIt(Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct)
    {
        Did.Add("erased " + disc.Drive);
        await Takes;

        return Fails is { } wrong ? throw wrong : new Outcome<string>.Ok(disc.Drive);
    }

    public bool ShutIt(Recorder drive) => ShutsItsTray;

    public bool CanShutItsOwnTray(Recorder drive) => ShutsItsTray;
}
