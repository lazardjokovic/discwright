namespace DiscWright.Core;

/// <summary>
/// Keeps a menu's look as a file of its own and opens one again, so a look
/// can be used on another disc or given to somebody else.
/// </summary>
public interface ILooksAsFiles
{
    /// <summary>The look written to the file, or why it was not.</summary>
    Refusal? Keep(AKeptLook look, string file);

    /// <summary>The look a file holds, unpacked into a folder that did not exist, or why it will not be used.</summary>
    Outcome<AKeptLook> Use(string file, string into);
}
