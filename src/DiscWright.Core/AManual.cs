namespace DiscWright.Core;

/// <summary>
/// The kinds of file a manual is offered as, wherever one is chosen: the
/// disc's own, and each game's.
/// </summary>
/// <remarks>
/// <para>
/// One list, because there were three and they disagreed: the disc's manual
/// on the main window had no CHM while the same choice in the dialog had it.
/// </para>
/// <para>
/// EPUB, CBR and CBZ since 2.0.7, for a book or a comic that came with a game:
/// xniwo, discwright#98, 30 November 2026. The menu opens a manual with
/// whatever the PC reads that kind of file with, so these need nothing of the
/// menu's own. A PC with no reader for one says so through Windows.
/// </para>
/// <para>
/// The picker also offers Anything, so this narrows what is shown first and
/// forbids nothing.
/// </para>
/// </remarks>
public static class AManual
{
    /// <summary>The extensions offered, the commonest first.</summary>
    public static IReadOnlyList<string> Kinds { get; } =
        [".pdf", ".txt", ".htm", ".html", ".rtf", ".chm", ".epub", ".cbr", ".cbz"];

    /// <summary>The picker's filter: those kinds, and then anything at all.</summary>
    public static string ForThePicker { get; } =
        "A manual|" + string.Join(';', Kinds.Select(kind => "*" + kind)) + "|Anything|*.*";
}
