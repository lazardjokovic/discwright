using System.Text.RegularExpressions;

namespace DiscWright.Core;

/// <summary>
/// What the name of a GOG installer says: which product it is, which version,
/// and which build.
/// </summary>
/// <remarks>
/// <para>
/// <c>setup_metro_exodus_-_sams_story_3.0.8.39_(64bit)_(62413).exe</c> is the
/// product <c>metro_exodus_-_sams_story</c>, version <c>3.0.8.39</c>, build
/// <c>62413</c>. GOG writes every installer this way: the product, the
/// version, then anything in brackets, and last of all the build in brackets
/// on its own.
/// </para>
/// <para>
/// Read from the name and never from inside the file, for the reason an
/// add-on's name is: every DLC reports the product name of the game it
/// installs onto, so all of them say "Metro Exodus" and the file cannot tell
/// the game from what goes on it.
/// </para>
/// <para>
/// <strong>Measured on a real download on 2026-11-20</strong>, Metro Exodus
/// Gold as GOG Galaxy saves it: two editions of the game and four DLC, all
/// in one folder, 45 files. Everything of the first edition carries
/// <c>1.0.8.39_(64bit)_(62346)</c> and everything of the Enhanced Edition
/// <c>3.0.8.39_(64bit)_(62413)</c>. Nothing else on the files says which DLC
/// goes with which game.
/// </para>
/// </remarks>
/// <param name="Product">What it is, as GOG spells it, in small letters.</param>
/// <param name="Version">Its version, or nothing when the name has none.</param>
/// <param name="Build">GOG's build number, or nothing when the name has none.</param>
public sealed partial record AGogInstallerName(string Product, string? Version, string? Build)
{
    /// <summary>
    /// What is in an installer's brackets other than the build, as somebody
    /// would say it: "64-bit", "cs". Nothing when there is nothing.
    /// </summary>
    /// <remarks>
    /// Asked of the file and not kept on the name, because two names are the
    /// same product, version and build whatever is in the brackets.
    /// </remarks>
    public static string? InTheBracketsOf(string fileName)
    {
        string bare = System.IO.Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
        string[] inside =
        [
            .. InBracketsOf().Matches(TheBuildAtTheEnd().Replace(bare, string.Empty))
                .Select(each => HowManyBits().Replace(each.Groups[1].Value, "$1-bit"))
        ];

        return inside.Length > 0 ? string.Join(", ", inside) : null;
    }

    /// <summary>
    /// What a file's name says, or nothing for a file that is not named as
    /// GOG names an installer.
    /// </summary>
    public static AGogInstallerName? Of(string fileName)
    {
        if (!fileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string bare = System.IO.Path.GetFileNameWithoutExtension(fileName);

        if (!bare.StartsWith("setup_", StringComparison.OrdinalIgnoreCase) || bare.Length == "setup_".Length)
        {
            return null;
        }

        string rest = bare["setup_".Length..].ToLowerInvariant();

        // The build is the last thing in the name, in brackets, all figures.
        string? build = null;
        Match last = TheBuildAtTheEnd().Match(rest);

        if (last.Success)
        {
            build = last.Groups[1].Value;
            rest = rest[..last.Index];
        }

        // Everything else in brackets is a language or an architecture, and
        // whatever follows the first of them is GOG's own business.
        int bracket = rest.IndexOf("_(", StringComparison.Ordinal);

        if (bracket >= 0)
        {
            rest = rest[..bracket];
        }

        // What is left is the product, an underscore and the version. A name
        // with no version is all product.
        int cut = rest.LastIndexOf('_');
        string? version = null;

        if (cut > 0 && cut < rest.Length - 1 && LooksLikeAVersion().IsMatch(rest[(cut + 1)..]))
        {
            version = rest[(cut + 1)..];
            rest = rest[..cut];
        }

        return rest.Length == 0 ? null : new AGogInstallerName(rest, version, build);
    }

    /// <summary>
    /// What a patch's name says of the installer it starts from, or nothing
    /// for a file that is not named as GOG names a patch:
    /// <c>patch_harbour_tales_1.0_(600)_to_1.2_(900).exe</c> is for
    /// <c>harbour_tales</c>.
    /// </summary>
    public static AGogInstallerName? OfWhatAPatchIsFor(string fileName)
    {
        int to = fileName.LastIndexOf("_to_", StringComparison.OrdinalIgnoreCase);

        return to > 0 && APatchAgainstTheInstaller.IsAPatch(fileName)
            ? Of(string.Concat("setup_", fileName.AsSpan("patch_".Length, to - "patch_".Length), ".exe"))
            : null;
    }

    /// <summary>
    /// Whether this installs onto that: its product is that product with
    /// more after it, as <c>metro_exodus_-_sams_story</c> is
    /// <c>metro_exodus</c> with more.
    /// </summary>
    /// <remarks>
    /// How GOG names a DLC, and the only thing that tells a DLC from its game
    /// when the DLC is the bigger of the two. A sequel kept in the same
    /// folder is named this way too, <c>gothic</c> and <c>gothic_2</c>, and
    /// that folder was two games taken for one before this and still is.
    /// A remaster is as well, and that one can be told: see
    /// <see cref="IsAnEditionOf"/>, which whoever asks this asks too.
    /// </remarks>
    public bool IsBuiltOn(AGogInstallerName other) =>
        Product.Length > other.Product.Length
        && Product.StartsWith(other.Product + "_", StringComparison.Ordinal);

    /// <summary>
    /// Whether the two are the same product in two builds, which is two
    /// versions of one thing.
    /// </summary>
    public bool IsAnotherBuildOf(AGogInstallerName other) =>
        string.Equals(Product, other.Product, StringComparison.Ordinal)
        && Build is not null
        && other.Build is not null
        && !string.Equals(Build, other.Build, StringComparison.Ordinal);

    /// <summary>
    /// Whether the two are one game in two editions, as
    /// <c>darksiders_warmastered_edition</c> and <c>darksiders</c> are: alike
    /// once the words that name an edition are off the end. The same whichever
    /// of the two is asked.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Taken for a DLC, a remaster was ticked as an add-on of the old game:
    /// a disc of 40 GB, with the remaster behind a button that waits for the
    /// old game. Found on the owner's own folders on 2 January 2027.
    /// </para>
    /// <para>
    /// Only when every word after the game's name is one of those, and the
    /// last of them ends it. <c>harbour_tales_remastered_soundtrack</c> is no
    /// edition, nor is anything after a dash, which is how GOG writes a DLC,
    /// nor <c>harbour_tales_2_remastered</c>, which is another game. Anything
    /// in doubt is not one, because a DLC taken for a version would get an
    /// Install button that installs nothing.
    /// </para>
    /// </remarks>
    public bool IsAnEditionOf(AGogInstallerName other) =>
        !string.Equals(Title, other.Title, StringComparison.Ordinal)
        && string.Equals(WithoutItsEdition, other.WithoutItsEdition, StringComparison.Ordinal);

    /// <summary>Whether this is that product, or something that goes onto it.</summary>
    public bool IsOrGoesOnto(AGogInstallerName other) =>
        string.Equals(Title, other.Title, StringComparison.Ordinal)
        || Title.StartsWith(other.Title + "_", StringComparison.Ordinal);

    /// <summary>
    /// Whether this goes onto that game in whichever edition:
    /// <c>baldurs_gate_siege_of_dragonspear</c> onto
    /// <c>baldurs_gate_enhanced_edition</c>.
    /// </summary>
    public bool GoesOntoAnEditionOf(AGogInstallerName other) =>
        Title.StartsWith(other.WithoutItsEdition + "_", StringComparison.Ordinal);

    /// <summary>
    /// The product without what GOG sometimes leaves of a version in it:
    /// <c>darksiders_warmastered_edition_cs2679</c> and
    /// <c>the_elder_scrolls_iii_morrowind_goty_1.6.0.1820_gog</c>.
    /// </summary>
    private string Title => WhatIsLeftOfAVersion().Replace(Product, string.Empty);

    /// <summary>The last word of the product: <c>deluxe</c> of <c>oblivion_goty_deluxe</c>.</summary>
    public string LastWord => Title[(Title.LastIndexOf('_') + 1)..];

    private string WithoutItsEdition => TheWordsOfAnEdition().Replace(Title, string.Empty);

    /// <summary>The version, or failing that the build, to tell somebody which one is meant.</summary>
    public string Which => Version ?? (Build is null ? "another one" : "build " + Build);

    [GeneratedRegex(@"_\(([0-9]+)\)$", RegexOptions.CultureInvariant)]
    private static partial Regex TheBuildAtTheEnd();

    [GeneratedRegex(@"\(([^()]+)\)", RegexOptions.CultureInvariant)]
    private static partial Regex InBracketsOf();

    [GeneratedRegex(@"^([0-9]+)[ _-]?bit$", RegexOptions.CultureInvariant)]
    private static partial Regex HowManyBits();

    [GeneratedRegex(@"_(?:cs[0-9]+|v?[0-9]+\.[0-9]).*$", RegexOptions.CultureInvariant)]
    private static partial Regex WhatIsLeftOfAVersion();

    // Seen on GOG's own files and folders: warmastered, remastered, enhanced,
    // special, bfg, goty, goty_deluxe, game_of_the_year, directors_cut,
    // classic and extreme_hd. The others are what everybody calls an edition.
    // Words that are as often a DLC's (deluxe, special, anniversary) count
    // only where GOG says edition too, or goty.
    [GeneratedRegex(
        @"(?<=.)(?:_(?:"
            + @"(?:warmastered|remastered|remaster|enhanced|classic|redux)(?:_edition)?"
            + @"|(?:special|bfg|definitive|anniversary)_edition"
            + @"|(?:goty|game_of_the_year)(?:_edition)?(?:_deluxe)?"
            + @"|directors_cut"
            + @"|(?:extreme_)?hd))+$",
        RegexOptions.CultureInvariant)]
    private static partial Regex TheWordsOfAnEdition();

    [GeneratedRegex(@"^v?[0-9]", RegexOptions.CultureInvariant)]
    private static partial Regex LooksLikeAVersion();
}
