using System.Runtime.InteropServices;

using GdiBitmap = System.Drawing.Bitmap;
using GdiFormat = System.Drawing.Imaging.PixelFormat;
using GdiLock = System.Drawing.Imaging.ImageLockMode;
using GdiRectangle = System.Drawing.Rectangle;
using WicDecoder = System.Windows.Media.Imaging.BitmapDecoder;
using WicFormats = System.Windows.Media.PixelFormats;

namespace DiscWright.Platform;

/// <summary>
/// Reads a picture GDI+ refuses, through Windows' own imaging codecs (WIC).
/// </summary>
/// <remarks>
/// <para>
/// GDI+ knows BMP, GIF, JPEG, PNG and TIFF and nothing more, so a WebP chosen
/// as a background was "not an image" however Windows itself showed it. WIC is
/// the decoder Explorer, Photos and Paint use, and it reads WebP wherever
/// Windows does: xniwo asked for WebP backgrounds, discwright#98, 30 November
/// 2026, to save converting pictures from the web.
/// </para>
/// <para>
/// GDI+ is still asked first, so every picture that worked before is read
/// exactly as it was. This is only for what it refuses. The first frame of an
/// animated picture is the one read: the menu's engine cannot show WebP at all,
/// so what reaches the disc is the menu's own PNG drawn from it.
/// </para>
/// </remarks>
internal static class PicturesGdiCannotRead
{
    /// <summary>The picture as a GDI+ bitmap, or null when Windows cannot read it either.</summary>
    internal static GdiBitmap? Read(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);

            WicDecoder decoder = WicDecoder.Create(
                file,
                System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);

            if (decoder.Frames.Count == 0)
            {
                return null;
            }

            return AsGdi(decoder.Frames[0]);
        }
        catch (Exception unreadable) when (unreadable is NotSupportedException or FileFormatException
            or COMException or ArgumentException or InvalidOperationException or OverflowException)
        {
            return null;
        }
    }

    /// <summary>One picture WIC read, as a GDI+ bitmap to draw with.</summary>
    internal static GdiBitmap AsGdi(System.Windows.Media.Imaging.BitmapSource picture)
    {
        System.Windows.Media.Imaging.FormatConvertedBitmap pixels = new(
            picture, WicFormats.Bgra32, null, 0);

        int width = pixels.PixelWidth;
        int height = pixels.PixelHeight;
        int stride = width * 4;
        byte[] bytes = new byte[stride * height];
        pixels.CopyPixels(bytes, stride, 0);

        GdiBitmap bitmap = new(width, height, GdiFormat.Format32bppArgb);
        System.Drawing.Imaging.BitmapData into = bitmap.LockBits(
            new GdiRectangle(0, 0, width, height), GdiLock.WriteOnly, GdiFormat.Format32bppArgb);

        try
        {
            // Row by row, because GDI+ may pad a row to a stride of its own.
            for (int row = 0; row < height; row++)
            {
                Marshal.Copy(bytes, row * stride, into.Scan0 + (row * into.Stride), stride);
            }
        }
        finally
        {
            bitmap.UnlockBits(into);
        }

        return bitmap;
    }
}
