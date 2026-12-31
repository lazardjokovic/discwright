using System.Text.Json;

namespace DiscWright.Core;

/// <summary>What a setting of one row is: a yes, a whole number, or a colour.</summary>
public enum DesignRowKind
{
    /// <summary>Said or not said.</summary>
    Yes,

    /// <summary>A whole number between two others, or one of a few.</summary>
    Number,

    /// <summary>A colour of six figures, or nothing for the look's own.</summary>
    Colour,
}

/// <summary>
/// One setting of a menu's design that is a yes, a number or a colour and no
/// more, with all there is to know about it.
/// </summary>
/// <remarks>
/// <para>
/// <strong>It prevents a setting that is kept in one place and lost in
/// another.</strong> Each used to be written out by hand where a design is
/// tidied, compared, read, written, put on a disc and told which app can open
/// it, and the page had the same list again. #485 left the ring round a lit
/// button off every disc that way, and a template came back without it.
/// </para>
/// <para>
/// The page's rows are in design.js, 01b. TheSettingsThatAreOneRow, in the
/// tests, holds the two to each other: a row in one and not in the other, or
/// with another limit, fails there.
/// </para>
/// </remarks>
/// <typeparam name="T">What it is a setting of: the menu, its buttons or a picture.</typeparam>
/// <param name="Name">What the file and the page call it.</param>
/// <param name="Since">The way of writing a design it came with: see <see cref="MenuDesign.TheFormatItNeeds"/>.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Of">What is said of it.</param>
/// <param name="With">The same thing saying something else of it.</param>
/// <param name="Least">The least a number may be.</param>
/// <param name="Most">The most.</param>
/// <param name="Usual">What a number is when nobody said.</param>
public sealed record DesignRow<T>(
    string Name, int Since, DesignRowKind Kind, Func<T, object?> Of, Func<T, object?, T> With, int Least = 0, int Most = 0, int Usual = 0)
{
    /// <summary>The only numbers it may be, or nothing for any between the two.</summary>
    public IReadOnlyList<int>? OnlyOf { get; init; }

    /// <summary>Whether it goes round and round, as an angle does, rather than stopping at the most.</summary>
    public bool GoesRound { get; init; }

    /// <summary>What it is when nobody said.</summary>
    public object? UsualSaid => Kind switch { DesignRowKind.Yes => false, DesignRowKind.Number => Usual, _ => null };

    /// <summary>Whether it says anything but what is usual.</summary>
    public bool Says(T of) => !Equals(Tidied(Of(of)), UsualSaid);

    /// <summary>The same thing with this kept within what it may be.</summary>
    public T Tidy(T of) => With(of, Tidied(Of(of)));

    /// <summary>The same thing with what a file says of this.</summary>
    public T Read(T of, JsonElement from) => With(of, Kind switch
    {
        DesignRowKind.Yes => MenuDesign.Yes(from, Name),
        DesignRowKind.Number => MenuDesign.Whole(from, Name, Usual),
        _ => MenuDesign.Text(from, Name),
    });

    /// <summary>Into a file being written, and only when it says something.</summary>
    public void Write(Utf8JsonWriter writing, T of)
    {
        if (!Says(of))
        {
            return;
        }

        switch (Of(of))
        {
            case int number:
                writing.WriteNumber(Name, number);
                break;
            case string colour:
                writing.WriteString(Name, colour);
                break;
            default:
                writing.WriteBoolean(Name, true);
                break;
        }
    }

    private object? Tidied(object? said) => said switch
    {
        int number when OnlyOf is not null => OnlyOf.Contains(number) ? number : Usual,
        int number when GoesRound => ((Math.Clamp(number, Least, Most) % 360) + 360) % 360,
        int number => Math.Clamp(number, Least, Most),
        string colour => SolidColour.Tidied(colour),
        _ => said,
    };
}

/// <summary>Every setting of a design that is one row, by what it is a setting of.</summary>
/// <remarks>
/// <strong>A new one is a row here, a row on the page and what draws
/// it.</strong> The order is the order they are written in.
/// </remarks>
public static class DesignRows
{
    /// <summary>The whole menu's.</summary>
    public static IReadOnlyList<DesignRow<MenuDesign>> OfTheMenu { get; } =
    [
        new("rounded", 3, DesignRowKind.Number, of => of.Rounded, (of, said) => of with { Rounded = (int)said! }, 0, MenuDesign.RoundedMost),
        new("fade", 3, DesignRowKind.Yes, of => of.Fade, (of, said) => of with { Fade = (bool)said! }),

        // An older app opens the menu by the screen, which is no harm.
        new("opensAt", 1, DesignRowKind.Number, of => of.OpensAt, (of, said) => of with { OpensAt = (int)said! }) { OnlyOf = MenuDesign.SizesItOpensAt },
        new("scanlines", 4, DesignRowKind.Number, of => of.Scanlines, (of, said) => of with { Scanlines = (int)said! }, 0, 100),
        new("exitOnMainOnly", 6, DesignRowKind.Yes, of => of.ExitOnMainOnly, (of, said) => of with { ExitOnMainOnly = (bool)said! }),
        new("noInstallAll", 6, DesignRowKind.Yes, of => of.NoInstallAll, (of, said) => of with { NoInstallAll = (bool)said! }),
        new("wordShadow", 6, DesignRowKind.Number, of => of.WordShadow, (of, said) => of with { WordShadow = (int)said! }, 0, 100),
        new("headingTurned", 6, DesignRowKind.Number, of => of.HeadingTurned, (of, said) => of with { HeadingTurned = (int)said! }, -36000, 36000) { GoesRound = true },
        new("backgroundLight", 6, DesignRowKind.Number, of => of.BackgroundLight, (of, said) => of with { BackgroundLight = (int)said! }, -100, 100),
        new("backgroundVivid", 6, DesignRowKind.Number, of => of.BackgroundVivid, (of, said) => of with { BackgroundVivid = (int)said! }, 0, 200, 100),
        new("backgroundBlur", 6, DesignRowKind.Number, of => of.BackgroundBlur, (of, said) => of with { BackgroundBlur = (int)said! }, 0, PictureChange.SoftestBlur),
    ];

    /// <summary>The buttons'.</summary>
    public static IReadOnlyList<DesignRow<DesignButtons>> OfTheButtons { get; } =
    [
        new("words", 3, DesignRowKind.Colour, of => of.Words, (of, said) => of with { Words = (string?)said }),
        new("lit", 3, DesignRowKind.Colour, of => of.Lit, (of, said) => of with { Lit = (string?)said }),
        new("litWidth", 3, DesignRowKind.Number, of => of.LitWidth, (of, said) => of with { LitWidth = (int)said! }, 1, DesignButtons.LitWidest, 1),
        new("pushed", 3, DesignRowKind.Yes, of => of.Pushed, (of, said) => of with { Pushed = (bool)said! }),
        new("shadow", 6, DesignRowKind.Number, of => of.Shadow, (of, said) => of with { Shadow = (int)said! }, 0, 100),
    ];

    /// <summary>The list's bar's, besides its place, its two colours and its ends.</summary>
    public static IReadOnlyList<DesignRow<DesignBar>> OfTheBar { get; } =
    [
        new("hollow", 6, DesignRowKind.Yes, of => of.Hollow, (of, said) => of with { Hollow = (bool)said! }),
    ];

    /// <summary>A picture's, besides its place and which screens it is on.</summary>
    public static IReadOnlyList<DesignRow<DesignPicture>> OfAPicture { get; } =
    [
        new("opacity", 2, DesignRowKind.Number, of => of.Opacity, (of, said) => of with { Opacity = (int)said! }, 5, 100, 100),
        new("turned", 2, DesignRowKind.Number, of => of.Turned, (of, said) => of with { Turned = (int)said! }, -36000, 36000) { GoesRound = true },
        new("flipAcross", 2, DesignRowKind.Yes, of => of.FlipAcross, (of, said) => of with { FlipAcross = (bool)said! }),
        new("flipDown", 2, DesignRowKind.Yes, of => of.FlipDown, (of, said) => of with { FlipDown = (bool)said! }),
        new("onTop", 3, DesignRowKind.Yes, of => of.OnTop, (of, said) => of with { OnTop = (bool)said! }),
        new("light", 6, DesignRowKind.Number, of => of.Light, (of, said) => of with { Light = (int)said! }, -100, 100),
        new("vivid", 6, DesignRowKind.Number, of => of.Vivid, (of, said) => of with { Vivid = (int)said! }, 0, 200, 100),
        new("blur", 6, DesignRowKind.Number, of => of.Blur, (of, said) => of with { Blur = (int)said! }, 0, PictureChange.SoftestBlur),
    ];

    /// <summary>The same thing with every row kept within what it may be.</summary>
    public static T Tidied<T>(this IReadOnlyList<DesignRow<T>> rows, T of) => rows.Aggregate(of, (so, row) => row.Tidy(so));

    /// <summary>The same thing with what a file says of every row.</summary>
    public static T ReadInto<T>(this IReadOnlyList<DesignRow<T>> rows, T of, JsonElement from) => rows.Aggregate(of, (so, row) => row.Read(so, from));

    /// <summary>The newest way of writing any row asks for, or 1 when none says anything.</summary>
    public static int FormatOf<T>(this IReadOnlyList<DesignRow<T>> rows, T of) =>
        rows.Where(row => row.Says(of)).Select(row => row.Since).DefaultIfEmpty(1).Max();
}
