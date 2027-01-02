using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Updating this copy: asking whether a newer DiscWright has been released,
/// and, when somebody presses Update, fetching it, checking it and installing it.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The version line under the title. It says
/// nothing until somebody asks. Asked, it says whether this build is the newest,
/// and offers the newer one's page. On a copy the installer put here, it offers
/// Update instead, which downloads the installer, checks it against the
/// checksum the release publishes, and runs it, closing DiscWright so it can be
/// replaced. A copy from the Microsoft Store only ever points at its Store page.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Everything on that line: what the version
/// link is called, the line of words beneath it, which page it opens, whether
/// an update is on offer, and where an update is, from being offered through
/// downloading and checking to waiting or closing. Also the downloaded
/// installer, until it runs or is thrown away.
/// </para>
/// <para>
/// <strong>What it reads.</strong> This build's own version, the Store page
/// when this copy came from the Store, what GitHub says was released, the
/// updater that downloads and runs an installer (none on a copy that cannot
/// update itself), the hasher that checks the download, and one question put
/// to the screen: whether a build, a burn or an erase is running. Updating
/// closes the program, and closing it during a burn ruins the disc.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never asks the network unless
/// somebody pressed the link, or ticked to be told as it opens, never runs a download that does not match its
/// checksum, never closes the program while something is running, and never
/// touches the disc being made, the games, the drives or another area.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the second area, moved as
/// it was with nothing it does changed.
/// </para>
/// </remarks>
public sealed class UpdatingThisCopy : INotifyPropertyChanged
{
    private readonly string _thisBuild;
    private readonly string? _storePage;
    private readonly IAskWhatIsReleased _releases;
    private readonly IUpdateThisCopy? _updater;
    private readonly IHasher _hasher;
    private readonly Func<bool> _somethingRuns;

    private bool _asking;
    private bool _onlyIfThereIsOne;
    private TheUpdate? _update;
    private Updating _updating;
    private long _downloaded;
    private string? _downloadedInstaller;
    private string? _updateWentWrong;

    /// <summary>Updating, handed everything it reads.</summary>
    /// <param name="thisBuild">This build's own version, as the header shows it.</param>
    /// <param name="storePage">The Store page, when this copy came from the Store, which updates it instead.</param>
    /// <param name="releases">What asks GitHub for the newest release.</param>
    /// <param name="updater">What downloads and runs an installer, or nothing when this copy cannot update itself.</param>
    /// <param name="hasher">What checks a download against the release's checksum.</param>
    /// <param name="somethingRuns">Whether a build, a burn or an erase is running right now.</param>
    internal UpdatingThisCopy(
        string thisBuild,
        string? storePage,
        IAskWhatIsReleased releases,
        IUpdateThisCopy? updater,
        IHasher hasher,
        Func<bool> somethingRuns)
    {
        _thisBuild = thisBuild;
        _storePage = storePage;
        _releases = releases;
        _updater = updater;
        _hasher = hasher;
        _somethingRuns = somethingRuns;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Tell(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>
    /// How this build compares with the newest released, once somebody has
    /// asked, or nothing because nobody has.
    /// </summary>
    public HowThisBuildCompares? AboutTheVersion { get; private set; }

    /// <summary>
    /// What the header says about this build, once somebody has asked, or
    /// nothing at all because nobody has.
    /// </summary>
    /// <remarks>
    /// The answer belongs where the question was asked. It used to arrive in a
    /// message box, which made it the only box in the program that was not
    /// reporting a problem, and every other field in this window says what it
    /// has to say in a quiet line under itself.
    /// </remarks>
    public string WhatTheVersionSays =>
        _update is TheUpdate update ? AboutTheUpdate(update) : AboutTheVersion?.InWords ?? string.Empty;

    /// <summary>
    /// What the one pressable thing on the version line is called.
    /// </summary>
    /// <remarks>
    /// Never empty, because that line is the only way in and a link that
    /// disappears once it has been used is a capability that works once.
    /// While it is asking it says so: the ask crosses a network, it can take a
    /// second or two, and a link that looks untouched after a press reads as
    /// broken.
    /// </remarks>
    public string WhatTheVersionLinkSays =>
        _storePage is not null ? "See it in the Store"
        : _asking ? "Asking GitHub"
            : _update is TheUpdate update
                ? _updating switch
                {
                    Updating.Downloading or Updating.Checking or Updating.Closing => "Updating",
                    Updating.Waiting => $"Install {update.Version}",
                    _ => $"Update to {update.Version}",
                }
            : AboutTheVersion is null ? "Check for new version"
            : AboutTheVersion.WorthGetting ? "Get it"
            : "Check again";

    /// <summary>
    /// The page for a newer release, when there is one worth getting, and
    /// nothing otherwise.
    /// </summary>
    /// <remarks>
    /// Whether a page is worth offering is a judgement, so it is made here
    /// rather than in the window. The window asks for a page and either gets
    /// one or asks again, and never sees <see cref="HowThisBuildCompares"/>.
    /// A copy from the Microsoft Store always has one, its Store page, which
    /// is where its updates come from.
    /// </remarks>
    public string? TheVersionPage =>
        _storePage
        ?? (AboutTheVersion is { WorthGetting: true } how ? how.Where : null);

    /// <summary>
    /// Whether the version link updates this copy when pressed, rather than
    /// opening a page or asking again.
    /// </summary>
    /// <remarks>
    /// True once a newer release has been found that publishes an installer
    /// with its checksum, and only on a copy the installer put here. The
    /// release page is then a second link of its own, What's new, so the page
    /// is never lost to the button.
    /// </remarks>
    public bool TheUpdateOnOffer => _update is not null;

    /// <summary>
    /// Asks what the newest released version is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>Only when somebody asks.</strong> Checking on every start is a
    /// network call nobody made, from a program whose whole point is putting
    /// things on a disc so they keep working with no network at all. Somebody
    /// who ticked to be told has asked: <see cref="LookForOneAsItOpens"/>.
    /// </para>
    /// <para>
    /// It never acts on the answer. Saying a newer one exists is the whole of
    /// it, and offering Update when this copy can take one. Fetching it waits
    /// for a second press, <see cref="UpdateThisCopy"/>.
    /// </para>
    /// </remarks>
    public Task CheckForANewVersion(CancellationToken ct = default)
    {
        // Pressed while the look at the start is still on its way, it is that
        // answer they are waiting for, whatever it turns out to be.
        _onlyIfThereIsOne = false;

        return Ask(ct);
    }

    /// <summary>
    /// The same question as the program opens, for somebody who ticked to be
    /// told, which says something only when there is a newer one.
    /// </summary>
    /// <remarks>
    /// "This is the newest one" at every start would be a line nobody asked
    /// for, and "could not ask" would greet everybody who starts it offline.
    /// </remarks>
    public Task LookForOneAsItOpens(CancellationToken ct = default)
    {
        if (_asking || AboutTheVersion is not null)
        {
            return Task.CompletedTask;
        }

        _onlyIfThereIsOne = true;

        return Ask(ct);
    }

    private async Task Ask(CancellationToken ct)
    {
        // A copy from the Store is updated by the Store, and asking GitHub
        // about it would be a network call that could only ever say
        // something the Store already decides.
        if (_storePage is not null || _asking || _updating != Updating.NotYet)
        {
            return;
        }

        _asking = true;
        TellAboutTheVersion();

        try
        {
            WhatWasReleased said = await _releases.TheLatest(ct);

            AboutTheVersion = new HowThisBuildCompares(
                _thisBuild, said.Tag, said.Where, said.WhyNot);

            _update = _updater is { CanUpdateItself: true } updater
                ? TheUpdate.Offered(AboutTheVersion, said.Files, updater.TheFileFor)
                : null;
        }
        catch (Exception wrong) when (wrong is not OperationCanceledException)
        {
            // The port is meant to report rather than throw, and a button that
            // takes the program down because a web request misbehaved would be
            // a poor trade for a version number.
            AboutTheVersion = new HowThisBuildCompares(
                _thisBuild, null, null, "Something went wrong asking.");
            _update = null;
        }
        finally
        {
            _asking = false;
        }

        if (_onlyIfThereIsOne && AboutTheVersion is not { WorthGetting: true })
        {
            AboutTheVersion = null;
        }

        _updateWentWrong = null;
        TellAboutTheVersion();
    }

    /// <summary>
    /// Downloads the newer installer, checks it against the release's own
    /// checksum, and runs it, closing this copy so it can be replaced.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>Only when somebody presses Update</strong>, after asking found
    /// one. Nothing about it starts by itself.
    /// </para>
    /// <para>
    /// <strong>Never while something is running.</strong> Updating closes the
    /// program, and closing it during a burn ruins the disc. Pressed during a
    /// build, a burn or an erase it says so and does nothing. If one starts
    /// while the download is on its way, the checked installer waits, and the
    /// link says Install until it is pressed again with nothing running.
    /// </para>
    /// <para>
    /// <strong>A download that does not match is never run.</strong> It is
    /// thrown away and the line says why, with the release page still a link
    /// away. So is one whose checksums do not list it, and one that did not
    /// finish.
    /// </para>
    /// </remarks>
    public async Task UpdateThisCopy(CancellationToken ct = default)
    {
        if (_update is not TheUpdate update
            || _updater is not IUpdateThisCopy updater
            || _updating is Updating.Downloading or Updating.Checking or Updating.Closing)
        {
            return;
        }

        if (_updating == Updating.Waiting && _downloadedInstaller is string ready)
        {
            InstallOnceNothingRuns(updater, ready);
            return;
        }

        if (_somethingRuns())
        {
            _updateWentWrong = "Something is running. Updating closes DiscWright, so press "
                + $"Update to {update.Version} once it is done.";
            TellAboutTheVersion();
            return;
        }

        _updateWentWrong = null;
        _downloaded = 0;
        _updating = Updating.Downloading;
        TellAboutTheVersion();

        string installer = updater.WhereTheDownloadGoes(update.Installer.Name);
        string? why;

        try
        {
            why = await Fetch(update, updater, installer, ct);
        }
        catch (Exception wrong) when (wrong is not OperationCanceledException)
        {
            why = "The download did not finish. Try again, or get it from What's new.";
        }

        if (why is not null)
        {
            try
            {
                updater.ThrowAway(installer);
            }
            catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
            {
                // A file that will not delete in the temporary folder is
                // Windows' to tidy. It is never run, which is what matters.
            }

            _updating = Updating.NotYet;
            _updateWentWrong = why;
            TellAboutTheVersion();
            return;
        }

        _downloadedInstaller = installer;
        InstallOnceNothingRuns(updater, installer);
    }

    /// <summary>
    /// The checksums, then the installer, then whether the two agree, or why
    /// it cannot go on.
    /// </summary>
    private async Task<string?> Fetch(TheUpdate update, IUpdateThisCopy updater, string installer, CancellationToken ct)
    {
        string sums = await updater.Read(update.Sums.Url, ct);

        if (TheUpdate.TheHashIn(sums, update.Installer.Name) is not string expected)
        {
            return "The release's checksums do not list its installer, so nothing was downloaded. "
                + "Get it from What's new instead.";
        }

        await updater.Download(
            update.Installer.Url,
            installer,
            new Progress<long>(bytes =>
            {
                _downloaded = bytes;
                Tell(nameof(WhatTheVersionSays));
            }),
            ct);

        _updating = Updating.Checking;
        TellAboutTheVersion();

        string hashed = await Task.Run(() => _hasher.Sha256(installer, ct), ct);

        return TheUpdate.Matches(expected, hashed)
            ? null
            : "The download did not match the checksum the release publishes, so it was thrown away "
                + "and nothing ran. Try again, or get it from What's new.";
    }

    private void InstallOnceNothingRuns(IUpdateThisCopy updater, string installer)
    {
        if (_somethingRuns())
        {
            _updating = Updating.Waiting;
            TellAboutTheVersion();
            return;
        }

        _updating = Updating.Closing;
        TellAboutTheVersion();

        try
        {
            updater.InstallAndClose(installer);
        }
        catch (Exception wrong) when (wrong is not OperationCanceledException)
        {
            _updating = Updating.NotYet;
            _downloadedInstaller = null;
            _updateWentWrong = $"The installer would not start, so this is still {_thisBuild}. "
                + "Try again, or get it from What's new.";
            TellAboutTheVersion();
        }
    }

    /// <summary>What the line says once an update is on offer.</summary>
    private string AboutTheUpdate(TheUpdate update) => _updating switch
    {
        Updating.Downloading => $"Downloading DiscWright {update.Version}, {TheDownloadPercent(update)}%.",
        Updating.Checking => "Checking the download against the checksum the release publishes.",
        Updating.Waiting => $"DiscWright {update.Version} is downloaded and checked. Updating closes "
            + $"DiscWright, so it waits until nothing is running. Press Install {update.Version} then.",
        Updating.Closing => $"DiscWright closes now, updates to {update.Version} and opens again by itself.",
        _ => _updateWentWrong ?? AboutTheVersion?.InWords ?? string.Empty,
    };

    private int TheDownloadPercent(TheUpdate update) =>
        update.Installer.Size > 0
            ? (int)Math.Clamp(_downloaded * 100 / update.Installer.Size, 0, 100)
            : 0;

    /// <summary>Everything on the version line, which changes together or not at all.</summary>
    private void TellAboutTheVersion()
    {
        Tell(nameof(AboutTheVersion));
        Tell(nameof(WhatTheVersionSays));
        Tell(nameof(WhatTheVersionLinkSays));
        Tell(nameof(TheVersionPage));
        Tell(nameof(TheUpdateOnOffer));
    }

    /// <summary>Where an update is, between being offered and the program closing for it.</summary>
    private enum Updating
    {
        NotYet,
        Downloading,
        Checking,
        Waiting,
        Closing,
    }
}
