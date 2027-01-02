using System.Text;
using System.Text.Json;

namespace DiscWright.Linux.ThePage;

/// <summary>
/// Everything the page asks Windows for, answered here: its files, and what
/// its window does.
/// </summary>
/// <remarks>
/// Each question has the name <c>windows.js</c> gives it. A page asks for
/// nothing else: one that is not in the list is an error in the page, as a
/// thing Windows has not got is there.
/// </remarks>
/// <param name="touch">Which files it may have.</param>
/// <param name="window">What shows it.</param>
/// <param name="local">What Windows calls %LOCALAPPDATA%: the folder DiscWright's own folder is in.</param>
public sealed class WhatThePageAsks(WhatThePageMayTouch touch, IAmThePagesWindow window, string local)
{
    /// <summary>The most a page reads as text. A design is a few thousand letters.</summary>
    private const long MostOfAText = 32L * 1024 * 1024;

    /// <summary>A question that cannot be answered, in the words the page is told.</summary>
    public sealed class CannotBeDoneException(string why) : Exception(why);

    /// <returns>What the page is handed back: words, a number, yes or no, or nothing.</returns>
    /// <exception cref="CannotBeDoneException">It may not, or it did not work.</exception>
    public object? Answer(string what, IReadOnlyList<JsonElement> with)
    {
        string At(int which) => PathsInThePage.OutOf(Text(which));
        string Text(int which) => which < with.Count ? with[which].ToString() : string.Empty;
        int Number(int which) => which < with.Count && with[which].TryGetDouble(out double number) ? (int)Math.Round(number) : 0;
        bool Yes(int which) => which < with.Count && with[which].ValueKind == JsonValueKind.True;

        try
        {
            switch (what)
            {
                case "screen":
                    TheScreen screen = window.Screen;
                    return new { wide = screen.Wide, high = screen.High, roomWide = screen.RoomWide, roomHigh = screen.RoomHigh, scaled = screen.Scaled };
                case "place":
                    (int left, int top) = window.Place;
                    return new { left, top };
                case "resize": window.Resize(Number(0), Number(1)); return null;
                case "move": window.Move(Number(0), Number(1)); return null;
                case "shut": window.Shut(); return null;
                case "putAway": window.PutAway(); return null;
                case "say": window.Say(Text(0)); return null;
                // One that is not there is no fault of the computer's: a video no
                // menu can play is left out when the menu is written.
                case "noVideo":
                    if (touch.MayRead(At(0)) && File.Exists(At(0)))
                    {
                        window.HasNoVideo();
                    }

                    return null;
                case "cut": return Cut(Text(0));
                case "openAFolder": window.OpenAFolder(At(0)); return null;

                case "open": return window.Open(Readable(At(0)));
                case "isOpen": return window.IsOpen(Number(0));
                case "close": window.Close(Number(0)); return null;
                case "bringForward": window.BringForward(Number(0)); return null;

                case "chooseAFile": return Chosen(window.ChooseAFile(Text(0)), touch.WasChosen);
                case "chooseAFolder": return Chosen(window.ChooseAFolder(Text(0)), touch.WasChosenToKeepIn);
                case "folder": return PathsInThePage.Into(NamedFolder(Text(0)));

                case "fileIsThere": return touch.MayRead(At(0)) && File.Exists(At(0));
                // The folder its notes' own folder is made in may be looked for as well.
                case "folderIsThere": return (At(0) == local || touch.MayRead(At(0))) && Directory.Exists(At(0));
                case "makeAFolder": Directory.CreateDirectory(Writable(At(0))); return null;
                case "read": return PathsInThePage.TextInto(Read(Readable(At(0))));
                case "write": Write(Writable(At(0)), PathsInThePage.TextOutOf(Text(1)), Yes(2)); return null;
                case "delete": File.Delete(ThereToWrite(At(0))); return null;
                case "moveAFile": File.Move(ThereToWrite(At(0)), Writable(At(1))); return null;
                case "copyAFile": File.Copy(ThereToRead(At(0)), Writable(At(1)), Yes(2)); return null;
                case "sizeOfAFile": return new FileInfo(ThereToRead(At(0))).Length;

                default: throw new CannotBeDoneException($"{what} is not something this can be asked");
            }
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new CannotBeDoneException(wrong.Message);
        }
    }

    private bool Cut(string line) =>
        TheShapeOfAWindow.Asked(line) is TheShapeOfAWindow shape
        && (shape.Picture is null || touch.MayRead(shape.Picture))
        && window.CutToShape(shape);

    private static string? Chosen(string? path, Action<string> may)
    {
        if (path is null)
        {
            return null;
        }

        may(path);

        return PathsInThePage.Into(path);
    }

    private string NamedFolder(string called) => called.ToUpperInvariant() switch
    {
        "%LOCALAPPDATA%" => local,
        "%USERPROFILE%" => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        "%TEMP%" => Path.GetTempPath().TrimEnd('/'),
        _ => called,
    };

    private string Readable(string path) => touch.MayRead(path) ? path : throw new CannotBeDoneException("File not found");

    private string Writable(string path) => touch.MayWrite(path) ? path : throw new CannotBeDoneException("Permission denied");

    private string ThereToRead(string path) => File.Exists(Readable(path)) ? path : throw new CannotBeDoneException("File not found");

    private string ThereToWrite(string path) => File.Exists(Writable(path)) ? path : throw new CannotBeDoneException("File not found");

    private static string Read(string path)
    {
        FileInfo file = new(path);

        if (!file.Exists)
        {
            throw new CannotBeDoneException("File not found");
        }

        return file.Length <= MostOfAText ? File.ReadAllText(path) : throw new CannotBeDoneException("That file is too big to be read");
    }

    /// <summary>In two bytes a letter when asked to, which is how the page leaves DiscWright its notes.</summary>
    private static void Write(string path, string text, bool inTwoBytes) =>
        File.WriteAllText(path, text, inTwoBytes ? Encoding.Unicode : new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
}
