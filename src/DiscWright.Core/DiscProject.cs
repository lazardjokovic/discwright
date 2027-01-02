namespace DiscWright.Core;

/// <summary>
/// What the disc is meant to be. The whole intent, and the only thing saved.
/// </summary>
/// <remarks>
/// Deliberately small for now and it will grow: the artwork, the manual, the
/// extras and the music all belong here. What is here is what the staging
/// pipeline needs in order to put files on a disc, and nothing has been added
/// in anticipation of a step that does not exist.
/// </remarks>
/// <param name="Label">
/// What This PC shows, and what AutoRun reads. Short, because AutoRun reads it
/// in the system codepage and a version in there costs the room the game's name
/// needs.
/// </param>
/// <param name="Games">In the order they were added, which is the order they appear.</param>
/// <param name="Options">Everything that has an answer already.</param>
/// <param name="Artwork">
/// The pictures, or null for a disc that carries none. Last and optional so
/// that adding it did not have to touch every place a project is made, which is
/// the first time that has mattered and will not be the last.
/// </param>
public sealed record DiscProject(
    string Label,
    IReadOnlyList<GameFolder> Games,
    DiscOptions Options,
    DiscArtwork? Artwork = null,
    DiscExtras? Extras = null,
    IReadOnlyList<AddOn>? AddOns = null)
{
    /// <summary>
    /// The games a project opened again names and did not find, written back
    /// into its file as they were until somebody finds them or leaves them
    /// off. Never built: a build is refused while there are any.
    /// </summary>
    public IReadOnlyList<AGameNotFound> NotFound { get; init; } = [];

    /// <summary>
    /// The manuals, extras and add-ons a project opened again names and did
    /// not find, of games it did find, written back into its file as they
    /// were. Never built: they are not there to build.
    /// </summary>
    public IReadOnlyList<KeptThoughGone> Kept { get; init; } = [];

    /// <summary>
    /// The menu's design as far as this disc has a use for it, or nothing
    /// when nobody arranged one. Asked here by everything that puts it on a
    /// disc, so that all of them mean the same pictures.
    /// </summary>
    public MenuDesign? DesignOnTheDisc => Options.Design?.Tidied().ForTheGames(Games.Select(game => game.MatchName));

    /// <summary>What the menu asks of its background's pixels, for the step that writes it, or nothing.</summary>
    public PictureChange? BackgroundChange => DesignOnTheDisc?.BackgroundChange;

    /// <summary>The add-ons, or none.</summary>
    public IReadOnlyList<AddOn> AddOnsOrNone => AddOns ?? [];

    /// <summary>The add-ons belonging to one game, in the order they were added.</summary>
    public IEnumerable<AddOn> AddOnsFor(int game) => AddOnsOrNone.Where(addOn => addOn.BelongsTo == game);

    /// <summary>
    /// The same project narrowed to some of its games, under another label,
    /// with the add-ons of those games pointed at where the games sit now.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For a game that gets a disc of its own when several will not share
    /// one. <strong>An add-on remembers its game by position</strong>, so a
    /// project cut down to one game with its add-on list left whole hands
    /// every game the add-ons of whichever game sat first: the second game's
    /// menu offered the first game's patches, and its own, whose files were
    /// on its disc, were on no button at all. The builder and the preview
    /// both cut the project down this way and both had this wrong.
    /// </para>
    /// <para>
    /// Games are matched by identity rather than by name, because two folders
    /// can report the same name and a patch must stay with the folder it was
    /// taken from.
    /// </para>
    /// </remarks>
    public DiscProject KeepingOnly(IReadOnlyList<GameFolder> kept, string label)
    {
        List<AddOn> addOns = [];

        for (int now = 0; now < kept.Count; now++)
        {
            int was = IndexOf(kept[now]);

            if (was < 0)
            {
                continue;
            }

            addOns.AddRange(AddOnsFor(was).Select(addOn => addOn with { BelongsTo = now }));
        }

        return this with { Label = label, Games = kept, AddOns = addOns };
    }

    private int IndexOf(GameFolder game)
    {
        for (int at = 0; at < Games.Count; at++)
        {
            if (ReferenceEquals(Games[at], game))
            {
                return at;
            }
        }

        return -1;
    }
}

/// <summary>
/// The things somebody can change but mostly does not.
/// </summary>
/// <remarks>
/// <para>
/// One record with defaults, so adding an option touches three named places:
/// here, its binding in the window, and its test. Not eleven.
/// </para>
/// <para>
/// Not among them since 2.0.7: whether the disc has a menu, and whether it
/// asks Windows to open it when it goes in. Every disc does both. The owner,
/// 29 November 2026: "no need to have these three ticks and just complicate
/// the stuff for the user". A disc without its menu had no way to install
/// anything, and whether AutoPlay offers the menu is the other PC's own
/// setting. A project file that says either was off is read as on.
/// </para>
/// </remarks>
/// <param name="Checksums">
/// A list the disc carries so somebody can prove it is still good in ten years
/// without this program. On by default, because that is the promise.
/// </param>
/// <param name="ArtworkOnDisc">
/// The cover and disc face, carried on the disc itself, so whoever holds it can
/// print them without this app and without a project file.
/// </param>
/// <param name="LegacyFileSystems">
/// ISO9660 and Joliet beside UDF, for machines older than Windows Vista. Dead
/// when any one file is over <see cref="FileSystems.Iso9660MaxFile"/>.
/// </param>
/// <param name="CutFiles">
/// Whether a single file bigger than a whole disc may be cut across several.
/// </param>
/// <param name="StartHere">
/// Whether the disc also carries Start Here.hta at its top, the way
/// in where AutoRun is off. On by default, because Windows has turned AutoRun
/// off for years and without it the menu sits in a folder nobody opens. Asked
/// for as an option on 2026-11-10 by somebody testing v1 (discwright#181).
/// </param>
/// <param name="Look">
/// How the menu is laid out, or nothing for the menu as it comes. Never the
/// plain look spelled out: see <see cref="MenuLook.OrNothingWhenPlain()"/>.
/// </param>
public sealed record DiscOptions(
    bool Checksums = true,
    bool LegacyFileSystems = false,
    bool CutFiles = false,
    bool StartHere = true,
    MenuLook? Look = null,
    bool OnlyTheImage = false,

    // Several games that do not fit on one disc share a set, and this is the
    // other way: a disc, or a set, for each game on its own, named after it,
    // which is what they got before 2026-11-21 whether asked for or not.
    bool ADiscForEachGame = false,

    // Where the menu's parts sit when somebody arranged them in the preview,
    // or nothing for the menu as it comes: see MenuDesign. Never a design of
    // nothing spelled out, as the look is never the plain one.
    MenuDesign? Design = null,

    // Whether the disc also says its name and shows its icon on a Linux
    // desktop: .xdg-volume-info and the icon as a PNG, neither of which
    // Windows reads. Off here, because that is what every disc of this
    // program was. Who offers it, and who starts with it on, is
    // TheNameOnLinux.
    bool LinuxNameAndIcon = false)
{
    /// <summary>The look chosen, or the plain one.</summary>
    public MenuLook LookOrPlain => Look ?? MenuLook.Plain;
}
