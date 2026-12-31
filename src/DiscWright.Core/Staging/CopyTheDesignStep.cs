namespace DiscWright.Core.Staging;

/// <summary>
/// Puts a design's pictures beside the menu that is drawn with them: its
/// border, what its buttons wear, and the pictures placed about it.
/// </summary>
/// <remarks>
/// <para>
/// Each under a number and its own kind, <c>AUTORUN\design\1.png</c>, and
/// written again from its pixels alone rather than copied: see
/// <see cref="IImages.WriteAgain"/>. A design may be made of parts somebody
/// else drew, and the file a disc carries should be one this program wrote.
/// Not under the name it had: a name is the one
/// thing about a picture somebody else chose, and the page that asks for it
/// was written by this program. <see cref="MenuDesign.AsADiscCarriesIt"/>
/// is asked for the names here and by the step that writes the page, so the
/// two cannot disagree about what a file is called.
/// </para>
/// <para>
/// A picture that is no longer where the project says, or that turns out
/// not to be a picture, is left out and the rest of the disc is made: the menu shows a gap where it was, which is a
/// menu, and a disc refused over a border is not.
/// </para>
/// </remarks>
/// <param name="isThere">
/// Whether a file is where the project says, asked of whoever can look. Without
/// it every file is taken to be there, which is what a test with no disk wants.
/// </param>
/// <param name="pictures">
/// What writes each picture again. Without it they are copied as they are,
/// which is also only what a test with no real pictures wants.
/// </param>
public sealed class CopyTheDesignStep(Func<string, bool>? isThere = null, IImages? pictures = null) : IBuildStep
{
    /// <summary>Where the menu lives on a disc.</summary>
    private const string MenuFolder = "AUTORUN";

    public string Says => "putting the menu's design on";

    public bool AppliesTo(BuildContext context) => context.Project.DesignOnTheDisc?.Files.Count > 0;

    public Task Run(BuildContext context, CancellationToken ct)
    {
        MenuDesign design = context.Project.DesignOnTheDisc!;
        IReadOnlyList<string> files = design.Files;
        IReadOnlyList<string> asTheyAre = design.FilesAsTheyAre;

        context.Writer.MakeFolder(context.On(MenuFolder + @"\" + MenuDesign.FolderOnTheDisc));

        foreach (string file in files)
        {
            ct.ThrowIfCancellationRequested();

            if ((isThere is not null && !isThere(file)) || !asTheyAre.Contains(file, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            string onTheDisc = context.On(MenuFolder + @"\" + MenuDesign.NameOnTheDisc(files, file, Moves).Replace('/', (char)92));

            if (string.Equals(file, design.Video, StringComparison.OrdinalIgnoreCase))
            {
                // Its pictures, without its sound. One the menu could not play is left out too.
                context.Writer.WriteAVideo(file, onTheDisc);
            }
            else if (pictures is null)
            {
                context.Writer.Copy(file, onTheDisc);
            }
            else
            {
                // False is a file that was no picture: left out, like one that has gone.
                pictures.WriteAgain(file, onTheDisc);
            }
        }

        // And the pictures somebody made brighter, paler or softer, each as it
        // is seen.
        foreach ((_, DesignPicture picture, string name) in design.NamesOfTheChanged(Moves))
        {
            ct.ThrowIfCancellationRequested();

            if (isThere is not null && !isThere(picture.File))
            {
                continue;
            }

            string onTheDisc = context.On(MenuFolder + @"\" + name.Replace('/', (char)92));

            if (pictures is null)
            {
                context.Writer.Copy(picture.File, onTheDisc);
            }
            else
            {
                pictures.WriteAgain(picture.File, onTheDisc, picture.Change!, picture.Width, picture.Height);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Whether a picture moves, which is what a WebP becomes on a disc: see
    /// <see cref="MenuDesign.AsADiscCarriesIt"/>, which the step writing the
    /// page asks the same way, so the two name a file alike.
    /// </summary>
    private bool Moves(string file) => pictures?.MotionOf(file) is not null;
}
