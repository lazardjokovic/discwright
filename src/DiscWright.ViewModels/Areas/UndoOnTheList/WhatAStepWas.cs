using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// What a change to the list was, in the words that go after Undo: "adding
/// DOOM", "moving the games", "unticking patch.exe".
/// </summary>
/// <remarks>
/// Worked out from how the list stood before and after rather than told by
/// whoever changed it, so a way of changing the list made later is said
/// right without knowing that this exists.
/// </remarks>
internal static class WhatAStepWas
{
    internal static string InWords(HowTheListStood before, HowTheListStood after)
    {
        string[] came = [.. TheGamesOnlyIn(after, before)];
        string[] went = [.. TheGamesOnlyIn(before, after)];
        string[] red = [.. before.NotFound.Where(each => !after.NotFound.Contains(each, ReferenceEqualityComparer.Instance)).Select(each => each.Name)];

        if (came.Length > 0 && went.Length > 0)
        {
            return "changing the games";
        }

        if (came.Length > 0)
        {
            return (red.Length > 0 ? "finding " : "adding ") + Named(came, "games");
        }

        if (went.Length > 0)
        {
            return "taking off " + Named(went, "games");
        }

        if (red.Length > 0)
        {
            return "leaving off " + Named(red, "games");
        }

        if (!before.Games.Select(ItsFolder).SequenceEqual(after.Games.Select(ItsFolder), StringComparer.OrdinalIgnoreCase))
        {
            return "changing the order of the games";
        }

        for (int at = 0; at < after.Games.Count; at++)
        {
            if (WhatHappenedTo(at, before, after) is string said)
            {
                return said;
            }
        }

        // After everything else about one game, because it is about several:
        // taking a version off leaves the last one with a button of its own.
        if (after.Games.Zip(before.Games).Where(pair => pair.First.Game.Under != pair.Second.Game.Under).Select(pair => pair.First.Game.Under).ToArray()
            is { Length: > 0 } changed)
        {
            return changed.FirstOrDefault(each => each is not null) is string words
                ? $"putting versions under one button, {words}"
                : "giving each version its own button";
        }

        string[] loose = [.. after.Loose.Except(before.Loose, StringComparer.OrdinalIgnoreCase).Select(TheNameOf)];

        if (loose.Length > 0)
        {
            return "adding " + Named(loose, "files");
        }

        // What a project points at and is not there, no longer kept for it.
        string[] kept = [.. before.Kept.Except(after.Kept).Select(each => TheNameOf(each.Path))];

        return kept.Length > 0 ? "leaving off " + Named(kept, "missing things") : "the last change";
    }

    // One game that is on both, in the same place.
    private static string? WhatHappenedTo(int at, HowTheListStood before, HowTheListStood after)
    {
        AGameAsItStood was = before.Games[at];
        AGameAsItStood now = after.Games[at];

        if (was.Game.Name != now.Game.Name)
        {
            return $"renaming {was.Game.Name} to {now.Game.Name}";
        }

        string[] had = [.. WhatIsIn(at, before)];
        string[] has = [.. WhatIsIn(at, after)];
        string[] more = [.. has.Except(had, StringComparer.OrdinalIgnoreCase).Select(TheNameOf)];
        string[] less = [.. had.Except(has, StringComparer.OrdinalIgnoreCase).Select(TheNameOf)];

        if (more.Length > 0)
        {
            return less.Length > 0 ? $"changing what {now.Game.Name} holds" : $"adding {Named(more, "things")} to {now.Game.Name}";
        }

        if (less.Length > 0)
        {
            return $"taking {Named(less, "things")} off {now.Game.Name}";
        }

        if (!was.Game.OwnOrNone.SequenceEqual(now.Game.OwnOrNone))
        {
            return $"changing what is the manual of {now.Game.Name}";
        }

        if (!TheAddOnsOf(at, before).SequenceEqual(TheAddOnsOf(at, after), StringComparer.OrdinalIgnoreCase))
        {
            return $"changing the order of {now.Game.Name}'s add-ons";
        }

        return WhatWasTicked(was, now);
    }

    private static string? WhatWasTicked(AGameAsItStood was, AGameAsItStood now)
    {
        string[] off = [.. OnlyIn(now, was)];
        string[] on = [.. OnlyIn(was, now)];

        if (off.Length > 0 && on.Length > 0)
        {
            return "changing what is ticked in " + now.Game.Name;
        }

        if (off.Length == 0 && on.Length == 0)
        {
            return null;
        }

        string what = off.Length > 0 ? "unticking " : "ticking ";
        int howMany = off.Length + on.Length;

        // Everything in it is its own box, pressed, or as good as.
        return what + (howMany == now.Row.EveryThing().Count()
            ? now.Game.Name
            : Named(off.Length > 0 ? off : on, "things in " + now.Game.Name));

        static IEnumerable<string> OnlyIn(AGameAsItStood one, AGameAsItStood other)
        {
            HashSet<string> there = new(other.Off.Select(each => each.ItsPath), StringComparer.OrdinalIgnoreCase);

            return one.Off.Where(each => !there.Contains(each.ItsPath)).Select(each => each.Name);
        }
    }

    private static IEnumerable<string> TheGamesOnlyIn(HowTheListStood one, HowTheListStood other)
    {
        HashSet<string> there = new(other.Games.Select(ItsFolder), StringComparer.OrdinalIgnoreCase);

        return one.Games.Where(each => !there.Contains(ItsFolder(each))).Select(each => each.Game.Name);
    }

    private static IEnumerable<string> WhatIsIn(int at, HowTheListStood list) =>
        list.Games[at].Game.Files.Select(each => each.RelativePath)
            .Concat(list.Games[at].Game.OwnOrNone.Select(each => each.Path))
            .Concat(TheAddOnsOf(at, list));

    private static IEnumerable<string> TheAddOnsOf(int at, HowTheListStood list) =>
        list.AddOns.Where(each => each.BelongsTo == at).Select(each => each.Path);

    // Two versions of a game can be in one folder, told apart by the installer.
    private static string ItsFolder(AGameAsItStood game) =>
        game.Game.InstallerWasChosen ? game.Game.Path + "|" + game.Game.Installer?.RelativePath : game.Game.Path;

    private static string TheNameOf(string path) => APath.GetFileName(path.TrimEnd('\\', '/'));

    private static string Named(string[] names, string several) =>
        names.Length == 1 ? names[0] : $"{names.Length} {several}";
}
