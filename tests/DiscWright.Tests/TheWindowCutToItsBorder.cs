using System.Reflection;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Which of a menu's window is kept when it takes its border's shape, asked
/// of the program every such disc carries, shape.exe, and not of its source.
/// </summary>
public sealed class TheWindowCutToItsBorder
{
    private static readonly MethodInfo Kept =
        Assembly.Load(MenuWriter.WhatShapesTheWindow()).GetType("Shaper", throwOnError: true)!.GetMethod("Kept")!;

    // A picture with a round of it kept, and the pixels of the window kept for it.
    private static (bool[] Picture, int[,] Window) Cut(int wide, int high, int windowWide, int windowHigh)
    {
        bool[] picture = new bool[wide * high];

        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                double across = ((x + 0.5) / wide) - 0.5, down = ((y + 0.5) / high) - 0.5;
                picture[(y * wide) + x] = (across * across) + (down * down) < 0.23;
            }
        }

        var rects = (List<int>)Kept.Invoke(null, [picture, wide, high, windowWide, windowHigh, 0, 0])!;
        int[,] window = new int[windowWide, windowHigh];

        for (int at = 0; at < rects.Count; at += 4)
        {
            for (int y = rects[at + 1]; y < rects[at + 3]; y++)
            {
                for (int x = rects[at]; x < rects[at + 2]; x++)
                {
                    window[x, y]++;
                }
            }
        }

        return (picture, window);
    }

    [Theory]
    // The menu's own size, at 100, 125, 150 and 200%.
    [InlineData(760, 480, 760, 480)]
    [InlineData(760, 480, 950, 600)]
    [InlineData(760, 480, 1140, 720)]
    [InlineData(760, 480, 1520, 960)]
    // A picture bigger than the window, and one of another shape.
    [InlineData(1520, 960, 760, 480)]
    [InlineData(1520, 960, 950, 600)]
    [InlineData(1000, 700, 1140, 720)]
    public void A_pixel_is_kept_once_when_its_middle_is_in_the_border_and_never_otherwise(int wide, int high, int windowWide, int windowHigh)
    {
        (bool[] picture, int[,] window) = Cut(wide, high, windowWide, windowHigh);
        int wrong = 0;

        for (int y = 0; y < windowHigh; y++)
        {
            for (int x = 0; x < windowWide; x++)
            {
                int across = (int)((((2L * x) + 1) * wide) / (2L * windowWide)), down = (int)((((2L * y) + 1) * high) / (2L * windowHigh));

                wrong += window[x, y] == (picture[(down * wide) + across] ? 1 : 0) ? 0 : 1;
            }
        }

        Assert.Equal(0, wrong);
    }

    [Fact]
    public void What_is_kept_lies_as_far_into_the_window_as_the_page_does()
    {
        bool[] picture = [true];
        var kept = (List<int>)Kept.Invoke(null, [picture, 1, 1, 3, 4, 10, 40])!;

        Assert.Equal("10 40 13 44", string.Join(' ', kept));
    }
}
