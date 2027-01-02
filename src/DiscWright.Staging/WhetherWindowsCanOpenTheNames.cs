using DiscWright.Core;

namespace DiscWright.Staging;

/// <summary>
/// Whether everything a project puts on its discs has a name Windows can
/// open, asked before a build writes anything.
/// </summary>
/// <remarks>
/// One folder after the other, as somebody has them, and not the disc as it
/// will be: a name is put right where the file is, so that is where it is
/// said. What is wrong is in <see cref="NamesWindowsCannotOpen"/>. The builder
/// asks only when it is told that folders here may hold any name.
/// </remarks>
public static class WhetherWindowsCanOpenTheNames
{
    /// <summary>The names that would not do, as a refusal, or nothing.</summary>
    /// <param name="project">What goes on the discs.</param>
    /// <param name="files">Where it is now.</param>
    /// <param name="alsoWrong">What else is wrong with one name, for an image that does not hold them all.</param>
    public static Refusal? WhyNot(DiscProject project, IFileSystem files, Func<string, string?>? alsoWrong = null)
    {
        DiscExtras extras = project.Extras ?? new DiscExtras();

        string?[] onTheirOwn =
        [
            extras.ManualPath,
            .. extras.Loose,
            .. project.Games.SelectMany(game => game.OwnOrNone).Select(own => own.Path),
            .. project.AddOnsOrNone.Where(addOn => !addOn.IsFiles)
                .SelectMany(addOn => addOn.PartsOrNone.Select(part => part.Path).Prepend(addOn.Path))
        ];

        IEnumerable<(string Folder, IEnumerable<string> Holds)> looked =
        [
            .. project.Games.Select(game => (game.Path, game.Files.Select(file => file.RelativePath))),
            .. project.AddOnsOrNone.Where(addOn => addOn.IsFiles)
                .Select(addOn => (addOn.Path, addOn.PartsOrNone.Select(part => part.GoesTo ?? string.Empty))),
            .. onTheirOwn.OfType<string>().Select(path =>
                (APath.GetDirectoryName(path) ?? string.Empty, WithWhatIsInIt(path, files))),
            .. extras.ExtrasFolderPath is string folder
                ? [(folder, files.List(folder).Files.Select(file => file.RelativePath))]
                : Array.Empty<(string, IEnumerable<string>)>()
        ];

        string[] wrong =
        [
            .. looked.SelectMany(each => NamesWindowsCannotOpen.In(each.Holds, alsoWrong)
                .Select(name => APath.Combine(each.Folder, name.RelativePath) + " " + name.Why + "."))
                .Distinct(StringComparer.Ordinal)
        ];

        return wrong.Length == 0 ? null : Refusals.WindowsCouldNotOpenTheseNames(wrong);
    }

    /// <summary>A file by its name, and a folder by its name and everything in it.</summary>
    private static IEnumerable<string> WithWhatIsInIt(string path, IFileSystem files)
    {
        string name = APath.GetFileName(APath.WithoutTheSlashAtTheEnd(path));

        return files.FolderExists(path)
            ? [name, .. files.List(path).Files.Select(file => name + '\\' + file.RelativePath)]
            : [name];
    }
}
