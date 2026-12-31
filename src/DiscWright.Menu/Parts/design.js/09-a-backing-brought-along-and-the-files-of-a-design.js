// The rules that give a part taken out of the panel the backing it had
// there, as the text of a style sheet, or nothing.
//
// A plain button is nearly see-through, and so are "Pick a game", the
// heading and the line about add-ons: all of them are read against the
// panel's dark backing and none of them has one of its own. Out of the panel
// they were left on the bare picture, and over a bright one could not be
// read: the grey add-ons and "Pick a game" over the test picture on
// 7 December 2026, and the first two games of a real disc with a lighthouse's
// beam behind them on 8 December. Somebody could give the buttons a colour,
// but only after noticing, and nothing could be given to the words.
//
// So each brings the panel's backing with it, without being asked:
//
//   the list      a plate behind all of it, "Pick a game" and the line about
//                 add-ons included, the panel's colour
//   the heading   a plate behind its words
//   a button      under the list or Exit, on its own or in a row: the colour
//                 it showed on the panel, the panel's coming through its own
//
// A plate is drawn as the part's own background and a shadow spread around
// it, so nothing is a pixel from where it was: what holds the list has the
// width of its buttons, and padding would have moved them. The buttons take
// the colour themselves because what holds them can be empty, on a disc
// with no manual and no extras whose Exit went somewhere else, and an empty
// plate is a dark box about nothing.
//
// Not when the buttons wear a picture, which is their backing and somebody's
// whole look, and not when the panel was made to show nothing: its colour
// let through by nought is no plate at all, which is how to have none.
//
// And not for a part that stands wholly on the panel, which is where sits
// says it is. The panel is still drawn under it, so a plate there was the
// backing twice: a heading, a list or a button taken out and put down on
// the panel again came out darker than it went in, the list's plate a
// band past its buttons. xniwo, 12 December 2026, over a photograph, where
// it shows most. Given no sits, as before: every part out brings it.
function theRulesOfABackingBroughtAlong(design, sits) {
    var rules = "", colour, share, plate, buttons, states, at, where, which, mixed, actionsOut, exitOut, exitAlone;

    if (!design || (design.buttons && design.buttons.picture)) {
        return "";
    }

    colour = design.panel ? design.panel.colour : "#060E11";
    share = design.panel ? design.panel.opacity : 58;

    if (share === 0) {
        return "";
    }

    plate = theSameColourThrough(colour, share);

    if (design.heading && !isWhollyOnThePanel(design.heading, sits)) {
        rules += "h1 { " + aColourLetThrough(colour, share) + " box-shadow: 0 0 0 " + AROUND_A_HEADING + "px " + plate.clear + "; }\n";
    }

    // Four up, because what holds a list ends a button's gap under its last
    // button: the plate keeps as much above "Pick a game" as under the list.
    //
    // And "Pick a game" is given a line of twelve pixels exactly. Left to
    // its lettering it is a fraction over, what holds the list then ends
    // part of the way down a pixel, and its background and the shadow
    // around it each paint that pixel in part: a line a shade lighter right
    // across the plate, under the list. Measured in the real mshta on
    // 8 December 2026: 51 parts in a hundred there for 58 everywhere else.
    if (design.list && !design.listOfAGame && !isWhollyOnThePanel(design.list, sits)) {
        rules += "#chooserOwn, #gameOwn { " + aColourLetThrough(colour, share) + " box-shadow: 0 -4px 0 " + AROUND_A_LIST + "px " + plate.clear + "; }\n"
            + "#chooserOwn .hint { line-height: 12px; }\n";
    }

    // Each screen's list by where that screen has it: one of them may be
    // on the panel and the other not.
    if (design.list && design.listOfAGame) {
        if (!isWhollyOnThePanel(design.list, sits)) {
            rules += "#chooserOwn { " + aColourLetThrough(colour, share) + " box-shadow: 0 -4px 0 " + AROUND_A_LIST + "px " + plate.clear + "; }\n"
                + "#chooserOwn .hint { line-height: 12px; }\n";
        }

        if (!isWhollyOnThePanel(design.listOfAGame, sits)) {
            rules += "#gameOwn { " + aColourLetThrough(colour, share) + " box-shadow: 0 -4px 0 " + AROUND_A_LIST + "px " + plate.clear + "; }\n";
        }
    }

    // The line the disc talks on, off the panel: its words alone, since
    // what holds them is there when they are not. Nothing above or below
    // them, so a line that says nothing is a plate of no height.
    if (design.line && !isWhollyOnThePanel(design.line, sits)) {
        rules += "#stillWanted { " + aColourLetThrough(colour, share) + " padding: 0 8px; }\n";
    }

    // Exit goes with the other three unless it was put somewhere of its own.
    actionsOut = !!design.actions && !isWhollyOnThePanel(design.actions, sits);
    exitOut = design.exit ? !isWhollyOnThePanel(design.exit, sits) : actionsOut;

    if (!actionsOut && !exitOut) {
        return rules;
    }

    // Every state the page gives a button a colour of its own for: as it
    // comes, the one to press next, and one that cannot be pressed.
    buttons = design.buttons;
    states = [
        ["", buttons ? buttons.colour : "#122026", buttons ? buttons.opacity : 22],
        [".next", "#103A3E", 55],
        [".dead", "#0A1114", 18]
    ];

    // Exit on its own when it is the only one out, or the only one still on
    // the panel: then it is written after the others, and wins by its names.
    exitAlone = exitOut !== actionsOut;

    for (at = 0; at < states.length; at++) {
        which = states[at][0];

        if (actionsOut) {
            where = "#chooserBelow .btn" + which + ", #gameBelow .btn" + which;
            mixed = oneColourOverAnother(states[at][1], states[at][2], colour, share);
            rules += where + " { background: " + mixed.solid + ";" + (mixed.clear !== mixed.solid ? " background: " + mixed.clear + ";" : "") + " }\n";
        }

        if (exitAlone) {
            where = "#chooserBelow #chooserExit" + which + ", #gameBelow #gameExit" + which;
            mixed = oneColourOverAnother(states[at][1], states[at][2], colour, exitOut ? share : 0);
            rules += where + " { background: " + mixed.solid + ";" + (mixed.clear !== mixed.solid ? " background: " + mixed.clear + ";" : "") + " }\n";
        }
    }

    return rules;
}

// Whether a part stands wholly on the panel: inside its edges, from its top
// to its bottom where it has one, and from its top alone where the page
// gives it the height of what is in it. Never, when where the panel sits
// was not said.
function isWhollyOnThePanel(part, sits) {
    if (!sits || !part) {
        return false;
    }

    return part.left >= sits.left && part.left + part.width <= sits.left + sits.width
        && part.top >= sits.top && (part.height > 0 ? part.top + part.height : part.top) <= sits.top + sits.height;
}

// Whether a file of the design is named from the top of a drive or a share
// rather than from beside the page: only ever while somebody is arranging.
function isNamedFromADrive(name) {
    var said = String(name || "");

    return /^[A-Za-z]:/.test(said) || said.substring(0, 2) === BACKSLASH + BACKSLASH;
}

// A file of the design as a page's markup and style ask for it. One beside
// the page is asked for by its name. One from somebody's own folders is
// written as an address, because a style reads a backslash as the start of
// something else and a path of them came out as no picture at all; a percent
// and a hash are written as their codes, since in an address they mean
// something a file's name does not.
//
// In the page a menu is arranged in, a picture from somebody's own folders is
// never asked for as it is: the page asks DiscWright for a copy written from
// its pixels alone and shows that, or nothing while it waits. The page that
// arranges puts what does that into showAPictureFromADrive as it loads; a
// disc's menu leaves it empty, and names its pictures beside itself, as
// DiscWright wrote them. Put there rather than asked for by name, because
// nothing a disc carries may lean on what arranges, which is never on one.
var showAPictureFromADrive = null;

function asThePageAsksForAFile(name) {
    var said = String(name || "");

    if (!isNamedFromADrive(said)) {
        return said;
    }

    if (showAPictureFromADrive) {
        said = showAPictureFromADrive(said);

        if (said === "") {
            return "";
        }
    }

    said = said.split("%").join("%25").split("#").join("%23").split(BACKSLASH).join("/");

    return said.charAt(0) === "/" ? "file:" + said : "file:///" + said;
}

// Where a file of the design is, as Windows wants a path: its own when it is
// named from a drive, and otherwise under the menu's folder on the disc.
function whereAFileOfTheDesignIs(discFolder, name) {
    return isNamedFromADrive(name) ? String(name) : onTheDisc(discFolder, "AUTORUN/" + name);
}

// Whether the window is cut to the outline of its border: only a menu with
// no frame, a border to take the outline from, and somebody having asked.
// A window with a frame cut to a shape loses its title bar in pieces.
function theWindowTakesTheBordersShape(design, look) {
    return !!design && design.shaped === true && design.border !== "" && theWindowHasNoFrame(look);
}

// How round the corners of a window with no frame may be cut, at most, in
// the menu's own pixels. MenuDesign.RoundedMost.
var ROUNDED_MOST = 40;

// The most pictures one menu holds, which is more than a menu this size has
// room for: a list with no end is a page that never finishes loading from a
// CD. MenuDesign.MostPictures. And what is said to somebody adding one more.
// Sixty since 2.6.0, and twenty before: a disc may hold thirty games, and
// each may have a background of its own.
var MOST_PICTURES = 60;
var NO_MORE_PICTURES = "This menu has sixty pictures already, which is as many as one holds.";

// Whether the window's corners are cut round: a menu with no frame, whose
// design asked, and which is not cut to its border's outline instead, which
// gives it its corners. xniwo, discwright#98, 20 December 2026: "Rounded
// corner options for a menu when there is no border frame added".
function theWindowHasRoundCorners(design, look) {
    return !!design && design.rounded > 0 && theWindowHasNoFrame(look) && !theWindowTakesTheBordersShape(design, look);
}

// Whether the window is cut at all, either way: it waits off the screen
// until it is, so that nobody sees it square first.
function theWindowIsCut(design, look) {
    return theWindowTakesTheBordersShape(design, look) || theWindowHasRoundCorners(design, look);
}

// What the helper is told to cut the window to: the border, where it is on
// the disc, or its corners round by so many pixels.
function whatTheWindowIsCutTo(design, look, discFolder) {
    return theWindowTakesTheBordersShape(design, look) ? whereAFileOfTheDesignIs(discFolder, design.border) : "round:" + design.rounded;
}

// What shapes the window, as the line a shell runs: the helper beside the
// page, told the window's title, the picture, and the size of the page.
// Every part in quotes of its own, and nothing in a part that could end
// them: the title is this page's own invention and the paths are the disc's.
function theLineThatShapesTheWindow(helper, title, picture) {
    return "\"" + helper + "\" \"" + title + "\" \"" + picture + "\" " + STAGE_WIDE + " " + STAGE_HIGH;
}

