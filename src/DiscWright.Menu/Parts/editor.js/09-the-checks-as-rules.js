// ------------------------------------------------------------ the checks
//
// xniwo, discwright#98, 8 December 2026: "a potential checklist to ensure
// the menu works". What it checks is what the owner chose: that Install and
// Play can be reached, that Exit can, that nothing runs off the menu, and
// that nothing sits on anything else. Said while the menu is arranged,
// rather than found on a burned disc.

// How far two boxes must cover each other, both ways, before one is said to
// be on the other, and how far a box must run past an edge before it is
// said to run off. Parts put edge to edge touch and are not on each other,
// and a pixel of a rounded drag is nobody's mistake.
var A_PIXEL_OR_TWO = 2;

// Every pair of parts whose boxes cover each other by more than that, each
// pair once, in the order the parts are given. parts are { name, box }; a
// part with no box is not on the screen, and is left out.
function whatSitsOnWhat(parts) {
    var found = [], a, b, one, other, wide, high;

    for (a = 0; parts && a < parts.length; a++) {
        for (b = a + 1; b < parts.length; b++) {
            one = parts[a].box;
            other = parts[b].box;

            if (!one || !other) {
                continue;
            }

            wide = Math.min(one.left + one.width, other.left + other.width) - Math.max(one.left, other.left);
            high = Math.min(one.top + one.height, other.top + other.height) - Math.max(one.top, other.top);

            if (wide > A_PIXEL_OR_TWO && high > A_PIXEL_OR_TWO) {
                found.push({ one: parts[a].name, other: parts[b].name });
            }
        }
    }

    return found;
}

// Every part whose box runs past an edge of the menu by more than a pixel
// or two, with the first edge it runs past of left, top, right and bottom.
// Then, for a window that takes its border's shape, every part with any of
// itself in what is cut away, a pixel or two in from its edges: outside is
// what whatIsOutside found, one to a pixel, 1 for cut away, or null for a
// window of the menu's own shape. A part with no box is left out.
function whatRunsOffTheMenu(parts, outside) {
    var found = [], at, box, edge;

    for (at = 0; parts && at < parts.length; at++) {
        box = parts[at].box;

        if (!box) {
            continue;
        }

        edge = box.left < -A_PIXEL_OR_TWO ? "left"
            : box.top < -A_PIXEL_OR_TWO ? "top"
            : box.left + box.width > STAGE_WIDE + A_PIXEL_OR_TWO ? "right"
            : box.top + box.height > STAGE_HIGH + A_PIXEL_OR_TWO ? "bottom"
            : outside && howMuchIsCutAway(box, outside) > 0 ? "shape"
            : "";

        if (edge) {
            found.push({ name: parts[at].name, edge: edge });
        }
    }

    return found;
}

// Of what was found while the disc's line was said, only what the line is
// in: a part off the menu that is the line, a pair one of which is.
//
// The checks measured the line with the screen fitted round it, the list
// cut short to make it room, and everything else as the screen stands at
// rest, the list at its full height and Exit that much lower. So a line
// that fits was said to lie over an Exit that is not there while the line
// is: three crosses on a full disc nobody had arranged. Seen on the test
// machine, 14 December 2026, on fourteen games with a manual and extras.
// Now each is measured as it stands with the other, and what the screen
// fitted round the line finds about anything else is not news: the same
// parts were measured at rest, which is how they are seen.
function onlyWhatTheLineIsIn(found) {
    var kept = [], at;

    for (at = 0; found && at < found.length; at++) {
        if (found[at].name === "line" || found[at].one === "line" || found[at].other === "line") {
            kept.push(found[at]);
        }
    }

    return kept;
}

// The room the line has in the panel, of where its words are and what holds
// them: what shows of it, and no more. The screen was fitted round words as
// long as a disc says while it installs, so this is what the menu gives
// such a line, cut to whole lines and scrolling past that. A line with a
// place of its own is measured by theRoomALineIsGiven instead.
function theRoomALineHasInThePanel(words, holds) {
    if (!words) {
        return null;
    }

    return { left: words.left, top: words.top, width: words.width,
        height: holds ? Math.min(words.height, holds.top + holds.height - words.top) : words.height };
}

// Whether the part in hand is in the way where it stands: on another part,
// or off the menu, by what edCheckThisScreen found on the screen showing.
// Exit is held against the others by itself, see edCheckThisScreen, and a
// part the checks do not hold against anything, the panel or a picture, is
// never in the way.
//
// xniwo, 12 December 2026: the checks said afterwards, in a list, that a
// part had been put on another, and nothing said so on the part while it
// was being put there. The owner agreed that the box round it should.
function isAPartInTheWay(part, found) {
    var on, off, at;

    if (!part || !found) {
        return false;
    }

    on = (found.on || []).concat(found.exitOn || []);
    off = (found.off || []).concat(found.exitOff || []);

    for (at = 0; at < on.length; at++) {
        if (on[at].one === part || on[at].other === part) {
            return true;
        }
    }

    for (at = 0; at < off.length; at++) {
        if (off[at].name === part) {
            return true;
        }
    }

    return false;
}

// How many pixels of a box are cut away, leaving out a pixel or two all
// round it, as the edges are left out.
function howMuchIsCutAway(box, outside) {
    var left = Math.max(0, Math.ceil(box.left) + A_PIXEL_OR_TWO), right = Math.min(STAGE_WIDE, Math.floor(box.left + box.width) - A_PIXEL_OR_TWO);
    var top = Math.max(0, Math.ceil(box.top) + A_PIXEL_OR_TWO), bottom = Math.min(STAGE_HIGH, Math.floor(box.top + box.height) - A_PIXEL_OR_TWO);
    var cut = 0, x, y;

    for (y = top; y < bottom; y++) {
        for (x = left; x < right; x++) {
            if (outside[y * STAGE_WIDE + x] === 1) {
                cut++;
            }
        }
    }

    return cut;
}

// The lines the checks give, from what they found on every screen the
// disc has: found.chooser, the main menu's, or null on a disc of one game,
// and found.games, one for each game's screen. Each has on and off for the
// parts and exitOn and exitOff for Exit, as edCheckThisScreen finds them.
// showing is the screen showing, "chooser" or the number of a game. It is
// looked at first, then the main menu and the games in order, and a line
// about any but the screen showing says which screen it is about.
//
// say holds the words that are the disc's own: say.part(name), a part as
// it goes in the middle of a sentence; say.game(index), a game's name; and
// what a game's own buttons are called, say.list of one game's and
// say.lists of all of them, which on a disc of installers are both
// "Install and Play".
//
// Each line is { ok, words } and, when it is not ok, part and screen, to go
// and see it. The first is a game's own buttons, and on the main menu the
// list of games they are reached through; the second is Exit; then one line
// for each part off the menu, or one saying there is none; then one for
// each two parts on each other, or one saying there are none. The same
// thing found on several screens is said once, about the first of them.
function whatTheChecksSay(found, showing, say) {
    var order = [showing, "chooser"], screens = [], lines = [], list = [], exit = [], off = [], on = [], s, f, at, each, screen;

    for (at = 0; found.games && at < found.games.length; at++) {
        order.push(at);
    }

    for (at = 0; at < order.length; at++) {
        if ((order[at] === "chooser" ? found.chooser : found.games && found.games[order[at]]) && !aScreenIn(screens, order[at])) {
            screens.push(order[at]);
        }
    }

    for (s = 0; s < screens.length; s++) {
        screen = screens[s];
        f = screen === "chooser" ? found.chooser : found.games[screen];

        for (at = 0; at < f.off.length; at++) {
            addAProblemOnce(off, { name: f.off[at].name, edge: f.off[at].edge, screen: screen }, ["name", "edge"]);

            if (f.off[at].name === "list") {
                addAProblemOnce(list, { onTheMainMenu: screen === "chooser", edge: f.off[at].edge, screen: screen }, ["onTheMainMenu", "edge"]);
            }
        }

        for (at = 0; at < f.on.length; at++) {
            each = f.on[at];
            addAProblemOnce(on, { one: each.one, other: each.other, screen: screen }, ["one", "other"]);

            if (each.one === "list" || each.other === "list") {
                addAProblemOnce(list, { onTheMainMenu: screen === "chooser", other: each.one === "list" ? each.other : each.one, screen: screen },
                    ["onTheMainMenu", "other"]);
            }
        }

        for (at = 0; at < f.exitOff.length; at++) {
            addAProblemOnce(exit, { edge: f.exitOff[at].edge, screen: screen }, ["edge"]);
        }

        for (at = 0; at < f.exitOn.length; at++) {
            if (f.exitOn[at].one === "exit") {
                addAProblemOnce(exit, { other: f.exitOn[at].other, screen: screen }, ["other"]);
            }
        }
    }

    // The install page of each game a set gathers, after the screens: it is
    // only reached from its game's, and is about the panel that holds it.
    for (s = 0; found.installs && s < found.installs.length; s++) {
        f = found.installs[s];

        for (at = 0; at < f.off.length; at++) {
            addAProblemOnce(off, { name: "installPage", edge: f.off[at].edge, screen: f.game }, ["name", "edge"]);
        }

        for (at = 0; at < f.on.length; at++) {
            addAProblemOnce(on, { one: "installPage", other: f.on[at].other, screen: f.game }, ["one", "other"]);
        }
    }

    // The install page by the game it is for, and not by the screen it is
    // on, since nobody can be on it while arranging.
    function named(name, screen) {
        return name === "installPage" ? "the install page of " + say.game(screen) : say.part(name);
    }

    function whereFor(name, screen) {
        return name === "installPage" ? "" : where(screen);
    }

    // Show goes to the game's screen and chooses the panel, which is what
    // has to be bigger or put elsewhere for its install page to fit.
    function toShow(name) {
        return name === "installPage" ? "panel" : name;
    }

    function where(screen) {
        return screen === showing ? "" : screen === "chooser" ? " On the main menu." : " On the screen for " + say.game(screen) + ".";
    }

    function runsOff(edge, plural) {
        return edge === "shape" ? (plural ? "are" : "is") + " cut away by the border's shape"
            : (plural ? "run" : "runs") + " off the " + edge + " edge";
    }

    if (list.length === 0) {
        lines.push({ ok: true, words: say.lists + " can be reached." });
    } else if (list[0].onTheMainMenu) {
        lines.push({
            ok: false, part: "list", screen: list[0].screen,
            words: "The list of games " + (list[0].edge ? runsOff(list[0].edge, false) : "overlaps " + say.part(list[0].other)) + "." + where(list[0].screen)
        });
    } else {
        lines.push({
            ok: false, part: "list", screen: list[0].screen,
            words: say.list + " " + (list[0].edge ? runsOff(list[0].edge, true) : "overlap " + say.part(list[0].other)) + "." + where(list[0].screen)
        });
    }

    lines.push(exit.length === 0
        ? { ok: true, words: "Exit can be reached." }
        : {
            ok: false, part: "exit", screen: exit[0].screen,
            words: "Exit " + (exit[0].edge ? runsOff(exit[0].edge, false) : "overlaps " + say.part(exit[0].other)) + "." + where(exit[0].screen)
        });

    if (off.length === 0) {
        lines.push({ ok: true, words: "Nothing runs off the menu." });
    }

    for (at = 0; at < off.length; at++) {
        lines.push({
            ok: false, part: toShow(off[at].name), screen: off[at].screen,
            words: (off[at].edge === "shape" ? "Cut away by the border's shape: " : "Off the " + off[at].edge + " edge: ")
                + named(off[at].name, off[at].screen) + "." + whereFor(off[at].name, off[at].screen)
        });
    }

    if (on.length === 0) {
        lines.push({ ok: true, words: "No part is on another." });
    }

    for (at = 0; at < on.length; at++) {
        lines.push({
            ok: false, part: toShow(on[at].one), screen: on[at].screen,
            words: "On each other: " + named(on[at].one, on[at].screen) + " and " + say.part(on[at].other) + "." + whereFor(on[at].one, on[at].screen)
        });
    }

    return lines;
}

// Whether a screen is among these already: "chooser", or a game's number.
function aScreenIn(screens, screen) {
    var at;

    for (at = 0; at < screens.length; at++) {
        if (screens[at] === screen) {
            return true;
        }
    }

    return false;
}

// Adds a problem unless one the same in what matters is already there: the
// same thing found on both screens is said once, about the first.
function addAProblemOnce(problems, problem, matters) {
    var at, k, same;

    for (at = 0; at < problems.length; at++) {
        same = true;

        for (k = 0; k < matters.length; k++) {
            if (problems[at][matters[k]] !== problem[matters[k]]) {
                same = false;
            }
        }

        if (same) {
            return;
        }
    }

    problems.push(problem);
}

