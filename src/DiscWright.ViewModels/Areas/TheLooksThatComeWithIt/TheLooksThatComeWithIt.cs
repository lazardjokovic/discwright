using System.Resources;

using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// One of the looks DiscWright comes with: its name, what it is like in a
/// line, and where its file and its small picture are in the program.
/// </summary>
/// <param name="Name">What it is called, which is also what its files are called.</param>
/// <param name="InWords">What it looks like, in a line somebody reads before choosing.</param>
public sealed record ALookThatComesWithIt(string Name, string InWords)
{
    /// <summary>The look as the file it is, the same a person keeps with "Keep this look".</summary>
    public Stream TheFile() => TheLooksThatComeWithIt.Held(Name + ".dwlook");

    /// <summary>A small picture of a menu wearing it.</summary>
    public Stream ThePicture() => TheLooksThatComeWithIt.Held(Name + ".png");
}

/// <summary>
/// The looks DiscWright comes with, so a menu can have a border and colours
/// of its own without anybody drawing one first.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The owner, 13 and 14 December 2026:
/// default templates that come with the app, each with a border of its own
/// and not the Windows frame, because most people will want a border and few
/// will draw one. xniwo asked for frames on discwright#98 on 12 December.
/// Every picture in them was drawn for DiscWright by a script, and none is
/// anybody's game art.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The list of them, in the order they are
/// offered, and the files themselves, which travel inside the program.
/// </para>
/// <para>
/// <strong>What it reads.</strong> Nothing but itself.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never puts a look on a disc. The
/// window writes one out as a file and hands that to the area that keeps and
/// uses looks, through the door a look from a file goes through, so one that
/// comes with the program is checked exactly as a stranger's is.
/// </para>
/// </remarks>
public static class TheLooksThatComeWithIt
{
    /// <summary>Every one of them, in the order they are offered.</summary>
    public static IReadOnlyList<ALookThatComesWithIt> All { get; } =
    [
        new("Midnight", "Deep blue under a steel frame with its four corners cut."),
        new("Parchment", "Old paper in a sepia frame, a bite out of each corner."),
        new("Terminal", "Green on black in a thin frame, two corners cut."),
        new("Ember", "Dark red glow in a rounded bronze frame with a crest."),
        new("Slate", "Pale grey in a thin frame with wide round corners."),
        new("Sunset", "A low sun over a neon grid, in a thin pink frame."),
        new("Castle", "A castle at dusk with its windows lit, in a thin gold frame."),
        new("Orbit", "A ringed planet in deep space, in a thin blue frame."),
        new("Pixels", "A little world of big pixels, in a yellow pixel frame."),
        new("Peaks", "Snowy mountains on a clear day, in a thin white frame."),
        new("Pines", "A pine forest in the morning mist, in a thin pale frame."),
        new("Deep", "Light falling through deep water, in a thin sea green frame."),
        new("Blueprint", "A disc drawn on blue paper, in a thin white frame."),
    ];

    /// <summary>The one of that name, or nothing.</summary>
    public static ALookThatComesWithIt? Named(string? name) =>
        All.FirstOrDefault(each => string.Equals(each.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The look written out as a file in a folder, and where: the door a look
    /// goes through reads files, and reading this one the same way is what
    /// has it checked the same way.
    /// </summary>
    public static string WrittenInto(ALookThatComesWithIt look, string folder)
    {
        Directory.CreateDirectory(folder);

        string file = APath.Combine(folder, look.Name + ".dwlook");

        using Stream from = look.TheFile();
        using FileStream to = new(file, FileMode.Create, FileAccess.Write, FileShare.None);

        from.CopyTo(to);

        return file;
    }

    internal static Stream Held(string name) =>
        typeof(TheLooksThatComeWithIt).Assembly.GetManifestResourceStream("DiscWright.Looks." + name)
        ?? throw new MissingManifestResourceException("DiscWright was built without " + name + ".");
}
