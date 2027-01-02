// The little of System.Drawing that the shared tests make and read pictures
// with, which Windows has and Linux has not. It is here so that those tests
// are the same files on both systems. Nothing of DiscWright uses it, and it
// reads with Skia's own GIF reader where DiscWright has one of its own, so
// what DiscWright wrote is read by somebody else.

#pragma warning disable CA1822, CS9113 // The names are Windows' and some of them have nothing to do here.

using System.Runtime.InteropServices;

using SkiaSharp;

namespace System.Drawing
{
    internal class Image : IDisposable
    {
        private readonly byte[]? _file;

        protected Image(SKBitmap pixels) => Pixels = pixels;

        private Image(byte[] file)
        {
            _file = file;
            Pixels = Frame(0);
        }

        internal SKBitmap Pixels { get; private set; }

        public int Width => Pixels.Width;

        public int Height => Pixels.Height;

        public Size Size => new(Width, Height);

        public Guid[] FrameDimensionsList => [Imaging.FrameDimension.Time.Guid];

        public Imaging.ImageFormat RawFormat
        {
            get
            {
                using SKCodec codec = SKCodec.Create(new MemoryStream(_file!));

                return new Imaging.ImageFormat(codec.EncodedFormat);
            }
        }

        public static Image FromFile(string path) => new Bitmap(File.ReadAllBytes(path));

        protected static SKBitmap Read(byte[] file, int frame)
        {
            using SKCodec codec = SKCodec.Create(new MemoryStream(file)) ?? throw new ArgumentException("Parameter is not valid.");
            SKBitmap read = new(new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul, null));
            SKCodecResult went = codec.GetPixels(read.Info, read.GetPixels(), read.RowBytes, new SKCodecOptions(frame));

            return went == SKCodecResult.Success ? read : throw new ArgumentException("Parameter is not valid: " + went);
        }

        protected SKBitmap Frame(int at) => Read(_file!, at);

        public int GetFrameCount(Imaging.FrameDimension dimension)
        {
            using SKCodec codec = SKCodec.Create(new MemoryStream(_file!));

            return Math.Max(1, codec.FrameCount);
        }

        public int SelectActiveFrame(Imaging.FrameDimension dimension, int at)
        {
            Pixels = Frame(at);

            return 0;
        }

        public void Dispose() => Pixels.Dispose();

        protected Image(byte[] file, bool _) : this(file)
        {
        }
    }

    internal sealed class Bitmap : Image
    {
        public Bitmap(int wide, int high, Imaging.PixelFormat format = Imaging.PixelFormat.Format32bppArgb)
            : base(Empty(wide, high, format))
        {
        }

        public Bitmap(Image other) : base(other.Pixels.Copy())
        {
        }

        public Bitmap(string path) : base(File.ReadAllBytes(path), true)
        {
        }

        internal Bitmap(byte[] file) : base(file, true)
        {
        }

        private static SKBitmap Empty(int wide, int high, Imaging.PixelFormat format)
        {
            SKBitmap made = new(new SKImageInfo(wide, high, SKColorType.Bgra8888, SKAlphaType.Unpremul, null));
            made.Erase(format == Imaging.PixelFormat.Format24bppRgb ? SKColors.Black : SKColors.Transparent);

            return made;
        }

        public Color GetPixel(int x, int y) => Color.FromArgb(unchecked((int)(uint)Pixels.GetPixel(x, y)));

        public void SetPixel(int x, int y, Color colour) => Pixels.SetPixel(x, y, new SKColor(unchecked((uint)colour.ToArgb())));

        public void SetResolution(float across, float down)
        {
        }

        public Imaging.BitmapData LockBits(Rectangle part, Imaging.ImageLockMode mode, Imaging.PixelFormat format) =>
            part.Size == Size && format == Imaging.PixelFormat.Format32bppArgb
                ? new Imaging.BitmapData(Pixels.GetPixels(), Pixels.RowBytes, Width, Height)
                : throw new NotSupportedException("Only a whole picture of 32 bits.");

        public void UnlockBits(Imaging.BitmapData held)
        {
        }

        public void Save(string path) => Save(path, Imaging.ImageFormat.Png);

        public void Save(string path, Imaging.ImageFormat format)
        {
            int[] all = new int[Width * Height];

            for (int row = 0; row < Height; row++)
            {
                Marshal.Copy(Pixels.GetPixels() + (row * Pixels.RowBytes), all, row * Width, Width);
            }

            if (format.Kind is SKEncodedImageFormat.Gif)
            {
                File.WriteAllBytes(path, DiscWright.Machine.AGifWritten.Of(Width, Height, [new DiscWright.Machine.AGifWritten.APicture(all, 0)], 1));
                return;
            }

            if (format.Kind is SKEncodedImageFormat.Bmp)
            {
                using BinaryWriter write = new(File.Create(path));
                write.Write("BM"u8);
                write.Write(54 + (all.Length * 4));
                write.Write(0);
                write.Write(54);
                write.Write(40);
                write.Write(Width);
                write.Write(-Height);
                write.Write((short)1);
                write.Write((short)32);
                write.Write(new byte[24]);
                write.Write(MemoryMarshal.AsBytes<int>(all));
                return;
            }

            using SKData packed = Pixels.Encode(format.Kind, 95);
            File.WriteAllBytes(path, packed.ToArray());
        }
    }

    /// <summary>One picture of an icon file, the one of the size asked for.</summary>
    internal sealed class Icon : IDisposable
    {
        private readonly byte[] _file;
        private readonly int _from;

        public Icon(string path)
        {
            _file = File.ReadAllBytes(path);
            _from = BitConverter.ToInt32(_file, 18);
        }

        public Icon(Icon other, int wide, int high)
        {
            _file = other._file;

            for (int at = 6; at < 6 + (16 * _file[4]); at += 16)
            {
                if (_file[at] == wide && _file[at + 1] == high)
                {
                    _from = BitConverter.ToInt32(_file, at + 12);
                }
            }
        }

        public int Width => BitConverter.ToInt32(_file, _from + 4);

        public int Height => BitConverter.ToInt32(_file, _from + 8) / 2;

        public Bitmap ToBitmap()
        {
            Bitmap made = new(Width, Height);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    made.SetPixel(x, y, Color.FromArgb(BitConverter.ToInt32(_file, _from + 40 + ((((Height - 1 - y) * Width) + x) * 4))));
                }
            }

            return made;
        }

        public void Dispose()
        {
        }
    }

    internal sealed class SolidBrush(Color colour) : IDisposable
    {
        internal SKPaint Paint { get; } = new() { Color = new SKColor(unchecked((uint)colour.ToArgb())), BlendMode = SKBlendMode.SrcOver };

        public void Dispose() => Paint.Dispose();
    }

    internal static class Brushes
    {
        public static SolidBrush Red { get; } = new(Color.Red);

        public static SolidBrush Blue { get; } = new(Color.Blue);

        public static SolidBrush White { get; } = new(Color.White);
    }

    internal sealed class Graphics : IDisposable
    {
        private readonly SKCanvas _canvas;
        private readonly SKBitmap _drawn;
        private readonly SKBitmap _into;

        private Graphics(SKBitmap into)
        {
            // Skia draws on a picture whose colours are multiplied by their
            // alpha, and the tests' pictures are not.
            _into = into;
            _drawn = new SKBitmap(into.Info.WithAlphaType(SKAlphaType.Premul));
            into.PeekPixels().ReadPixels(_drawn.PeekPixels());
            _canvas = new SKCanvas(_drawn);
        }

        public static Graphics FromImage(Image picture) => new(picture.Pixels);

        public void Clear(Color colour)
        {
            _canvas.Clear(new SKColor(unchecked((uint)colour.ToArgb())));
            Done();
        }

        public void FillRectangle(SolidBrush brush, float left, float top, float wide, float high)
        {
            _canvas.DrawRect(left, top, wide, high, brush.Paint);
            Done();
        }

        public void FillRectangle(SolidBrush brush, Rectangle where) => FillRectangle(brush, where.X, where.Y, where.Width, where.Height);

        public void FillEllipse(SolidBrush brush, float left, float top, float wide, float high)
        {
            _canvas.DrawOval(SKRect.Create(left, top, wide, high), brush.Paint);
            Done();
        }

        // After each thing drawn, since a test may save the picture before
        // it lets go of this.
        private void Done()
        {
            _canvas.Flush();
            _drawn.PeekPixels().ReadPixels(_into.PeekPixels());
        }

        public void Dispose()
        {
            _canvas.Dispose();
            _drawn.Dispose();
        }
    }
}

namespace System.Drawing.Imaging
{
    internal enum PixelFormat
    {
        Format32bppArgb,
        Format24bppRgb,
    }

    internal enum ImageLockMode
    {
        ReadOnly,
        WriteOnly,
        ReadWrite,
    }

    internal sealed record BitmapData(IntPtr Scan0, int Stride, int Width, int Height);

    internal sealed record ImageFormat(SKEncodedImageFormat Kind)
    {
        public Guid Guid => new((int)Kind, 0, 0, new byte[8]);

        public static ImageFormat Png { get; } = new(SKEncodedImageFormat.Png);

        public static ImageFormat Jpeg { get; } = new(SKEncodedImageFormat.Jpeg);

        public static ImageFormat Gif { get; } = new(SKEncodedImageFormat.Gif);

        public static ImageFormat Bmp { get; } = new(SKEncodedImageFormat.Bmp);
    }

    internal sealed class FrameDimension(Guid guid)
    {
        public static FrameDimension Time { get; } = new(new Guid("6aedbd6d-3fb5-418a-83a6-7f45229dc872"));

        public Guid Guid => guid;
    }
}

namespace System.Windows.Media
{
    internal enum PixelFormats
    {
        Bgra32,
        Indexed8,
    }

    internal readonly record struct Color(byte R, byte G, byte B)
    {
        public static Color FromRgb(byte red, byte green, byte blue) => new(red, green, blue);
    }
}

namespace System.Windows.Media.Imaging
{
    internal enum BitmapCreateOptions
    {
        None,
        PreservePixelFormat,
    }

    internal enum BitmapCacheOption
    {
        OnLoad,
    }

    internal sealed record BitmapPalette(IReadOnlyList<Color> Colors);

    /// <summary>A picture as numbers: alpha, red, green and blue in one each.</summary>
    internal sealed record BitmapSource(int PixelWidth, int PixelHeight, int[] Pixels)
    {
        public static BitmapSource Create(
            int wide, int high, double _, double __, PixelFormats format, BitmapPalette? palette, byte[] pixels, int ___) =>
            new(wide, high, format == PixelFormats.Bgra32
                ? MemoryMarshal.Cast<byte, int>(pixels).ToArray()
                : [.. pixels.Select(each => palette!.Colors[each]).Select(each => unchecked((int)0xFF000000) | (each.R << 16) | (each.G << 8) | each.B)]);
    }

    internal static class BitmapFrame
    {
        public static BitmapSource Create(BitmapSource picture) => picture;
    }

    internal sealed class FormatConvertedBitmap(BitmapSource picture, PixelFormats _, BitmapPalette? __, double ___)
    {
        public int PixelWidth => picture.PixelWidth;

        public int PixelHeight => picture.PixelHeight;

        public void CopyPixels(byte[] into, int stride, int at) => MemoryMarshal.AsBytes<int>(picture.Pixels).CopyTo(into.AsSpan(at));
    }

    internal sealed class GifBitmapEncoder
    {
        public List<BitmapSource> Frames { get; } = [];

        public void Save(Stream file) => file.Write(DiscWright.Machine.AGifWritten.Of(
            Frames[0].PixelWidth, Frames[0].PixelHeight, [.. Frames.Select(each => new DiscWright.Machine.AGifWritten.APicture(each.Pixels, 0))], 1));
    }

    internal sealed record BitmapDecoder(IReadOnlyList<BitmapSource> Frames)
    {
        public static BitmapDecoder Create(Stream file, BitmapCreateOptions _, BitmapCacheOption __)
        {
            using MemoryStream whole = new();
            file.CopyTo(whole);
            whole.Position = 0;
            using SKCodec codec = SKCodec.Create(whole) ?? throw new NotSupportedException();
            List<BitmapSource> frames = [];

            for (int at = 0; at < Math.Max(1, codec.FrameCount); at++)
            {
                using SKBitmap read = new(new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul, null));
                codec.GetPixels(read.Info, read.GetPixels(), read.RowBytes, new SKCodecOptions(at));
                frames.Add(new BitmapSource(read.Width, read.Height, MemoryMarshal.Cast<byte, int>(read.Bytes).ToArray()));
            }

            return new BitmapDecoder(frames);
        }
    }
}

namespace DiscWright.Tests
{
    /// <summary>What Windows' own reader of pictures throws, and a test wants to see survived.</summary>
    internal sealed class FileFormatException : FormatException;
}
