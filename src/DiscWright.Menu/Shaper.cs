// Gives a menu's window the outline of a picture.
//
// A window is a rectangle unless somebody tells Windows otherwise, and a page
// cannot. This finds the menu's window by the title it was told, reads which
// parts of a picture are see-through from its edge inwards, and has Windows
// cut the window to what is left. Old installers' menus did exactly this.
//
// Usage: shaper <title> <picture> <page width> <page height>
//        shaper <title> round:<radius> <page width> <page height>
// The second cuts the window's corners round instead, the radius in the
// page's own pixels, for a menu with no frame and no border to take a shape
// from. xniwo, discwright#98, 20 December 2026: "Rounded corner options for
// a menu when there is no border frame added".
// Exit: 0 shaped, 2 no such window, 3 the picture would not load, 1 anything else.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

public static class Shaper
{
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out R r);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out R r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref P p);
    [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr region, bool redraw);
    [DllImport("gdi32.dll")] static extern IntPtr ExtCreateRegion(IntPtr xform, uint count, byte[] data);
    [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Rt, B; }
    [StructLayout(LayoutKind.Sequential)] struct P { public int X, Y; }

    public static int Main(string[] args)
    {
        // Before anything is asked of Windows. A program that does not say it
        // knows about a screen set to 150 percent is told every window is two
        // thirds its real size, and the shape it then hands over is taken as
        // real pixels: the menu was cut down to its top left corner, list and
        // all, on the test machine on 2026-12-07. Nothing turns on it where
        // Windows is too old to have the call.
        try { SetProcessDPIAware(); } catch (Exception) { }

        try { return Shape(args[0], args[1], int.Parse(args[2]), int.Parse(args[3])); }
        catch (Exception) { return 1; }
    }

    public static int Shape(string title, string picture, int pageWidth, int pageHeight)
    {
        IntPtr window = IntPtr.Zero;

        // The page has only just set its title when it asks, so look more than once.
        for (int tries = 0; tries < 40 && window == IntPtr.Zero; tries++)
        {
            EnumWindows((h, l) =>
            {
                StringBuilder name = new StringBuilder(64);
                GetClassName(h, name, 64);
                if (name.ToString() != "HTML Application Host Window Class") return true;
                StringBuilder text = new StringBuilder(256);
                GetWindowText(h, text, 256);
                if (text.ToString() != title) return true;
                window = h;
                return false;
            }, IntPtr.Zero);

            if (window == IntPtr.Zero) System.Threading.Thread.Sleep(50);
        }

        if (window == IntPtr.Zero) return 2;

        if (picture.StartsWith("round:", StringComparison.Ordinal)) return Round(window, int.Parse(picture.Substring(6)), pageWidth, pageHeight);

        bool[] inside;
        int w, h2;

        try { inside = Inside(picture, out w, out h2); }
        catch (Exception) { return 3; }

        // The page may be drawn larger than its own numbers, on a screen set
        // to 125 or 150 percent, and the frame, when there is one, is not the
        // page. Both are read off the window rather than assumed.
        R client, whole;
        GetClientRect(window, out client);
        GetWindowRect(window, out whole);
        P origin = new P();
        ClientToScreen(window, ref origin);
        List<int> rects = Kept(inside, w, h2, client.Rt - client.L, client.B - client.T, origin.X - whole.L, origin.Y - whole.T);

        // RGNDATA: a header of 32 bytes and then the rectangles.
        int count = rects.Count / 4;
        byte[] data = new byte[32 + count * 16];
        BitConverter.GetBytes(32).CopyTo(data, 0);
        BitConverter.GetBytes(1).CopyTo(data, 4);
        BitConverter.GetBytes(count).CopyTo(data, 8);
        BitConverter.GetBytes(count * 16).CopyTo(data, 12);
        BitConverter.GetBytes(0).CopyTo(data, 16);
        BitConverter.GetBytes(0).CopyTo(data, 20);
        BitConverter.GetBytes(whole.Rt - whole.L).CopyTo(data, 24);
        BitConverter.GetBytes(whole.B - whole.T).CopyTo(data, 28);
        Buffer.BlockCopy(rects.ToArray(), 0, data, 32, count * 16);

        IntPtr region = ExtCreateRegion(IntPtr.Zero, (uint)data.Length, data);
        if (region == IntPtr.Zero) return 1;

        return SetWindowRgn(window, region, true) != 0 ? 0 : 1;
    }

    // The rectangles of the window that are kept, four numbers each: the
    // picture w by h over an inside of wide by high, that far into the window.
    // A pixel of the window is kept when its middle is in a pixel of the
    // picture that is. Any pixel touched was kept until then, and a menu
    // drawn at 125 percent showed up to a pixel of its background outside
    // its border, all the way round: seen on the test machine, 2026-12-23.
    public static List<int> Kept(bool[] inside, int w, int h, int wide, int high, int dx, int dy)
    {
        List<int> rects = new List<int>();

        for (int y = 0; y < h; y++)
        {
            int top = From(y, h, high), bottom = From(y + 1, h, high), x = 0;
            if (bottom <= top) continue;

            while (x < w)
            {
                while (x < w && !inside[y * w + x]) x++;
                if (x >= w) break;
                int from = x;
                while (x < w && inside[y * w + x]) x++;

                int left = From(from, w, wide), right = From(x, w, wide);
                if (right <= left) continue;
                rects.Add(dx + left);
                rects.Add(dy + top);
                rects.Add(dx + right);
                rects.Add(dy + bottom);
            }
        }

        return rects;
    }

    // The first pixel of the window whose middle is at or past this edge of
    // the picture's.
    static int From(int edge, int of, int over)
    {
        return (int)Math.Ceiling((double)edge * over / of - 0.5);
    }

    // The window's inside with its corners cut round, measured as the
    // outline of a picture is: off the window, since the page may be drawn
    // larger than its own numbers. The radius grows with it.
    public static int Round(IntPtr window, int radius, int pageWidth, int pageHeight)
    {
        R client, whole;
        GetClientRect(window, out client);
        GetWindowRect(window, out whole);
        P origin = new P();
        ClientToScreen(window, ref origin);
        int wide = client.Rt - client.L, high = client.B - client.T;
        int dx = origin.X - whole.L, dy = origin.Y - whole.T;
        int across = (int)Math.Round(2.0 * radius * wide / pageWidth), down = (int)Math.Round(2.0 * radius * high / pageHeight);
        IntPtr region = CreateRoundRectRgn(dx, dy, dx + wide + 1, dy + high + 1, across, down);
        if (region == IntPtr.Zero) return 1;
        return SetWindowRgn(window, region, true) != 0 ? 0 : 1;
    }

    // Which pixels are the window: everything but the see-through ones that
    // can be reached from the picture's edge. A hole in the middle of a frame
    // is where the background shows, and stays part of the window.
    public static bool[] Inside(string picture, out int w, out int h)
    {
        byte[] alpha;

        using (Bitmap read = new Bitmap(picture))
        using (Bitmap bitmap = new Bitmap(read.Width, read.Height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bitmap)) { g.DrawImage(read, 0, 0, read.Width, read.Height); }
            w = bitmap.Width; h = bitmap.Height;
            BitmapData bits = bitmap.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] all = new byte[bits.Stride * h];
            Marshal.Copy(bits.Scan0, all, 0, all.Length);
            bitmap.UnlockBits(bits);
            alpha = new byte[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) alpha[y * w + x] = all[y * bits.Stride + x * 4 + 3];
        }

        bool[] outside = new bool[w * h];
        Stack<int> todo = new Stack<int>();

        for (int x = 0; x < w; x++) { todo.Push(x); todo.Push((h - 1) * w + x); }
        for (int y = 0; y < h; y++) { todo.Push(y * w); todo.Push(y * w + w - 1); }

        while (todo.Count > 0)
        {
            int at = todo.Pop();
            if (outside[at] || alpha[at] >= 128) continue;
            outside[at] = true;
            int x = at % w, y = at / w;
            if (x > 0) todo.Push(at - 1);
            if (x < w - 1) todo.Push(at + 1);
            if (y > 0) todo.Push(at - w);
            if (y < h - 1) todo.Push(at + w);
        }

        bool[] inside = new bool[w * h];
        for (int i = 0; i < inside.Length; i++) inside[i] = !outside[i];
        return inside;
    }
}
