using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Whether the disc also says its name and shows its icon on a Linux desktop:
/// one tick under More options.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Windows reads a disc's name and icon out
/// of <c>autorun.inf</c>, and a Linux desktop never does. Without two small
/// files of its own it shows a short name in capitals and a plain picture. The
/// PowerShell app wrote them, and the owner asked for them back on
/// 15 November 2026: a tick, on as it comes where DiscWright runs on Linux.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The tick, and the answer to who may have it.
/// Where it is not offered there is no tick to take it off with, so a project
/// saved on Linux with it on is opened without it, and its disc is the disc
/// that machine has always made.
/// </para>
/// <para>
/// <strong>What it reads.</strong> Whether this machine offers it, once, and
/// the disc's options, asked of the screen each time.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never writes the files. That is
/// <c>WriteTheLinuxNameStep</c>, which asks only the project. It never looks
/// at which system it runs on, and never reaches into another area.
/// </para>
/// </remarks>
public sealed class TheNameOnLinux : INotifyPropertyChanged
{
    private readonly bool _offered;
    private readonly Func<DiscOptions> _options;
    private readonly Action<DiscOptions> _take;

    internal TheNameOnLinux(bool offered, Func<DiscOptions> options, Action<DiscOptions> take)
    {
        _offered = offered;
        _options = options;
        _take = take;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Whether the disc is named for a Linux desktop too.</summary>
    public bool IsNamed
    {
        get => _options().LinuxNameAndIcon;
        set
        {
            if (!_offered || value == IsNamed)
            {
                return;
            }

            _take(_options() with { LinuxNameAndIcon = value });
            TellEverything();
        }
    }

    /// <summary>What a new disc starts with: on where it is offered.</summary>
    internal DiscOptions ForANewDisc(DiscOptions options) => options with { LinuxNameAndIcon = _offered };

    /// <summary>What a project opened again asks for, as far as this machine offers it.</summary>
    internal DiscOptions AsOpened(DiscOptions options) =>
        options with { LinuxNameAndIcon = _offered && options.LinuxNameAndIcon };

    /// <summary>Said after a project was opened, which changes the options without asking here.</summary>
    internal void TellEverything() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNamed)));
}
