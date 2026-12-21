using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// A picture and which way it is turned, which is what the window needs to
/// draw the background as the disc will have it.
/// </summary>
/// <remarks>
/// One value, so the window's converter is handed the picture and the way it
/// is turned together, and the view models never name a picture type of WPF.
/// </remarks>
/// <param name="Path">The picture.</param>
/// <param name="Flipped">Which way it is turned: see <see cref="BackgroundFlip"/>.</param>
public sealed record APictureTurned(string Path, BackgroundFlip Flipped);
