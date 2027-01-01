using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// The sixteen colours somebody keeps in the row of Windows' colour dialog
/// are there the next time the program is started. xniwo, discwright#98,
/// 8 December 2026: "Maybe it isn't possible to change, but I noticed custom
/// colours don't remain for the next startup of DW."
/// </summary>
/// <remarks>
/// Three parts and each is held here: the text they are kept as, the file
/// the text is in, and the row the dialog is handed. The dialog itself is
/// Windows' and cannot be shown in a suite, so what is held of it is what
/// happens round it: the row is filled before it is shown and written down
/// after when it changed. That it does so with the real dialog was seen in
/// the real window on the test machine.
/// </remarks>
public sealed class TheColoursKeptBetweenRuns : IDisposable
{
    private const int White = 0xFFFFFF;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dw-colours-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_folder))
            {
                Directory.Delete(_folder, recursive: true);
            }
            else if (File.Exists(_folder))
            {
                File.Delete(_folder);
            }
        }
        catch (IOException)
        {
        }
    }

    // ------------------------------------------------------------ the text

    [Fact]
    public void With_nothing_kept_it_is_sixteen_whites_one_to_a_line()
    {
        string written = TheColoursSomebodyKept.Written(TheColoursSomebodyKept.NoneYet);

        Assert.Equal(string.Concat(Enumerable.Repeat("#ffffff\r\n", 16)), written);
        Assert.Equal(16, TheColoursSomebodyKept.HowMany);
        Assert.Equal(16, TheColoursSomebodyKept.NoneYet.Count);
        Assert.All(TheColoursSomebodyKept.NoneYet, each => Assert.Equal(White, each));
    }

    [Fact]
    public void A_colour_is_written_as_this_program_writes_one_and_not_as_Windows_counts_it()
    {
        // Windows keeps red in the lowest byte.
        int[] colours = [0x0000FF, 0x00FF00, 0xFF0000, 0x2F4981];
        string[] lines = TheColoursSomebodyKept.Written(colours).Split("\r\n");

        Assert.Equal("#ff0000", lines[0]);
        Assert.Equal("#00ff00", lines[1]);
        Assert.Equal("#0000ff", lines[2]);
        Assert.Equal("#81492f", lines[3]);
        Assert.Equal("#ffffff", lines[4]);
        Assert.Equal("#ffffff", lines[15]);
        Assert.Equal(string.Empty, lines[16]);
        Assert.Equal(17, lines.Length);
    }

    public static TheoryData<int, int> EveryPlaceAndAColourInIt()
    {
        TheoryData<int, int> rows = [];

        foreach (int colour in new[] { 0x000000, 0x0000FF, 0x00FF00, 0xFF0000, 0x2F4981, 0x010203, 0xFEFDFC, 0x808080, 0xFFFFFF })
        {
            for (int place = 0; place < 16; place++)
            {
                rows.Add(place, colour);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(EveryPlaceAndAColourInIt))]
    public void A_colour_kept_in_any_place_comes_back_in_that_place_and_no_other(int place, int colour)
    {
        int[] colours = [.. Enumerable.Repeat(White, 16)];
        colours[place] = colour;

        IReadOnlyList<int> back = TheColoursSomebodyKept.Read(TheColoursSomebodyKept.Written(colours));

        Assert.Equal(colours, back);
    }

    [Theory]
    [MemberData(nameof(EveryPlaceAndAColourInIt))]
    public void A_colour_kept_in_any_place_comes_back_through_the_file(int place, int colour)
    {
        int[] colours = [.. Enumerable.Range(0, 16).Select(at => at * 0x010101)];
        colours[place] = colour;
        ANoteOfTheColoursKept note = new(_folder);

        note.Keep(colours);

        Assert.Equal(colours, new ANoteOfTheColoursKept(_folder).Recalled());
    }

    public static TheoryData<int> AHundredRows() => [.. Enumerable.Range(1, 100)];

    [Theory]
    [MemberData(nameof(AHundredRows))]
    public void Any_sixteen_colours_come_back_as_they_were(int seed)
    {
        Random any = new(seed);
        int[] colours = [.. Enumerable.Range(0, 16).Select(_ => any.Next(0, 0x1000000))];

        Assert.Equal(colours, TheColoursSomebodyKept.Read(TheColoursSomebodyKept.Written(colours)));
        Assert.True(TheColoursSomebodyKept.AreTheSame(colours, TheColoursSomebodyKept.Read(TheColoursSomebodyKept.Written(colours))));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\r\n\r\n")]
    [InlineData("not a colour at all")]
    [InlineData("{ \"colours\": [] }")]
    [InlineData("#12345\r\n#1234567\r\n#gggggg\r\n12 34 56")]
    public void A_file_with_no_colour_in_it_is_sixteen_whites(string? text)
    {
        IReadOnlyList<int> read = TheColoursSomebodyKept.Read(text);

        Assert.Equal(16, read.Count);
        Assert.All(read, each => Assert.Equal(White, each));
    }

    [Theory]
    [InlineData("#ff0000")]
    [InlineData("#FF0000")]
    [InlineData("ff0000")]
    [InlineData("  #ff0000  ")]
    [InlineData("\t#Ff0000")]
    public void A_colour_is_read_however_it_was_typed(string line)
    {
        Assert.Equal(0x0000FF, TheColoursSomebodyKept.Read(line)[0]);
        Assert.Equal(0x0000FF, TheColoursSomebodyKept.Read("#000000\n" + line + "\n")[1]);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Lines_are_lines_however_they_end(string ending)
    {
        string text = string.Join(ending, "#ff0000", "#00ff00", "#0000ff");

        IReadOnlyList<int> read = TheColoursSomebodyKept.Read(text);

        Assert.Equal(0x0000FF, read[0]);
        Assert.Equal(0x00FF00, read[1]);
        Assert.Equal(0xFF0000, read[2]);
        Assert.Equal(White, read[3]);
    }

    [Fact]
    public void A_spoiled_line_is_white_in_its_own_place_and_the_rest_keep_theirs()
    {
        IReadOnlyList<int> read = TheColoursSomebodyKept.Read("#ff0000\r\nrubbish\r\n\r\n#0000ff\r\n");

        Assert.Equal(0x0000FF, read[0]);
        Assert.Equal(White, read[1]);
        Assert.Equal(White, read[2]);
        Assert.Equal(0xFF0000, read[3]);
        Assert.Equal(16, read.Count);
    }

    [Fact]
    public void More_than_sixteen_lines_are_sixteen_colours()
    {
        string text = string.Join("\r\n", Enumerable.Repeat("#000000", 40));

        IReadOnlyList<int> read = TheColoursSomebodyKept.Read(text);

        Assert.Equal(16, read.Count);
        Assert.All(read, each => Assert.Equal(0, each));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(64)]
    public void However_many_are_given_sixteen_are_written(int given)
    {
        int[] colours = [.. Enumerable.Repeat(0, given)];
        string[] lines = TheColoursSomebodyKept.Written(colours).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(16, lines.Length);
        Assert.Equal(Math.Min(given, 16), lines.Count(line => line == "#000000"));
        Assert.Equal(16 - Math.Min(given, 16), lines.Count(line => line == "#ffffff"));
    }

    [Fact]
    public void Nothing_given_is_sixteen_whites_written()
    {
        Assert.Equal(TheColoursSomebodyKept.Written(TheColoursSomebodyKept.NoneYet), TheColoursSomebodyKept.Written(null));
        Assert.Equal(TheColoursSomebodyKept.NoneYet, TheColoursSomebodyKept.Sixteen(null));
    }

    [Fact]
    public void The_byte_Windows_does_not_use_is_not_kept()
    {
        int[] colours = [unchecked((int)0xFF2F4981), 0x12ABCDEF];

        Assert.Equal(0x2F4981, TheColoursSomebodyKept.Sixteen(colours)[0]);
        Assert.Equal(0xABCDEF, TheColoursSomebodyKept.Sixteen(colours)[1]);
        Assert.StartsWith("#81492f\r\n#efcdab\r\n", TheColoursSomebodyKept.Written(colours), StringComparison.Ordinal);
        Assert.True(TheColoursSomebodyKept.AreTheSame(colours, [0x2F4981, 0xABCDEF]));
    }

    [Fact]
    public void Two_rows_are_the_same_only_when_every_place_is()
    {
        int[] one = [.. Enumerable.Range(0, 16)];

        Assert.True(TheColoursSomebodyKept.AreTheSame(one, [.. one]));
        Assert.True(TheColoursSomebodyKept.AreTheSame(null, TheColoursSomebodyKept.NoneYet));
        Assert.True(TheColoursSomebodyKept.AreTheSame([], null));

        for (int place = 0; place < 16; place++)
        {
            int[] other = [.. one];
            other[place] = 0x123456;

            Assert.False(TheColoursSomebodyKept.AreTheSame(one, other));
        }

        // The same colours in other places are other rows.
        Assert.False(TheColoursSomebodyKept.AreTheSame(one, [.. Enumerable.Reverse(one)]));
    }

    // ------------------------------------------------------------ the file

    [Fact]
    public void The_note_recalls_sixteen_whites_when_it_was_never_told_anything()
    {
        Assert.Equal(TheColoursSomebodyKept.NoneYet, new ANoteOfTheColoursKept(_folder).Recalled());

        // And asking made nothing.
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void The_note_makes_its_folder_and_writes_the_text_and_nothing_else()
    {
        int[] colours = [0x0000FF, 0x2F4981];

        new ANoteOfTheColoursKept(_folder).Keep(colours);

        string file = Assert.Single(Directory.GetFiles(_folder));

        Assert.Equal("colours-kept.txt", Path.GetFileName(file));
        Assert.Equal(ANoteOfTheColoursKept.FileName, Path.GetFileName(file));
        Assert.Equal(TheColoursSomebodyKept.Written(colours), File.ReadAllText(file));
        Assert.StartsWith("#ff0000\r\n#81492f\r\n#ffffff\r\n", File.ReadAllText(file), StringComparison.Ordinal);
    }

    [Fact]
    public void The_note_replaces_what_it_kept_before()
    {
        ANoteOfTheColoursKept note = new(_folder);

        note.Keep([0x0000FF]);
        note.Keep([0x00FF00, 0xFF0000]);

        IReadOnlyList<int> recalled = note.Recalled();

        Assert.Equal(0x00FF00, recalled[0]);
        Assert.Equal(0xFF0000, recalled[1]);
        Assert.Equal(White, recalled[2]);
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void A_note_somebody_spoiled_is_sixteen_whites_and_can_be_kept_again()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(Path.Combine(_folder, ANoteOfTheColoursKept.FileName), [0, 159, 146, 150, 255, 254, 13, 10, 0, 0]);
        ANoteOfTheColoursKept note = new(_folder);

        Assert.Equal(TheColoursSomebodyKept.NoneYet, note.Recalled());

        note.Keep([0x2F4981]);

        Assert.Equal(0x2F4981, note.Recalled()[0]);
    }

    [Fact]
    public void A_note_mended_by_hand_is_read()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, ANoteOfTheColoursKept.FileName), "81492F\n#00ff00\n");

        IReadOnlyList<int> recalled = new ANoteOfTheColoursKept(_folder).Recalled();

        Assert.Equal(0x2F4981, recalled[0]);
        Assert.Equal(0x00FF00, recalled[1]);
        Assert.Equal(White, recalled[2]);
    }

    [Fact]
    public void A_folder_that_cannot_be_made_is_not_a_reason_to_fall_over()
    {
        // A file where the folder would be.
        File.WriteAllText(_folder, "in the way");
        ANoteOfTheColoursKept note = new(_folder);

        note.Keep([0x2F4981]);

        Assert.Equal(TheColoursSomebodyKept.NoneYet, note.Recalled());
        Assert.Equal("in the way", File.ReadAllText(_folder));
    }

    [Fact]
    public void A_file_that_cannot_be_written_is_not_a_reason_to_fall_over()
    {
        Directory.CreateDirectory(_folder);
        string file = Path.Combine(_folder, ANoteOfTheColoursKept.FileName);
        ANoteOfTheColoursKept note = new(_folder);
        note.Keep([0x0000FF]);

        using (FileStream held = new(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            note.Keep([0x00FF00]);

            // And it cannot be read either while somebody holds it.
            Assert.Equal(TheColoursSomebodyKept.NoneYet, note.Recalled());
        }

        Assert.Equal(0x0000FF, note.Recalled()[0]);
    }

    [Fact]
    public void It_is_kept_beside_the_look_under_the_one_folder_this_program_has()
    {
        string colours = File.ReadAllText(Repository.File("src", "DiscWright.Machine", "ANoteOfTheColoursKept.cs"));
        string look = File.ReadAllText(Repository.File("src", "DiscWright.Machine", "ANoteAboutTheLook.cs"));

        const string TheFolder = "Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),";

        Assert.Contains(TheFolder, colours, StringComparison.Ordinal);
        Assert.Contains(TheFolder, look, StringComparison.Ordinal);
        Assert.Contains("\"DiscWright\"));", colours, StringComparison.Ordinal);
        Assert.Contains("\"DiscWright\"));", look, StringComparison.Ordinal);

        // Two notes, two files.
        Assert.Contains("\"appearance.txt\"", look, StringComparison.Ordinal);
        Assert.NotEqual("appearance.txt", ANoteOfTheColoursKept.FileName);
    }

    // ------------------------------------------------------------ the row

    [Fact]
    public void Told_where_they_are_kept_the_row_holds_what_was_kept_there()
    {
        int[] colours = [.. Enumerable.Range(0, 16).Select(at => 0x2F4981 + at)];
        new ANoteOfTheColoursKept(_folder).Keep(colours);

        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));

        Assert.Equal(colours, WindowsColourDialog.TheSixteen());
    }

    [Fact]
    public void Told_where_and_nothing_is_there_the_row_is_white_and_nothing_is_written()
    {
        WindowsColourDialog.Hold([0x123456]);

        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));

        Assert.Equal(TheColoursSomebodyKept.NoneYet, WindowsColourDialog.TheSixteen());
        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void Nowhere_to_keep_them_is_refused_by_name()
    {
        Assert.Throws<ArgumentNullException>(() => WindowsColourDialog.TheyAreKeptIn(null!));
    }

    [Fact]
    public void A_row_the_dialog_changed_is_written_down()
    {
        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));
        IReadOnlyList<int> before = WindowsColourDialog.TheSixteen();

        // What Windows does when somebody presses Add to Custom Colors.
        int[] after = [.. before];
        after[0] = 0x2F4981;
        WindowsColourDialog.Hold(after);

        WindowsColourDialog.WriteDownWhatChanged(before);

        Assert.Equal(after, new ANoteOfTheColoursKept(_folder).Recalled());
    }

    public static TheoryData<int> EveryPlace() => [.. Enumerable.Range(0, 16)];

    [Theory]
    [MemberData(nameof(EveryPlace))]
    public void A_change_in_any_one_place_is_written_down_and_is_there_at_the_next_start(int place)
    {
        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));
        IReadOnlyList<int> before = WindowsColourDialog.TheSixteen();

        int[] after = [.. before];
        after[place] = 0x010203 * (place + 1);
        WindowsColourDialog.Hold(after);
        WindowsColourDialog.WriteDownWhatChanged(before);

        // The next start: the row is whatever it is, and is told where to look.
        WindowsColourDialog.Hold(null);
        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));

        Assert.Equal(after, WindowsColourDialog.TheSixteen());
    }

    [Fact]
    public void A_row_the_dialog_left_alone_is_not_written_down()
    {
        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));

        WindowsColourDialog.WriteDownWhatChanged(WindowsColourDialog.TheSixteen());

        Assert.False(Directory.Exists(_folder));
    }

    [Fact]
    public void A_row_left_alone_does_not_touch_a_file_that_is_there()
    {
        new ANoteOfTheColoursKept(_folder).Keep([0x2F4981]);
        string file = Path.Combine(_folder, ANoteOfTheColoursKept.FileName);
        File.SetLastWriteTimeUtc(file, new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc));

        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));
        WindowsColourDialog.WriteDownWhatChanged(WindowsColourDialog.TheSixteen());

        Assert.Equal(new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc), File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void A_colour_put_back_to_white_is_a_change_too()
    {
        new ANoteOfTheColoursKept(_folder).Keep([0x2F4981, 0x00FF00]);
        WindowsColourDialog.TheyAreKeptIn(new ANoteOfTheColoursKept(_folder));
        IReadOnlyList<int> before = WindowsColourDialog.TheSixteen();

        int[] after = [.. before];
        after[0] = White;
        WindowsColourDialog.Hold(after);
        WindowsColourDialog.WriteDownWhatChanged(before);

        IReadOnlyList<int> recalled = new ANoteOfTheColoursKept(_folder).Recalled();

        Assert.Equal(White, recalled[0]);
        Assert.Equal(0x00FF00, recalled[1]);
    }

    [Fact]
    public void The_row_holds_sixteen_whatever_it_is_given()
    {
        WindowsColourDialog.Hold([0x000001, 0x000002]);

        IReadOnlyList<int> held = WindowsColourDialog.TheSixteen();

        Assert.Equal(16, held.Count);
        Assert.Equal(0x000001, held[0]);
        Assert.Equal(0x000002, held[1]);
        Assert.All(held.Skip(2), each => Assert.Equal(White, each));

        WindowsColourDialog.Hold([.. Enumerable.Repeat(0x000003, 40)]);

        Assert.Equal(16, WindowsColourDialog.TheSixteen().Count);
        Assert.All(WindowsColourDialog.TheSixteen(), each => Assert.Equal(0x000003, each));

        WindowsColourDialog.Hold(null);

        Assert.Equal(TheColoursSomebodyKept.NoneYet, WindowsColourDialog.TheSixteen());
    }

    // ------------------------------------------------------------ the program

    [Fact]
    public void The_dialog_is_handed_the_row_and_writes_it_down_whether_or_not_a_colour_was_chosen()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.Platform", "WindowsColourDialog.cs"));
        int starts = code.IndexOf("public static string? Ask(", StringComparison.Ordinal);
        int ends = code.IndexOf("\n    }", starts, StringComparison.Ordinal);
        string ask = code[starts..ends];

        Assert.Contains("ColoursKept = TheColoursKept,", ask, StringComparison.Ordinal);

        int before = ask.IndexOf("IReadOnlyList<int> before = TheSixteen();", StringComparison.Ordinal);
        int shown = ask.IndexOf("bool chosen = ChooseColor(ref asking);", StringComparison.Ordinal);
        int written = ask.IndexOf("WriteDownWhatChanged(before);", StringComparison.Ordinal);
        int answered = ask.IndexOf("return chosen ? SolidColour.FromWindows(asking.Colour) : null;", StringComparison.Ordinal);

        Assert.True(before >= 0 && before < shown && shown < written && written < answered, ask);

        // Not only when a colour was chosen.
        Assert.DoesNotContain("if (chosen)", ask, StringComparison.Ordinal);
    }

    [Fact]
    public void The_program_says_where_they_are_kept_as_it_starts_before_any_window()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));

        int told = code.IndexOf("WindowsColourDialog.TheyAreKeptIn(ANoteOfTheColoursKept.ForThisUser());", StringComparison.Ordinal);
        int window = code.IndexOf("MainWindow window = new(", StringComparison.Ordinal);

        Assert.True(told >= 0, "The program never says where the colours are kept.");
        Assert.True(window > told, "A window is made before the colours are recalled.");
        Assert.Equal(told, code.LastIndexOf("WindowsColourDialog.TheyAreKeptIn(", StringComparison.Ordinal));
    }
}
