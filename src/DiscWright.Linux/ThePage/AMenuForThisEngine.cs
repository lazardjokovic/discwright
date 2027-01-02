using System.Text.RegularExpressions;

namespace DiscWright.Linux.ThePage;

/// <summary>
/// A menu, or the page one is arranged in, made ready for a web engine of
/// today. It is written for the one inside Windows.
/// </summary>
/// <remarks>
/// <para>
/// Nothing of it is written anew. Its scripts are told apart by the name
/// Windows gave the language, which no other engine runs, so that name goes.
/// What stands in for Windows' own things comes before the first script, and
/// what Linux does in its own way after the last.
/// </para>
/// <para>
/// The disc gets none of this. It is done to the text on its way to the
/// engine, and the files stay as a disc would have them.
/// </para>
/// </remarks>
public static partial class AMenuForThisEngine
{
    /// <summary>What Windows is told of the window in the page's first lines, which here the window itself has to do.</summary>
    /// <param name="Title">What its bar says.</param>
    /// <param name="HasABar">Whether it has one. A menu may be without.</param>
    /// <param name="MayBeMadeBigger">Whether the bar has the button for it.</param>
    public sealed record ItsWindow(string Title, bool HasABar, bool MayBeMadeBigger);

    /// <param name="page">The page as it was written for the disc.</param>
    /// <param name="standIns">Where the two scripts are found, for the page: with a stroke at its end.</param>
    /// <param name="inATab">Whether it is shown in a browser's tab and not in a window of its own.</param>
    public static string Of(string page, string standIns, bool inATab = false)
    {
        string first = $"<script src=\"{standIns}windows.js\"></script>" + (inATab ? $"\n<script src=\"{standIns}browser.js\"></script>" : string.Empty);
        string ready = TheWindowsOwn().Replace(page.TrimStart('\uFEFF'), string.Empty, 1);

        ready = TheOldEngine().Replace(ready, string.Empty);
        ready = ready.Replace("<script language=\"JScript\"", "<script", StringComparison.Ordinal);
        ready = TheFirstLine().Replace(ready, "<!doctype html>\n<html>", 1);
        ready = TheHead().Replace(ready, $"<head>\n<meta charset=\"utf-8\">\n{first}", 1);

        int end = ready.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);

        return PathsInThePage.TextInto(end < 0 ? ready : ready.Insert(end, $"<script src=\"{standIns}hooks.js\"></script>\n"));
    }

    public static ItsWindow WindowOf(string page)
    {
        string said = TheWindowsOwn().Match(page).Value;

        return new ItsWindow(
            System.Net.WebUtility.HtmlDecode(TheTitle().Match(page).Groups[1].Value).Trim(),
            !said.Contains("caption=\"no\"", StringComparison.OrdinalIgnoreCase),
            said.Contains("maximizebutton=\"yes\"", StringComparison.OrdinalIgnoreCase));
    }

    [GeneratedRegex("<hta:application.*?/>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TheWindowsOwn();

    [GeneratedRegex("<meta http-equiv=\"X-UA-Compatible\"[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex TheOldEngine();

    [GeneratedRegex("<html>", RegexOptions.IgnoreCase)]
    private static partial Regex TheFirstLine();

    [GeneratedRegex("<head>", RegexOptions.IgnoreCase)]
    private static partial Regex TheHead();

    [GeneratedRegex("<title>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TheTitle();
}
