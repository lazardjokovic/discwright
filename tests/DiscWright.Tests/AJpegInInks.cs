using BitMiracle.LibJpeg.Classic;

namespace DiscWright.Tests;

/// <summary>A JPEG in a printer's four inks, packed in the ways such files come.</summary>
internal static class AJpegInInks
{
    /// <param name="wide">How many pixels a row has.</param>
    /// <param name="inks">How much of each ink, four numbers a pixel, 255 being all of it.</param>
    /// <param name="mixed">The first three kept as light and two colours, as Photoshop does it, or as they are.</param>
    /// <param name="inSteps">Kept so that it can be shown coarse first and finer after.</param>
    public static byte[] Of(int wide, byte[] inks, bool mixed, bool inSteps = false)
    {
        using MemoryStream file = new();
        jpeg_compress_struct jpeg = new(new jpeg_error_mgr());
        jpeg.jpeg_stdio_dest(file);
        jpeg.Image_width = wide;
        jpeg.Image_height = inks.Length / 4 / wide;
        jpeg.Input_components = 4;
        jpeg.In_color_space = J_COLOR_SPACE.JCS_CMYK;
        jpeg.jpeg_set_defaults();
        jpeg.jpeg_set_colorspace(mixed ? J_COLOR_SPACE.JCS_YCCK : J_COLOR_SPACE.JCS_CMYK);
        jpeg.jpeg_set_quality(97, true);

        if (inSteps)
        {
            jpeg.jpeg_simple_progression();
        }

        jpeg.jpeg_start_compress(true);

        foreach (byte[] row in inks.Chunk(wide * 4))
        {
            jpeg.jpeg_write_scanlines([[.. row.Select(each => (byte)(255 - each))]], 1);
        }

        jpeg.jpeg_finish_compress();

        return file.ToArray();
    }
}
