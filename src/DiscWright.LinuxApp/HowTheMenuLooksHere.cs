using System.Globalization;
using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>What is only ever shown: the twins of the converters of pictures, parts, colours and faces in App.xaml.cs.</summary>
public abstract class OnlyShown : IValueConverter
{
    public abstract object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Nothing is changed by being shown.");
}

/// <summary>A small picture of a file somebody chose, for showing it back to them.</summary>
/// <remarks>
/// Read by what makes the disc's own pictures, so that every kind a disc takes
/// is seen here too, and let go of at once: the first thing somebody does
/// after choosing the wrong picture is replace it.
/// </remarks>
public sealed class APicture : OnlyShown
{
    /// <summary>
    /// The last few, because a picture that is dragged or zoomed is asked for
    /// again at every step, and a big one takes a while to read.
    /// </summary>
    private readonly List<((string, DateTime, int, BackgroundFlip) Which, Bitmap Picture)> _already = [];

    public override object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        BackgroundFlip flipped = value is APictureTurned turned ? turned.Flipped : BackgroundFlip.None;

        if ((value is APictureTurned picture ? picture.Path : value) is not string path || !File.Exists(path))
        {
            return null;
        }

        int tall = parameter is string asked && int.TryParse(asked, NumberStyles.None, CultureInfo.InvariantCulture, out int given) ? given : 96;

        try
        {
            (string, DateTime, int, BackgroundFlip) which = (path, File.GetLastWriteTimeUtc(path), tall, flipped);

            if (_already.Find(each => each.Which == which).Picture is Bitmap known)
            {
                return known;
            }

            (int[] pixels, int wide, int high) = SkiaImages.Small(path, tall, flipped);
            Bitmap small = AsABitmap(pixels, wide, high);

            _already.Add((which, small));

            if (_already.Count > 6)
            {
                _already.RemoveAt(0);
            }

            return small;
        }
        catch (Exception wrong) when (wrong is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            // Why it cannot be read is said beside the picker, by the screen,
            // in words that name the file.
            return null;
        }
    }

    private static Bitmap AsABitmap(int[] pixels, int wide, int high)
    {
        GCHandle held = GCHandle.Alloc(pixels, GCHandleType.Pinned);

        try
        {
            return new Bitmap(
                PixelFormat.Bgra8888, AlphaFormat.Unpremul, held.AddrOfPinnedObject(),
                new PixelSize(wide, high), new Vector(96, 96), wide * sizeof(int));
        }
        finally
        {
            held.Free();
        }
    }
}

/// <summary>The part of a picture the screen says is kept, as what a brush is told to show. All of it for anything else.</summary>
public sealed class AsARect : OnlyShown
{
    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Kept part && part.Width > 0 && part.Height > 0
            ? new RelativeRect(part.X, part.Y, part.Width, part.Height, parameter is "Absolute" ? RelativeUnit.Absolute : RelativeUnit.Relative)
            : RelativeRect.Fill;
}

/// <summary>A colour the screen keeps as text, as the brush it names, or nothing.</summary>
public sealed class AsABrush : OnlyShown
{
    public override object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && Color.TryParse(text, out Color colour) ? new SolidColorBrush(colour) : null;
}

/// <summary>
/// A face the screen names, or a font file it points at, as the face to write
/// a sample of the menu in. One that cannot be read is written in the
/// window's own face.
/// </summary>
public sealed class AsAFace : OnlyShown
{
    /// <summary>One font file, as a collection a face can be named out of.</summary>
    private sealed class OneFile(int number) : FontCollectionBase
    {
        public override Uri Key { get; } = new($"fonts:chosen-{number}");
    }

    private readonly Dictionary<(string, DateTime), FontFamily?> _files = [];

    public override object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not string { Length: > 0 } named ? AvaloniaProperty.UnsetValue
        : !Path.IsPathRooted(named) ? new FontFamily(named)
        : OutOfAFile(named) ?? AvaloniaProperty.UnsetValue;

    private FontFamily? OutOfAFile(string path)
    {
        (string, DateTime) which = (path, File.GetLastWriteTimeUtc(path));

        if (!_files.TryGetValue(which, out FontFamily? face))
        {
            _files[which] = face = Read(path, _files.Count);
        }

        return face;
    }

    private static FontFamily? Read(string path, int number)
    {
        try
        {
            OneFile one = new(number);

            // Read whole first, so the file is not held for as long as the
            // font is shown.
            if (!one.TryAddGlyphTypeface(new MemoryStream(File.ReadAllBytes(path)), out GlyphTypeface? face))
            {
                return null;
            }

            FontManager.Current.AddFontCollection(one);

            return new FontFamily($"{one.Key}#{face.FamilyName}");
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException or InvalidOperationException
            or ArgumentException or NotSupportedException or FormatException)
        {
            return null;
        }
    }
}
