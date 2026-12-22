// Parts grouped and ungrouped: the rules. What a group is, and how one is
// tidied, is in design.js, theGroupsOf.

// The parts grouped with this one, itself among them, or none.
function theGroupOf(groups, name) {
    var at, names;

    for (at = 0; groups && at < groups.length; at++) {
        names = groups[at].split(" ");

        if (isAmong(names, name)) {
            return names;
        }
    }

    return [];
}

// Which group a part is in, the first being 1, or 0 for none.
function whichGroupIsIt(groups, name) {
    var at;

    for (at = 0; groups && at < groups.length; at++) {
        if (isAmong(groups[at].split(" "), name)) {
            return at + 1;
        }
    }

    return 0;
}

// The groups with these parts out of any they were in. A group left with
// one part is no group.
function theGroupsWithout(groups, names) {
    var left = [], at, each, had, kept;

    for (at = 0; groups && at < groups.length; at++) {
        had = groups[at].split(" ");
        kept = [];

        for (each = 0; each < had.length; each++) {
            if (!isAmong(names, had[each])) {
                kept.push(had[each]);
            }
        }

        if (kept.length > 1) {
            left.push(kept.join(" "));
        }
    }

    return left;
}

// These parts one group, out of whatever group any of them was in.
function theGroupsWith(groups, names) {
    return theGroupsWithout(groups, names).concat(names.length > 1 ? [names.join(" ")] : []);
}

// The design's groups after its pictures changed places, each picture's new
// place asked for by its old one, and -1 for one that is gone. A part goes
// by its number, so without this a picture taken off handed its place in a
// group to whichever picture moved up into its number.
function regroupAfter(design, many, nowAt) {
    var became = [], at, groups;

    for (at = 0; at < many; at++) {
        became.push(nowAt(at));
    }

    groups = theGroupsOf(design.groups, became);

    if (groups.length > 0) {
        design.groups = groups;
    } else {
        delete design.groups;
    }
}

// A picture taken off a design, and the groups told.
function aPictureTakenOff(design, gone) {
    var many = design.pictures.length;

    design.pictures.splice(gone, 1);
    regroupAfter(design, many, function (at) { return at === gone ? -1 : at > gone ? at - 1 : at; });
}

// A picture drawn a place later or earlier than it was, and the groups told.
function aPictureMovedInTheOrder(design, from, to) {
    var moved = design.pictures.splice(from, 1)[0];

    design.pictures.splice(to, 0, moved);
    regroupAfter(design, design.pictures.length, function (at) {
        return at === from ? to : at > from && at <= to ? at - 1 : at < from && at >= to ? at + 1 : at;
    });
}

