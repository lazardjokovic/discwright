using System.Text.RegularExpressions;

namespace DiscWright.Core;

/// <summary>
/// A name an installer reports about itself, made fit for a button.
/// </summary>
/// <remarks>
/// Found on a real CD-R of five GOG DOS games before 2.0.7, 5 December 2026:
/// the menu said "ELDER SCROLLS - ARENA, THE" and "ULTIMA™  WORLDS OF
/// ADVENTURE 2", because GOG's installers report the name as it sits in a
/// list sorted by name, with the trademark sign and a double space where a
/// colon was. The owner asked for them tidied. Three things and nothing else:
/// a "The" at the end after a comma goes back in front, the trademark,
/// registered and copyright signs come out, and runs of spaces become one.
/// The capitals are never touched, so "STAR WARS" stays as it is.
/// </remarks>
public static partial class NameOnTheMenu
{
    /// <summary>The name tidied, or as it was when there is nothing to tidy.</summary>
    public static string Tidied(string name)
    {
        string tidied = Signs().Replace(name, " ");
        tidied = Spaces().Replace(tidied, " ").Trim();

        Match the = TheAtTheEnd().Match(tidied);

        if (the.Success)
        {
            tidied = the.Groups["the"].Value + " " + the.Groups["rest"].Value;
        }

        // A sign taken from in front of a colon or a dash leaves a space there.
        tidied = SpaceBeforeAColon().Replace(tidied, "$1");

        return tidied.Length > 0 ? tidied : name.Trim();
    }

    [GeneratedRegex(@"™|®|©|\((?:TM|R|C)\)", RegexOptions.IgnoreCase)]
    private static partial Regex Signs();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^(?<rest>.*\S)\s*,\s*(?<the>the)$", RegexOptions.IgnoreCase)]
    private static partial Regex TheAtTheEnd();

    [GeneratedRegex(@" +([:,])")]
    private static partial Regex SpaceBeforeAColon();
}
