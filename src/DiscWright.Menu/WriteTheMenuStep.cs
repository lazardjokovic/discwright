using DiscWright.Core;
using DiscWright.Core.Staging;

namespace DiscWright.Menu;

/// <summary>
/// Puts the menu on the disc: the logic, and the shell that carries this
/// disc's own facts.
/// </summary>
/// <remarks>
/// The step lives here, beside the menu, rather than in <c>Staging</c>. A step
/// is just something that implements an interface from <c>Core</c>, so it can
/// live wherever the thing it does lives, and <c>Staging</c> is not allowed to
/// reference <c>Menu</c> anyway. The window decides which steps make up a
/// build; nothing else has to know the list.
/// </remarks>
/// <param name="forADisc">
/// Whether this is a disc being made, as against a preview of one. The only
/// thing it changes is whether the menu insists on being the only one open: a
/// disc should refocus its own window rather than opening a second, and a
/// preview must not refocus the stale window left from previewing something
/// else a minute ago.
/// </param>
/// <param name="playsMusic">
/// Whether this menu plays the tune. Always true on a disc. A preview of a
/// set opens a window for every disc, and every disc of a set carries the
/// tune, so without this they all start playing it over one another.
/// </param>
/// <param name="fonts">
/// What reads a font file of somebody's own, for how tall its capitals are.
/// Without it such a font is written at the step's sizes as they stand.
/// </param>
/// <param name="pictures">
/// What reads a background for whether it moves. Without it every background
/// is still, which is what a menu was before 2.0.7.
/// </param>
/// <param name="toArrange">
/// Whether a second page is written beside the menu for arranging it in: the
/// same menu in a window with a frame, with the script that arranges and the
/// design's files named where they are on this machine. Only ever a preview.
/// </param>
public sealed class WriteTheMenuStep(
    bool forADisc = true, bool playsMusic = true, IFonts? fonts = null, IImages? pictures = null,
    bool toArrange = false, Func<string, int, byte[]>? theFrontOfAFile = null,
    Func<string, long, int, byte[]>? aPieceOfAFile = null) : IBuildStep
{
    /// <summary>Where the menu lives on a disc. Uppercase, as v1 writes it.</summary>
    private const string Folder = "AUTORUN";

    /// <summary>
    /// What the background is called, beside the page that draws it.
    /// </summary>
    private const string TheBackdrop = "background.png";

    /// <summary>
    /// The one file at the top of the disc that starts the menu by hand.
    /// </summary>
    /// <remarks>
    /// The name is reserved in <see cref="ReservedDiscNames"/>, so a game
    /// bringing its own file of this name is moved out of the way rather than
    /// quietly overwriting this one.
    /// </remarks>
    private const string TheWayIn = "Start Here.hta";

    /// <summary>What the menu wears when the disc chose no artwork.</summary>
    private const string OurOwnIcon = "menu.ico";

    /// <summary>Where the extras land, which is where the manual lands too.</summary>
    private const string ExtrasFolder = "Extras";

    public string Says => "writing the menu";

    /// <summary>
    /// Every disc. A disc with no menu was a choice until 2.0.7, and it was a
    /// disc with no way to install anything on it: the owner, 29 November
    /// 2026, "no need to have these three ticks and just complicate the stuff
    /// for the user".
    /// </summary>
    public bool AppliesTo(BuildContext context) => true;

    public Task Run(BuildContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        context.Writer.MakeFolder(context.On(Folder));

        // Untouched, so the file the tests run under cscript and the file on
        // the disc are the same bytes.
        context.Writer.WriteText(context.On(Folder + @"\menu.js"), MenuWriter.MenuScript());

        MenuFacts facts = FactsFor(context);

        // A preview opened to be arranged is tried from this page, which
        // then wears whatever was just arranged: it needs what draws a
        // design even when the project has none yet.
        bool mayBeArranged = toArrange && !forADisc;

        if (mayBeArranged)
        {
            facts = facts with { BackdropFits = (context.Project.Artwork ?? new DiscArtwork()).HowItFits };
        }

        // And frames its background live, from the whole picture the artwork
        // step wrote for it: how big that is, and how it is framed now. Try
        // it frames it the same way, from the same facts.
        if (mayBeArranged && pictures is not null
            && TheBackgroundWhole.Of(pictures, context.Project.Artwork, CopyTheArtworkStep.MenuWidth, CopyTheArtworkStep.MenuHeight)
                is TheBackgroundWhole whole)
        {
            facts = facts with { WholeBackdrop = whole, BackdropKept = context.Project.Artwork!.WhatIsKept };
        }

        // The sharper background beside the small one, when the artwork step
        // wrote it: never when it wrote the whole picture instead.
        if (facts.WholeBackdrop is null && pictures is not null
            && TheBackgroundSharp.SizeFor(pictures, context.Project.Artwork, CopyTheArtworkStep.MenuWidth, CopyTheArtworkStep.MenuHeight) is not null)
        {
            facts = facts with { SharpBackdropFile = TheBackgroundSharp.FileName };
        }

        context.Writer.WriteText(
            context.On(Folder + @"\menu.hta"),
            MenuWriter.MenuPage(mayBeArranged ? facts with { Design = facts.Design ?? new MenuDesign() } : facts));

        // What draws a design, only beside a page that has one or may.
        if (facts.Design is not null || mayBeArranged)
        {
            context.Writer.WriteText(context.On(Folder + @"\" + MenuWriter.TheScriptOfADesignIsCalled), MenuWriter.TheScriptOfADesign());
        }

        // What cuts the window to its border's outline, or rounds its
        // corners, only on a disc whose design asked: eight kilobytes nobody
        // else needs.
        if (context.Project.Options.Design is { Shaped: true, Border: not null } or { Rounded: > 0 }
            && context.Project.Options.LookOrPlain.NoFrame)
        {
            context.Writer.WriteBytes(context.On(Folder + @"\shape.exe"), MenuWriter.WhatShapesTheWindow());
        }

        // The page a preview is arranged in, beside the menu it arranges.
        // Its design names every file where it is on this machine, because
        // that is what the project keeps and what is read back from it.
        if (mayBeArranged)
        {
            context.Writer.WriteText(
                context.On(Folder + @"\" + MenuWriter.ThePageThatArranges),
                MenuWriter.MenuPage(facts with { Design = context.Project.Options.Design ?? new MenuDesign(), Arranging = true }));

            context.Writer.WriteText(context.On(Folder + @"\editor.js"), MenuWriter.TheScriptThatArranges());

            // And the menu with its frame the other way, for Try it once
            // that was changed on the page.
            MenuLook look = facts.Look ?? MenuLook.Plain;
            context.Writer.WriteText(
                context.On(Folder + @"\" + MenuWriter.TheMenuFramedTheOtherWay),
                MenuWriter.MenuPage(facts with { Design = facts.Design ?? new MenuDesign(), Look = look with { NoFrame = !look.NoFrame } }));

            // And what shapes the window whether or not the design asks yet:
            // somebody may ask in a moment, and press Try it.
            context.Writer.WriteBytes(context.On(Folder + @"\shape.exe"), MenuWriter.WhatShapesTheWindow());
        }

        // At the TOP of the disc, where somebody looking at it in Explorer
        // will see it. A disc opens its menu by itself only where AutoRun is
        // switched on, and Windows has been turning that off for years:
        // without this the disc appears to do nothing at all, and the menu
        // sits in AUTORUN where nobody has any reason to look.
        //
        // Unless somebody turned it off, which a tester of v1 asked to be
        // able to do (discwright#181): the menu still opens by itself where
        // AutoRun is on, and from the AUTORUN folder where it is not.
        if (context.Project.Options.StartHere)
        {
            context.Writer.WriteText(context.On(TheWayIn), MenuWriter.TheWayInWithoutAutorun());
        }

        // Only when the disc has no icon of its own. A menu wearing the blank
        // default looks like nobody finished it, and this is 33 KB.
        if (context.Project.Artwork?.IconPath is null)
        {
            context.Writer.WriteBytes(
                context.On(Folder + @"\" + OurOwnIcon), MenuWriter.TheIconToFallBackOn());
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// What the menu wears, named relative to the page: the disc's own icon
    /// at the root when it has one, and ours beside the page when it does
    /// not.
    /// </summary>
    private static string TheIconFor(BuildContext context) =>
        context.Project.Artwork?.IconPath is not null
            ? "../" + context.IconFileName
            : OurOwnIcon;

    /// <summary>
    /// The buttons this disc should have, which is only ever the ones it can
    /// honour.
    /// </summary>
    /// <remarks>
    /// A Manual button on a disc with no manual is worse than no button: it is
    /// a promise the disc cannot keep, discovered by somebody who has already
    /// burned it. So the buttons are worked out from what is actually going on
    /// the disc. Every disc of a set carries the extras, so every disc offers
    /// them.
    /// </remarks>
    private static List<string> ButtonsFor(BuildContext context, GameFolder? game)
    {
        List<string> buttons = [game?.Kind == GameKind.FilesOnly ? "Open folder" : "Install"];

        DiscExtras? extras = context.Project.Extras;
        bool thisDiscCarriesThem = context.Layout.CarriesTheExtras(context.Disc.Number);

        // The game's own count as much as the disc's: its screen opens its
        // own, and the disc's on a disc of one game. On a disc of several the
        // page decides per game, theManualFor in menu.js.
        IReadOnlyList<GameExtra> own = game?.OwnOrNone ?? [];

        // And the disc's do not count when they are small buttons in the
        // corner: a game's screen then offers only what is its own. Each of
        // the two by its own tick.
        MenuLook look = context.Project.Options.LookOrPlain;

        if ((!look.DiscManualAsASmallButton && extras?.ManualPath is not null && thisDiscCarriesThem)
            || own.Any(each => each.Kind == GameExtraKind.Manual))
        {
            buttons.Add("Manual");
        }

        if ((!look.DiscExtrasAsASmallButton && TheExtrasOn(context) is not null) || own.Any(each => each.Kind == GameExtraKind.Extra))
        {
            buttons.Add("Extras");
        }

        buttons.Add("Exit");

        return buttons;
    }

    /// <summary>
    /// Where the manual is on this disc, or nothing.
    /// </summary>
    /// <remarks>
    /// On every disc that carries the extras, which is every disc when there
    /// are any. A Manual button on a disc with no manual is a promise the disc
    /// cannot keep, found by somebody who has already burned it.
    /// </remarks>
    private static string? TheManualOn(BuildContext context)
    {
        DiscExtras? extras = context.Project.Extras;

        return extras?.ManualPath is not null && context.Layout.CarriesTheExtras(context.Disc.Number)
            ? ExtrasFolder + "/" + System.IO.Path.GetFileName(extras.ManualPath)
            : null;
    }

    /// <summary>
    /// What this disc plays behind its menu, or nothing.
    /// </summary>
    /// <remarks>
    /// Every disc of a set, like the manual and the extras. Music belongs to
    /// the menu rather than to the content, every disc has a menu of its own,
    /// and that is why the planner counts it as overhead on all of them.
    /// </remarks>
    private string? TheMusicOn(BuildContext context) =>
        playsMusic && CopyTheMusicStep.NameOnTheDisc(context.Project) is string tune
            ? Folder + "/" + tune
            : null;

    /// <summary>Where the extras are on this disc, or nothing.</summary>
    /// <remarks>
    /// <para>
    /// <strong>Only an extras folder somebody chose makes one.</strong> Loose
    /// files land at the root of the disc under their own names, so they put
    /// nothing in <c>Extras</c>, and counting them here gave every menu an
    /// Extras button pointing at a folder nobody wrote: xniwo, discwright#98,
    /// 16 November, with a stray PDF beside the folder of games. It hid
    /// whenever a manual or an extras folder was chosen as well, because then
    /// the folder was there for another reason. v1 offers the button for the
    /// extras folder and nothing else.
    /// </para>
    /// <para>
    /// The buttons ask this too rather than deciding again, so a button and
    /// the place it opens cannot disagree.
    /// </para>
    /// </remarks>
    private static string? TheExtrasOn(BuildContext context)
    {
        DiscExtras? extras = context.Project.Extras;

        bool anything = extras?.ExtrasFolderPath is not null;

        return anything && context.Layout.CarriesTheExtras(context.Disc.Number)
            ? ExtrasFolder
            : null;
    }

    /// <summary>
    /// Each game, with where it landed on this disc and what starts it.
    /// </summary>
    /// <remarks>
    /// The folder comes from <see cref="OnTheDisc"/>, which is the same place
    /// the builder asked when it copied the files there. Worked out twice they
    /// would agree until somebody changed one of them, and then the menu's only
    /// button would point at a folder that is not there.
    /// </remarks>
    /// <summary>
    /// What the menu is told to install this game without GOG's window, or
    /// nothing: see <see cref="AGogInstallersKind"/>, and for one from another
    /// shop <see cref="AnInnoSetupInstaller"/>.
    /// </summary>
    /// <remarks>
    /// Nothing too when the installer's file cannot be read here. That is a
    /// game whose Install opens the installer's own window, as every game's did, and
    /// not a disc that cannot be made.
    /// </remarks>
    private AQuietInstall? HowItInstallsQuietly(GameFolder game)
    {
        if (theFrontOfAFile is null || game.Installer is null || game.Kind is not (GameKind.GogInstaller or GameKind.AnotherInstaller))
        {
            return null;
        }

        try
        {
            string installer = System.IO.Path.Combine(game.Path, game.Installer.RelativePath);
            byte[] front = theFrontOfAFile(installer, AGogInstallersKind.HowMuchOfTheFrontToRead);

            return game.Kind == GameKind.AnotherInstaller
                ? AnInnoSetupInstaller.HowItInstallsQuietly(game, front)
                : WithWhatItTakes(AGogInstallersKind.HowItInstallsQuietly(game, front), installer, front);
        }
        catch (Exception wrong) when (wrong is System.IO.IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The same for an add-on, from the front of its own file, and nothing
    /// when that cannot be read here: its button opens its own window then.
    /// </summary>
    private AQuietInstall? HowItInstallsQuietly(AddOn addOn)
    {
        if (theFrontOfAFile is null)
        {
            return null;
        }

        try
        {
            byte[] front = theFrontOfAFile(addOn.Path, AGogInstallersKind.HowMuchOfTheFrontToRead);

            // A patch says whose it is at its end, where it is signed.
            if (aPieceOfAFile is not null
                && System.IO.Path.GetFileName(addOn.Path).StartsWith("patch_", StringComparison.OrdinalIgnoreCase))
            {
                int howMuch = (int)Math.Min(addOn.Bytes, AGogInstallersKind.HowMuchOfTheEndToRead);

                // And how many steps it takes in its own list, which is what
                // lets the menu say how far it is.
                return TheStepsAGogPatchTakes.Told(
                    AGogInstallersKind.HowAPatchInstallsQuietly(
                        addOn, front, aPieceOfAFile(addOn.Path, addOn.Bytes - howMuch, howMuch)),
                    front,
                    (from, howMany) => aPieceOfAFile(addOn.Path, from, howMany));
            }

            return AGogInstallersKind.HowAnAddOnInstallsQuietly(addOn, front);
        }
        catch (Exception wrong) when (wrong is System.IO.IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // What the game takes once installed, read from the installer's own
    // list: see TheSizeAGogGameTakes. As it was where the file cannot be
    // read from the middle here.
    private AQuietInstall? WithWhatItTakes(AQuietInstall? quietly, string installer, byte[] front) =>
        aPieceOfAFile is null
            ? quietly
            : TheSizeAGogGameTakes.Told(quietly, front, (from, howMany) => aPieceOfAFile(installer, from, howMany));

    private List<MenuGame> GamesOn(BuildContext context)
    {
        IReadOnlyList<GameFolder> games = context.Project.Games;
        List<MenuGame> onTheMenu = [];

        for (int at = 0; at < games.Count; at++)
        {
            GameFolder game = games[at];
            string folder = OnTheDisc.FolderFor(at + 1, game, games.Count);

            string runs = game.Installer is null
                ? string.Empty
                : Join(folder, game.Installer.RelativePath);

            // A patch the installer provably already covers gets no button:
            // after installing from this disc, running it can only produce
            // its own refusal, and a button that can only refuse is worse
            // than no button. The file still rides the disc's Add-ons
            // folder for whoever goes looking. Only proof keeps one off,
            // and only a GOG installer's name can prove it, so a non GOG
            // disc offers every patch it carries.
            List<MenuAddOn> addOns =
            [
                .. context.Project.AddOnsFor(at)
                    .Where(addOn => APatchAgainstTheInstaller.For(
                            game.Installer?.Name,
                            System.IO.Path.GetFileName(addOn.Path))
                        != WhatAPatchAdds.NothingTheInstallerLacks)
                    .Select(addOn => addOn.IsFiles ? APatchOf(context.Project, at, folder, addOn) : new MenuAddOn(
                        addOn.Name,
                        Join(Join(folder, AddOn.Folder), System.IO.Path.GetFileName(addOn.Path)),

                        // Its parts, where the build put them: beside it and
                        // under their own names.
                        [.. addOn.PartsOrNone.Select(part =>
                            Join(Join(folder, AddOn.Folder), System.IO.Path.GetFileName(part.Path)))],
                        HowItInstallsQuietly(addOn)))
            ];

            // Only when there is exactly one. Several is a question nobody
            // has answered yet, and the menu does not get to guess.
            string plays = game.WhatStartsIt is string starts ? WithForwardSlashes(starts) : string.Empty;

            // The game's own manual and extras, from where the build put
            // them. One manual opens itself; several open the folder holding
            // them, because guessing which language somebody reads is not the
            // menu's to do.
            GameExtra[] manuals = [.. game.OwnOrNone.Where(own => own.Kind == GameExtraKind.Manual)];

            string manual = manuals.Length switch
            {
                0 => string.Empty,
                1 => Join(folder, manuals[0].OnTheDisc(string.Empty)),
                _ => Join(folder, GameExtra.ManualFolder)
            };

            string extras = game.OwnOrNone.Any(own => own.Kind == GameExtraKind.Extra)
                ? Join(folder, GameExtra.ExtrasFolder)
                : string.Empty;

            // Only where the plan put each game's own on one disc with it.
            // Anywhere else they ride every disc and are the disc's to open.
            IReadOnlyList<string>? apart = context.Layout.EachGamesOwnIsPlaced
                ? [.. game.OwnOrNone.Select(own => WithForwardSlashes(own.OnTheDisc(folder)))]
                : null;

            onTheMenu.Add(new MenuGame(game.Name, runs, folder, addOns, game.MatchName, plays, manual, extras, apart, HowItInstallsQuietly(game)) { Under = game.Under });
        }

        return onTheMenu;
    }

    /// <summary>
    /// A patch made of files, as the menu is told of it: the folder its files
    /// are in, and that it is one. The files are not named, because there can
    /// be thousands and the menu reads the folder.
    /// </summary>
    private static MenuAddOn APatchOf(DiscProject project, int game, string folder, AddOn patch) =>
        new(patch.Name, Join(Join(folder, AddOn.Folder), APatchOfFiles.FolderFor(project.AddOnsFor(game), patch))) { IsFiles = true };

    /// <summary>
    /// A path on the disc, with forward slashes, because it goes into the
    /// menu's script rather than into a Windows API and the menu builds its own
    /// paths from it.
    /// </summary>
    private static string Join(string folder, string file) =>
        folder.Length == 0
            ? WithForwardSlashes(file)
            : WithForwardSlashes(folder) + "/" + WithForwardSlashes(file);

    private static string WithForwardSlashes(string path) => path.Replace('\\', '/');

    private MenuFacts FactsFor(BuildContext context)
    {
        GameFolder? game = context.Project.Games.Count > 0 ? context.Project.Games[0] : null;

        // A disc holding several games is named after the DISC, not after
        // whichever game happened to be added first. Somebody looking at a
        // compilation called "Hollow Knight" would reasonably conclude the
        // other three were not on it.
        string name = context.Project.Games.Count > 1
            ? context.Project.Label
            : game?.Name ?? context.Project.Label;

        return new MenuFacts(
            name,

            // What Windows tells one running menu from another by. The disc's
            // label rather than the game's name, because two discs of one set
            // are the same application and a second one should refocus the
            // first rather than opening beside it.
            //
            // A preview's is its own. The disc's menu asks to be the only one
            // of its name, so with a preview of the same disc open Windows
            // brought the preview forward and the disc's menu never opened.
            // xniwo, discwright#98, 12 December 2026: the disc "quit" while
            // the app showed its preview. Proved on the VM with 2.1.0.
            (forADisc ? "DiscWright." : "DiscWright.Preview.") + context.Project.Label,
            context.Disc.Number,
            context.Layout.Discs.Count,

            // One accent, on one button: whichever is the thing to do next.
            game?.Kind == GameKind.FilesOnly ? "Open folder" : "Install",
            ButtonsFor(context, game),

            // A disc, not a preview. A preview sets this false, or previewing a
            // second disc refocuses the first one's stale window.
            forADisc,

            GamesOn(context),

            // The same condition the artwork step copies it under, so the
            // page never names a file that was not written.
            context.Project.Artwork?.BackgroundPath is not null ? TheBackdrop : null,

            // The disc's own icon sits at the root and the menu sits in
            // AUTORUN, so it is one folder up from here. Checked by
            // rendering a page that asks for one that way: it wears it.
            TheIconFor(context),

            // The same file again, spelled from the root of the disc with
            // forward slashes, for the script to turn into an absolute path.
            context.Project.Artwork?.IconPath is not null
                ? context.IconFileName
                : Folder + "/" + OurOwnIcon,

            TheManualOn(context),
            TheExtrasOn(context),

            // Named from the step that copies it rather than spelled out
            // again here. The one thing worse than a menu that plays nothing
            // is a menu that asks the player for a file nobody wrote.
            TheMusicOn(context),

            // Only when there is no picture, which is also how the writer
            // settles a file that carries both.
            BackdropColour: context.Project.Artwork?.BackgroundPath is null
                ? context.Project.Artwork?.BackgroundColour
                : null,

            // Every disc's icon of the set, not only this one's, so a copy off
            // this disc leaves the others' behind as well.
            IconsOfTheSet: context.Project.Artwork?.IconPath is not null
                ? [.. Enumerable.Range(1, context.Layout.Discs.Count).Select(number =>
                    DiscIconName.For(context.Project.Label, number, context.Layout.Discs.Count))]
                : null,

            Look: context.Project.Options.Look,

            CarriesAChecksumList: context.Project.Options.Checksums,

            HasAFontOfItsOwn: context.Project.Artwork?.MenuFontPath is not null,

            // Named from the step that copies them, like the music.
            MoveSound: CopyTheMenusSoundsStep.MoveNameOnTheDisc(context.Project) is string move ? Folder + "/" + move : null,
            PressSound: CopyTheMenusSoundsStep.PressNameOnTheDisc(context.Project) is string press ? Folder + "/" + press : null,

            // Read off the file itself, so a step of the size is the same
            // height of capital in it as in Tahoma. A number this program
            // worked out, never one a project file says.
            OwnFontsCapHeight: context.Project.Artwork?.MenuFontPath is string own ? fonts?.CapHeight(own) : null,

            // The pictures of a background that moves, as the artwork step
            // wrote them: both ask MovingBackground which are kept.
            BackdropPictures: [.. Moving(context).Select((_, at) => MovingBackground.NameOf(at + 1))],
            BackdropTimes: [.. Moving(context).Select(picture => picture.Milliseconds)],
            BackdropLoops: context.Project.Artwork?.BackgroundPath is string loops
                ? pictures?.MotionOf(loops)?.Loops ?? 0
                : 0,

            // Named as the step that copies its files names them, so the
            // page never asks for a picture nobody wrote.
            Design: context.Project.DesignOnTheDisc?.AsADiscCarriesIt(file => pictures?.MotionOf(file) is not null).OrNothingWhenPlain());
    }

    /// <summary>The kept pictures of the background when it moves, or none.</summary>
    private IReadOnlyList<KeptPicture> Moving(BuildContext context) =>
        context.Project.Artwork?.BackgroundPath is string background && pictures is not null
            ? MovingBackground.Keeping(pictures.MotionOf(background)?.Milliseconds ?? [])
            : [];
}
