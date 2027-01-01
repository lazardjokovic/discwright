using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Core.Video;
using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// A video behind the menu: which files are taken, what a disc carries of one,
/// and what the menu does with it.
/// </summary>
/// <remarks>
/// The videos in <c>tests/fixtures/videos</c> are test patterns made for this.
/// Those in <c>as-on-the-disc</c> are what this program writes of two of
/// them, held against the file each came from with ffmpeg on 31 December 2026,
/// picture for picture and time for time, as eight more were.
/// </remarks>
public sealed class AVideoBehindTheMenu : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dwvideo").FullName;

    public AVideoBehindTheMenu()
    {
        foreach (string file in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(file), Path.Combine(_folder, file));
        }

        File.Copy(Repository.File("src", "DiscWright.Menu", "Parts", "menu.hta.template", "07b-a-video-behind-the-menu.js"), Path.Combine(_folder, "behind.js"));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static string Fixture(params string[] name) => Repository.File(["tests", "fixtures", "videos", .. name]);

    private static byte[] AsOnADisc(byte[] video)
    {
        using MemoryStream onto = new();
        AVideoForTheMenu.Write(new MemoryStream(video), onto);
        return onto.ToArray();
    }

    // ------------------------------------------------- which ones are taken

    [Theory]
    [InlineData("plain.mp4", 160, 90, 1.5, 18)]
    [InlineData("camera.mov", 160, 90, 1.5, 18)]
    // Its pictures are not in the order they are shown.
    [InlineData("order.mp4", 160, 90, 1.5, 18)]
    [InlineData("most.mp4", 1920, 1080, 0.6, 3)]
    [InlineData("tall.mp4", 1080, 1920, 0.6, 3)]
    public void One_the_menu_can_play_is_taken_and_known(string name, int wide, int high, double seconds, int pictures)
    {
        using FileStream held = File.OpenRead(Fixture(name));

        Assert.Equal(new VideoFacts(wide, high, seconds, pictures), AVideoForTheMenu.Read(held));
    }

    [Theory]
    [InlineData("h265.mp4", "That video is H.265 (HEVC), and the menu can only play H.264")]
    [InlineData("vp9.mp4", "That video is VP9, and the menu can only play H.264")]
    [InlineData("old.mp4", "That video is MPEG-4 of the older kind, and the menu can only play H.264")]
    [InlineData("ten.mp4", "That video has more colour in it than the menu can play. Save it as ordinary H.264, which is 8 bit and 4:2:0")]
    [InlineData("full.mp4", "That video has more colour in it than the menu can play. Save it as ordinary H.264, which is 8 bit and 4:2:0")]
    [InlineData("pieces.mp4", "That video is written in pieces, as one saved from a stream is, and the menu cannot play it so")]
    [InlineData("wide.mp4", "That video is 1922 by 1080, and the most one can be is 1920 by 1080")]
    [InlineData("sound.mp4", "There is no video in that file")]
    // The menu's engine passes over the note, and shows it lying on its side.
    [InlineData("turned.mp4", "That video only has a note that it is to be turned, as one from a phone may, and the menu would show it the wrong way up. Turn it in a video program and save it again")]
    public void One_it_cannot_play_is_refused_and_told_why(string name, string why)
    {
        using FileStream held = File.OpenRead(Fixture(name));

        Assert.Equal(why, Assert.Throws<InvalidDataException>(() => AVideoForTheMenu.Read(held)).Message);
    }

    [Fact]
    public void Words_and_half_a_file_are_refused_too()
    {
        byte[] whole = File.ReadAllBytes(Fixture("plain.mp4"));

        Assert.StartsWith("That is not an MP4", Assert.Throws<InvalidDataException>(() => AsOnADisc("only words, and not a video"u8.ToArray())).Message, StringComparison.Ordinal);
        Assert.StartsWith("That is not an MP4", Assert.Throws<InvalidDataException>(() => AsOnADisc([])).Message, StringComparison.Ordinal);
        Assert.StartsWith("That video is damaged", Assert.Throws<InvalidDataException>(() => AsOnADisc(whole[..3000])).Message, StringComparison.Ordinal);
    }

    // ------------------------------------------------- what a disc carries

    [Theory]
    [InlineData("plain.mp4")]
    [InlineData("order.mp4")]
    public void The_copy_is_the_one_another_program_read_the_same_pictures_from(string name) =>
        Assert.Equal(File.ReadAllBytes(Fixture("as-on-the-disc", name)), AsOnADisc(File.ReadAllBytes(Fixture(name))));

    [Fact]
    public void Nothing_but_the_pictures_goes_along_and_the_table_comes_first()
    {
        byte[] given = File.ReadAllBytes(Fixture("plain.mp4")), copy = AsOnADisc(given);
        string was = Encoding.Latin1.GetString(given), text = Encoding.Latin1.GetString(copy);

        // The one given has a sound and a title, and its table last.
        Assert.Contains("mp4a", was, StringComparison.Ordinal);
        Assert.Contains("filmed at home", was, StringComparison.Ordinal);
        Assert.True(was.IndexOf("moov", StringComparison.Ordinal) > was.IndexOf("mdat", StringComparison.Ordinal));

        Assert.DoesNotContain("mp4a", text, StringComparison.Ordinal);
        Assert.DoesNotContain("filmed at home", text, StringComparison.Ordinal);
        Assert.True(text.IndexOf("moov", StringComparison.Ordinal) < text.IndexOf("mdat", StringComparison.Ordinal));

        // And a copy of the copy is the copy.
        Assert.Equal(copy, AsOnADisc(copy));
    }

    // Its table says where each picture is, and one of them past the end.
    [Fact]
    public void One_whose_pictures_are_not_in_the_file_is_refused_before_anything_is_written()
    {
        byte[] copy = File.ReadAllBytes(Fixture("as-on-the-disc", "plain.mp4"));
        int places = Encoding.Latin1.GetString(copy).IndexOf("stco", StringComparison.Ordinal) + 12;

        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(copy.AsSpan(places), (uint)copy.Length - 1);

        using MemoryStream onto = new();
        Assert.StartsWith("That video is damaged", Assert.Throws<InvalidDataException>(() => AVideoForTheMenu.Write(new MemoryStream(copy), onto)).Message, StringComparison.Ordinal);
        Assert.Equal(0, onto.Length);
    }

    // Whatever is wrong with a file, it is read or it is refused, and never
    // more is written than was given and a table.
    [Theory]
    [InlineData("plain.mp4", 1)]
    [InlineData("order.mp4", 2)]
    [InlineData("camera.mov", 3)]
    public void A_damaged_one_is_read_or_refused_and_nothing_else(string name, int seed)
    {
        byte[] whole = File.ReadAllBytes(Fixture(name));
        int table = Encoding.Latin1.GetString(whole).IndexOf("moov", StringComparison.Ordinal);
        Random any = new(seed);
        int refused = 0;

        for (int round = 0; round < 3000; round++)
        {
            byte[] hurt = (byte[])whole.Clone();

            for (int each = any.Next(1, 5); each > 0; each--)
            {
                hurt[any.Next(table, whole.Length)] = (byte)(any.Next(3) == 0 ? 255 : any.Next(256));
            }

            try
            {
                Assert.InRange(AsOnADisc(hurt).Length, 1, (2 * whole.Length) + 5000);
            }
            catch (InvalidDataException)
            {
                refused++;
            }
        }

        Assert.InRange(refused, 100, 2900);
    }

    [Fact]
    public async Task On_a_disc_it_is_numbered_after_every_picture_and_its_copy_is_there()
    {
        MenuDesign design = new(Video: Fixture("camera.mov"), Pictures: [new DesignPicture(APicture("a.png"), 0, 0, 40, 40)]);
        PlannedDisc disc = new(1, [], 0);
        BuildContext context = new(
            new DiscProject("HARBOUR", [], new DiscOptions() with { Design = design }, null),
            new DiscLayout([disc], 1_000_000, false), disc, Path.Combine(_folder, "stage"), new WindowsStageWriter());

        await new CopyTheDesignStep(File.Exists, new WindowsImages()).Run(context, CancellationToken.None);

        Assert.Equal("design/2.mp4", design.AsADiscCarriesIt().Video);
        Assert.Equal(AsOnADisc(File.ReadAllBytes(Fixture("camera.mov"))), File.ReadAllBytes(Path.Combine(context.On("AUTORUN"), "design", "2.mp4")));
    }

    [Fact]
    public void One_damaged_since_it_was_chosen_leaves_nothing_on_the_disc()
    {
        string bad = Path.Combine(_folder, "bad.mp4"), onto = Path.Combine(_folder, "1.mp4");
        File.WriteAllText(bad, "not any more");

        Assert.False(new WindowsStageWriter().WriteAVideo(bad, onto));
        Assert.False(File.Exists(onto));
    }

    // ------------------------------------------------- in a design, a look and a page

    [Fact]
    public void A_design_keeps_it_needs_the_newest_version_for_it_and_takes_nothing_else_as_one()
    {
        MenuDesign design = new(Video: @"C:\films\sea.mp4");

        Assert.Equal(design.Tidied(), MenuDesign.Read(design.Written()));
        Assert.Equal(6, design.TheFormatItNeeds);
        Assert.NotNull(design.Tidied().OrNothingWhenPlain());
        Assert.NotEqual(design, new MenuDesign(Video: @"C:\films\lake.mp4"));
        Assert.Null(new MenuDesign(Video: @"C:\films\sea.exe").Tidied().Video);
        Assert.Null(new MenuDesign(Video: @"C:\films\a""b.mp4").Tidied().Video);
        Assert.DoesNotContain("video", new MenuDesign(Rounded: 5).Written(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("C:/films/sea.mp4", true)]
    [InlineData("C:/films/SEA.MOV", true)]
    [InlineData("C:/films/sea.m4v", true)]
    [InlineData("C:/films/sea.png", false)]
    [InlineData("C:/films/sea.mp4.exe", false)]
    public void The_page_and_the_app_take_the_same_names(string name, bool taken)
    {
        Assert.Equal(taken ? name : "", Ask("theDesignOf({ design: { video: '" + name + "' } }, true).video"));
        Assert.Equal(taken ? name : null, new MenuDesign(Video: name).Tidied().Video);
        Assert.Contains(taken ? "\"format\": 6" : "\"format\": 1", Ask("theDesignWritten({ video: aVideoOfTheDesign('" + name + "', true) })"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_look_carries_the_copy_and_gives_it_back()
    {
        string file = Path.Combine(_folder, "a.dwlook");
        LooksAsFiles looks = new(new WindowsImages());

        Assert.Null(looks.Keep(new AKeptLook(Design: new MenuDesign(Video: Fixture("camera.mov"))), file));

        AKeptLook back = Assert.IsType<Outcome<AKeptLook>.Ok>(looks.Use(file, Path.Combine(_folder, "used"))).Value;

        Assert.Equal(AsOnADisc(File.ReadAllBytes(Fixture("camera.mov"))), File.ReadAllBytes(back.Design!.Video!));
    }

    [Fact]
    public void A_look_with_one_the_menu_cannot_play_is_not_kept_and_says_so()
    {
        Refusal said = new LooksAsFiles(new WindowsImages()).Keep(new AKeptLook(Design: new MenuDesign(Video: Fixture("h265.mp4"))), Path.Combine(_folder, "a.dwlook"))!;

        Assert.StartsWith("That video is H.265 (HEVC)", said.Because, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("camera.mov", "1.mp4", null)]
    [InlineData("h265.mp4", "1.no", "That video is H.265 (HEVC), and the menu can only play H.264")]
    [InlineData("gone.mp4", "1.no", "That video is not where it was chosen from")]
    public void The_page_is_handed_a_copy_or_told_why_not(string name, string answer, string? why)
    {
        string page = Path.Combine(_folder, "AUTORUN"), asked = Path.Combine(page, PicturesThePageAsksFor.AskedFolder), given = Path.Combine(_folder, name);
        Directory.CreateDirectory(asked);

        if (name != "gone.mp4")
        {
            File.Copy(Fixture(name), given);
        }

        File.WriteAllText(Path.Combine(asked, "1.txt"), given, Encoding.Unicode);
        new PicturesThePageAsksFor(new WindowsImages()).Answer(page);

        string got = Assert.Single(Directory.GetFiles(Path.Combine(page, PicturesThePageAsksFor.CheckedFolder)));
        Assert.Equal(answer, Path.GetFileName(got));

        if (why is null)
        {
            Assert.Equal(AsOnADisc(File.ReadAllBytes(given)), File.ReadAllBytes(got));
        }
        else
        {
            Assert.Equal(why, File.ReadAllText(got));
        }
    }

    [Fact]
    public void A_template_brings_its_video_from_beside_it_and_a_part_does_not()
    {
        Assert.Equal(
            "C:/kept\\sea.mp4 none none",
            Ask("(function () { function v(kind, name) { return aDesignWithAPart({ pictures: [] }, { kind: kind, video: name, rounded: 5, border: 'b.png' }, 'C:/kept').design.video || 'none'; } return v('template', 'sea.mp4') + ' ' + v('border', 'sea.mp4') + ' ' + v('template', '..\\\\sea.mp4'); }())"));
        Assert.True(ATemplateFile.IsAVideoBesideIt("sea.mp4"));
        Assert.False(ATemplateFile.IsAVideoBesideIt(@"..\sea.mp4"));
        Assert.False(ATemplateFile.IsAVideoBesideIt("sea.png"));
    }

    // ------------------------------------------------- what the menu does with it

    [Theory]
    [InlineData(1920, 1080, "-47 0 854 480")]
    [InlineData(1520, 960, "0 0 760 480")]
    [InlineData(1080, 1920, "0 -436 760 1352")]
    [InlineData(0, 0, "0 0 760 480")]
    public void It_covers_the_menu_in_its_own_shape(int wide, int high, string at) =>
        Assert.Equal(at, Ask($"(function () {{ var b = howAVideoCovers({wide}, {high}); return [b.left, b.top, b.width, b.height].join(' '); }}())"));

    [Fact]
    public void It_is_seen_once_it_plays_rests_out_of_sight_and_lets_the_drive_go()
    {
        Assert.Equal(
            "hidden playing | visible playing | visible paused | visible playing | gone hidden | hidden playing | visible playing | gone hidden",
            Ask("(function () { var out = []; function say() { out.push(seen()); }"
                + " playTheVideoBehind('a.mp4'); say(); video().onplaying(); say();"
                + " window.screenLeft = -32000; lookAfterTheVideo(); say(); window.screenLeft = 0; lookAfterTheVideo(); say();"
                + " restoring.installing = true; lookAfterTheVideo(); say(); restoring.installing = false; lookAfterTheVideo(); say(); video().onplaying(); say();"
                + " playTheVideoBehind(''); say(); return out.join(' | '); }())"));
    }

    [Theory]
    [InlineData("restoring.busy = true")]
    [InlineData("restoring.installing = true")]
    [InlineData("restoring.wanting = 2")]
    [InlineData("checking = true")]
    public void Whatever_wants_the_drive_gets_it(string wanted) =>
        Assert.Equal("gone hidden", Ask("(function () { playTheVideoBehind('a.mp4'); video().onplaying(); " + wanted + "; lookAfterTheVideo(); return seen(); }())"));

    [Fact]
    public void One_that_will_not_play_leaves_the_background_and_is_not_tried_over_and_over()
    {
        Assert.Equal(
            "gone hidden, made 1, then made 2",
            Ask("(function () { playTheVideoBehind('a.mp4'); video().onerror(); lookAfterTheVideo(); lookAfterTheVideo(); playTheVideoBehind('a.mp4'); var was = seen() + ', made ' + made;"
                + " playTheVideoBehind('b.mp4'); return was + ', then made ' + made; }())"));
    }

    [Fact]
    public void Worn_again_and_again_it_goes_on_and_is_silent_and_has_one_timer()
    {
        Assert.Equal(
            "1 1 true 0 true",
            Ask("(function () { for (var at = 0; at < 5; at++) { playTheVideoBehind('a.mp4'); } return made + ' ' + timers + ' ' + video().muted + ' ' + video().volume + ' ' + video().loop; }())"));
    }

    // ------------------------------------------------- helpers

    private string APicture(string name)
    {
        string path = Path.Combine(_folder, name);

        using System.Drawing.Bitmap one = new(8, 8);
        one.Save(path);

        return path;
    }

    private const string APage = """
        var made = 0, timers = 0, restoring = { busy: false, installing: false, wanting: 0 }, checking = false;
        window = { screenLeft: 0, setInterval: function () { timers++; return timers; } };
        function thing() {
            var it = { style: {}, paused: true, children: [], firstChild: null };
            it.appendChild = function (child) { it.children.push(child); it.firstChild = it.children[0]; };
            it.removeChild = function () { it.children.shift(); it.firstChild = it.children[0] || null; };
            it.insertBefore = function (child) { things[child.id] = child; };
            it.play = function () { it.paused = false; }; it.pause = function () { it.paused = true; };
            it.load = function () {}; it.removeAttribute = function () {}; it.setAttribute = function () {};
            return it;
        }
        var things = { stage: thing(), pictures: thing() };
        document = { getElementById: function (id) { return things[id] || null; }, createElement: function (what) { if (what === "video") { made++; } return thing(); } };
        function video() { return things.videoUnder.firstChild; }
        function seen() { return (video() ? things.videoUnder.style.visibility + (video().paused ? " paused" : " playing") : "gone " + things.videoUnder.style.visibility); }
        """;

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n  <script language=\"JScript\" src=\"behind.js\" />\n"
                + "  <script language=\"JScript\">\n    " + APage + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);
        string output = WaitingForAScript.WhatItSaid(running, 30_000);
        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
