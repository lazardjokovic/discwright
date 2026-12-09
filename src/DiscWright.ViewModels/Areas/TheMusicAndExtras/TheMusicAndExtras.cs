using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The music, the menu's two sounds, the manual and the folder of extras:
/// the files somebody chooses to go on the disc beside the games.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> What plays behind the menu, the sound it
/// makes moving between buttons and pressing one, a manual for the whole
/// disc, and a folder of extras copied onto it as it is.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The five paths, each a file or a folder or
/// nothing. The screen reads them when it saves a project, builds, or checks
/// that every chosen file is still where it was, hands a project's back when
/// one is opened, and clears them for a new disc.
/// </para>
/// <para>
/// <strong>What it reads.</strong> Nothing from the machine. Each one is a
/// path somebody picked, kept as it was given, apart from blank text, which
/// is the same as nothing.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never reads, copies or plays the
/// files, never touches the games, the pictures or the drives, and never
/// reaches into another area. The files sitting loose in a game's folder are
/// not here: they arrive with the games, and stay with the games list. After
/// every change it says one thing back to the screen: a file changed, so the
/// plan is made again, because everything chosen for the disc takes room on
/// it.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the fourth area, moved
/// as it was with nothing it does changed.
/// </para>
/// </remarks>
public sealed class TheMusicAndExtras : INotifyPropertyChanged
{
    private readonly Action _aFileChanged;

    private string? _manual;
    private string? _extrasFolder;
    private string? _music;
    private string? _moveSound;
    private string? _pressSound;

    /// <summary>The music and extras, handed what to say after a change.</summary>
    /// <param name="aFileChanged">After any of the five changed: the plan is made again.</param>
    internal TheMusicAndExtras(Action aFileChanged)
    {
        _aFileChanged = aFileChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Takes the five back from a project that was opened. Says nothing yet:
    /// the screen says everything once the whole project is back, with
    /// <see cref="TellEverything"/>.
    /// </summary>
    internal void TakeBack(DiscExtras? was)
    {
        _manual = was?.ManualPath;
        _extrasFolder = was?.ExtrasFolderPath;
        _music = was?.MusicPath;
        _moveSound = was?.MoveSoundPath;
        _pressSound = was?.PressSoundPath;
    }

    /// <summary>Says all five again, as a project just opened needs.</summary>
    internal void TellEverything()
    {
        Tell(nameof(Manual));
        Tell(nameof(ExtrasFolder));
        Tell(nameof(Music));
        Tell(nameof(MoveSound));
        Tell(nameof(PressSound));
    }

    private void Tell(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>What plays behind the menu.</summary>
    public string? Music
    {
        get => _music;
        set
        {
            _music = Tidy(value);
            Tell(nameof(Music));

            // Everything chosen for the disc takes room on it, so the plan is
            // made again. It was not, and a manual too big for the disc left
            // Build live, and clearing one left the refusal up and Build dead.
            _aFileChanged();
        }
    }

    /// <summary>
    /// The sound the menu plays on moving to another button, or nothing for
    /// silence. xniwo, discwright#98, 30 November 2026.
    /// </summary>
    public string? MoveSound
    {
        get => _moveSound;
        set
        {
            _moveSound = Tidy(value);
            Tell(nameof(MoveSound));
            _aFileChanged();
        }
    }

    /// <summary>The sound the menu plays on pressing a button, or nothing for silence.</summary>
    public string? PressSound
    {
        get => _pressSound;
        set
        {
            _pressSound = Tidy(value);
            Tell(nameof(PressSound));
            _aFileChanged();
        }
    }

    /// <summary>The manual, which the menu offers a button for.</summary>
    public string? Manual
    {
        get => _manual;
        set
        {
            _manual = Tidy(value);
            Tell(nameof(Manual));
            _aFileChanged();
        }
    }

    /// <summary>A folder of extras that rides one disc of a set.</summary>
    public string? ExtrasFolder
    {
        get => _extrasFolder;
        set
        {
            _extrasFolder = Tidy(value);
            Tell(nameof(ExtrasFolder));
            _aFileChanged();
        }
    }

    private static string? Tidy(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : path;
}
