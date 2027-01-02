using System.IO.Compression;
using System.Text;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;
using DiscWright.Tests;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>
/// An image read file by file, without the system opening it: the ones
/// DiscWright makes on Windows, and the ones it makes here.
/// </summary>
/// <remarks>
/// The two in <c>tests/fixtures/images</c> were made on Windows on 2 January
/// 2027 by the same code the app has there, one the way a disc is made now and
/// one with the older ways beside it. Each file in them holds its own name.
/// On Windows <c>AnImageFromWindowsReadOnLinux</c> holds the same reader
/// against Windows itself.
/// </remarks>
public sealed class ReadingAnImageOnLinux : IDisposable
{
    private readonly string _room = Directory.CreateTempSubdirectory("dw-read").FullName;

    public void Dispose() => Directory.Delete(_room, recursive: true);

    [Theory]
    [InlineData("from-windows")]
    [InlineData("from-windows-both-ways")]
    public void Every_file_of_an_image_made_on_Windows_is_read_whole(string kept)
    {
        using IOpenedImage opened = Opened(Kept(kept));

        Assert.Equal(66, opened.Files.Count);
        Assert.Contains(opened.Files, file => file.RelativePath == "Café Ω 雪.txt");
        Assert.Contains(opened.Files, file => file.RelativePath == "Game/one/two/three/deep.txt");
        Assert.Contains(opened.Files, file => file.RelativePath == "no ending");

        foreach (FileOnADisc file in opened.Files)
        {
            int times = file.RelativePath.StartsWith("nothing", StringComparison.Ordinal) ? 0
                : file.RelativePath.Contains("long as", StringComparison.Ordinal) ? 3000 : 1;
            string held = string.Concat(Enumerable.Repeat(file.RelativePath + "\n", times));

            Assert.Equal(held, Text(opened, file));
            Assert.Equal(Encoding.UTF8.GetByteCount(held), file.Bytes);
        }
    }

    [Fact]
    public async Task An_image_made_here_is_read_with_the_names_Windows_reads()
    {
        string stage = Path.Combine(_room, "disc");
        string[] names = ["autorun.inf", "empty.txt", "no ending", "Café Ω 雪.txt", "Game/a name that is longer than eight letters and three.bin", "Game/one/two/deep.txt",
            .. Enumerable.Range(0, 90).Select(each => $"menu/picture number {each:000}.png")];

        foreach (string name in names)
        {
            string full = Path.Combine(stage, name);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, name == "empty.txt" ? "" : name);
        }

        string image = Path.Combine(_room, "made here.iso");
        Assert.IsType<Outcome<MadeImage>.Ok>(await new XorrisoImageMaker(new WindowsFileSystem(), new RunningPrograms())
            .Make(stage, image, "MADE HERE", false, 1, 1, null, default));

        using IOpenedImage opened = Opened(image);

        Assert.Equal(names.Order(StringComparer.Ordinal), opened.Files.Select(file => file.RelativePath));
        Assert.All(opened.Files, file => Assert.Equal(file.RelativePath == "empty.txt" ? "" : file.RelativePath, Text(opened, file)));
    }

    /// <summary>A file over 4 GB is several entries on an image, and one on Windows' may have a part that was never written.</summary>
    [Fact]
    public void A_file_in_several_pieces_is_read_as_one()
    {
        string image = Path.Combine(_room, "pieces");
        File.WriteAllText(image, "xxONExxTWO?");
        AFileInAnImage file = new("big.bin", 8, [new(2, 3), new(null, 2), new(7, 4)]);

        using MemoryStream came = new();
        using (AFileInAnImageStream stream = new(File.OpenRead(image), file))
        {
            Assert.Equal(8, stream.Length);
            stream.CopyTo(came, 2);
        }

        // The last piece is longer than the file, which ends where it says.
        Assert.Equal("ONE\0\0TWO", Encoding.ASCII.GetString(came.ToArray()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(600_000)]
    [InlineData(2_000_000)]
    public void What_is_not_an_image_is_refused_in_a_sentence(int bytes)
    {
        string image = Path.Combine(_room, "not one.iso");
        File.WriteAllBytes(image, new byte[bytes]);

        Refusal why = Assert.IsType<Outcome<IOpenedImage>.No>(new ImagesReadHere().Open(image)).Refusal;

        Assert.Equal("not one.iso could not be opened", why.Headline);
    }

    [Fact]
    public void An_image_that_is_gone_is_refused_too() =>
        Assert.IsType<Outcome<IOpenedImage>.No>(new ImagesReadHere().Open(Path.Combine(_room, "gone.iso")));

    [Fact]
    public void The_older_way_is_read_when_it_is_the_only_one()
    {
        using IOpenedImage opened = Opened(Changed("from-windows-both-ways", image => Array.Clear(image, 256 * 2048, 2048)));

        Assert.Equal(66, opened.Files.Count);
        Assert.All(opened.Files, file => Assert.StartsWith(file.Bytes == 0 ? "" : file.RelativePath, Text(opened, file), StringComparison.Ordinal));
    }

    [Fact]
    public void The_newer_way_is_read_first_and_the_older_may_be_damaged()
    {
        // Every folder Joliet has begins with an entry for itself.
        using IOpenedImage opened = Opened(Changed("from-windows-both-ways", image =>
        {
            for (int at = 17 * 2048; at < 20 * 2048; at += 2048)
            {
                image[at + 156 + 2] ^= 0x55;
            }
        }));

        Assert.Equal(66, opened.Files.Count);
    }

    [Fact]
    public void A_file_that_was_deleted_is_not_there()
    {
        using IOpenedImage opened = Opened(Changed("from-windows", image => image[EntryOf(image, "no ending") + 18] |= 4));

        Assert.Equal(65, opened.Files.Count);
        Assert.DoesNotContain(opened.Files, file => file.RelativePath == "no ending");
    }

    /// <summary>Windows writes every name in two bytes a letter. Others save the half where they can.</summary>
    [Fact]
    public void A_name_in_one_byte_a_letter_is_read()
    {
        using IOpenedImage opened = Opened(Changed("from-windows", image =>
        {
            // As long as it was, with what is saved in the room before the name.
            int entry = EntryOf(image, "no ending");
            (image[entry + 19], image[entry + 36]) = (10, 9);
            byte[] name = [8, .. Encoding.Latin1.GetBytes("nö ending")];
            name.CopyTo(image, entry + 38 + 9);
        }));

        Assert.Equal(66, opened.Files.Count);
        Assert.Contains(opened.Files, file => file.RelativePath == "nö ending");
    }

    /// <summary>A small file may be kept inside the block that describes it. Windows has not been seen to, and others do.</summary>
    [Fact]
    public void A_file_inside_its_own_description_is_read()
    {
        using IOpenedImage opened = Opened(Changed("from-windows", image =>
        {
            int described = Enumerable.Range(0, image.Length / 2048).Select(sector => sector * 2048).First(at =>
                BitConverter.ToUInt16(image, at) is 261 or 266
                && image[at + 16 + 11] == 5 && BitConverter.ToInt64(image, at + 56) == 10);
            bool bigger = BitConverter.ToUInt16(image, described) == 266;
            int begins = described + (bigger ? 216 : 176) + BitConverter.ToInt32(image, described + (bigger ? 208 : 168));

            image[described + 34] = (byte)((image[described + 34] & ~7) | 3);
            BitConverter.GetBytes(10).CopyTo(image, described + (bigger ? 212 : 172));
            "it is here"u8.CopyTo(image.AsSpan(begins));
        }));

        Assert.Equal("it is here", Text(opened, opened.Files.Single(file => file.RelativePath == "no ending")));
    }

    [Fact]
    public void Folders_that_hold_each_other_come_to_an_end()
    {
        string image = Changed("from-windows", held =>
            held.AsSpan(EntryOf(held, "one") + 20, 16).CopyTo(held.AsSpan(EntryOf(held, "three") + 20)));

        Refusal why = Assert.IsType<Outcome<IOpenedImage>.No>(new ImagesReadHere().Open(image)).Refusal;

        Assert.Contains("circle", why.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// Every place in an image spoiled one after another. What comes out is a
    /// list of files or a sentence, never a program that stops or never ends.
    /// </summary>
    [Theory]
    [InlineData("from-windows")]
    [InlineData("from-windows-both-ways")]
    public void A_damaged_image_is_refused_or_read_and_nothing_else(string kept)
    {
        byte[] whole = File.ReadAllBytes(Kept(kept));
        string image = Path.Combine(_room, "damaged.iso");
        Random any = new(2027);
        int refused = 0;

        // Only where something stands, and the front, where the names are.
        int[] places = [.. Enumerable.Range(0, Math.Min(whole.Length, 1_500_000)).Where(at => whole[at] != 0)];

        for (int each = 0; each < 400; each++)
        {
            byte[] spoiled = [.. whole];

            for (int more = 0; more < 8; more++)
            {
                spoiled[places[any.Next(places.Length)]] = (byte)any.Next(256);
            }

            File.WriteAllBytes(image, spoiled);

            if (new ImagesReadHere().Open(image) is Outcome<IOpenedImage>.Ok(IOpenedImage opened))
            {
                foreach (FileOnADisc file in opened.Files)
                {
                    try
                    {
                        using Stream reading = opened.Read(file);
                        reading.CopyTo(Stream.Null);
                    }
                    catch (IOException)
                    {
                    }
                }
            }
            else
            {
                refused++;
            }
        }

        Assert.NotEqual(0, refused);
    }

    /// <summary>Where a folder of the newer way names that file: 38 bytes before the name, which begins with a 16.</summary>
    private static int EntryOf(byte[] image, string name) =>
        image.AsSpan().IndexOf((byte[])[16, .. Encoding.BigEndianUnicode.GetBytes(name)]) - 38;

    private string Changed(string kept, Action<byte[]> how)
    {
        byte[] whole = File.ReadAllBytes(Kept(kept));
        how(whole);
        string image = Path.Combine(_room, "changed.iso");
        File.WriteAllBytes(image, whole);
        return image;
    }

    private static IOpenedImage Opened(string image) => new ImagesReadHere().Open(image) switch
    {
        Outcome<IOpenedImage>.Ok(IOpenedImage opened) => opened,
        Outcome<IOpenedImage>.No(Refusal why) => throw new InvalidOperationException(why.ToString()),
        _ => throw new InvalidOperationException(),
    };

    private static string Text(IOpenedImage image, FileOnADisc file)
    {
        using StreamReader reading = new(image.Read(file), new UTF8Encoding(false));
        return reading.ReadToEnd();
    }

    private string Kept(string name)
    {
        string image = Path.Combine(_room, name + ".iso");

        if (!File.Exists(image))
        {
            using GZipStream packed = new(File.OpenRead(Repository.File("tests", "fixtures", "images", name + ".iso.gz")), CompressionMode.Decompress);
            using FileStream onto = File.Create(image);
            packed.CopyTo(onto);
        }

        return image;
    }
}
