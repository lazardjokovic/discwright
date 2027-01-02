namespace DiscWright.ViewModels;

/// <summary>
/// A build, a burn, an erase or a copy, as closing the window sees it: what
/// to ask while it runs, and how to leave it.
/// </summary>
/// <remarks>
/// Beside the areas and not in one, like <see cref="TheWork"/>, because every
/// area that runs something is one of these and an area never names another.
/// The run words its own question, since only it knows how far it is and what
/// a stop would do to the disc in the drive. All of it is asked as the window
/// closes and none of it is shown, so these are methods: a property would
/// promise to say when it changed.
/// </remarks>
public interface IRunThatCanBeLeft
{
    /// <summary>
    /// What closing the window asks now, or nothing when nothing runs or the
    /// run is ending already. The likely answer is always to stay.
    /// </summary>
    AQuestion? BeforeLeavingIt();

    /// <summary>
    /// Whether it is on its way to its end and only has to be waited for: it
    /// was stopped and is tidying up, or what it made is made.
    /// </summary>
    bool IsEnding();

    /// <summary>
    /// Ends it as soon as it can be ended without harm. At once for most of
    /// them, and after the disc in the drive for a burn that is writing.
    /// </summary>
    void LeaveIt();

    /// <summary>Somebody thought again: a run that was to end after this disc goes on.</summary>
    void StayAfterAll();

    /// <summary>
    /// Whether it ended with something somebody has to know, which closing
    /// the window would take away with it.
    /// </summary>
    bool EndedWithBadNews();
}
