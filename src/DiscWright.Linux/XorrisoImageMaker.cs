using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// Turns a staged folder into one file that is the disc, with xorriso.
/// </summary>
/// <remarks>
/// <para>
/// The twin of <c>WindowsImageMaker</c>. Windows writes UDF, and no free
/// program on Linux writes that, so the image is ISO 9660 with Joliet, which
/// is what Windows reads, and Rock Ridge, which is what Linux reads. Windows
/// 11 mounts it, shows its name and reads every file back, one over 4 GiB too.
/// </para>
/// <para>
/// The older file systems somebody can ask for on Windows are what this image
/// is made of already, so that wish changes nothing here.
/// </para>
/// </remarks>
/// <param name="files">Reads the staged folder.</param>
/// <param name="programs">Starts xorriso.</param>
/// <param name="xorriso">Where it is, or its name when it is the system's own.</param>
public sealed class XorrisoImageMaker(IFileSystem files, IRunPrograms programs, string xorriso = XorrisoImageMaker.Program)
    : IMakeImages
{
    /// <summary>The program, by the name a person installs it under.</summary>
    public const string Program = "xorriso";

    /// <summary>The line to type to install it, for the three families of system.</summary>
    /// <remarks>
    /// On Arch the package is called libisoburn and xorriso is the program
    /// inside it, which nobody should have to find out for themselves.
    /// </remarks>
    public static IReadOnlyList<Figure> HowToGetIt { get; } =
    [
        new("Ubuntu, Debian, Mint", "sudo apt install xorriso"),
        new("Fedora", "sudo dnf install xorriso"),
        new("Arch, Manjaro", "sudo pacman -S libisoburn")
    ];

    /// <summary>
    /// Why no image could be made on this machine, or nothing. For asking
    /// before a build, which would else copy many gigabytes first.
    /// </summary>
    public Refusal? WhyNot() =>
        programs.Has(xorriso) ? null : Refusals.TheProgramThatMakesImagesIsNotThere(Program, HowToGetIt);

    public async Task<Outcome<MadeImage>> Make(
        string stagedFolder,
        string imagePath,
        string label,
        bool wantsLegacyFileSystems,
        int discNumber,
        int ofDiscs,
        IProgress<ImageProgress>? progress,
        CancellationToken ct)
    {
        // Away from whoever asked, as on Windows: a big folder takes a while
        // to list, and the one asking is the window.
        FolderListing staged = await Task.Run(() => files.List(stagedFolder), ct).ConfigureAwait(false);

        if (staged.Files.Count == 0)
        {
            return Refusals.ThereIsNothingToPutOnADisc();
        }

        // Asked before the build already, of the folders somebody chose. This
        // is the folder as it came out, and xorriso would change such a name
        // without a word.
        IReadOnlyList<ANameThatWillNotDo> lost =
            NamesWindowsCannotOpen.In(staged.Files.Select(file => file.RelativePath), NamesAnIsoImageLoses.Why);

        if (lost.Count > 0)
        {
            return Refusals.TheImageWouldLoseNames([.. lost.Select(name => name.ToString())]);
        }

        if (WhyNot() is Refusal missing)
        {
            return missing;
        }

        ImagePlan plan = ImagePlan.For(
            label,
            staged.Bytes,
            staged.Files.Max(file => file.Bytes),
            wantsLegacyFileSystems: false,
            discNumber,
            ofDiscs);

        try
        {
            if (File.Exists(imagePath))
            {
                File.Delete(imagePath);
            }
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            return Refusals.TheOldImageWillNotMoveAside(imagePath, wrong.Message);
        }

        List<string> said = [];

        try
        {
            // Begun here and not by xorriso. Where the file may not be
            // written, the system says why in a sentence, and xorriso says
            // only that something called libburn had a failure.
            await File.Create(imagePath).DisposeAsync().ConfigureAwait(false);

            int ended = await programs.Run(
                xorriso,
                TheCommand(stagedFolder, imagePath, plan.VolumeName),
                line =>
                {
                    if (WhatXorrisoSaid.HowFar(line) is double far)
                    {
                        progress?.Report(new ImageProgress((long)Math.Round(far * plan.Blocks), plan.Blocks));
                    }
                    else
                    {
                        said.Add(line);
                    }
                },
                ct).ConfigureAwait(false);

            if (ended != 0)
            {
                NotHalfAnImage.Leave(imagePath);
                string why = WhatXorrisoSaid.WhatWentWrong(said);

                return WhatXorrisoSaid.IsAboutRoom(why)
                    ? Refusals.TheImageCouldNotBeWritten(imagePath, why)
                    : Refusals.WindowsCouldNotMakeTheImage(why);
            }

            // A small disc is written before xorriso has said how far it is.
            progress?.Report(new ImageProgress(plan.Blocks, plan.Blocks));

            return new MadeImage(imagePath, new FileInfo(imagePath).Length, plan.Worry);
        }
        catch (OperationCanceledException)
        {
            NotHalfAnImage.Leave(imagePath);
            throw;
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            NotHalfAnImage.Leave(imagePath);
            return Refusals.TheImageCouldNotBeWritten(imagePath, wrong.Message);
        }
    }

    /// <summary>
    /// What xorriso is asked, one argument each. Every one was measured with
    /// the image read in Windows 11.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>-input-charset UTF-8</c> looks optional and is not. Without it
    /// xorriso takes the one of the language setting, and where that is plain
    /// C it wrote "Caf&#233;" so that Windows reads "Caf__".
    /// </para>
    /// <para>
    /// <c>-iso-level 3</c> lets a file over 4 GiB be stored in pieces, which
    /// Windows reads as one. <c>-J -joliet-long</c> writes the names Windows
    /// reads, up to 103 characters and not 64, and <c>-joliet-utf16</c> keeps
    /// letters beyond sixteen bits, emoji above all. <c>-r</c> writes the
    /// names Linux reads, and lets everybody read the files.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<string> TheCommand(string stagedFolder, string imagePath, string volumeName) =>
    [
        "-as", "mkisofs",
        "-input-charset", "UTF-8",
        "-iso-level", "3",
        "-J", "-joliet-long", "-joliet-utf16",
        "-r",
        "-V", volumeName,
        "-o", imagePath,
        stagedFolder
    ];
}
