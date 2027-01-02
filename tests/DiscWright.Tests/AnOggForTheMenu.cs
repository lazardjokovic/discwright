using System.Buffers.Binary;

using DiscWright.Core;
using DiscWright.Imaging;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// An OGG chosen for the menu, which Windows cannot play: it is written as a
/// WAV on its way to the disc. discwright#98.
/// </summary>
/// <remarks>
/// The sounds in <c>tests/fixtures/sounds</c> are tones and noise made for
/// this, and each WAV beside one is what ffmpeg makes of it, as long as the
/// file says it is: ffmpeg leaves the filling of the last block on one this
/// short. Forty more, of
/// every rate and every quality, and a four minute song were held against
/// ffmpeg the same way on 31 December 2026, and 90,000 damaged ones were read
/// or refused without anything else happening.
/// </remarks>
public sealed class AnOggForTheMenu : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dwogg").FullName;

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

    private static string Fixture(string name) => Repository.File("tests", "fixtures", "sounds", name);

    private static byte[] AsAWave(byte[] ogg)
    {
        using MemoryStream wave = new();
        OggAsAWave.Write(new MemoryStream(ogg), wave);
        return wave.ToArray();
    }

    private static short[] Samples(byte[] wave) =>
        [.. Enumerable.Range(0, (wave.Length - 44) / 2).Select(each => BinaryPrimitives.ReadInt16LittleEndian(wave.AsSpan(44 + (each * 2))))];

    [Theory]
    [InlineData("two-channels")]
    [InlineData("one-channel")]
    public void It_sounds_as_another_program_makes_it_sound(string name)
    {
        byte[] theirs = File.ReadAllBytes(Fixture(name + ".wav"));
        byte[] ours = AsAWave(File.ReadAllBytes(Fixture(name + ".ogg")));

        // The head to the byte: the rate, the channels and how long it is.
        Assert.Equal(theirs[..44], ours[..44]);
        Assert.Equal(theirs.Length, ours.Length);

        short[] made = Samples(ours);
        short[] meant = Samples(theirs);

        // Not a file of silence held against another.
        Assert.True(meant.Max() > 8000);

        // One step is rounding. Two is a mistake.
        Assert.All(made.Zip(meant), pair => Assert.InRange(pair.First - pair.Second, -1, 1));
    }

    [Fact]
    public void More_than_two_channels_are_mixed_down_to_two()
    {
        byte[] wave = AsAWave(File.ReadAllBytes(Fixture("six-channels.ogg")));

        Assert.Equal(2, BinaryPrimitives.ReadInt16LittleEndian(wave.AsSpan(22)));
        Assert.Equal(22050, BinaryPrimitives.ReadInt32LittleEndian(wave.AsSpan(24)));
        Assert.InRange((wave.Length - 44) / 4 / 22050.0, 0.19, 0.22);
        Assert.InRange(Samples(wave).Max(), (short)3000, short.MaxValue);
    }

    [Fact]
    public void One_sound_after_another_in_a_file_is_all_of_it()
    {
        byte[] one = File.ReadAllBytes(Fixture("two-channels.ogg"));
        byte[] alone = AsAWave(one);
        byte[] both = AsAWave([.. one, .. one]);

        Assert.Equal([.. alone[44..], .. alone[44..]], both[44..]);
        Assert.Equal(both.Length, OggAsAWave.HowBig(new MemoryStream([.. one, .. one])));

        // Each sound has a number of its own, which is how two joined really are.
        byte[] another = (byte[])one.Clone();

        for (int at = 0; at < another.Length - 4; at++)
        {
            if (another.AsSpan(at).StartsWith("OggS"u8))
            {
                another[at + 14] ^= 0x5A;
            }
        }

        SumAgain(another);
        Assert.Equal(both, AsAWave([.. one, .. another]));

        // Another kind after it is not run on at the wrong speed.
        Assert.Equal(alone, AsAWave([.. one, .. File.ReadAllBytes(Fixture("one-channel.ogg"))]));
    }

    [Theory]
    [InlineData("two-channels.ogg")]
    [InlineData("one-channel.ogg")]
    [InlineData("six-channels.ogg")]
    public void How_big_it_will_be_is_known_without_unpacking_it(string name)
    {
        byte[] ogg = File.ReadAllBytes(Fixture(name));

        Assert.Equal(AsAWave(ogg).Length, OggAsAWave.HowBig(new MemoryStream(ogg)));
        Assert.Equal(AsAWave(ogg).Length, SoundsOnDisk.HowBigAsAWave(Fixture(name)));
    }

    [Fact]
    public void What_is_not_one_is_refused_with_why()
    {
        static string Why(byte[] held)
        {
            string asked = Assert.Throws<InvalidDataException>(() => { OggAsAWave.HowBig(new MemoryStream(held)); }).Message;
            Assert.Equal(asked, Assert.Throws<InvalidDataException>(() => { AsAWave(held); }).Message);
            return asked;
        }

        Assert.Contains("Opus", Why(File.ReadAllBytes(Fixture("opus.ogg"))), StringComparison.Ordinal);
        Assert.Equal("There is no sound in it.", Why([]));
        Assert.Equal("There is no sound in it.", Why([.. "ID3"u8, 3, 0, 0, 0, 0, 0, 9]));

        // Cut off before the books are whole.
        Assert.Equal("There is no sound in it.", Why(File.ReadAllBytes(Fixture("two-channels.ogg"))[..2000]));
    }

    [Fact]
    public void A_bad_spot_is_passed_over_and_the_rest_is_there()
    {
        byte[] ogg = File.ReadAllBytes(Fixture("two-channels.ogg"));
        byte[] first = (byte[])ogg.Clone();

        // In the last page, which holds the sound: its sum is wrong now, and
        // there is nothing left but the books.
        first[^40] ^= 0x55;
        Assert.Equal(44, AsAWave(first).Length);

        // The same twice over: the second is whole.
        Assert.Equal(AsAWave(ogg)[44..], AsAWave([.. first, .. ogg])[44..]);
    }

    /// <summary>Anything may be in a stranger's file. It is read, or it is refused, and nothing else.</summary>
    [Fact]
    public void A_damaged_one_is_read_or_refused_and_nothing_else()
    {
        byte[] whole = File.ReadAllBytes(Fixture("one-channel.ogg"));
        Random chance = new(20261231);
        int read = 0;
        int refused = 0;

        for (int each = 0; each < 400; each++)
        {
            byte[] held = (byte[])whole.Clone();

            for (int many = chance.Next(1, 8); many > 0; many--)
            {
                held[chance.Next(28, each % 2 == 0 ? 400 : held.Length)] = (byte)chance.Next(256);
            }

            SumAgain(held);

            try
            {
                AsAWave(held);
                read++;
            }
            catch (InvalidDataException)
            {
                refused++;
            }
        }

        // Both happened, or the sums were wrong and nothing was tried.
        Assert.True(read > 20 && refused > 20, $"{read} read and {refused} refused");
    }

    // Every page's sum made right again, or the damage never gets past it.
    private static void SumAgain(byte[] ogg)
    {
        for (int at = 0; at + 27 <= ogg.Length;)
        {
            if (!ogg.AsSpan(at).StartsWith("OggS"u8) || at + 27 + ogg[at + 26] > ogg.Length)
            {
                at++;
                continue;
            }

            int length = 27 + ogg[at + 26];

            foreach (byte piece in ogg.AsSpan(at + 27, ogg[at + 26]))
            {
                length += piece;
            }

            length = Math.Min(length, ogg.Length - at);
            ogg.AsSpan(at + 22, 4).Clear();
            uint sum = 0;

            foreach (byte each in ogg.AsSpan(at, length))
            {
                sum ^= (uint)each << 24;

                for (int bit = 0; bit < 8; bit++)
                {
                    sum = (sum & 0x80000000) != 0 ? (sum << 1) ^ 0x04C11DB7 : sum << 1;
                }
            }

            BinaryPrimitives.WriteUInt32LittleEndian(ogg.AsSpan(at + 22), sum);
            at += length;
        }
    }

    [Fact]
    public void It_takes_the_room_of_the_WAV_it_becomes_and_a_games_own_OGG_does_not()
    {
        List<string> asked = [];
        DiscProject project = AProject(new DiscExtras(MusicPath: @"C:\a\Tune.OGG", MoveSoundPath: @"C:\a\m.mp3", PressSoundPath: @"C:\a\p.ogg"));

        long with = DiscOverhead.For(project, path =>
        {
            asked.Add(path);
            return OggAsAWave.AskedAbout(path) is null ? 10 : 5000;
        });

        Assert.Equal([@"C:\a\Tune.OGG|", @"C:\a\m.mp3", @"C:\a\p.ogg|"], asked);
        Assert.Equal(10_010, with - DiscOverhead.For(AProject(null), _ => 0));

        // The window answers that question, and so does the build.
        Assert.Contains("OggAsAWave.AskedAbout(path) is string ogg", File.ReadAllText(Repository.File("src", "DiscWright.Staging", "HowBigAThingIs.cs")), StringComparison.Ordinal);
        Assert.Contains("OggAsAWave.AskedAbout(path) is string ogg", File.ReadAllText(Repository.File("src", "DiscWright.Staging", "DiscBuilder.cs")), StringComparison.Ordinal);
    }

    private DiscProject AProject(DiscExtras? extras) =>
        TheMainWindowWithoutAWindow.New().AsAProject() with { Label = "KEEP", Games = [AGame()], Extras = extras };

    private GameFolder AGame()
    {
        string folder = Path.Combine(_folder, "Keep");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "setup_keep_1.0_(1).exe"), new byte[4000]);
        return Assert.IsType<Outcome<GameFolder>.Ok>(GameFolders.InTheUsualOrder(new WindowsFileSystem(), new FileVersionFacts()).At(folder)).Value;
    }

    [Fact]
    public async Task On_a_real_disc_all_three_are_WAVs_the_menu_names()
    {
        string tune = Path.Combine(_folder, "Hornet's Theme.OGG");
        File.Copy(Fixture("two-channels.ogg"), tune);
        string @out = Path.Combine(_folder, "out");

        Outcome<BuiltDiscs> went = await ABuilder().Build(
            AProject(new DiscExtras(MusicPath: tune, MoveSoundPath: Fixture("one-channel.ogg"), PressSoundPath: Fixture("one-channel.wav"))),
            new Medium("TEST", "a test disc", 700L * 1024 * 1024), @out, null, CancellationToken.None);

        string menu = Path.Combine(Assert.Single(Assert.IsType<Outcome<BuiltDiscs>.Ok>(went).Value.Discs).Folder, "AUTORUN");

        Assert.Equal(["move.wav", "music.wav", "press.wav"], Directory.GetFiles(menu, "*.*").Select(Path.GetFileName).Where(name => name!.EndsWith(".wav", StringComparison.Ordinal) || name.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)).Order());
        Assert.Equal(AsAWave(File.ReadAllBytes(tune)), File.ReadAllBytes(Path.Combine(menu, "music.wav")));
        Assert.Equal(File.ReadAllBytes(Fixture("one-channel.wav")), File.ReadAllBytes(Path.Combine(menu, "press.wav")));

        string page = File.ReadAllText(Directory.GetFiles(menu, "*.hta").Single());

        Assert.Contains("music: \"AUTORUN/music.wav\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain(".ogg", page, StringComparison.OrdinalIgnoreCase);
    }

    private static DiscBuilder ABuilder() =>
        new(new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher());

    [Fact]
    public async Task One_that_cannot_be_read_is_refused_before_anything_is_written()
    {
        DiscProject project = AProject(new DiscExtras(PressSoundPath: Fixture("opus.ogg")));
        Medium medium = new("TEST", "a test disc", 700L * 1024 * 1024);
        string @out = Path.Combine(_folder, "out");

        Refusal built = Assert.IsType<Outcome<BuiltDiscs>.No>(await ABuilder().Build(project, medium, @out, null, CancellationToken.None)).Refusal;

        Assert.Equal("opus.ogg cannot be played by the menu", built.Headline);
        Assert.False(Directory.Exists(@out));

        string into = Path.Combine(Path.GetTempPath(), WhereAPreviewGoes.TheFolderTheyAllGoIn, "dwogg_" + Guid.NewGuid().ToString("N")[..8]);

        try
        {
            Assert.Equal(built.Headline, Assert.IsType<Outcome<IReadOnlyList<string>>.No>(
                new APreviewOfTheMenu(new WindowsStageWriter(), new WindowsImages()).Write(project, medium, path => 10, into)).Refusal.Headline);
        }
        finally
        {
            Directory.Delete(into, recursive: true);
        }

        // Where it is chosen, too, and only an OGG is looked into.
        Assert.Equal(built.Headline, SoundsOnDisk.WhatIsWrongWith(Fixture("opus.ogg"))!.Headline);
        Assert.Null(SoundsOnDisk.WhatIsWrongWith(Fixture("two-channels.ogg")));
        Assert.Null(SoundsOnDisk.WhatIsWrongWith(@"C:\not there\tune.mp3"));

        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));
        Assert.Equal(3, window.Split("SoundsOnDisk.WhatIsWrongWith);").Length - 1);
    }

    [Fact]
    public void A_build_that_is_stopped_gives_it_up()
    {
        WindowsStageWriter writer = new();
        writer.StopWhen(new CancellationToken(canceled: true));

        Assert.ThrowsAny<OperationCanceledException>(() => writer.WriteAsAWave(Fixture("two-channels.ogg"), Path.Combine(_folder, "music.wav")));
    }

    [Fact]
    public void A_look_with_one_says_it_needs_the_newest_DiscWright()
    {
        AKeptLook With(string sound) => new(Sounds: new ALooksSounds(Path.Combine(_folder, sound), null, null));

        // 2.5.0 would refuse the whole look over the file's name. It says
        // instead that a newer DiscWright made it.
        Assert.Contains("\"format\": 6", ALookFile.Write(With("a.ogg")).Text, StringComparison.Ordinal);
        Assert.Contains("\"format\": 1", ALookFile.Write(With("a.mp3")).Text, StringComparison.Ordinal);
    }
}
