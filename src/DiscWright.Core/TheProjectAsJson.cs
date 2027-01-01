using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// Writes <c>discproject.json</c>, the file that lets a disc be opened again.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="AProjectFile"/> has read these since the rewrite began and
/// nothing has ever written one, so <strong>every disc 2.0 has built is one
/// nothing can reopen</strong>. The promise in that file, that somebody who
/// finds a disc in a drawer can open it, change one thing and build it again,
/// was half kept: the reading half.
/// </para>
/// <para>
/// Written in the shape version 14 of v1 wrote, because that is the shape the
/// reader understands and the one every existing disc carries. A field the
/// reader does not read is not written, and a field it reads is written even
/// when it carries a default, so that what comes back is what went in rather
/// than what a missing field happens to mean.
/// </para>
/// <para>
/// <c>SourceFolder</c> and <c>GameName</c> are written at the top level as
/// well, pointing at the first game. Nothing here reads them. Version 1 knew
/// about exactly one game and stored it there, and v1 went on writing them so
/// that a project saved by a later build still opened in an earlier one. Same
/// courtesy, same two lines.
/// </para>
/// </remarks>
public static class TheProjectAsJson
{
    /// <summary>The name every disc's project file has.</summary>
    public const string FileName = "discproject.json";

    /// <summary>
    /// The version of the format this writes, which is the newest the reader
    /// knows about.
    /// </summary>
    public const int Version = 14;

    /// <summary>Turns a project into the file that describes it.</summary>
    /// <param name="project">What was built.</param>
    /// <param name="madeBy">Which build of DiscWright wrote it.</param>
    /// <param name="mediaKey">
    /// The disc size that was aimed at, or empty for whatever fits.
    /// </param>
    /// <param name="outputFolder">Where the discs were built.</param>
    /// <param name="savedUtc">When, so that a file says when it was written.</param>
    /// <param name="two">
    /// The two sizes, for a set on discs of two. <paramref name="mediaKey"/>
    /// names the large one alone, and a file with nothing more in it opened
    /// as a set of large discs only, so building it again made another set.
    /// </param>
    public static string Of(
        DiscProject project,
        string madeBy,
        string mediaKey,
        string outputFolder,
        DateTimeOffset savedUtc,
        AMixOfSizes? two = null)
    {
        ArgumentNullException.ThrowIfNull(project);

        MemoryStream into = new();

        // The relaxed encoder, because the strict one escapes anything that
        // would be unsafe inside HTML. A version like "2.0.0+abc123" comes out
        // as "2.0.0\u002Babc123" and a path with an accent in it becomes
        // unreadable, neither of which any file v1 wrote looks like. Nothing
        // puts this file inside a page, so there is nothing for that escaping
        // to protect.
        JsonWriterOptions how = new()
        {
            Indented = true,
            // The same file on both systems: it travels on the disc.
            NewLine = "\r\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        using (Utf8JsonWriter writing = new(into, how))
        {
            writing.WriteStartObject();

            writing.WriteNumber("Version", Version);
            writing.WriteString("AppVersion", madeBy);
            writing.WriteString("SavedUtc", savedUtc.UtcDateTime.ToString("s", CultureInfo.InvariantCulture));

            // Where version 1 kept the only game it knew about.
            GameFolder? first = project.Games.Count > 0 ? project.Games[0] : null;
            WriteOrNull(writing, "SourceFolder", first?.Path);
            WriteOrNull(writing, "GameName", first?.Name);

            writing.WriteStartArray("Games");

            for (int at = 0; at < project.Games.Count; at++)
            {
                GameFolder game = project.Games[at];

                writing.WriteStartObject();
                writing.WriteString("Folder", game.Path);
                writing.WriteString("GameName", game.Name);
                writing.WriteString("MatchName", game.MatchName);
                WriteOrNull(writing, "Setup", TheInstallerPathOf(game));
                writing.WriteString("Kind", "Game");
                // Anything that is not a GOG download is a folder of files,
                // whether or not something in it can be run. Only a folder
                // with something to run was written as Files, so a folder with
                // nothing to run came back as a download and v1 went looking
                // for a setup exe that was never there.
                writing.WriteString("Source", game.Kind == GameKind.GogInstaller ? "GOG" : "Files");
                writing.WriteNumber("Parent", -1);
                writing.WriteNull("Manual");
                writing.WriteNull("Extras");

                // The game's own manual and extras, since 2.0.4. Under new
                // names rather than in Manual and Extras above, which v1
                // read as one path each and would misread a list as.
                // After each kind, the ones opening did not find, as the
                // file had them, so a save does not lose a manual for being
                // on a drive that was unplugged. See KeptThoughGone.
                GameExtra[] itsOwn =
                [
                    .. game.OwnOrNone,
                    .. project.Kept
                        .Where(each => each.Own is not null && each.IsOf(game))
                        .Select(each => each.Own!)
                        .Where(each => !game.OwnOrNone.Any(own => string.Equals(own.Path, each.Path, StringComparison.OrdinalIgnoreCase)))
                ];

                writing.WriteStartArray("OwnManuals");
                foreach (GameExtra own in itsOwn.Where(own => own.Kind == GameExtraKind.Manual))
                {
                    writing.WriteStringValue(own.Path);
                }

                writing.WriteEndArray();
                writing.WriteStartArray("OwnExtras");
                foreach (GameExtra own in itsOwn.Where(own => own.Kind == GameExtraKind.Extra))
                {
                    writing.WriteStringValue(own.Path);
                }

                writing.WriteEndArray();
                WriteWhatIsOnAndOff(writing, WhatIsBesideTheInstallerOf(game, project.Kept), game.LeftOff);
                WriteWhatStartsIt(writing, game.WhatStartsIt);
                WriteWhatItIsAVersionOf(writing, game.Under, game.InstallerWasChosen);
                writing.WriteEndObject();
            }

            // The games opening did not find, after the ones it did and as the
            // file had them, so a save does not lose them. Before 13 December
            // 2026 a save after opening wrote the project without them, for
            // good, while the window said the file still named them.
            foreach (AGameNotFound missing in project.NotFound)
            {
                WriteAsItWas(writing, missing.Game, -1);
            }

            // An add-on is an entry of its own, pointing at the game it
            // belongs to by where that game sits in the list above. By name
            // would bind a patch to the wrong game whenever two folders report
            // the same one, which GOG folders do.
            foreach (AddOn addOn in project.AddOnsOrNone)
            {
                writing.WriteStartObject();
                writing.WriteString("Folder", FolderOf(addOn.Path));
                writing.WriteString("GameName", addOn.Name);
                writing.WriteString("MatchName", addOn.Name);
                writing.WriteString("Setup", addOn.Path);
                writing.WriteString("Kind", "AddOn");
                writing.WriteString("Source", "GOG");
                writing.WriteNumber("Parent", addOn.BelongsTo);
                writing.WriteNull("Manual");
                writing.WriteNull("Extras");
                writing.WriteEndObject();
            }

            // The add-ons opening did not find, of games it did, as the file
            // had them and pointing at where their game sits now. One whose
            // game has been taken off the list goes with it, and one added
            // again by hand since is not written twice.
            foreach (KeptThoughGone gone in project.Kept.Where(each => each.AddOn is not null))
            {
                int itsGame = -1;

                for (int at = 0; at < project.Games.Count && itsGame < 0; at++)
                {
                    itsGame = gone.IsOf(project.Games[at]) ? at : -1;
                }

                if (itsGame >= 0 && !project.AddOnsOrNone.Any(addOn =>
                    addOn.BelongsTo == itsGame && string.Equals(addOn.Path, gone.Path, StringComparison.OrdinalIgnoreCase)))
                {
                    WriteAsItWas(writing, gone.AddOn!, itsGame);
                }
            }

            // And theirs, pointing at where each game not found sits above:
            // after every game that was.
            for (int at = 0; at < project.NotFound.Count; at++)
            {
                foreach (ProjectEntry addOn in project.NotFound[at].AddOns)
                {
                    WriteAsItWas(writing, addOn, project.Games.Count + at);
                }
            }

            writing.WriteEndArray();

            writing.WriteString("Label", project.Label);

            DiscArtwork? art = project.Artwork;
            WriteOrNull(writing, "IconPath", art?.IconPath);
            writing.WriteBoolean("IconIsIco", IsAlreadyAnIcon(art?.IconPath));
            // Always true since 2.0.7, when every disc got its menu. Still
            // written, because the PowerShell app and every 2.0 before 2.0.7
            // read it, and absent they would build a disc with no menu.
            writing.WriteBoolean("Menu", true);
            WriteOrNull(writing, "BgPath", art?.BackgroundPath);
            // The yes or no, as it always was, for the PowerShell app and
            // every 2.0 before this: true for stretched and false for
            // everything else, which opens there filled. The word that says
            // which of the four it really is comes at the end of the file,
            // after everything they wrote.
            BackgroundFit fit = art?.HowItFits ?? BackgroundFit.Fill;
            writing.WriteBoolean("BgAsIs", fit == BackgroundFit.Stretch);
            WriteOrNull(writing, "BgColour", art?.BackgroundColour);
            WriteOrNull(writing, "CoverPath", art?.CoverPath);
            WriteOrNull(writing, "DiscArtPath", art?.DiscFacePath);

            DiscExtras? extras = project.Extras;
            WriteOrNull(writing, "MusicFile", extras?.MusicPath);
            WriteOrNull(writing, "ManualPath", extras?.ManualPath);
            WriteOrNull(writing, "ExtrasPath", extras?.ExtrasFolderPath);

            writing.WriteStartArray("ExtraItems");
            foreach (string loose in extras?.Loose ?? [])
            {
                writing.WriteStringValue(loose);
            }

            writing.WriteEndArray();

            writing.WriteString("MediaKey", mediaKey);
            writing.WriteBoolean("LinuxInfo", false);
            writing.WriteBoolean("LegacyFs", project.Options.LegacyFileSystems);
            writing.WriteBoolean("Checksums", project.Options.Checksums);
            // Always true. The option is gone and the behaviour it named is
            // now what always happens, but v1 still reads this field and a
            // file saying false would open there as a disc without artwork.
            writing.WriteBoolean("ArtworkOnDisc", true);
            writing.WriteBoolean("DiscSet", false);
            writing.WriteBoolean("CutFiles", project.Options.CutFiles);
            writing.WriteBoolean("StartHere", project.Options.StartHere);
            writing.WriteString("OutDir", outputFolder);

            // Under a name of its own and never as PanelSide, which is one of
            // the keys the PowerShell app writes and this program tells its
            // files by. Always written, plain or not, so the file says what
            // the disc will look like rather than leaving it to a default.
            TheLookAsJson.Write(writing, project.Options.LookOrPlain);

            writing.WriteString("BgFit", fit.ToString());

            // After everything the older versions wrote. They ignore it and
            // keep the folder, which is what they always did.
            writing.WriteBoolean("IsoOnly", project.Options.OnlyTheImage);
            writing.WriteBoolean("ADiscForEachGame", project.Options.ADiscForEachGame);

            // Only for a set on discs of two sizes, since 2.5.0. An older
            // version passes over both and aims at the large size alone.
            if (two is not null)
            {
                writing.WriteString("ThenMediaKey", two.Small.Key);
                writing.WriteNumber("DiscsOfTheFirstSize", two.HowMany);
            }

            // Only when somebody arranged the menu. Every picture is named
            // where it is on this machine, as the background and the font are.
            if (project.Options.Design is MenuDesign design)
            {
                writing.WritePropertyName("MenuDesign");
                design.WriteTo(writing);
            }

            // Only when somebody chose one. A file without it is a menu in
            // one of the faces every Windows has, as every menu was.
            if (art?.MenuFontPath is string font)
            {
                writing.WriteString("MenuFontFile", font);
            }

            // The menu's sounds, since 2.0.7, only when somebody chose one: a
            // file without them is a silent menu, as every menu was, and a
            // silent project writes exactly what it did before.
            if (extras?.MoveSoundPath is string move)
            {
                writing.WriteString("MoveSoundFile", move);
            }

            if (extras?.PressSoundPath is string press)
            {
                writing.WriteString("PressSoundFile", press);
            }

            // Only when the picture is turned over, so a file of a picture
            // the right way round is the file it always was.
            if (art?.BackgroundPath is not null && FlipsInWords.Written(art.Flipped) is string flipped)
            {
                writing.WriteString("BgFlip", flipped);
            }

            // Only when somebody framed the picture. The middle is what a
            // file without it means, here and in every version before.
            if (art?.Kept is { IsTheMiddle: false } kept)
            {
                writing.WriteStartObject("BgKept");
                writing.WriteNumber("Across", Math.Round(kept.Across, 4));
                writing.WriteNumber("Down", Math.Round(kept.Down, 4));
                writing.WriteNumber("Zoom", Math.Round(kept.Zoom, 4));

                if (kept.Turned != 0)
                {
                    writing.WriteNumber("Turned", kept.Turned);
                }

                writing.WriteEndObject();
            }

            writing.WriteEndObject();
        }

        return Encoding.UTF8.GetString(into.ToArray());
    }

    /// <summary>
    /// An entry written back as it was read, for a game opening did not find
    /// and its add-ons, so the file names them as it did before.
    /// </summary>
    private static void WriteAsItWas(Utf8JsonWriter writing, ProjectEntry entry, int parent)
    {
        writing.WriteStartObject();
        writing.WriteString("Folder", entry.Folder);
        WriteOrNull(writing, "GameName", entry.Name);
        WriteOrNull(writing, "MatchName", entry.MatchName);
        WriteOrNull(writing, "Setup", entry.Installer);
        writing.WriteString("Kind", entry.IsAnAddOn ? "AddOn" : "Game");
        writing.WriteString("Source", entry.WasAGogDownload ? "GOG" : "Files");
        writing.WriteNumber("Parent", parent);
        writing.WriteNull("Manual");
        writing.WriteNull("Extras");

        if (!entry.IsAnAddOn)
        {
            writing.WriteStartArray("OwnManuals");
            foreach (GameExtra own in entry.OwnOrNone.Where(own => own.Kind == GameExtraKind.Manual))
            {
                writing.WriteStringValue(own.Path);
            }

            writing.WriteEndArray();
            writing.WriteStartArray("OwnExtras");
            foreach (GameExtra own in entry.OwnOrNone.Where(own => own.Kind == GameExtraKind.Extra))
            {
                writing.WriteStringValue(own.Path);
            }

            writing.WriteEndArray();
            WriteWhatIsOnAndOff(writing, entry.BesideOrNone, entry.LeftOffOrNone);
            WriteWhatStartsIt(writing, entry.StartedBy);
            WriteWhatItIsAVersionOf(writing, entry.Under, entry.InstallerWasChosen);
        }

        writing.WriteEndObject();
    }

    /// <summary>
    /// The files of a game that reading its folder again would not come to by
    /// itself, since 2.5.0: those kept beside the installer, which a folder
    /// with an installer in it leaves out, and those left off, which it puts
    /// on. Each only when there are any, so any other game is written as it
    /// always was. An older version passes over both.
    /// </summary>
    private static void WriteWhatIsOnAndOff(Utf8JsonWriter writing, IReadOnlyList<string> beside, IReadOnlyList<string> leftOff)
    {
        foreach ((string name, IReadOnlyList<string> files) in new[] { ("Beside", beside), ("LeftOff", leftOff) })
        {
            if (files.Count == 0)
            {
                continue;
            }

            writing.WriteStartArray(name);

            foreach (string file in files)
            {
                writing.WriteStringValue(file);
            }

            writing.WriteEndArray();
        }
    }

    /// <summary>
    /// The program that starts a game of files, since 2.5.0. Somebody was
    /// asked when there were several, and a file without the answer opened as
    /// a game nobody had said that of: its disc lost Play.
    /// </summary>
    private static void WriteWhatStartsIt(Utf8JsonWriter writing, string? program)
    {
        if (program is not null)
        {
            writing.WriteString("StartedBy", program);
        }
    }

    /// <summary>
    /// The menu button it shares with other versions of the game, since
    /// 2.7.0, and only when it shares one, and whether its installer was
    /// chosen out of several in its folder. An older version passes over both
    /// and gives each a button of its own, on the folder's heaviest installer.
    /// </summary>
    private static void WriteWhatItIsAVersionOf(Utf8JsonWriter writing, string? under, bool installerWasChosen)
    {
        if (installerWasChosen)
        {
            writing.WriteBoolean("InstallerChosen", true);
        }

        if (under is not null)
        {
            writing.WriteString("Under", under);
        }
    }

    /// <summary>
    /// Everything on the disc with a GOG installer that is neither it nor one
    /// of its parts. Of any other game, reading the folder finds every file.
    /// After them the ones opening did not find, so a save does not lose them.
    /// </summary>
    internal static IReadOnlyList<string> WhatIsBesideTheInstallerOf(GameFolder game, IEnumerable<KeptThoughGone> kept) =>
        game.Kind != GameKind.GogInstaller
            ? []
            :
            [
                .. game.Files.Except([.. game.ThePartsOfItsInstaller, game.Installer!]).Select(file => file.RelativePath)
                    .Union(kept.Where(each => each.Beside is not null && each.IsOf(game)).Select(each => each.Beside!), StringComparer.OrdinalIgnoreCase)
            ];

    private static void WriteOrNull(Utf8JsonWriter writing, string name, string? value)
    {
        if (value is null)
        {
            writing.WriteNull(name);
        }
        else
        {
            writing.WriteString(name, value);
        }
    }

    /// <summary>
    /// The installer as a full path, which is what the reader expects.
    /// </summary>
    /// <remarks>
    /// An entry's <c>Setup</c> is a path and not a folder, because an add-on
    /// shares a folder with the game it patches. Re-reading from the folder
    /// alone would find the game again and turn the patch into a second copy
    /// of it.
    /// </remarks>
    private static string? TheInstallerPathOf(GameFolder game) =>
        game.Installer is null ? null : APath.Combine(game.Path, game.Installer.RelativePath);

    private static string FolderOf(string path) =>
        APath.GetDirectoryName(path) ?? path;

    private static bool IsAlreadyAnIcon(string? path) =>
        path is not null && path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase);
}
