using System.Security.Cryptography;

using DiscWright.Core;
using DiscWright.Imaging;
using DiscWright.Linux;
using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// An image made by Windows, read by what reads images on Linux and by Windows
/// itself, which has to come to the same files and the same bytes.
/// </summary>
/// <remarks>
/// Only here can both be asked about one image. On Linux the reader is held
/// against an image that was made here once and kept.
/// </remarks>
public sealed class AnImageFromWindowsReadOnLinux : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("discwright-read-").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Both_find_the_same_files_and_the_same_bytes(bool theOldWaysToo)
    {
        string image = await AnImage(theOldWaysToo);

        using IOpenedImage here = Opened(new ImagesReadHere().Open(image));
        using (IOpenedImage windows = Opened(new WindowsImageOpener().Open(image)))
        {
            Assert.Equal(
                windows.Files.Select(file => (file.RelativePath.Replace('\\', '/'), file.Bytes)).Order(),
                here.Files.Select(file => (file.RelativePath, file.Bytes)).Order());
            Assert.Equal(308, here.Files.Count);

            foreach (FileOnADisc file in windows.Files)
            {
                using Stream theirs = windows.Read(file);
                using Stream ours = here.Read(file with { RelativePath = file.RelativePath.Replace('\\', '/') });
                Assert.Equal(Convert.ToHexString(SHA256.HashData(theirs)), Convert.ToHexString(SHA256.HashData(ours)));
            }
        }
    }

    private static IOpenedImage Opened(Outcome<IOpenedImage> how) => how switch
    {
        Outcome<IOpenedImage>.Ok(IOpenedImage opened) => opened,
        Outcome<IOpenedImage>.No(Refusal why) => throw new InvalidOperationException($"{why.Headline}: {why}"),
        _ => throw new InvalidOperationException(),
    };

    private async Task<string> AnImage(bool theOldWaysToo)
    {
        string staged = Path.Combine(_root, "staged");
        Put(staged, "autorun.inf", 60);
        Put(staged, "nothing in it.txt", 0);
        Put(staged, "one sector.bin", 2048);
        Put(staged, "one more.bin", 2049);
        Put(staged, "Café Ω 雪.txt", 700);
        Put(staged, Path.Combine("Game", "a name as long as the older way never had room for, with its number 1.0.2.bin"), 3_000_001);
        Put(staged, Path.Combine("Game", "one", "two", "three", "four", "deep.txt"), 5);
        Put(staged, "no ending", 12);

        // More names than one sector holds, or ten.
        for (int each = 0; each < 300; each++)
        {
            Put(staged, Path.Combine("menu", $"picture number {each:000}.png"), each * 7);
        }

        string image = Path.Combine(_root, "made.iso");
        Assert.IsType<Outcome<MadeImage>.Ok>(
            await new WindowsImageMaker(new WindowsFileSystem()).Make(staged, image, "READ ME", theOldWaysToo, 1, 1, null, default));
        return image;
    }

    private static void Put(string staged, string name, int bytes)
    {
        string full = Path.Combine(staged, name);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, RandomNumberGenerator.GetBytes(bytes));
    }
}
