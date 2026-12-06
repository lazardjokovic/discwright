namespace DiscWright.Core.Staging;

/// <summary>
/// Puts a design's pictures beside the menu that is drawn with them: its
/// border, what its buttons wear, and the pictures placed about it.
/// </summary>
/// <remarks>
/// <para>
/// Copied exactly as they were given, each under a number and its own kind,
/// <c>AUTORUN\design\1.png</c>. Not under the name it had: a name is the one
/// thing about a picture somebody else chose, and the page that asks for it
/// was written by this program. <see cref="MenuDesign.AsADiscCarriesIt"/>
/// is asked for the names here and by the step that writes the page, so the
/// two cannot disagree about what a file is called.
/// </para>
/// <para>
/// A picture that is no longer where the project says is left out and the
/// rest of the disc is made: the menu shows a gap where it was, which is a
/// menu, and a disc refused over a border is not.
/// </para>
/// </remarks>
/// <param name="isThere">
/// Whether a file is where the project says, asked of whoever can look. Without
/// it every file is taken to be there, which is what a test with no disk wants.
/// </param>
public sealed class CopyTheDesignStep(Func<string, bool>? isThere = null) : IBuildStep
{
    /// <summary>Where the menu lives on a disc.</summary>
    private const string MenuFolder = "AUTORUN";

    public string Says => "putting the menu's design on";

    public bool AppliesTo(BuildContext context) => context.Project.Options.Design?.Tidied().Files.Count > 0;

    public Task Run(BuildContext context, CancellationToken ct)
    {
        IReadOnlyList<string> files = context.Project.Options.Design!.Tidied().Files;

        context.Writer.MakeFolder(context.On(MenuFolder + @"\" + MenuDesign.FolderOnTheDisc));

        foreach (string file in files)
        {
            ct.ThrowIfCancellationRequested();

            if (isThere is not null && !isThere(file))
            {
                continue;
            }

            context.Writer.Copy(
                file,
                context.On(MenuFolder + @"\" + MenuDesign.NameOnTheDisc(files, file).Replace('/', (char)92)));
        }

        return Task.CompletedTask;
    }
}
