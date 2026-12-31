namespace DiscWright.Core.Staging;

/// <summary>
/// Puts the manual, the extras folder and the loose files on every disc.
/// </summary>
/// <remarks>
/// <strong>Every disc of a set, since 2026-11-10.</strong> On one disc, every
/// other disc's menu offered Manual and Extras buttons with nothing behind them,
/// which the owner met on disc 2 of his Hollow Knight set. The cost is their
/// room on each disc, and the planner takes it off every one; a three gigabyte
/// texture pack is better off as an add-on than as an extra.
/// </remarks>
public sealed class CopyTheExtrasStep(IFileSystem files) : IBuildStep
{
    /// <summary>Where the manual and the extras folder land.</summary>
    public const string ExtrasFolder = "Extras";

    public string Says => "adding the extras";

    public bool AppliesTo(BuildContext context) =>
        context.Project.Extras?.IsAnythingOnOneDisc == true
        && context.Layout.CarriesTheExtras(context.Disc.Number);

    public Task Run(BuildContext context, CancellationToken ct)
    {
        DiscExtras extras = context.Project.Extras!;

        if (extras.ManualPath is not null)
        {
            ct.ThrowIfCancellationRequested();

            context.Writer.MakeFolder(context.On(ExtrasFolder));

            // Keeps its own name. Somebody looking for the manual in ten years
            // is looking for whatever it was called.
            context.Writer.Copy(
                extras.ManualPath,
                context.On(System.IO.Path.Combine(ExtrasFolder, NameOf(extras.ManualPath))));
        }

        if (extras.ExtrasFolderPath is not null)
        {
            ct.ThrowIfCancellationRequested();

            // Its CONTENTS, not the folder itself. Somebody picking a folder
            // called "stuff for the disc" did not mean to put a folder called
            // "stuff for the disc" on it.
            CopyInto(context, extras.ExtrasFolderPath, ExtrasFolder, ct);
        }

        foreach (string item in extras.Loose)
        {
            ct.ThrowIfCancellationRequested();

            if (files.FolderExists(item))
            {
                // A folder keeps its name here, unlike the extras folder,
                // because this one was added as itself rather than as a
                // container of things.
                CopyInto(context, item, NameOf(item), ct);
            }
            else
            {
                context.Writer.Copy(item, context.On(NameOf(item)));
            }
        }

        return Task.CompletedTask;
    }

    private void CopyInto(BuildContext context, string from, string into, CancellationToken ct)
    {
        context.Writer.MakeFolder(context.On(into));

        foreach (ListedFile file in files.List(from).Files)
        {
            ct.ThrowIfCancellationRequested();

            string landing = context.On(System.IO.Path.Combine(into, file.RelativePath));
            string? folder = System.IO.Path.GetDirectoryName(landing);

            if (!string.IsNullOrEmpty(folder))
            {
                context.Writer.MakeFolder(folder);
            }

            context.Writer.Copy(System.IO.Path.Combine(from, file.RelativePath), landing);
        }
    }

    private static string NameOf(string path) =>
        System.IO.Path.GetFileName(path.TrimEnd(
            System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));
}

/// <summary>
/// Puts the music the menu plays on every disc.
/// </summary>
/// <remarks>
/// Its own step, and one that applies to every disc, because music is the one
/// piece of extra content that is not content: it belongs to the menu, and
/// every disc has a menu of its own to play it. That is also why it is counted
/// as overhead rather than as payload.
/// </remarks>
public sealed class CopyTheMusicStep : IBuildStep
{
    /// <summary>Where the music lands, beside the menu that plays it.</summary>
    public const string MenuFolder = "AUTORUN";

    public string Says => "adding the music";

    public bool AppliesTo(BuildContext context) =>
        context.Project.Extras?.MusicPath is not null;

    /// <summary>
    /// What the music is called once it is on the disc, or null when the disc
    /// has none.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Renamed to "music", keeping its extension, or as a WAV when it was an
    /// OGG. The menu then names one file
    /// whatever somebody's download was called, and a name with a quote or a
    /// bracket in it never reaches the menu's script at all.
    /// </para>
    /// <para>
    /// Asked here by both the step that copies it and the menu that plays it,
    /// rather than spelled out twice. Spelled twice they agree until one of
    /// them changes, and then the menu asks the player for a file that is not
    /// there and the disc is silent with nothing to say why.
    /// </para>
    /// </remarks>
    public static string? NameOnTheDisc(DiscProject project) =>
        project.Extras?.MusicPath is string music
            ? "music" + OggAsAWave.EndingOnTheDisc(music)
            : null;

    public Task Run(BuildContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        string music = context.Project.Extras!.MusicPath!;

        context.Writer.MakeFolder(context.On(MenuFolder));

        Put(context, music, NameOnTheDisc(context.Project)!);

        return Task.CompletedTask;
    }

    /// <summary>Puts one sound beside the menu, as it is, or an OGG as the WAV the menu can play.</summary>
    internal static void Put(BuildContext context, string sound, string called)
    {
        string landing = context.On(MenuFolder + (char)92 + called);

        if (OggAsAWave.IsOne(sound))
        {
            context.Writer.WriteAsAWave(sound, landing);
        }
        else
        {
            context.Writer.Copy(sound, landing);
        }
    }
}

/// <summary>
/// Puts the menu's own sounds beside it: one for moving to another button,
/// one for pressing one, either or both, on every disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 30 November 2026: "add your own menu sound effects",
/// to match a disc's theme. Silent unless somebody chooses a sound, the
/// owner's choice, so every disc built before stays as it was. Renamed to
/// "move" and "press", keeping their extensions, for the reason the music is
/// renamed: the menu names one file whatever the download was called.
/// </remarks>
public sealed class CopyTheMenusSoundsStep : IBuildStep
{
    public string Says => "adding the menu's sounds";

    public bool AppliesTo(BuildContext context) =>
        context.Project.Extras?.MoveSoundPath is not null || context.Project.Extras?.PressSoundPath is not null;

    /// <summary>What the moving sound is called on the disc, or null when there is none.</summary>
    public static string? MoveNameOnTheDisc(DiscProject project) =>
        project.Extras?.MoveSoundPath is string move
            ? "move" + OggAsAWave.EndingOnTheDisc(move)
            : null;

    /// <summary>What the pressing sound is called on the disc, or null when there is none.</summary>
    public static string? PressNameOnTheDisc(DiscProject project) =>
        project.Extras?.PressSoundPath is string press
            ? "press" + OggAsAWave.EndingOnTheDisc(press)
            : null;

    public Task Run(BuildContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        context.Writer.MakeFolder(context.On(CopyTheMusicStep.MenuFolder));

        if (context.Project.Extras?.MoveSoundPath is string move)
        {
            CopyTheMusicStep.Put(context, move, MoveNameOnTheDisc(context.Project)!);
        }

        if (context.Project.Extras?.PressSoundPath is string press)
        {
            CopyTheMusicStep.Put(context, press, PressNameOnTheDisc(context.Project)!);
        }

        return Task.CompletedTask;
    }
}
