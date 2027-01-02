using System.Drawing;
using System.Drawing.Imaging;
using System.IO.Compression;
using System.Text;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A look kept as a file and used again, through real zips and real pictures:
/// only what it names comes out, only where it is told, and every picture is
/// written again first.
/// </summary>
public sealed class ALookFileOnDisk : IDisposable
{
    private const string Marker = "CARRIED AFTER THE END";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwlookdisk_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly LooksAsFiles _looks = new(new WindowsImages());

    public ALookFileOnDisk() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void A_look_kept_and_used_again_is_the_same_look_with_every_picture_written_again()
    {
        string border = APicture(@"mine\stone-border.png", carrying: Marker);
        string background = APicture(@"mine\sea.jpg");
        string font = APath.Combine(_folder, "mine", "Cinzel.ttf");
        File.WriteAllBytes(font, [0, 1, 0, 0, 9, 9, 9]);

        AKeptLook kept = new(
            new MenuLook(Heading: "Emberfall", MusicLoudness: MenuLoudness.Quieter),
            new MenuDesign(Border: border, Shaped: true, Pictures: [new DesignPicture(border, 1, 2, 30, 40)]),
            background, BackgroundFit.Fit, FontFile: font);

        string file = APath.Combine(_folder, "Emberfall" + ALookFile.Ending);
        Assert.Null(_looks.Keep(kept, file));

        string into = APath.Combine(_folder, "used");
        AKeptLook back = Used(file, into);

        Assert.Equal(kept.Look, back.Look);
        Assert.Equal(BackgroundFit.Fit, back.Fit);
        Assert.Equal(APath.Combine(into, "stone-border.png"), back.Design!.Border);
        Assert.Equal(back.Design.Border, Assert.Single(back.Design.PicturesOrNone).File);
        Assert.Equal(APath.Combine(into, "background.jpg"), back.Background);
        Assert.Equal(File.ReadAllBytes(font), File.ReadAllBytes(back.FontFile!));

        // Nothing carried past a picture's end survives either crossing.
        Assert.DoesNotContain(Marker, Encoding.Latin1.GetString(File.ReadAllBytes(back.Design.Border!)), StringComparison.Ordinal);
        Assert.Equal(200, PixelOf(back.Design.Border!).R);
        Assert.Equal(["background.jpg", "font.ttf", "stone-border.png"], Directory.GetFiles(into).Select(Path.GetFileName).Order());
    }

    public static TheoryData<string, byte[]> TheKindsOfSoundALookMayBring => new()
    {
        { "tune.mp3", [.. "ID3"u8, 3, 0, 0, 0, 0, 0, 9, 9, 9] },
        { "bare.MP3", [0xFF, 0xFB, 0x90, 0, 1, 2, 3, 4, 5, 6, 7, 8] },
        { "tune.flac", [.. "fLaC"u8, 0, 0, 0, 34, 1, 2, 3, 4] },
        { "tune.wav", [.. "RIFF"u8, 36, 0, 0, 0, .. "WAVEfmt "u8] },
        { "tune.ogg", [.. "OggS"u8, 0, 2, .. new byte[20], 1, 30, .. "\u0001vorbis"u8, 0, 0] },
        { "tune.m4a", [0, 0, 0, 32, .. "ftypM4A "u8] },
    };

    [Theory]
    [MemberData(nameof(TheKindsOfSoundALookMayBring))]
    public void Its_music_and_its_sounds_go_and_come_back_byte_for_byte(string name, byte[] held)
    {
        string sound = APath.Combine(_folder, name);
        File.WriteAllBytes(sound, held);
        string file = APath.Combine(_folder, "heard" + ALookFile.Ending);

        Assert.Null(_looks.Keep(new AKeptLook(Sounds: new ALooksSounds(sound, null, sound)), file));
        ALooksSounds back = Used(file, APath.Combine(_folder, "used")).Sounds!;

        Assert.Equal(held, File.ReadAllBytes(back.Music!));
        Assert.Null(back.Moving);
        Assert.Equal(back.Music, back.Pressing);
    }

    [Theory]
    // How a Windows Media file begins, whatever it is called.
    [InlineData(new byte[] { 0x30, 0x26, 0xB2, 0x75, 0x8E, 0x66, 0xCF, 0x11, 0xA6, 0xD9, 0x00, 0xAA })]
    [InlineData(new byte[] { 0x4D, 0x5A, 0x90, 0x00 })]
    // An OGG with something else in it than the kind DiscWright reads.
    [InlineData(new byte[] { 0x4F, 0x67, 0x67, 0x53, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 19, 0x4F, 0x70, 0x75, 0x73, 0x48, 0x65, 0x61, 0x64 })]
    [InlineData(new byte[0])]
    public void A_strangers_sound_that_is_not_what_its_name_says_is_refused_and_nothing_stays(byte[] held)
    {
        string file = AZip((ALookFile.TextName, Encoding.UTF8.GetBytes("""{ "kind": "look", "music": "tune.mp3" }""")), ("tune.mp3", held));
        string into = APath.Combine(_folder, "used");

        Assert.Equal("A sound of that look is not one", Refused(file, into).Headline);
        Assert.False(Directory.Exists(into));
    }

    [Theory]
    [InlineData("tune.wma")]
    [InlineData("tune.exe")]
    [InlineData("..\\tune.mp3")]
    [InlineData("https://example.test/tune.mp3")]
    public void A_sound_a_look_may_not_name_is_refused(string name)
    {
        foreach (string called in new[] { "music", "moveSound", "pressSound" })
        {
            string file = AZipOfText((ALookFile.TextName, $$"""{ "kind": "look", "{{called}}": "{{name.Replace("\\", "\\\\", StringComparison.Ordinal)}}" }"""), ("tune.wma", "x"), ("tune.exe", "x"));

            Assert.Equal("That look names a file it may not", Refused(file, APath.Combine(_folder, "used")).Headline);
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData("music", ALookFile.MostMusicWeighs)]
    [InlineData("moveSound", ALookFile.MostASoundWeighs)]
    [InlineData("pressSound", ALookFile.MostASoundWeighs)]
    public void A_sound_too_big_or_not_there_is_refused(string called, long most)
    {
        string text = $$"""{ "kind": "look", "{{called}}": "a.mp3" }""";

        Assert.IsType<Outcome<AKeptLook>.Ok>(ALookFile.Read(text, _folder, _ => most));
        Assert.Equal("Part of that look is too big", Assert.IsType<Outcome<AKeptLook>.No>(ALookFile.Read(text, _folder, _ => most + 1)).Refusal.Headline);
        Assert.Equal("Part of that look is not there", Assert.IsType<Outcome<AKeptLook>.No>(ALookFile.Read(text, _folder, _ => null)).Refusal.Headline);
    }

    [Fact]
    public void A_moving_background_goes_and_comes_back_as_it_was()
    {
        string moving = APath.Combine(_folder, "embers.gif");
        File.WriteAllBytes(moving, Convert.FromBase64String(AMovingBackground.AGifThatMoves));

        string file = APath.Combine(_folder, "moving" + ALookFile.Ending);
        Assert.Null(_looks.Keep(new AKeptLook(Background: moving), file));

        AKeptLook back = Used(file, APath.Combine(_folder, "used"));

        Assert.Equal(File.ReadAllBytes(moving), File.ReadAllBytes(back.Background!));
        Assert.NotNull(new WindowsImages().MotionOf(back.Background!));
    }

    [Fact]
    public void A_still_background_goes_in_written_again()
    {
        string file = APath.Combine(_folder, "still" + ALookFile.Ending);
        Assert.Null(_looks.Keep(new AKeptLook(Background: APicture("sea.png", carrying: Marker)), file));

        using ZipArchive zip = ZipFile.OpenRead(file);
        using StreamReader inside = new(zip.GetEntry("background.png")!.Open(), Encoding.Latin1);

        Assert.DoesNotContain(Marker, inside.ReadToEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_still_background_in_a_strangers_look_comes_out_written_again()
    {
        string file = AZip(
            ("look.json", Encoding.UTF8.GetBytes("""{"format": 1, "kind": "look", "background": "background.png"}""")),
            ("background.png", File.ReadAllBytes(APicture("sea.png", carrying: Marker))));

        AKeptLook back = Used(file, APath.Combine(_folder, "used"));

        Assert.DoesNotContain(Marker, Encoding.Latin1.GetString(File.ReadAllBytes(back.Background!)), StringComparison.Ordinal);
        Assert.Equal(200, PixelOf(back.Background!).R);
    }

    [Fact]
    public void A_picture_that_will_not_open_is_said_and_no_file_is_left()
    {
        string fake = APath.Combine(_folder, "border.png");
        File.WriteAllText(fake, "<script>new ActiveXObject('WScript.Shell').Run('calc')</script>");
        string file = APath.Combine(_folder, "fake" + ALookFile.Ending);

        Refusal? refused = _looks.Keep(new AKeptLook(Design: new MenuDesign(Border: fake)), file);

        Assert.Equal("A picture of that look would not open", refused?.Headline);
        Assert.False(File.Exists(file));
        Assert.Empty(Directory.GetFiles(_folder, "*.writing"));
    }

    [Fact]
    public void A_strangers_look_whose_picture_is_not_one_is_refused_and_nothing_of_it_stays()
    {
        string file = AZipOfText(
            ("look.json", """{"format": 1, "kind": "look", "design": {"format": 1, "kind": "template", "border": "b.png"}}"""),
            ("b.png", "<script>new ActiveXObject('WScript.Shell').Run('calc')</script>"));
        string into = APath.Combine(_folder, "used");

        Assert.Equal("A picture of that look would not open", Refused(file, into).Headline);
        Assert.False(Directory.Exists(into));
    }

    [Fact]
    public void Only_what_its_text_names_at_the_top_comes_out_and_nowhere_else()
    {
        byte[] picture = File.ReadAllBytes(APicture("b.png"));
        string file = AZip(
            ("look.json", Encoding.UTF8.GetBytes("""{"format": 1, "kind": "look", "background": "b.png"}""")),
            ("b.png", picture),
            ("../escaped.png", picture),
            ("sub/b.png", picture),
            ("run me.hta", Encoding.UTF8.GetBytes("<script>calc</script>")),
            ("unnamed.png", picture));
        string into = APath.Combine(_folder, "deep", "used");

        Used(file, into);

        Assert.Equal(["b.png"], Directory.GetFiles(into, "*", SearchOption.AllDirectories).Select(Path.GetFileName));
        Assert.False(File.Exists(APath.Combine(_folder, "deep", "escaped.png")));
    }

    [Fact]
    public void A_file_named_only_inside_a_folder_of_it_is_not_there()
    {
        string file = AZip(
            ("look.json", Encoding.UTF8.GetBytes("""{"format": 1, "kind": "look", "background": "b.png"}""")),
            ("sub/b.png", File.ReadAllBytes(APicture("b.png"))));

        Assert.Equal("Part of that look is not there", Refused(file, APath.Combine(_folder, "used")).Headline);
    }

    [Fact]
    public void A_zip_with_far_more_files_than_a_look_is_refused()
    {
        List<(string, byte[])> many = [("look.json", Encoding.UTF8.GetBytes("""{"format": 1, "kind": "look"}"""))];
        many.AddRange(Enumerable.Range(0, ALookFile.MostFiles + 1).Select(at => ("x" + at + ".png", new byte[] { 1 })));

        Assert.Equal("That look holds far more than a look does", Refused(AZip([.. many]), APath.Combine(_folder, "used")).Headline);
        Assert.IsType<Outcome<AKeptLook>.Ok>(_looks.Use(AZip([.. many.Take(ALookFile.MostFiles + 1)]), APath.Combine(_folder, "fine")));
    }

    [Theory]
    [InlineData("not a zip at all")]
    [InlineData("PK\u0003\u0004 broken")]
    public void Anything_that_is_not_a_zip_is_not_a_look(string held)
    {
        string file = APath.Combine(_folder, "x" + ALookFile.Ending);
        File.WriteAllText(file, held);

        Assert.Equal("That is not a DiscWright look", Refused(file, APath.Combine(_folder, "used")).Headline);
    }

    [Fact]
    public void A_zip_without_its_text_or_with_too_much_of_it_is_not_a_look()
    {
        Assert.Equal("That is not a DiscWright look", Refused(AZipOfText(("b.png", "x")), APath.Combine(_folder, "a")).Headline);
        Assert.Equal(
            "That is not a DiscWright look",
            Refused(AZipOfText(("look.json", "{\"kind\": \"look\", \"x\": \"" + new string('a', (int)LooksAsFiles.MostTheTextWeighs) + "\"}")), APath.Combine(_folder, "b")).Headline);
    }

    // ---------------------------------------------------------- helpers

    private AKeptLook Used(string file, string into) =>
        Assert.IsType<Outcome<AKeptLook>.Ok>(_looks.Use(file, into)).Value;

    private Refusal Refused(string file, string into) =>
        Assert.IsType<Outcome<AKeptLook>.No>(_looks.Use(file, into)).Refusal;

    private string AZipOfText(params (string Name, string Text)[] entries) =>
        AZip([.. entries.Select(each => (each.Name, Encoding.UTF8.GetBytes(each.Text)))]);

    private string AZip(params (string Name, byte[] Bytes)[] entries)
    {
        string file = APath.Combine(_folder, Guid.NewGuid().ToString("N")[..8] + ALookFile.Ending);

        using (ZipArchive zip = ZipFile.Open(file, ZipArchiveMode.Create))
        {
            foreach ((string name, byte[] bytes) in entries)
            {
                using Stream entry = zip.CreateEntry(name).Open();
                entry.Write(bytes);
            }
        }

        return file;
    }

    private string APicture(string where, string? carrying = null)
    {
        string path = APath.Combine(_folder, where);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using (Bitmap picture = new(4, 3, PixelFormat.Format32bppArgb))
        {
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    picture.SetPixel(x, y, Color.FromArgb(255, 200, 30, 60));
                }
            }

            picture.Save(path, path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? ImageFormat.Jpeg : ImageFormat.Png);
        }

        if (carrying is not null)
        {
            File.AppendAllText(path, carrying);
        }

        return path;
    }

    private static Color PixelOf(string path)
    {
        using Bitmap picture = new(path);

        return picture.GetPixel(1, 1);
    }
}
