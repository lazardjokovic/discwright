namespace DiscWright.ViewModels;

/// <summary>
/// What one part of the screen held at one moment, for Undo to give back:
/// what of it counts as a change, and how to have it so again.
/// </summary>
/// <remarks>
/// Beside the screen rather than in an area, because areas never reach into
/// one another: a part that remembers something about the games makes one of
/// these, and <c>Areas/UndoOnTheList</c> keeps it without knowing whose it is
/// or what is in it.
/// </remarks>
/// <param name="WhatCounts">
/// The things in it whose coming or going somebody would call a change. Told
/// apart as objects, not by what they say. Empty when nothing in it is worth
/// an Undo of its own.
/// </param>
/// <param name="PutBack">Has the part hold what it held then.</param>
internal sealed record AsItStood(IReadOnlyList<object> WhatCounts, Action PutBack);
