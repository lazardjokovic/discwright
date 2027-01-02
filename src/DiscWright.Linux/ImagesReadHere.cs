using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>Opening an image so that its files can be read, without the system knowing.</summary>
/// <remarks>
/// The twin of <c>WindowsImageOpener</c>, which has Windows open the image and
/// give it no letter. Linux has nothing like "no letter": opened by the
/// system, an image is a disc in the file manager, and on some computers that
/// wants a password. So it is read here. It needs nobody's leave and leaves
/// nothing behind.
/// </remarks>
public sealed class ImagesReadHere : IOpenImages
{
    public Outcome<IOpenedImage> Open(string image)
    {
        try
        {
            using FileStream stream = Reading(image);

            // The newer way first: an image can have both, and the older one
            // may have shortened a name or left out a big file.
            return new Outcome<IOpenedImage>.Ok(new AnOpenedImage(
                image,
                AUdfImage.Files(stream) ?? AnIsoImage.Files(stream) ?? throw new NotAnImage("It is not an image of a disc.")));
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            return Refusals.TheImageWouldNotOpen(Path.GetFileName(image), wrong.Message);
        }
    }

    private static FileStream Reading(string image) =>
        new(image, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.SequentialScan);

    private sealed class AnOpenedImage(string image, IReadOnlyList<AFileInAnImage> files) : IOpenedImage
    {
        private readonly Dictionary<string, AFileInAnImage> _byName =
            files.ToDictionary(file => file.RelativePath, StringComparer.Ordinal);

        public IReadOnlyList<FileOnADisc> Files { get; } =
        [
            .. files.Select(file => new FileOnADisc(file.RelativePath, file.Bytes))
                .OrderBy(file => file.RelativePath, StringComparer.Ordinal)
        ];

        public Stream Read(FileOnADisc file) => new AFileInAnImageStream(Reading(image), _byName[file.RelativePath]);

        // Each file is opened by itself, so nothing is held between them.
        public void Dispose()
        {
        }
    }
}
