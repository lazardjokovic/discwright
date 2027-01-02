using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// Four discs made the way the window makes them, every file they come out
/// with compared, byte for byte, with what they came out with before.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What this is for.</strong> The split of <see cref="MakeADisc"/>
/// into one part per area, decided on 9 December 2026, moves code that every
/// disc goes through and is meant to change nothing about any of them. The
/// rest of the suite asks whether each thing is right; this asks whether
/// anything at all is different. A move that is right in every way the other
/// tests look at, and still changes one byte of one menu, fails here.
/// </para>
/// <para>
/// <strong>How it works.</strong> Each disc is made by driving the screen as
/// the window does: games added, one renamed, one moved, a look chosen from
/// the screen's own lists, pictures, music and a manual picked, a design
/// taken back from the editor. Then it is built for real, by the real builder
/// onto the real disk, and every file under the output folder is listed with
/// its size and its SHA-256. That list is compared with the one kept in
/// <c>tests/fixtures/the-discs-as-they-come-out</c>.
/// </para>
/// <para>
/// The only thing that differs from one run to the next is where the run
/// happens, so the folder it runs in is written as <c>«here»</c> in every
/// text file before it is hashed. The clock the project file is stamped with
/// is fixed and the version is left out.
/// </para>
/// <para>
/// <strong>When a change is meant to change a disc,</strong> run the suite
/// once with <c>DISCWRIGHT_WRITE_THE_DISCS=1</c>. The lists are written again,
/// this test fails to say so, and the change to them is in the diff to be
/// read before it is committed, line by line, like any other change.
/// </para>
/// </remarks>
public sealed class TheDiscsAsTheyComeOut : IDisposable
{
    private static readonly DateTimeOffset Then = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private const long Overhead = 2L * 1024 * 1024;

    private readonly string _root = Path.Combine(Path.GetTempPath(), "dw-come-out-" + Guid.NewGuid().ToString("N")[..8]);

    private readonly TheImagesAskedFor _images = new();

    public TheDiscsAsTheyComeOut() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
            // Left for the temp folder's own tidying. Not worth failing a run over.
        }
    }

    public static TheoryData<string> EveryDisc() =>
        ["one game as it comes", "three games dressed", "a set of two discs", "game files to play"];

    [Theory]
    [MemberData(nameof(EveryDisc))]
    public async Task Comes_out_exactly_as_it_did(string disc)
    {
        // The lists were written in English. A size on a disc's own list of
        // its games is 1,5 GB in German, as it should be.
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");

        MakeADisc screen = TheScreen();

        switch (disc)
        {
            case "one game as it comes": OneGameAsItComes(screen); break;
            case "three games dressed": ThreeGamesDressed(screen); break;
            case "a set of two discs": ASetOfTwoDiscs(screen); break;
            default: GameFilesToPlay(screen); break;
        }

        await screen.Building.MakeIt();

        Assert.True(screen.Work.ItWentWrong is null, $"The disc \"{disc}\" was not made: {screen.Work.ItWentWrong?.Headline} {screen.Work.ItWentWrong?.Because}");
        Assert.NotNull(screen.Building.Made);

        string file = Repository.File("tests", "fixtures", "the-discs-as-they-come-out", disc + ".txt");
        string now = WhatCameOut(disc, File.Exists(file) ? File.ReadAllLines(file) : []);

        if (Environment.GetEnvironmentVariable("DISCWRIGHT_WRITE_THE_DISCS") == "1")
        {
            File.WriteAllText(file, now, new UTF8Encoding(false));
            Assert.Fail($"Written again: {file}. Read what changed in it before committing it.");
        }

        string before = File.Exists(file) ? File.ReadAllText(file) : "(nothing kept yet)";

        Assert.True(
            before.ReplaceLineEndings() == now.ReplaceLineEndings(),
            $"The disc \"{disc}\" no longer comes out as it did. What is different, before and now:"
                + Environment.NewLine + Differences(before, now));
    }

    [Fact]
    public async Task Left_to_its_own_clock_a_set_says_the_time_here_and_the_project_says_it_in_UTC()
    {
        // The app gives the builder no clock, so this is the time every real
        // disc carries. The set file is read by a person and says the time
        // where they are; the project file says UTC and says so in its name.
        // On a machine whose time is UTC the two are the same and this cannot
        // tell them apart, which is CI; it can on any other.
        MakeADisc screen = TheScreen(clock: null);
        ASetOfTwoDiscs(screen);

        await screen.Building.MakeIt();

        Assert.True(screen.Work.ItWentWrong is null, screen.Work.ItWentWrong?.Headline);

        string set = File.ReadAllText(APath.Combine(_root, "out", "disc D1", "Disc set.txt"));
        string project = File.ReadAllText(APath.Combine(_root, "out", "discproject.json"));

        DateTime written = DateTime.ParseExact(
            System.Text.RegularExpressions.Regex.Match(set, @"Written +(\d{4}-\d\d-\d\d \d\d:\d\d)").Groups[1].Value,
            "yyyy-MM-dd HH:mm",
            CultureInfo.InvariantCulture);
        DateTime saved = DateTime.ParseExact(
            System.Text.RegularExpressions.Regex.Match(project, @"""SavedUtc"": ""([^""]+)""").Groups[1].Value,
            "s",
            CultureInfo.InvariantCulture);

        Assert.InRange((DateTime.Now - written).TotalMinutes, -1, 2);
        Assert.InRange((DateTime.UtcNow - saved).TotalMinutes, -1, 2);
    }

    [Fact]
    public void The_text_files_are_read_without_where_they_were_made()
    {
        // The guard on the one thing this test changes before hashing: the
        // folder the run happens in, in each of the three ways a file can
        // spell it, and nothing else.
        string here = @"C:\Temp\dw-come-out-1234";
        string text = @"{ ""out"": ""C:\\Temp\\dw-come-out-1234\\out"", ""in"": ""C:\Temp\dw-come-out-1234\src"", ""web"": ""C:/Temp/dw-come-out-1234/x"", ""kept"": ""C:\\Temp\\other"" }";

        Assert.Equal(
            @"{ ""out"": ""«here»\\out"", ""in"": ""«here»\src"", ""web"": ""«here»/x"", ""kept"": ""C:\\Temp\\other"" }",
            WithoutHere(text, here, "«here»"));
    }

    // ------------------------------------------------------------ the four discs

    /// <summary>One game, nothing chosen: the disc most people make.</summary>
    private void OneGameAsItComes(MakeADisc screen)
    {
        screen.Medium = ADisc(8 * 1024 * 1024);
        screen.Adding.Add(AGogGame("Emberfall", 40_000));
        screen.Label = "EMBERFALL";
    }

    /// <summary>
    /// Three games, an add-on, a rename, a move, and every choice of the look,
    /// the artwork and the extras away from where it starts.
    /// </summary>
    private void ThreeGamesDressed(MakeADisc screen)
    {
        screen.Medium = ADisc(8 * 1024 * 1024);
        screen.Adding.Add(
            AGogGame("Emberfall", 40_000),
            [new LeftBehind(new ListedFile("patch_emberfall_1.0_to_1.1.exe", 3_000), LeftBehindKind.LooksLikeAnAddOn)]);
        File.WriteAllBytes(APath.Combine(_root, "src", "Emberfall", "patch_emberfall_1.0_to_1.1.exe"), Filler(3_000, 7));
        screen.Adding.Add(AGogGame("Lanternhold", 30_000));
        screen.Adding.Add(AGogGame("Tidewake", 20_000));
        screen.Label = "THREE TALES";

        AThingOnTheDisc tidewake = Row(screen, "Tidewake");
        screen.Renaming.BeginRenaming(tidewake);
        screen.Renaming.FinishRenaming(tidewake, "Tidewake: Harbour Edition");

        screen.WhatIsSelected = Row(screen, "Lanternhold");
        screen.Order.MoveTheGame(-1);

        screen.Look.ListOnTheLeft = true;
        screen.Look.CornerAtTheBottom = true;
        screen.Look.OpenTheDiscButton = true;
        screen.Look.MenuHeading = "Three Tales";
        screen.Look.MenuWithoutAFrame = true;
        screen.Look.MenuInkText = "#E8C070";
        screen.Look.TheMenusFont = screen.Look.TheMenusFonts.First(each => each.Which == MenuFont.Georgia);
        screen.Look.TheMenusTextSize = screen.Look.TheMenusTextSizes.First(each => each.Which == MenuTextSize.Larger);
        screen.Look.TheMenusColumnWidth = screen.Look.TheMenusColumnWidths.First(each => each.Which == MenuColumnWidth.Wider);
        screen.Look.TheSmallButtonsShape = screen.Look.TheSmallButtonsShapes.First(each => each.Which == MenuButtonShape.Round);
        screen.Look.TheSmallButtonsBacking = screen.Look.TheSmallButtonsBackings.First(each => each.Which == MenuButtonBacking.SeeThrough);
        screen.Look.TheMusicsLoudness = screen.Look.TheMenusLoudnesses.First(each => each.Which == MenuLoudness.Quieter);
        screen.Look.TheSoundsLoudness = screen.Look.TheMenusLoudnesses.First(each => each.Which == MenuLoudness.Louder);

        screen.Artwork.DiscIcon = Fixture("icon.png");
        screen.Artwork.Background = Fixture("background.png");
        screen.Artwork.BackgroundColourText = "#101830";
        screen.Artwork.Cover = Fixture("background.png");
        screen.Artwork.DiscFace = Fixture("icon.png");

        screen.MusicAndExtras.Manual = Fixture("manual.pdf");
        screen.Look.DiscManualAsASmallButton = true;
        screen.MusicAndExtras.Music = Fixture("music.mp3");
        screen.MusicAndExtras.MoveSound = Fixture("move.wav");
        screen.MusicAndExtras.PressSound = Fixture("press.wav");

        // What the editor writes when the heading and the list are given
        // boxes of their own.
        screen.TakeTheDesign(
            """{ "format": 1, "heading": { "left": 420, "top": 40, "width": 300 }, "list": { "left": 420, "top": 120, "width": 240, "height": 260 } }""");
    }

    /// <summary>
    /// Two games too big for one disc, one of them bigger than any disc: a
    /// set, each disc with its own menu, and one installer cut between discs
    /// to be joined back together on the other side.
    /// </summary>
    private void ASetOfTwoDiscs(MakeADisc screen)
    {
        screen.Medium = ADisc(3 * 1024 * 1024);
        screen.CutFiles = true;
        screen.Adding.Add(AGogGame("Emberfall", 4 * 1024 * 1024));
        screen.Adding.Add(AGogGame("Lanternhold", 1024 * 1024));
        screen.Label = "TWO DISCS";
    }

    /// <summary>A folder of game files with a program to run: Play from disc and no Install.</summary>
    private void GameFilesToPlay(MakeADisc screen)
    {
        string folder = APath.Combine(_root, "src", "Harbour Tales");
        Directory.CreateDirectory(APath.Combine(folder, "data"));
        File.WriteAllBytes(APath.Combine(folder, "harbour.exe"), Filler(12_000, 3));
        File.WriteAllBytes(APath.Combine(folder, "data", "harbour.pak"), Filler(30_000, 5));

        ListedFile[] listed = [new("harbour.exe", 12_000), new(APath.Combine("data", "harbour.pak"), 30_000)];

        screen.Medium = ADisc(8 * 1024 * 1024);
        screen.Adding.Add(new GameFolder(folder, GameKind.FilesWithLauncher, "Harbour Tales", "Harbour Tales", null, listed, [listed[0]], null));
        screen.Label = "HARBOUR";
    }

    // ----------------------------------------------------------------- the making

    /// <summary>
    /// The screen over the real builder, the real disk and real pictures,
    /// with the clock fixed unless the test wants the builder's own.
    /// </summary>
    private MakeADisc TheScreen() => TheScreen(() => Then);

    private MakeADisc TheScreen(Func<DateTimeOffset>? clock)
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New(
            builder: new DiscBuilder(new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(), madeBy: "", now: clock),
            images: _images,
            disk: new WindowsFileSystem(),
            pictures: new WindowsImages(),
            hasher: new Sha256Hasher());

        screen.OutputFolder = APath.Combine(_root, "out");
        return screen;
    }

    private static Medium ADisc(long room) => new("TEST", "a test disc", Overhead + room);

    /// <summary>A GOG download of one installer of that many bytes, as real files.</summary>
    private GameFolder AGogGame(string name, int bytes)
    {
        string folder = APath.Combine(_root, "src", name);
        string installer = "setup_" + name.ToLowerInvariant() + ".exe";
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(APath.Combine(folder, installer), Filler(bytes, name.Length));

        ListedFile file = new(installer, bytes);
        return new GameFolder(folder, GameKind.GogInstaller, name, name, file, [file], [], null);
    }

    private static AThingOnTheDisc Row(MakeADisc screen, string name) =>
        screen.WhatGoesOnIt.First(row => row.Name == name);

    /// <summary>Bytes that differ from game to game, the same on every run.</summary>
    private static byte[] Filler(int bytes, int seed)
    {
        byte[] filled = new byte[bytes];

        for (int at = 0; at < bytes; at++)
        {
            filled[at] = (byte)((at * 31) + seed);
        }

        return filled;
    }

    private static string Fixture(string name) => Repository.File("tests", "fixtures", "the-discs-as-they-come-out", name);

    // --------------------------------------------------------------- the reading

    /// <summary>
    /// Every file under the output folder, with its size and hash, and every
    /// image the builder asked for, as one list in a stable order.
    /// </summary>
    private string WhatCameOut(string disc, string[] before)
    {
        string output = APath.Combine(_root, "out");
        Dictionary<string, string> sums = TheSumsOfWhatLinuxDraws(output, before);
        StringBuilder said = new();

        said.AppendLine(CultureInfo.InvariantCulture, $"# {disc}: every file as it came out, its size, and its SHA-256.");
        said.AppendLine("# Written by TheDiscsAsTheyComeOut. Read the change before committing one.");

        foreach (string file in Directory.GetFiles(output, "*", SearchOption.AllDirectories).OrderBy(file => OnTheList(output, file), StringComparer.Ordinal))
        {
            byte[] bytes = WithSums(Read(file), sums);
            string where = OnTheList(output, file);

            said.AppendLine(CultureInfo.InvariantCulture, $"{where}\t{bytes.Length}\t{sums.GetValueOrDefault(Sum(bytes), Sum(bytes))}");
        }

        foreach (string image in _images.AskedFor)
        {
            said.AppendLine(CultureInfo.InvariantCulture, $"image asked for: {WithoutWhere(image)}");
        }

        // The two files that say in words what was chosen, written out whole,
        // so that a disc that changes says which choice changed rather than
        // only that a hash did.
        foreach (string file in Directory.GetFiles(output, "*", SearchOption.AllDirectories)
            .Where(file => Path.GetFileName(file) is "discproject.json" or "autorun.inf")
            .OrderBy(file => OnTheList(output, file), StringComparer.Ordinal))
        {
            said.AppendLine(CultureInfo.InvariantCulture, $"--- {OnTheList(output, file)}, in full:");
            said.AppendLine(Encoding.UTF8.GetString(Read(file)).TrimStart('﻿').ReplaceLineEndings().TrimEnd());
        }

        return said.ToString();
    }

    private static string Sum(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>
    /// The icon drawn from a picture, by its sum and the sum Windows' one has.
    /// The only file of these discs a Linux one may differ in, because two
    /// programs never smooth a picture quite alike. Everything else is held
    /// to the byte, the list of checksums too once this one sum is exchanged.
    /// </summary>
    private Dictionary<string, string> TheSumsOfWhatLinuxDraws(string output, string[] before)
    {
        Dictionary<string, string> sums = [];

        if (!APath.IsFromLinux(_root))
        {
            return sums;
        }

        foreach (string line in before.Where(line => line.Contains(".ico\t", StringComparison.Ordinal) && !line.Contains(@"AUTORUN\menu.ico", StringComparison.Ordinal)))
        {
            string[] said = line.Split('\t');
            string here = APath.Combine(output, said[0]);

            if (File.Exists(here))
            {
                sums[Sum(File.ReadAllBytes(here))] = said[2];
            }
        }

        return sums;
    }

    private static byte[] WithSums(byte[] bytes, Dictionary<string, string> sums)
    {
        // Letter for letter, a byte each, so nothing else can move.
        string text = Encoding.Latin1.GetString(bytes);

        return sums.Any(each => text.Contains(each.Key, StringComparison.Ordinal))
            ? Encoding.Latin1.GetBytes(sums.Aggregate(text, (now, each) => now.Replace(each.Key, each.Value, StringComparison.Ordinal)))
            : bytes;
    }

    /// <summary>Where a file is, as the lists have it: with Windows' slashes, whichever system made it.</summary>
    private static string OnTheList(string output, string file) => Path.GetRelativePath(output, file).Replace('/', '\\');

    /// <summary>A file's bytes, with where it was made taken out if it is text.</summary>
    private byte[] Read(string file)
    {
        byte[] bytes = File.ReadAllBytes(file);

        if (!IsText(file))
        {
            return bytes;
        }

        // Read and written back in the same encoding, so that only the
        // folder changes. A file with a byte-order mark keeps it.
        Encoding encoding = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble) ? new UTF8Encoding(true) : new UTF8Encoding(false);
        string text = encoding.GetString(bytes);
        string without = WithoutWhere(text);

        // The project names the files somebody chose, and on Linux those
        // places have that system's slashes. The lists have Windows' ones.
        if (APath.IsFromLinux(_root))
        {
            without = System.Text.RegularExpressions.Regex.Replace(
                without, "(?<=«(here|repo)»)/[^\"]*", place => place.Value.Replace("/", @"\\", StringComparison.Ordinal));
        }

        return without == text ? bytes : [.. encoding.GetPreamble(), .. encoding.GetBytes(without.TrimStart('\uFEFF'))];
    }

    private static bool IsText(string file) =>
        Path.GetExtension(file).ToLowerInvariant() is ".json" or ".inf" or ".hta" or ".js" or ".txt" or ".html" or ".css" or ".sha256" or ".xml";

    /// <summary>
    /// The two folders that differ from machine to machine, the one the run
    /// happens in and the checkout the pictures are picked from, as
    /// <c>«here»</c> and <c>«repo»</c>. The run's folder goes first: it is
    /// in the temp folder, never inside the checkout, so neither swallows
    /// the other.
    /// </summary>
    private string WithoutWhere(string text) => WithoutHere(WithoutHere(text, _root, "«here»"), Repository.Root(), "«repo»");

    /// <summary>One folder, however a file spells it, as the marker given.</summary>
    private static string WithoutHere(string text, string here, string marker) =>
        text.Replace(here.Replace(@"\", @"\\", StringComparison.Ordinal), marker, StringComparison.OrdinalIgnoreCase)
            .Replace(here, marker, StringComparison.OrdinalIgnoreCase)
            .Replace(here.Replace('\\', '/'), marker, StringComparison.OrdinalIgnoreCase);

    /// <summary>The lines only one side has, each marked with the side it is on.</summary>
    private static string Differences(string before, string now)
    {
        string[] was = before.ReplaceLineEndings().Split(Environment.NewLine);
        string[] @is = now.ReplaceLineEndings().Split(Environment.NewLine);

        return string.Join(
            Environment.NewLine,
            [.. was.Except(@is).Select(line => "before: " + line), .. @is.Except(was).Select(line => "now:    " + line)]);
    }

    /// <summary>
    /// Makes no image, and keeps what it was asked for: the label, the disc's
    /// place in its set, and whether the older file systems were wanted. The
    /// image itself is the imaging code's to test, with its own tests.
    /// </summary>
    private sealed class TheImagesAskedFor : IMakeImages
    {
        internal List<string> AskedFor { get; } = [];

        public Task<Outcome<MadeImage>> Make(
            string stagedFolder,
            string imagePath,
            string label,
            bool wantsLegacyFileSystems,
            int discNumber,
            int ofDiscs,
            IProgress<ImageProgress>? progress,
            CancellationToken ct)
        {
            AskedFor.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{Path.GetFileName(stagedFolder)} as {Path.GetFileName(imagePath)}, labelled {label}, disc {discNumber} of {ofDiscs}, older file systems {(wantsLegacyFileSystems ? "on" : "off")}"));

            return Task.FromResult<Outcome<MadeImage>>(new MadeImage(imagePath, 0, null));
        }
    }
}
