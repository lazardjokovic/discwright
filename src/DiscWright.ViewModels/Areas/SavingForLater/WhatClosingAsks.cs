namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The question asked when the window is closed with a disc on it that is
/// not kept anywhere as it stands.
/// </summary>
/// <param name="Headline">What is the matter, in a line.</param>
/// <param name="Because">What each answer does.</param>
/// <param name="SaveAndClose">The button that saves and closes, or nothing when there is nowhere to save.</param>
/// <param name="CloseWithoutSaving">The button that closes and loses the changes.</param>
/// <param name="Stay">The button that leaves the window open, which closing the question means too.</param>
public sealed record WhatClosingAsks(string Headline, string Because, string? SaveAndClose, string CloseWithoutSaving, string Stay);
