using DiscWright.Core;
using DiscWright.Core.Video;
using DiscWright.Machine;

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
/// <param name="pictures">What reads a picture and writes it again.</param>
/// <param name="takeOut">Takes a part of a menu out of a ZIP and says where its file is, or nothing where no ZIP is ever asked about.</param>
public sealed class PicturesThePageAsksFor(IImages pictures, Func<string, Outcome<string>>? takeOut = null)
{
    /// <summary>Where the page puts what it asks: one file per picture, named by a number, holding its path.</summary>
    public const string AskedFolder = "asked";

    /// <summary>Where the answers go: the copy, named by the same number, or that number with <c>.no</c>.</summary>
    public const string CheckedFolder = "checked";

    /// <summary>What an answer about a ZIP ends in: a small file that says where the part's own file is now.</summary>
    public const string APartIsHere = ".part";

    /// <summary>The kinds of picture a menu's design can wear, as the page's own rule has them.</summary>
    private static readonly string[] Pictures = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp"];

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

                // The refusal carries why, in plain letters, for the page to
                // say. It was an empty file, and the page had one sentence
                // for every reason: see WhyNot.
                if (WhyItIsNotTaken(wanted, answers, number) is string why)
                {
                    File.WriteAllText(Path.Combine(answers, number + ".no"), why, System.Text.Encoding.ASCII);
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

    /// <summary>The copy written, or why there is none.</summary>
    /// <remarks>
    /// <para>
    /// xniwo, discwright#98, 20 December 2026: "the editor was not able to
    /// add any additional images until I restarted. No errors, just nothing
    /// showing." And on the 25th, that it came of "testing out random web gif
    /// creations until it bugged out with any image".
    /// </para>
    /// <para>
    /// Of 449 odd GIFs tried that day four made the decoder say something
    /// nobody had caught. It went out through the timer that looks at the
    /// page, into a box behind a page that fills the screen, and the ask was
    /// still in its folder. So the next look met it first and stopped there
    /// again, and no picture chosen after it was ever answered.
    /// </para>
    /// <para>
    /// So whatever a file makes the decoder say, that file is refused and the
    /// next one is looked at. Only a file held or half written is left for
    /// the next look, by the caller.
    /// </para>
    /// </remarks>
    private string? WhyItIsNotTaken(string wanted, string answers, string number)
    {
        try
        {
            if (takeOut is not null && Path.IsPathFullyQualified(wanted) && Path.GetExtension(wanted).Equals(APartInAZip.Ending, StringComparison.OrdinalIgnoreCase))
            {
                return WhereThePartIs(takeOut, wanted, Path.Combine(answers, number));
            }

            if (AVideoForTheMenu.IsOne(wanted) && Path.IsPathFullyQualified(wanted))
            {
                return WhyNotThisVideo(wanted, Path.Combine(answers, number));
            }

            return TheCopyOf(wanted, answers, number) is null ? WhyNot(wanted) : null;
        }
        catch (Exception damaged) when (damaged is not (IOException or UnauthorizedAccessException))
        {
            return NotAPicture;
        }
    }

    /// <summary>A ZIP taken out and where its part is written down, or why it was not.</summary>
    /// <remarks>
    /// In Unicode, so a folder with letters outside the machine's codepage
    /// reaches the page as it is, and under another name first, as a copy is.
    /// </remarks>
    private static string? WhereThePartIs(Func<string, Outcome<string>> takeOut, string zip, string answer)
    {
        if (!File.Exists(zip))
        {
            return "That ZIP is not where it was chosen from";
        }

        switch (takeOut(zip))
        {
            case Outcome<string>.Ok taken:
                File.WriteAllText(answer + ".writing", taken.Value, System.Text.Encoding.Unicode);
                File.Move(answer + ".writing", answer + APartIsHere, overwrite: true);

                return null;

            case Outcome<string>.No no:
                return no.Refusal.Headline + ". " + no.Refusal.Because;

            default:
                return NotAPicture;
        }
    }

    /// <summary>A video's pictures written as the file the page plays, or why it could not play them.</summary>
    /// <remarks>Under another name first, as a picture's copy is.</remarks>
    private static string? WhyNotThisVideo(string video, string answer)
    {
        if (!File.Exists(video))
        {
            return "That video is not where it was chosen from";
        }

        string? why = LooksAsFiles.WhyNotThisVideo(video, answer + "-writing");

        if (why is null)
        {
            File.Move(answer + "-writing", answer + AVideoForTheMenu.Ending, overwrite: true);
        }

        return why;
    }

    /// <summary>What is said of a file no decoder here can read.</summary>
    private const string NotAPicture = "That file would not open as a picture";

    /// <summary>Why a picture was refused, as a sentence's beginning for the page to finish.</summary>
    /// <remarks>
    /// xniwo, 20 December 2026, of GIFs added as pictures: "Some gifs also
    /// just fail to import at all." His kind, of 39.7 MB, was refused with
    /// "That picture would not open as a picture". It would have opened: it
    /// was over the weight a picture may be, and nothing said so, or how
    /// much that is. Worked out after the refusal and apart from it, so
    /// what is let through is decided in one place and only described here.
    /// </remarks>
    private string WhyNot(string wanted)
    {
        try
        {
            if (!Path.IsPathFullyQualified(wanted) || !Pictures.Contains(Path.GetExtension(wanted).ToLowerInvariant()))
            {
                return "That is not a kind of picture a menu can show";
            }

            if (!File.Exists(wanted))
            {
                return "That picture is not where it was chosen from";
            }

            long weighs = new FileInfo(wanted).Length;

            if (weighs > WindowsImages.MostAChosenPictureWeighs)
            {
                return string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"That picture is {weighs / 1048576.0:0.0} MB, and the most one can be is {WindowsImages.MostAChosenPictureWeighs / 1048576} MB");
            }

            ImageFacts facts = pictures.Read(wanted);

            return facts.Readable && (long)facts.Width * facts.Height > WindowsImages.MostPixelsOfAChosenPicture
                ? string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"That picture is {facts.Width} by {facts.Height}, and the most one can have is {WindowsImages.MostPixelsOfAChosenPicture / 1000000} million pixels")
                : NotAPicture;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return NotAPicture;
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

        // A WebP is shown as what a disc carries it as, which the page's
        // engine can draw: a GIF when it moves and a PNG when it is still,
        // the same question the disc's own naming asks.
        if (kind == ".webp")
        {
            kind = pictures.MotionOf(wanted) is null ? ".png" : ".gif";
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
