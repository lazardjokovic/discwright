using System.Reflection;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The menu's files as the build made them, for the tests that run them or
/// read them.
/// </summary>
/// <remarks>
/// <para>
/// <c>menu.js</c>, <c>menu.hta.template</c>, <c>editor.js</c> and
/// <c>design.js</c> are each kept as parts under
/// <c>src/DiscWright.Menu/Parts</c> and joined when the menu's project is
/// built, so there is no such file in the source tree to point a test at.
/// What a test wants is the file a disc gets, and that is the one inside the
/// assembly: these are its bytes, written out once for the run.
/// </para>
/// <para>
/// Written to a folder of its own rather than read from <c>obj</c>, because
/// where <c>obj</c> is moves with the configuration and the framework, and a
/// test that found last week's joined file there would pass against the wrong
/// one.
/// </para>
/// </remarks>
internal static class TheMenusFiles
{
    private static readonly Lazy<string> Folder = new(WrittenOut, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>The files that are joined from parts, by the name each is joined to.</summary>
    internal static readonly string[] JoinedFromParts = ["menu.js", "menu.hta.template", "editor.js", "design.js"];

    /// <summary>
    /// The path of one of the menu's files as it was built: one of the four
    /// joined from parts, or any other the assembly carries whole.
    /// </summary>
    internal static string AsBuilt(string name)
    {
        string path = Path.Combine(Folder.Value, name);

        return File.Exists(path)
            ? path
            : throw new InvalidOperationException($"{name} is not one of the menu's files. There are: {string.Join(", ", Names())}");
    }

    /// <summary>The bytes of one of them, straight from the assembly.</summary>
    internal static byte[] Bytes(string name)
    {
        using Stream stream = typeof(MenuWriter).Assembly.GetManifestResourceStream(Prefix + name)
            ?? throw new InvalidOperationException($"{name} is not one of the menu's files. There are: {string.Join(", ", Names())}");
        using MemoryStream all = new();

        stream.CopyTo(all);

        return all.ToArray();
    }

    /// <summary>Where the parts of one of the four are kept in the source tree.</summary>
    internal static string PartsOf(string name) => Repository.File("src", "DiscWright.Menu", "Parts", name);

    private const string Prefix = "DiscWright.Menu.";

    private static IEnumerable<string> Names() =>
        typeof(MenuWriter).Assembly.GetManifestResourceNames()
            .Where(each => each.StartsWith(Prefix, StringComparison.Ordinal))
            .Select(each => each[Prefix.Length..]);

    private static string WrittenOut()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dw-menus-files-" + Guid.NewGuid().ToString("N")[..8]);

        Directory.CreateDirectory(folder);

        foreach (string name in Names())
        {
            File.WriteAllBytes(Path.Combine(folder, name), Bytes(name));
        }

        // Nothing else knows when the last test has run.
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        };

        return folder;
    }
}
