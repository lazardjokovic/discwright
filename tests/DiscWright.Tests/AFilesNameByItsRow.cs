using System.Globalization;
using System.Text.RegularExpressions;

namespace DiscWright.Tests;

/// <summary>
/// In the editor's tools, the name of a file chosen in a row sits up against
/// that row and clear of the next. xniwo, discwright#98, 8 December 2026: "I
/// can see the sound icon image selections in yellow are closer to the next
/// option to add a file, so perhaps moving them closer to what they relate
/// to may help, or using a small divider so someone knows which icon option
/// they do and don't belong to."
/// </summary>
/// <remarks>
/// Measured in the real editor on the test machine that day: a name was six
/// pixels from the row over it and six from the row under it, and the row
/// over it ends in the foot of its buttons, so the name read as the next
/// row's. Now two and twelve, in under the buttons, with a rule down its
/// side. Where things land is a browser's doing and was measured there;
/// what is held here is what the page is told.
/// </remarks>
public partial class AFilesNameByItsRow
{
    private static readonly string Editor = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));

    private static readonly string[] Lines = Editor.Split('\n');

    [Theory]
    [InlineData("buttons.picture")]
    [InlineData("buttons.pictureLit")]
    [InlineData("icon.picture")]
    [InlineData("icon.pictureLit")]
    [InlineData("icon.pictureOff")]
    public void A_name_under_the_row_it_was_chosen_in_is_marked_as_that_rows(string what)
    {
        string line = Assert.Single(Lines, each => each.Contains($"edFileName({what})", StringComparison.Ordinal));

        Assert.Contains("class=\\\"edNote edFile edFileOf\\\"", line, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("buttons.picture", "<label>Picture</label>", "edChooseButtonPicture('picture')")]
    [InlineData("buttons.pictureLit", "<label>When lit</label>", "edChooseButtonPicture('pictureLit')")]
    [InlineData("icon.picture", "<label>Picture</label>", "'picture')")]
    [InlineData("icon.pictureLit", "<label>When lit</label>", "'pictureLit')")]
    [InlineData("icon.pictureOff", "<label>When off</label>", "'pictureOff')")]
    public void The_row_just_before_such_a_name_is_the_row_that_chooses_that_file(string what, string label, string chooses)
    {
        int at = Array.FindIndex(Lines, each => each.Contains($"edFileName({what})", StringComparison.Ordinal));

        // The statement before it that writes anything, an if between them or not.
        int row = at - 1;

        while (row >= 0 && !Lines[row].Contains("html +=", StringComparison.Ordinal))
        {
            row--;
        }

        Assert.Contains("<div class=\\\"edRow\\\">" + label, Lines[row], StringComparison.Ordinal);
        Assert.Contains(chooses, Lines[row], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("design.border")]
    [InlineData("picture.file")]
    public void A_name_that_stands_over_its_rows_is_left_where_it_was(string what)
    {
        string line = Assert.Single(Lines, each => each.Contains($"edFileName({what})", StringComparison.Ordinal) && each.Contains("edFile", StringComparison.Ordinal));

        Assert.Contains("class=\\\"edNote edFile\\\"", line, StringComparison.Ordinal);
        Assert.DoesNotContain("edFileOf", line, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_name_marked_so_is_one_of_the_five_and_there_are_no_others()
    {
        Assert.Equal(5, Lines.Count(each => each.Contains("edFileOf\\\">", StringComparison.Ordinal)));
        Assert.Equal(7, Lines.Count(each => each.Contains("class=\\\"edNote edFile", StringComparison.Ordinal)));
    }

    [Fact]
    public void Such_a_name_is_nearer_the_row_over_it_than_the_row_under_it()
    {
        (int top, int right, int bottom, int left) = TheMarginsOf("edFileOf");
        int rowAbove = TheMarginsOf("edRow").Bottom;
        int rowBelow = TheMarginsOf("edRow").Top;

        // Margins that meet fall into one, and one that is less than nothing is taken off the other.
        int over = rowAbove + top;
        int under = Math.Max(bottom, rowBelow);

        Assert.True(top < 0, "It is not drawn up towards its row.");
        Assert.True(over >= 0, "It would lie over its own row.");
        Assert.True(under >= over * 3, $"{over} over and {under} under is not plainly nearer the one over.");
        Assert.True(bottom >= rowBelow * 2, $"{bottom} under it is no more than a row leaves anyway.");
        Assert.Equal(14, right);
        Assert.True(left > 14);
    }

    [Fact]
    public void Such_a_name_begins_under_the_rows_buttons_and_not_under_its_label()
    {
        int left = TheMarginsOf("edFileOf").Left;
        int rowLeft = TheMarginsOf("edRow").Left;
        int label = int.Parse(
            LabelWidth().Match(Editor).Groups[1].Value, CultureInfo.InvariantCulture);

        // The row's own margin, its label, and the gap a browser leaves after it.
        Assert.InRange(left, rowLeft + label, rowLeft + label + 8);
    }

    [Fact]
    public void Such_a_name_has_a_rule_down_its_side_in_the_colour_of_a_name_dimmed()
    {
        string rule = TheRuleFor("edFileOf");

        Assert.Contains("border-left: 2px solid #8A7226;", rule, StringComparison.Ordinal);
        Assert.Contains("padding-left: 6px;", rule, StringComparison.Ordinal);

        // And it is still a name: the yellow and the wrapping come from the class it already had.
        Assert.Contains("color: #FFD24A;", TheRuleFor("edFile"), StringComparison.Ordinal);
        Assert.Contains("word-wrap: break-word;", TheRuleFor("edFile"), StringComparison.Ordinal);
        Assert.DoesNotContain("color:", rule, StringComparison.Ordinal);
    }

    [Fact]
    public void Its_rule_comes_after_the_ones_it_overrides()
    {
        int note = Editor.IndexOf("\".edNote {", StringComparison.Ordinal);
        int file = Editor.IndexOf("\".edFile {", StringComparison.Ordinal);
        int of = Editor.IndexOf("\".edFileOf {", StringComparison.Ordinal);

        Assert.True(note >= 0 && note < file && file < of);
        Assert.Equal(of, Editor.LastIndexOf("\".edFileOf {", StringComparison.Ordinal));
    }

    [Fact]
    public void The_code_says_who_asked()
    {
        int of = Editor.IndexOf("\".edFileOf {", StringComparison.Ordinal);
        string before = Editor[(of - 500)..of];

        Assert.Contains("xniwo, discwright#98, 8 December 2026", before, StringComparison.Ordinal);
    }

    private static string TheRuleFor(string named)
    {
        Match rule = Regex.Match(Editor, "\"\\." + named + " \\{([^}]*)\\}\"");

        Assert.True(rule.Success, $"No rule for .{named}.");

        return rule.Groups[1].Value;
    }

    private static (int Top, int Right, int Bottom, int Left) TheMarginsOf(string named)
    {
        Match margin = Regex.Match(TheRuleFor(named), "margin: ([^;]*);");

        Assert.True(margin.Success, $".{named} has no margin.");

        int[] parts = [.. margin.Groups[1].Value.Split(' ').Select(each => int.Parse(each.Replace("px", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture))];

        return parts.Length switch
        {
            1 => (parts[0], parts[0], parts[0], parts[0]),
            2 => (parts[0], parts[1], parts[0], parts[1]),
            3 => (parts[0], parts[1], parts[2], parts[1]),
            _ => (parts[0], parts[1], parts[2], parts[3]),
        };
    }

    [GeneratedRegex(@"\.edRow label \{ display: inline-block; width: (\d+)px;")]
    private static partial Regex LabelWidth();
}
