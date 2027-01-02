namespace DiscWright.Machine;

/// <summary>
/// The one folder DiscWright keeps its own notes in, for whoever runs it.
/// </summary>
/// <remarks>
/// <para>
/// On Windows that is in this user's local application data. On Linux it is
/// in <c>~/.local/share</c>, or where XDG_DATA_HOME says, which .NET calls by
/// the same name.
/// </para>
/// <para>
/// Asked for here and nowhere else, because the plain question has a trap:
/// where the folder is not there yet, .NET answers with nothing at all. A new
/// account on Linux has no <c>~/.local/share</c>, and the notes would go into
/// whatever folder DiscWright was started from. So it is asked where the
/// folder would be, and whoever writes there makes it.
/// </para>
/// </remarks>
public static class WhatDiscWrightKeeps
{
    /// <summary>Where every program of this user keeps such things.</summary>
    public static string OfEveryProgram =>
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);

    /// <summary>DiscWright's own.</summary>
    public static string Folder => Path.Combine(OfEveryProgram, "DiscWright");
}
