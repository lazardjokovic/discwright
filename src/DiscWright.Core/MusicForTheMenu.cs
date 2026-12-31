namespace DiscWright.Core;

/// <summary>
/// The kinds of file the picker offers for what plays behind the menu.
/// </summary>
/// <remarks>
/// <para>
/// The menu plays its tune with the Windows Media Player control, so this
/// is a list of what that control plays, and each kind was measured rather
/// than assumed: handed the file under cscript, muted, the control reports
/// that it is playing and its position moves.
/// </para>
/// <para>
/// <strong>FLAC since 2.0.5</strong>, asked for on discwright#98, 6 November:
/// "I tried to add an audio track to the menu and it didn't show in DW,
/// before I eventually realised it was flac." Measured on Windows 11 on
/// 2026-11-19: playing, position 2.3 seconds after 2.5. Windows 10 and 11
/// carry the decoder. Windows 7 and 8 do not, and there the menu is silent
/// and everything else about it works, which is what it does on any machine
/// that cannot play the tune it was given.
/// </para>
/// <para>
/// <strong>OGG since 2.6.0</strong>, which the control does not play: it
/// puts up a box of its own about the file. It is written as a WAV on its way
/// to the disc, <see cref="OggAsAWave"/>.
/// </para>
/// <para>
/// The picker also offers Anything, so this narrows what is shown first
/// and forbids nothing.
/// </para>
/// </remarks>
public static class MusicForTheMenu
{
    /// <summary>The extensions offered, the commonest first.</summary>
    public static IReadOnlyList<string> Kinds { get; } = [".mp3", ".flac", ".wav", ".wma", ".m4a", OggAsAWave.Ending];

    /// <summary>The picker's filter: those kinds, and then anything at all.</summary>
    public static string ForThePicker { get; } =
        "Music|" + string.Join(';', Kinds.Select(kind => "*" + kind)) + "|Anything|*.*";
}

/// <summary>
/// What the menu's own sounds may be chosen as: the kinds its player was
/// measured to play, the same player as the music's, a second one of it.
/// </summary>
/// <remarks>
/// Measured under mshta on 1 December 2026: a second Windows Media Player
/// starts a short sound 15 milliseconds after it is asked, 40 the first time,
/// ten times running, and the music goes on playing under it.
/// </remarks>
public static class SoundsForTheMenu
{
    /// <summary>The picker's filter: the music's kinds, and then anything at all.</summary>
    public static string ForThePicker { get; } =
        "A sound|" + string.Join(';', MusicForTheMenu.Kinds.Select(kind => "*" + kind)) + "|Anything|*.*";
}
