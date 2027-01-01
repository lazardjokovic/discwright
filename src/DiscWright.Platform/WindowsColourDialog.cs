using System.Runtime.InteropServices;

using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.Platform;

/// <summary>
/// Windows' own colour dialog, the one Paint has: a spectrum to click in, a
/// slider for how light, and boxes for red, green and blue.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 23 November 2026: typing six hex figures is not how
/// anybody chooses a colour, and he asked for "a custom colour option, which
/// you click on for options (eg a colour wheel), which changes the value of
/// the hash". Windows has had that dialog since 3.1 and every PC this app
/// runs on carries it, so nothing is drawn here and nothing is installed.
/// </para>
/// <para>
/// It opens with the spectrum showing, starting at the colour already in the
/// box, and what it gives back is a colour SolidColour wrote, so the box and
/// the disc only ever get six hex figures. Cancelled, it gives back nothing
/// and the box keeps what it had.
/// </para>
/// </remarks>
public static class WindowsColourDialog
{
    private const int StartAtTheColourGiven = 0x1;

    private const int OpenWithTheSpectrum = 0x2;

    private const int AnyColourAtAll = 0x100;

    /// <summary>
    /// The sixteen colours somebody can keep in the dialog's own row, held
    /// for as long as the program runs so a colour saved there for the
    /// backdrop is there again for the text. White to begin with, as
    /// Windows begins them. Never freed: sixty-four bytes, once.
    /// </summary>
    private static readonly nint TheColoursKept = SixteenWhites();

    /// <summary>
    /// Where they are written down between one run and the next, once the
    /// program has said where: see <see cref="TheyAreKeptIn"/>.
    /// </summary>
    private static ANoteOfTheColoursKept? _note;

    [StructLayout(LayoutKind.Sequential)]
    private struct Asking
    {
        public int Size;
        public nint Owner;
        public nint Instance;
        public int Colour;
        public nint ColoursKept;
        public int Flags;
        public nint CustomData;
        public nint Hook;
        public nint Template;
    }

    [DllImport("comdlg32.dll", EntryPoint = "ChooseColorW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ChooseColor(ref Asking asking);

    /// <summary>
    /// Shows the dialog over the window given, starting at the colour given
    /// when it is one, and says the colour chosen, or nothing when it was
    /// cancelled.
    /// </summary>
    public static string? Ask(nint owner, string? startingAt)
    {
        Asking asking = new()
        {
            Size = Marshal.SizeOf<Asking>(),
            Owner = owner,
            Colour = SolidColour.ToWindows(startingAt),
            ColoursKept = TheColoursKept,
            Flags = StartAtTheColourGiven | OpenWithTheSpectrum | AnyColourAtAll,
        };

        IReadOnlyList<int> before = TheSixteen();
        bool chosen = ChooseColor(ref asking);

        // Whether or not a colour was chosen: a colour put in the row and
        // the dialog then cancelled is still a colour somebody kept.
        WriteDownWhatChanged(before);

        return chosen ? SolidColour.FromWindows(asking.Colour) : null;
    }

    /// <summary>
    /// Says where the sixteen are written down, and puts what was written
    /// there last time back in the row.
    /// </summary>
    /// <remarks>
    /// xniwo, discwright#98, 8 December 2026: "I noticed custom colours
    /// don't remain for the next startup of DW." Called once as the program
    /// starts, before any dialog is shown.
    /// </remarks>
    public static void TheyAreKeptIn(ANoteOfTheColoursKept note)
    {
        ArgumentNullException.ThrowIfNull(note);

        _note = note;
        Hold(note.Recalled());
    }

    /// <summary>The sixteen in the row now, as Windows counts a colour.</summary>
    public static IReadOnlyList<int> TheSixteen()
    {
        int[] sixteen = new int[TheColoursSomebodyKept.HowMany];

        for (int each = 0; each < sixteen.Length; each++)
        {
            sixteen[each] = Marshal.ReadInt32(TheColoursKept, each * sizeof(int));
        }

        return sixteen;
    }

    /// <summary>Puts these sixteen in the row, white wherever there is none.</summary>
    public static void Hold(IReadOnlyList<int>? colours)
    {
        IReadOnlyList<int> sixteen = TheColoursSomebodyKept.Sixteen(colours);

        for (int each = 0; each < sixteen.Count; each++)
        {
            Marshal.WriteInt32(TheColoursKept, each * sizeof(int), sixteen[each]);
        }
    }

    /// <summary>
    /// Writes the row down when it is not what it was before the dialog
    /// was shown, and leaves the file alone when it is: a dialog opened
    /// and shut is not a reason to write to anybody's disk.
    /// </summary>
    public static void WriteDownWhatChanged(IReadOnlyList<int> before)
    {
        IReadOnlyList<int> now = TheSixteen();

        if (!TheColoursSomebodyKept.AreTheSame(before, now))
        {
            _note?.Keep(now);
        }
    }

    private static nint SixteenWhites()
    {
        nint kept = Marshal.AllocHGlobal(16 * sizeof(int));

        for (int each = 0; each < 16; each++)
        {
            Marshal.WriteInt32(kept, each * sizeof(int), 0xFFFFFF);
        }

        return kept;
    }
}
