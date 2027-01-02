namespace DiscWright.Machine;

/// <summary>
/// The last step of an update, which is the system's own: whether this copy
/// can be replaced, and putting the new one in its place.
/// </summary>
/// <remarks>
/// Asking, fetching and checking are the same everywhere and are not here.
/// What arrives at <see cref="Begin"/> has matched its checksum already.
/// </remarks>
public interface IPutANewOneIn
{
    /// <summary>Whether this copy came here in a way an update can repeat.</summary>
    bool CanReplaceThisCopy { get; }

    /// <summary>What a release calls the file that is put in here.</summary>
    string TheFileFor(string version);

    /// <summary>
    /// Begins putting the new one in, and sees to it that it opens once it
    /// is there. This program closes straight after, so nothing here waits
    /// for it to be gone.
    /// </summary>
    void Begin(string download);
}
