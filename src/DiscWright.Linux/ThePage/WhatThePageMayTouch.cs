namespace DiscWright.Linux.ThePage;

/// <summary>
/// The files a page may read and write: what was written for it, its own two
/// notes, and what somebody chose for it in a file window.
/// </summary>
/// <remarks>
/// On Windows the page is a program and may touch whatever the person may.
/// Here it is a page in a web engine, now and then in somebody's own browser,
/// and there it gets no more than it needs. Anything else is as if it were
/// not there.
/// </remarks>
/// <param name="written">The folder the menu was written into.</param>
/// <param name="kept">Where DiscWright keeps its notes.</param>
/// <param name="parts">Where DiscWright puts what it took out of a ZIP for the page. Only to read.</param>
public sealed class WhatThePageMayTouch(string written, string kept, string parts)
{
    private readonly string _written = Path.GetFullPath(written);
    private readonly string _kept = Path.GetFullPath(kept);
    private readonly string _parts = Path.GetFullPath(parts);
    private readonly HashSet<string> _toRead = new(StringComparer.Ordinal);
    private readonly HashSet<string> _besideAPart = new(StringComparer.Ordinal);
    private readonly HashSet<string> _toKeepIn = new(StringComparer.Ordinal);
    private readonly Lock _one = new();

    /// <summary>
    /// Somebody chose this file for the page. A part kept as a file brings the
    /// pictures that lie beside it, which it names by their names alone.
    /// Nothing else comes with it, and nothing from a folder below.
    /// </summary>
    public void WasChosen(string file)
    {
        string whole = Path.GetFullPath(file);

        lock (_one)
        {
            _toRead.Add(whole);

            if (whole.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && Path.GetDirectoryName(whole) is string folder)
            {
                _besideAPart.Add(folder);
            }
        }
    }

    /// <summary>Somebody chose this folder for the page to keep something in.</summary>
    public void WasChosenToKeepIn(string folder)
    {
        lock (_one)
        {
            _toKeepIn.Add(Path.GetFullPath(folder));
        }
    }

    public bool MayRead(string path)
    {
        string whole = Path.GetFullPath(path);

        if (MayWrite(path) || IsIn(_parts, whole))
        {
            return true;
        }

        lock (_one)
        {
            return _toRead.Contains(whole)
                || (_besideAPart.Contains(Path.GetDirectoryName(whole) ?? whole) && IsAPicture(whole));
        }
    }

    /// <summary>Into its own folder, its notes, and a folder chosen to keep something in.</summary>
    public bool MayWrite(string path)
    {
        // Whole first, so that "../" is gone before anything is compared.
        string whole = Path.GetFullPath(path);

        if (IsIn(_written, whole) || whole == _kept
            || (Path.GetDirectoryName(whole) == _kept && Path.GetFileName(whole).StartsWith("Arranging", StringComparison.Ordinal)))
        {
            return true;
        }

        lock (_one)
        {
            return _toKeepIn.Any(each => IsIn(each, whole));
        }
    }

    private static bool IsAPicture(string path) =>
        Path.GetExtension(path).ToUpperInvariant() is ".PNG" or ".JPG" or ".JPEG" or ".GIF" or ".BMP" or ".WEBP";

    private static bool IsIn(string folder, string path) =>
        path == folder || path.StartsWith(folder.TrimEnd('/') + '/', StringComparison.Ordinal);
}
