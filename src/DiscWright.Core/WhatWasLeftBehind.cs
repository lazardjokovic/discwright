namespace DiscWright.Core;

/// <summary>
/// The files in a folder that the game did not take.
/// </summary>
/// <remarks>
/// <para>
/// A GOG download holds the installer and its parts, and often a patch, a
/// README, a manual or a soundtrack beside them. The recogniser takes the
/// installer and its parts, because that is what the game is, and <strong>said
/// nothing at all about the rest</strong>: somebody pointed at a folder with
/// four files in it and got a disc with two, with no sign that two had gone.
/// </para>
/// <para>
/// Losing a file quietly is the worst way to lose it. So this is what the
/// window asks about.
/// </para>
/// <para>
/// A folder of game files leaves nothing behind, because that recogniser takes
/// everything. This is a GOG download's problem.
/// </para>
/// </remarks>
public static class WhatWasLeftBehind
{
    /// <summary>
    /// Everything in the folder that is not part of the game, in the order the
    /// folder listed it.
    /// </summary>
    public static IReadOnlyList<LeftBehind> In(FolderListing folder, GameFolder game, IFileFacts? facts = null)
    {
        HashSet<string> taken = new(
            game.Files.Select(file => file.RelativePath),
            StringComparer.OrdinalIgnoreCase);

        List<ListedFile> left = [.. folder.Files.Where(file => !taken.Contains(file.RelativePath))];

        // An installer that was left behind keeps its numbered parts, and
        // they are not rows of their own. Asked about separately, a DLC's
        // .exe was suggested as an add-on and its .bin files as extras, and
        // a disc made by pressing OK carried a DLC that could not install.
        Dictionary<string, List<ListedFile>> partsOf = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> carried = new(StringComparer.OrdinalIgnoreCase);

        foreach (ListedFile installer in left.Where(file => file.Extension == ".exe"))
        {
            List<ListedFile> parts = AddOn.PartsOf(installer, left);

            if (parts.Count > 0)
            {
                partsOf[installer.RelativePath] = parts;
                carried.UnionWith(parts.Select(part => part.RelativePath));
            }
        }

        LeftBehind[] rows =
        [
            .. left
                .Where(file => !carried.Contains(file.RelativePath))
                .Select(file => new LeftBehind(
                    file,
                    KindOf(file),
                    Parts: partsOf.GetValueOrDefault(file.RelativePath),
                    ForAnotherVersion: TheOtherVersionItGoesWith(folder, game, file) ?? TheOtherEditionItGoesWith(folder, game, file))
                {
                    IsTheGameItself = game.Installer is not null
                        && AGogInstallerName.Of(game.Installer.Name) is AGogInstallerName theGame
                        && AGogInstallerName.Of(file.Name) is AGogInstallerName named
                        && (string.Equals(named.Product, theGame.Product, StringComparison.Ordinal)

                            // Beside the game's own, where it can be a
                            // version. In a folder under it, as it was.
                            || (file.Name == file.RelativePath && named.IsAnEditionOf(theGame)))
                })
        ];

        // Each installer told what it would be called as an add-on, when
        // there is something to ask the files with: see AnAddOnsName.
        return facts is null ? rows : AnAddOnsName.Among(rows, game, facts);
    }

    /// <summary>
    /// Which other version of the game an installer goes with, when the
    /// folder holds two versions of the game and this one is built for the
    /// other, or nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// GOG Galaxy saves every edition of a game into one folder. Metro
    /// Exodus Gold, measured on 2026-11-20, is the game twice, 1.0.8.39 and
    /// the Enhanced Edition 3.0.8.39, with Sam's Story and The Two Colonels
    /// once for each. The Enhanced Edition was taken for the game, rightly,
    /// and then the other edition and both of its DLC were offered as
    /// add-ons to it, ticked. A disc made by pressing OK carried 76 GB that
    /// could never install.
    /// </para>
    /// <para>
    /// Only when the other version's own installer is there to be seen. A
    /// DLC whose build differs from its game's is ordinary: GOG does not
    /// rebuild every DLC each time the game is patched. What gives it away
    /// is a second installer of the game itself carrying the DLC's build.
    /// </para>
    /// </remarks>
    private static string? TheOtherVersionItGoesWith(FolderListing folder, GameFolder game, ListedFile file)
    {
        if (game.Installer is null
            || AGogInstallerName.Of(game.Installer.Name) is not AGogInstallerName theGame
            || AGogInstallerName.Of(file.Name) is not AGogInstallerName named
            || named.Build is null
            || !(string.Equals(named.Product, theGame.Product, StringComparison.Ordinal) || named.IsBuiltOn(theGame)))
        {
            return null;
        }

        return folder.AtTheTop
            .Select(other => AGogInstallerName.Of(other.Name))
            .FirstOrDefault(other =>
                other is not null
                && other.IsAnotherBuildOf(theGame)
                && string.Equals(other.Build, named.Build, StringComparison.Ordinal))
            ?.Which;
    }

    /// <summary>
    /// Which other edition of the game a file is, or goes with, when the
    /// folder holds the game and its remaster, or nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// As <see cref="TheOtherVersionItGoesWith"/> is for two builds of one
    /// product, and for the same reason: both on one disc is twice the
    /// gigabytes, so the other one and what was made for it start left off.
    /// </para>
    /// <para>
    /// What the name has most in common with is what it was made for, except
    /// where its build is the game's own: Siege of Dragonspear is not named
    /// after the Enhanced Edition it goes onto, and is built with it. A
    /// soundtrack or an artbook is as good beside either, so it stays on.
    /// </para>
    /// </remarks>
    private static string? TheOtherEditionItGoesWith(FolderListing folder, GameFolder game, ListedFile file)
    {
        AGogInstallerName? patched = AGogInstallerName.OfWhatAPatchIsFor(file.Name);

        if (game.Installer is null
            || AGogInstallerName.Of(game.Installer.Name) is not AGogInstallerName theGame
            || (patched ?? AGogInstallerName.Of(file.Name)) is not AGogInstallerName named
            || (patched is null && AddOn.LooksLikeOne(file.Name)))
        {
            return null;
        }

        AGogInstallerName[] others =
        [
            .. folder.AtTheTop
                .Select(other => AGogInstallerName.Of(other.Name))
                .OfType<AGogInstallerName>()
                .Where(other => other.IsAnEditionOf(theGame))
        ];

        if (named.Build is not null && named.Build == theGame.Build && !named.IsAnEditionOf(theGame))
        {
            return null;
        }

        AGogInstallerName? its = others
            .Append(theGame)
            .Where(named.IsOrGoesOnto)
            .MaxBy(other => other.Product.Length);

        return its == theGame ? null : its?.Which;
    }

    /// <summary>
    /// The game with some of what was left behind put back into it.
    /// </summary>
    /// <remarks>
    /// They become part of the game's own files rather than anything new, so
    /// they land in its folder on the disc, get planned with it, get cut with
    /// it and appear in the checksum list like everything else. A README that
    /// came from beside the installer belongs beside the installer.
    /// </remarks>
    /// <summary>
    /// Everything in a folder that is not inside the one game folder in it,
    /// as that game's own manual and extras: a folder as one extra, each file
    /// as the manual or an extra by what it looks like.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A GOG download in a folder of its own, with other things beside that
    /// folder, went on whole as one entry of files named after the outer
    /// folder, Copy and Play, with the installer as one file among them.
    /// xniwo, discwright#98, 12 December 2026, with a mock-up of what it should
    /// be: the game as the entry, and the rest as its extras.
    /// </para>
    /// <para>
    /// Paths are the folder's own, not the game's, because none of it is in
    /// the game's folder. What would be suggested as an add-on goes on as an
    /// extra: attaching is a question about a game's installer, and these
    /// were never beside it.
    /// </para>
    /// </remarks>
    /// <param name="outer">The folder somebody pointed at.</param>
    /// <param name="gameFolder">The one game folder in it, relative to it.</param>
    public static IReadOnlyList<GameExtra> BesideTheGame(FolderListing outer, string gameFolder)
    {
        string within = gameFolder.TrimEnd('/', (char)92);

        bool InTheGame(ListedFile file) =>
            file.RelativePath.Length > within.Length
            && file.RelativePath.StartsWith(within, StringComparison.OrdinalIgnoreCase)
            && (file.RelativePath[within.Length] == '/' || file.RelativePath[within.Length] == (char)92);

        // The game's files as a game of the outer folder, so everything else
        // is what was left behind, judged and gathered the way the dialog
        // judges and gathers it.
        GameFolder around = new(outer.Path, GameKind.FilesOnly, string.Empty, string.Empty, null,
            [.. outer.Files.Where(InTheGame)], [], null);

        List<GameExtra> own = [];

        foreach (LeftBehind row in Gathered(In(outer, around)))
        {
            own.Add(new GameExtra(
                System.IO.Path.Combine(outer.Path, row.File.RelativePath),
                row.Suggested == WhatBecomesOfIt.Manual ? GameExtraKind.Manual : GameExtraKind.Extra,
                row.File.Bytes,
                row.Inside?.Count ?? 1));

            own.AddRange((row.Parts ?? []).Select(part => new GameExtra(
                System.IO.Path.Combine(outer.Path, part.RelativePath),
                GameExtraKind.Extra,
                part.Bytes,
                1)));
        }

        return own;
    }

    public static GameFolder Taking(GameFolder game, IEnumerable<LeftBehind> chosen) =>
        game with { Files = [.. game.Files, .. chosen.SelectMany(each => each.Inside ?? each.WithItsParts)] };

    /// <summary>
    /// The same files, with everything inside a folder gathered into one row
    /// for the folder.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An artbook is a folder of forty pictures, and asking about it picture
    /// by picture is forty questions with one answer. A file at the top of
    /// the folder stays a row of its own, in the order the folder listed it;
    /// a folder takes the place of its first file.
    /// </para>
    /// <para>
    /// <strong>An installer inside a folder is not gathered with it.</strong>
    /// Somebody who keeps a game's DLC in a folder beside its installer got
    /// one row for the folder, which could only become an extra, so nothing
    /// in it could go under the game's Install button. Reported against
    /// 2.0.4. An installer named the way GOG names one stays a row of its
    /// own, called by where it is, and the rest of the folder is gathered
    /// as before. A folder holding nothing else gets no row at all.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<LeftBehind> Gathered(IReadOnlyList<LeftBehind> left)
    {
        List<LeftBehind> rows = [];
        Dictionary<string, List<ListedFile>> folders = new(StringComparer.OrdinalIgnoreCase);
        List<string> order = [];

        foreach (LeftBehind each in left)
        {
            string path = each.File.RelativePath;
            int slash = path.IndexOfAny(['/', (char)92]);

            if (slash < 0 || IsAnInstallerOfItsOwn(each))
            {
                rows.Add(each);
                order.Add(path);
                continue;
            }

            string folder = path[..slash];

            if (!folders.TryGetValue(folder, out List<ListedFile>? inside))
            {
                folders[folder] = inside = [];
                rows.Add(null!);
                order.Add(folder);
            }

            // With its parts, which are files in that folder like any other.
            inside.AddRange(each.WithItsParts);
        }

        for (int at = 0; at < rows.Count; at++)
        {
            if (rows[at] is null)
            {
                List<ListedFile> inside = folders[order[at]];

                rows[at] = new LeftBehind(
                    new ListedFile(order[at], inside.Sum(file => file.Bytes)),
                    LeftBehindKind.LooksLikeSomethingToKeep,
                    inside);
            }
        }

        return rows;
    }

    /// <summary>
    /// Whether a file inside a folder is asked about on its own rather than
    /// as part of that folder.
    /// </summary>
    /// <remarks>
    /// Only what is named the way GOG names an installer or a patch. Any
    /// executable would take a folder of tools apart into a row a tool,
    /// which is the forty questions the gathering exists to spare.
    /// </remarks>
    private static bool IsAnInstallerOfItsOwn(LeftBehind each) =>
        AddOn.IsNamedLikeAnInstaller(each.File.Name);

    /// <summary>
    /// What the tick offering the same answers for the games after this one
    /// says, or nothing when no game comes after it, and then there is no
    /// tick at all.
    /// </summary>
    public static string? TheSameForTheRest(int after) => after switch
    {
        <= 0 => null,
        1 => "Answer the same way for the other game being added",
        _ => $"Answer the same way for the other {after} games being added"
    };

    /// <summary>
    /// Whether the link beside the rows ticks them all, which it does while
    /// any is unticked, or unticks them all, once none is.
    /// </summary>
    /// <remarks>
    /// It only ever ticked, and greyed once everything was ticked. With 36
    /// things beside a game and three of them wanted, that was 33 unticks by
    /// hand. xniwo, discwright#98, 12 December 2026. One link that does
    /// whichever is left to do, rather than two side by side.
    /// </remarks>
    public static bool TickingThemAllTicks(IEnumerable<bool> wanted) => wanted.Any(one => !one);

    /// <summary>What that link says, for what it will do.</summary>
    public static string TickingThemAllSays(bool ticks) => ticks ? "Tick them all" : "Untick them all";

    /// <summary>The dialog's headline, counting rows as somebody sees them.</summary>
    public static string Headline(IReadOnlyList<LeftBehind> rows)
    {
        string what = rows.All(row => !row.IsAFolder) ? "file" : "thing";

        return rows.Count == 1
            ? $"There is one more {what} in that folder"
            : $"There are {rows.Count} more {what}s in that folder";
    }

    /// <summary>
    /// The game as the answers make it, and what is to be attached to it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Here rather than in the dialog, which no test can open, so what each
    /// of the four answers does can be asked.
    /// </para>
    /// <para>
    /// The game's manual and its extras become its own, pointing at where
    /// they are in the folder, and get its menu's Manual and Extras buttons.
    /// Beside the installer goes in with the game's files, with no button,
    /// which is what "Copy it onto the disc" always did. An add-on is
    /// something that installs, so a folder answered as one goes on as an
    /// extra: there is nothing in a folder to run.
    /// </para>
    /// </remarks>
    public static (GameFolder Game, IReadOnlyList<LeftBehind> AddOns) Answered(
        GameFolder game, IEnumerable<(LeftBehind What, WhatBecomesOfIt As)> answers)
    {
        List<LeftBehind> beside = [];
        List<LeftBehind> addOns = [];
        List<GameExtra> own = [.. game.OwnOrNone];

        foreach ((LeftBehind what, WhatBecomesOfIt becomes) in answers)
        {
            // Neither is a thing it can be: a folder is no add-on, and only
            // an installer is a version of the game.
            WhatBecomesOfIt really = becomes == WhatBecomesOfIt.AVersion && !what.CanBeAVersion ? what.Suggested
                : becomes == WhatBecomesOfIt.AddOn && what.IsAFolder ? WhatBecomesOfIt.Extra
                : becomes;

            switch (really)
            {
                case WhatBecomesOfIt.BesideTheInstaller:
                    beside.Add(what);
                    break;

                case WhatBecomesOfIt.AddOn:
                    addOns.Add(what);
                    break;

                case WhatBecomesOfIt.AVersion:
                    addOns.Add(what with { AsAVersion = true });
                    break;

                default:
                    own.Add(new GameExtra(
                        System.IO.Path.Combine(game.Path, what.File.RelativePath),
                        really == WhatBecomesOfIt.Manual ? GameExtraKind.Manual : GameExtraKind.Extra,
                        what.File.Bytes,
                        what.Inside?.Count ?? 1));

                    // An installer kept as something to look at still has
                    // its parts, and they go where it goes rather than
                    // nowhere.
                    own.AddRange((what.Parts ?? []).Select(part => new GameExtra(
                        System.IO.Path.Combine(game.Path, part.RelativePath),
                        GameExtraKind.Extra,
                        part.Bytes,
                        1)));
                    break;
            }
        }

        GameFolder taken = Taking(game, beside);

        return (own.Count > 0 ? taken with { Own = own } : taken, addOns);
    }

    /// <summary>
    /// What a left behind file looks like it is.
    /// </summary>
    /// <remarks>
    /// A guess, and only a guess: it decides what the window suggests, never
    /// what happens. An executable beside a game is nearly always something
    /// that installs onto the game, which is what an add-on is, and everything
    /// else is something to read or look at.
    /// </remarks>
    private static LeftBehindKind KindOf(ListedFile file) =>
        file.Extension is ".exe" or ".msi"
            ? LeftBehindKind.LooksLikeAnAddOn
            : LeftBehindKind.LooksLikeSomethingToKeep;

    /// <summary>
    /// The sentence the dialog says once, above the rows, when patches are
    /// among what was left behind, or nothing when none are and there is
    /// nothing to explain.
    /// </summary>
    /// <remarks>
    /// The owner's ask on 2026-11-09: one place where a person who has
    /// never heard of patches gets the explanation. Worded here rather
    /// than in the dialog so a test can read it.
    /// </remarks>
    public static string? AboutThePatches(string? installerFileName, IEnumerable<LeftBehind> left)
    {
        if (!left.Any(each => APatchAgainstTheInstaller.IsAPatch(each.File.Name)))
        {
            return null;
        }

        string? installs = APatchAgainstTheInstaller.WhatTheInstallerInstalls(installerFileName);

        return installs is null
            ? "A patch takes an installed game from one version to the next. DiscWright cannot "
                + "tell which version this game's installer carries, so it suggests keeping every patch."
            : "A patch is GOG's small installer that takes the game from one version to the next. "
                + $"The installer going on this disc already installs {installs}.";
    }
}

/// <summary>One file the game did not take, or one folder of them.</summary>
/// <param name="File">
/// The file, or for a folder, its name and everything in it summed.
/// </param>
/// <param name="Inside">
/// The files in it, when it is a folder, each by its path in the game's
/// folder. None for a file.
/// </param>
/// <param name="Parts">
/// The numbered parts of an installer, which go wherever it goes and are
/// never asked about on their own. None for anything else.
/// </param>
/// <param name="ForAnotherVersion">
/// The other version of the game this was built for, when the folder holds
/// two and this goes with the one that is not on the disc. Nothing otherwise.
/// </param>
public sealed record LeftBehind(
    ListedFile File,
    LeftBehindKind Kind,
    IReadOnlyList<ListedFile>? Inside = null,
    IReadOnlyList<ListedFile>? Parts = null,
    string? ForAnotherVersion = null)
{
    /// <summary>The file, and after it the parts that go with it.</summary>
    public IReadOnlyList<ListedFile> WithItsParts => [File, .. Parts ?? []];

    /// <summary>
    /// The add-on this becomes when it is attached to a game, with its
    /// parts pointing at where they are in the game's folder.
    /// </summary>
    /// <param name="game">Which game on the list it belongs to, from nought.</param>
    /// <param name="folder">The folder it was found in.</param>
    public AddOn AttachedTo(int game, string folder) => new(
        game,
        System.IO.Path.Combine(folder, File.RelativePath),
        AsAnAddOn,
        File.Bytes,
        Parts is { Count: > 0 } parts
            ? [.. parts.Select(part => new AddOnPart(System.IO.Path.Combine(folder, part.RelativePath), part.Bytes))]
            : null);

    /// <summary>
    /// Whether it is another installer of the game the folder was read as,
    /// rather than something that goes on it: the same product by its name, or
    /// another edition of it, a remaster beside the old game.
    /// </summary>
    public bool IsTheGameItself { get; init; }

    /// <summary>Whether it was taken as a version of the game, with a button beside the game's own.</summary>
    public bool AsAVersion { get; init; }

    /// <summary>
    /// Whether it could be a version of the game: a GOG installer beside the
    /// game's own, and not in a folder under it, where its parts are not
    /// looked for.
    /// </summary>
    public bool CanBeAVersion =>
        !IsAFolder && Name == File.RelativePath && AGogInstallerName.Of(File.Name) is not null;

    /// <summary>Whether this row is a whole folder.</summary>
    public bool IsAFolder => Inside is not null;

    /// <summary>
    /// What the dialog suggests for it, which is only ever a suggestion.
    /// </summary>
    /// <remarks>
    /// The table in the design the owner approved on 2026-11-13: something
    /// with manual or guide in its name is the game's manual, an executable
    /// is an add-on, and everything else, folders, archives, music and
    /// pictures, is one of the game's extras.
    /// </remarks>
    public WhatBecomesOfIt Suggested =>
        IsTheGameItself && CanBeAVersion ? WhatBecomesOfIt.AVersion
        : Kind == LeftBehindKind.LooksLikeAnAddOn && !IsAFolder ? WhatBecomesOfIt.AddOn
        : LooksLikeAManual ? WhatBecomesOfIt.Manual
        : WhatBecomesOfIt.Extra;

    // Every kind a manual may be chosen as, and a zip as well, since 2.0.6:
    // GOG hands its manuals over zipped, as deadspace_manual.zip and
    // The_Witcher_manual.zip, and the owner's real set on 25 November 2026
    // offered Dead Space's as an extra.
    private static readonly string[] ManualsAre = [.. AManual.Kinds, ".zip"];

    private bool LooksLikeAManual
    {
        get
        {
            string bare = IsAFolder ? Name : System.IO.Path.GetFileNameWithoutExtension(Name);

            bool named = bare.Contains("manual", StringComparison.OrdinalIgnoreCase)
                || bare.Contains("guide", StringComparison.OrdinalIgnoreCase);

            return named && (IsAFolder || ManualsAre.Contains(
                System.IO.Path.GetExtension(Name), StringComparer.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// What to call it on the window: its name, and for a file inside a
    /// folder, the folder in front of it, which is the only thing that
    /// tells two installers in two folders apart.
    /// </summary>
    public string Name => File.RelativePath;

    /// <summary>How big it is, with its parts when it has them.</summary>
    public long Bytes => File.Bytes + (Parts?.Sum(part => part.Bytes) ?? 0);

    /// <summary>
    /// What it would be called as an add-on, which is not its file name.
    /// </summary>
    public string AsAnAddOn => Called ?? AddOn.NameFor(File.Name);

    /// <summary>
    /// What its installer calls itself, when that is what it is called as an
    /// add-on, or nothing when its file name is. See <see cref="AnAddOnsName"/>.
    /// </summary>
    public string? Called { get; init; }

    /// <summary>
    /// The line under the file's name in the dialog, judged against the
    /// disc's installer when the file is a patch the names can judge.
    /// </summary>
    public string ExplainedAgainst(string? installerFileName)
    {
        if (Inside is { } inside)
        {
            return inside.Count == 1 ? "A folder of 1 file" : $"A folder of {inside.Count} files";
        }

        if (Kind != LeftBehindKind.LooksLikeAnAddOn)
        {
            return Suggested == WhatBecomesOfIt.Manual
                ? "Looks like the game's manual"
                : "Looks like something to read or look at";
        }

        return (WhyItIsLeftOff() ?? WhatItIs(installerFileName)) + Parts switch
        {
            null or { Count: 0 } => string.Empty,
            { Count: 1 } => " Its 1 part goes with it.",
            _ => $" Its {Parts.Count} parts go with it.",
        };
    }

    /// <summary>
    /// What to say of another version of the game, or of something built for
    /// one, or nothing for anything else.
    /// </summary>
    private string? WhyItIsLeftOff()
    {
        if (IsTheGameItself)
        {
            return "Another version of the game itself"
                + (ForAnotherVersion is string other ? $", {other}. It starts left off." : ".")
                + " With it on, the menu has one button for the game and a button behind it for each version.";
        }

        if (ForAnotherVersion is not string which)
        {
            return null;
        }

        return $"Goes with another version of this game, {which}, whose installer is in this folder too, "
                + "so it starts left off.";
    }

    private string WhatItIs(string? installerFileName)
    {
        return APatchAgainstTheInstaller.For(installerFileName, File.Name) switch
        {
            WhatAPatchAdds.NothingTheInstallerLacks =>
                $"Reaches {APatchAgainstTheInstaller.WhatItReaches(File.Name)}, which the installer "
                    + "already includes, so it adds nothing to this disc.",
            WhatAPatchAdds.SomethingPastTheInstaller =>
                $"Updates the installed game past this disc's installer, to {APatchAgainstTheInstaller.WhatItReaches(File.Name)}.",
            _ => "Looks like something that installs onto the game, so: " + AsAnAddOn,
        };
    }

    /// <summary>
    /// Whether the file's tick starts on. Only a patch the installer
    /// provably already covers starts off, because keeping a file is the
    /// recoverable mistake and quietly losing one is not.
    /// </summary>
    /// <remarks>
    /// And something built for another version of the game than the one
    /// this disc carries, which cannot install onto it.
    /// </remarks>
    public bool WantedAgainst(string? installerFileName) =>
        ForAnotherVersion is null
        && APatchAgainstTheInstaller.For(installerFileName, File.Name) != WhatAPatchAdds.NothingTheInstallerLacks;
}

/// <summary>
/// The five answers the dialog offers for each row, in the order it lists
/// them.
/// </summary>
public enum WhatBecomesOfIt
{
    /// <summary>The game's manual, behind its menu's Manual button.</summary>
    Manual,

    /// <summary>One of the game's extras, behind its menu's Extras button.</summary>
    Extra,

    /// <summary>Something that installs onto the game, dead until it is installed.</summary>
    AddOn,

    /// <summary>
    /// With the game's files, beside its installer, with no button. Called
    /// "Copy it onto the disc" before 2.0.4, which xniwo found said nothing
    /// about where it went or that nothing on the menu would show it.
    /// </summary>
    BesideTheInstaller,

    /// <summary>
    /// Another installer of the game itself: a game of its own, under one
    /// button of the menu with this one. See <see cref="AVersionOfItsOwn"/>.
    /// </summary>
    AVersion
}

/// <summary>What a left behind file looks like it is.</summary>
public enum LeftBehindKind
{
    /// <summary>
    /// Something that installs onto the game: a patch, a DLC, a mod. It belongs
    /// in the game's Add-ons folder, dead until the game is installed.
    /// </summary>
    LooksLikeAnAddOn,

    /// <summary>
    /// Something to read or look at: a README, a manual, cover art. It belongs
    /// beside the game, as part of it.
    /// </summary>
    LooksLikeSomethingToKeep
}
