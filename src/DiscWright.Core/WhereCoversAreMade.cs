namespace DiscWright.Core;

/// <summary>
/// The cover maker on DiscWright's site: the cover of a case and the picture
/// on a disc, at the size they are printed.
/// </summary>
/// <remarks>
/// A page rather than a maker in here. DiscWright copies printed artwork and
/// does not draw it, the page does the same for somebody without the app, and
/// one maker cannot disagree with itself.
/// </remarks>
public static class WhereCoversAreMade
{
    public const string Page = "https://discwright.com/cover-maker/";
}
