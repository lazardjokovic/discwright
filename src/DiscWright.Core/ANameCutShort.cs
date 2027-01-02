namespace DiscWright.Core;

/// <summary>
/// A game's name that its installer cut in the middle of a word, with that
/// word whole again.
/// </summary>
/// <remarks>
/// <para>
/// GOG's installer has room for 60 letters of its name. Oblivion Deluxe says
/// "The Elder Scrolls IV - Oblivion - Game of the Year Edition D", and that
/// went on the menu and the cover. Found on the owner's own folder on
/// 2 January 2027. The file is called <c>..._oblivion_goty_deluxe_...</c>, so
/// the word is there to be read.
/// </para>
/// <para>
/// Only a name of exactly 60 letters, and only when its last piece begins the
/// last word of the file's name. Anything else stays as the installer says it,
/// because a name somebody can read beats a wrong guess.
/// </para>
/// <para>
/// Only what is shown. The name the menu looks for in the registry stays as
/// the installer gives it, because what GOG registers for such a game has not
/// been seen.
/// </para>
/// </remarks>
public static class ANameCutShort
{
    private const int TheRoomThereIs = 60;

    /// <summary>The name with its last word whole, or as it was.</summary>
    /// <param name="name">The name the installer reports.</param>
    /// <param name="installerFileName">The installer's file name.</param>
    public static string Whole(string name, string installerFileName)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length != TheRoomThereIs
            || AGogInstallerName.Of(installerFileName) is not AGogInstallerName named)
        {
            return name;
        }

        string piece = name[(name.LastIndexOf(' ') + 1)..];
        string word = named.LastWord;

        return piece.Length > 0 && word.Length > piece.Length && word.StartsWith(piece, StringComparison.OrdinalIgnoreCase)
            ? name + word[piece.Length..]
            : name;
    }
}
