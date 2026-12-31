using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// What a menu's letters are written in: the font from the list, and over it
/// a font file of somebody's own, when there is one.
/// </summary>
/// <param name="Listed">The font from the list, worn where the file cannot be.</param>
/// <param name="File">The file of somebody's own, or nothing.</param>
public sealed record TheFontOfAMenu(MenuFont Listed, string? File);
