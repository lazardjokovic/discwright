namespace DiscWright.Core;

/// <summary>
/// Everything about a project that the page a menu is arranged in was written
/// from and cannot change itself, as text that two projects share only when
/// that page would show them alike.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 12 December 2026: with the arranging page open he
/// chose another background in Artwork, music and extras, and the page went on
/// showing the old one until it was closed and opened again. Nothing told it,
/// and nothing could: a page is written once, from the project as it stood.
/// This is how the window knows the page it is following has fallen behind.
/// </para>
/// <para>
/// Left out is what the page itself sets as somebody arranges, or every
/// change made on the page would look like one made behind its back: the
/// design, the heading typed on it, and which part of the background is kept.
/// The colour of the letters is in it, because the page only ever puts it
/// back, and so is the window's frame, which can be changed in both: whoever
/// follows a page says which to count, see WhatThePageSays.
/// </para>
/// </remarks>
public static class WhatAPageIsWrittenFrom
{
    /// <summary>The project as a page shows it, and the size of disc, which decides how many discs it is on.</summary>
    public static string Of(DiscProject project, string mediaKey)
    {
        ArgumentNullException.ThrowIfNull(project);

        DiscOptions options = project.Options with
        {
            Design = null,
            Look = project.Options.Look is MenuLook look ? look with { Heading = null } : null
        };

        DiscArtwork? artwork = project.Artwork is DiscArtwork art ? art with { Kept = null } : null;

        return TheProjectAsJson.Of(
            project with { Options = options, Artwork = artwork },
            string.Empty,
            mediaKey,
            string.Empty,
            default);
    }
}
