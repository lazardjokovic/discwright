using DiscWright.Core;

namespace DiscWright.Platform;

/// <summary>
/// The pictures the page a menu is arranged in asks to see, each written
/// again from its pixels alone before the page is let near it.
/// </summary>
/// <remarks>
/// <para>
/// A part of a menu is somebody else's work, and its pictures came with it.
/// The page that arranges a menu is drawn by the old Internet Explorer engine,
/// which no longer gets fixes for much, and a picture made to attack its
/// decoder is the one way left for a part to do harm. A disc was already safe:
/// every picture of a design is written again when a disc or a preview is
/// made. The page was not, because it showed a part's pictures the moment the
/// part was used, as they were given (the open item in the write-up of
/// 6 December 2026, "SECURITY - parts and uploads").
/// </para>
/// <para>
/// So the page no longer opens a picture from anywhere on the machine. It
/// writes, into a folder of its own, the name of the picture it wants, one
/// small file per picture, and shows nothing until this has answered with a
/// copy this program wrote, or with a refusal. Windows' current decoder reads
/// the picture here, in this process, and the page only ever sees the copy.
/// The design itself goes on naming the picture where it is, because that is
/// what the project keeps and this folder is emptied by every preview.
/// </para>
/// <para>
/// Answered from the timer that already looks at the page's design while it
/// is open, so there is no second thing to start and stop.
/// </para>
/// </remarks>
public sealed class PicturesThePageAsksFor(IImages pictures)
{
    /// <summary>Where the page puts what it asks: one file per picture, named by a number, holding its path.</summary>
    public const string AskedFolder = "asked";

    /// <summary>Where the answers go: the copy, named by the same number, or that number with <c>.no</c>.</summary>
    public const string CheckedFolder = "checked";

    /// <summary>The kinds of picture a menu's design can wear, as the page's own rule has them.</summary>
    private static readonly string[] Pictures = [".png", ".jpg", ".jpeg", ".gif", ".bmp"];

    /// <summary>
    /// Answers everything the page beside this design has asked since the last
    /// look. Nothing is ever written outside the page's own checked folder.
    /// </summary>
    /// <param name="pagesFolder">The folder the page and its design are in.</param>
    public void Answer(string pagesFolder)
    {
        string asked = Path.Combine(pagesFolder, AskedFolder);

        if (!Directory.Exists(asked))
        {
            return;
        }

        string answers = Path.Combine(pagesFolder, CheckedFolder);

        foreach (string ask in Directory.GetFiles(asked, "*.txt"))
        {
            try
            {
                string number = Path.GetFileNameWithoutExtension(ask);

                // A number the page made, and nothing else. A name with
                // anything more in it could put the answer somewhere else.
                if (number.Length is 0 or > 9 || !number.All(char.IsAsciiDigit))
                {
                    File.Delete(ask);
                    continue;
                }

                string wanted = File.ReadAllText(ask).Trim();

                Directory.CreateDirectory(answers);

                string? copy = TheCopyOf(wanted, answers, number);

                if (copy is null)
                {
                    File.WriteAllText(Path.Combine(answers, number + ".no"), string.Empty);
                }

                File.Delete(ask);
            }
            catch (Exception busy) when (busy is IOException or UnauthorizedAccessException)
            {
                // Caught while the page was still writing it, or held for a
                // moment: the next look answers it.
            }
        }
    }

    /// <summary>
    /// The picture written again as the answer, or null when it is not a
    /// picture this menu can wear or would not be read as one.
    /// </summary>
    /// <remarks>
    /// Written under another name first and only then given the one the page
    /// looks for, so the page never finds a copy half written.
    /// </remarks>
    private string? TheCopyOf(string wanted, string answers, string number)
    {
        string kind = Path.GetExtension(wanted).ToLowerInvariant();

        if (!Path.IsPathFullyQualified(wanted)
            || !Pictures.Contains(kind)
            || !File.Exists(wanted))
        {
            return null;
        }

        string writing = Path.Combine(answers, number + "-writing" + kind);
        string answer = Path.Combine(answers, number + kind);

        if (!pictures.WriteAgain(wanted, writing) || !File.Exists(writing))
        {
            return null;
        }

        File.Move(writing, answer, overwrite: true);

        return answer;
    }
}
