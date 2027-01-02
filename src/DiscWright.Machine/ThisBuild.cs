using System.Reflection;

namespace DiscWright.Machine;

/// <summary>
/// Which build of DiscWright is running.
/// </summary>
public static class ThisBuild
{
    /// <summary>
    /// What this build calls itself.
    /// </summary>
    /// <remarks>
    /// The informational version, which carries the commit after a plus, cut
    /// back to the part that is a version. Read from the assembly rather than
    /// written down twice, because two places that both say what the version
    /// is will disagree eventually and the wrong one will be the one shown.
    /// </remarks>
    public static string Version()
    {
        Assembly? app = Assembly.GetEntryAssembly();

        string? said = app?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? app?.GetName().Version?.ToString();

        if (said is null)
        {
            return string.Empty;
        }

        int plus = said.IndexOf('+', StringComparison.Ordinal);

        return plus >= 0 ? said[..plus] : said;
    }
}
