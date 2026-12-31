// ------------------------------------------------------- where things are

// An element's box on the stage, or null when it is not showing.
function edBoxOf(element) {
    var stage, its;

    if (!element || element.offsetWidth === 0) {
        return null;
    }

    stage = el("stage").getBoundingClientRect();
    its = element.getBoundingClientRect();

    // On the screen, and the menu may be drawn bigger than it is.
    return {
        left: onTheMenu(its.left - stage.left, arranging.size),
        top: onTheMenu(its.top - stage.top, arranging.size),
        width: onTheMenu(its.right - its.left, arranging.size),
        height: onTheMenu(its.bottom - its.top, arranging.size)
    };
}

// How solid a small button is drawn while arranging when this disc will not
// show it: there to be placed, and plainly not the others.
var A_SAMPLE_IS_DRAWN_AT = 0.35;

// Why this disc will not show one of its small buttons, in a sentence, or
// nothing when it will. By the same rules the page itself goes by, so the
// faded ones are those Try it leaves out.
//
// Without it the arranging page drew every small button alike, and nothing
// on it said that the real menu would show only some of them. Asked about on
// 11 December 2026, from the recordings for 2.1.0: The Witcher's page had
// three where its menu had the check alone.
function whyThisDiscHasNoUseFor(disc, name) {
    var look = disc ? disc.look : null, own;

    if (!disc) {
        return "";
    }

    if (name === "sound") {
        return disc.music || disc.moveSound || disc.pressSound ? "" : "No music or sounds are chosen for this disc.";
    }

    if (name === "check") {
        return aPreviewShowsTheCheck(disc) ? "" : "\"A list of what every file should be\" is not ticked, so the disc has nothing to check against.";
    }

    if (name === "manual" || name === "extras") {
        own = name === "manual" ? disc.manual : disc.extras;

        if (!own || String(own).length === 0) {
            return name === "manual" ? "No manual is chosen for the disc." : "No extras folder is chosen for the disc.";
        }

        return theDiscsOwnIsASmallButton(look, name) ? "" : "It is a row in the list. Tick \"Disc " + name + " as a small button\" to have it here.";
    }

    if (name === "open") {
        return thereIsAButtonThatOpensTheDisc(look) ? "" : "\"A small button that opens the disc\" is not ticked.";
    }

    return "";
}

// The small button's name, from the id it has on the page: "mute" is "sound".
function theIconOfAButton(id) {
    var at;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (ICONS_OF_A_MENU[at].id === id) {
            return ICONS_OF_A_MENU[at].name;
        }
    }

    return "";
}

// Whether a small button is one this disc will not show.
function edIsFaded(name) {
    return whyThisDiscHasNoUseFor(DISC, name) !== "";
}

// Which small buttons the arranging page draws, and which of them faded:
// { id: "shown" | "faded" | "hidden" } for every button of the row.
//
// The ones this disc will show, and nothing else unless somebody asks. Until
// 11 December 2026 every one the disc could have was drawn, the missing ones
// faded, and they still counted: in the lines a part is lined up with, in the
// size of the row's box, and in where each of the others went. The owner
// arranged The Witcher's with three where the disc had one and only Try it
// said what it would really look like. Asked for: hidden, and shown faded
// only when "Show buttons this disc does not have" is on, for placing a row a kept
// look will carry to a disc that has more.
function theSmallButtonsShownWhileArranging(disc, showTheOthers) {
    var shown = {}, at, icon;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = ICONS_OF_A_MENU[at];

        if (!icon.ofTheWindow) {
            shown[icon.id] = whyThisDiscHasNoUseFor(disc, icon.name) === "" ? "shown" : showTheOthers ? "faded" : "hidden";
        }
    }

    return shown;
}

// The small buttons drawn as theSmallButtonsShownWhileArranging says, and the
// row laid out again from those alone. Again after anything that draws a
// screen, which shows and hides the disc's own manual and extras by the
// page's rules and knows nothing of what is being arranged.
function edShowTheSmallButtons() {
    var shown = theSmallButtonsShownWhileArranging(DISC, arranging.showTheOthers === true), id, button;

    for (id in shown) {
        button = el(id);

        if (button) {
            button.style.display = shown[id] === "hidden" ? "none" : "block";
            button.style.opacity = shown[id] === "faded" ? String(A_SAMPLE_IS_DRAWN_AT) : "";
        }
    }

    // The page's own, which a test standing in for part of it may not have.
    if (typeof placeTheCornerButtons === "function") {
        placeTheCornerButtons();
    }
}

// "Show buttons this disc does not have", on or off. Not part of the design and
// not kept: it is how the page is looked at, not how the menu looks.
function edShowTheOthers(on) {
    arranging.showTheOthers = on;
    edShowTheSmallButtons();
    edDrawLines(null);

    // Drawn again as after any change, the size said under the menu too, but
    // nothing kept: the design is as it was.
    edChanged();
}

// Whether a small button is drawn at all just now. A hidden one has no box
// (see edBoxOf), so is never lined up with, held against or pressed.
function edIsDrawn(id) {
    var button = el(id);

    return !!button && button.offsetWidth > 0;
}

// The small buttons still in the row: one put somewhere of its own is not
// part of what is moved when the row is. A hidden one has no box and adds
// nothing. onlyTheDiscs leaves out the faded ones too, for the checks, which
// are about this disc and not the next a kept look goes on.
function edCornerButtons(onlyTheDiscs) {
    var boxes = [], at, id;

    for (at = 0; at < CORNER_BUTTONS.length; at++) {
        id = CORNER_BUTTONS[at];

        if (!(onlyTheDiscs && edIsFaded(theIconOfAButton(id)))
            && !anIconSitsApart(theDesignOf(DISC, true), id)) {
            boxes.push(edBoxOf(el(id)));
        }
    }

    return boxes;
}

// How far Close stands to the right of where the pair is put, which is
// where Minimise is: see placeTheWindowsButtons.
var CLOSE_STANDS_IN = 28;

// Whether one of the window's two buttons was put somewhere of its own.
function edIsApart(id) {
    return anIconSitsApart(theDesignOf(DISC, true), id);
}

// The cross and the dash, likewise.
function edWindowButtons() {
    var boxes = [];

    if (!edIsApart("tuck")) { boxes.push(edBoxOf(el("tuck"))); }
    if (!edIsApart("shut")) { boxes.push(edBoxOf(el("shut"))); }

    return boxes;
}

// A small button, from the name of the part it is: "icon.sound".
function edIconNamed(part) {
    var at;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (part === "icon." + ICONS_OF_A_MENU[at].name) {
            return ICONS_OF_A_MENU[at];
        }
    }

    return null;
}

// What sits under the list on the screen that is showing: the box around
// its buttons, since along a row the thing that holds them is far wider
// than they are.
function edActions() {
    return theBoxAround(edEachAction()) || (theDesign().exit ? null : edBoxOf(edWhatHoldsTheActions()));
}

function edWhatHoldsTheActions() {
    return edBoxOf(el("chooserBelow")) ? el("chooserBelow") : el("gameBelow");
}

// Manual, Extras, Back and Exit each, as they are drawn, null for one the
// screen does not show. Not Exit once it has a place of its own: it is
// still held by the same thing in the page, and counted here it stretched
// the box of the other three right across the menu to wherever Exit had
// been put.
function edEachAction() {
    var all = edWhatHoldsTheActions().getElementsByTagName("a"), boxes = [], at;

    for (at = 0; at < all.length; at++) {
        if (!(theDesign().exit && (all[at].id === "chooserExit" || all[at].id === "gameExit"))) {
            boxes.push(edBoxOf(all[at]));
        }
    }

    return boxes;
}

// The things a part chosen as one is made of, each where it is drawn: the
// buttons under the list, the small buttons, Close and Minimise. Nothing for
// a part that is one thing.
//
// xniwo, discwright#98, 20 December 2026: with a border frame drawn too
// small, the small buttons could be hidden under it, and choosing "Manual,
// Extras, Back, Exit" showed one box round them all, which said nothing of
// where each one was. Each is outlined now, over everything on the menu.
function edEachOf(part) {
    var boxes = part === "actions" ? edEachAction() : part === "corner" ? edCornerButtons() : part === "windowButtons" ? edWindowButtons() : [];
    var each = [], at;

    // A border on each part, where several are chosen.
    if (part === "several") {
        return edBoxesOf(edEachChosen());
    }

    for (at = 0; at < boxes.length; at++) {
        if (boxes[at]) {
            each.push(boxes[at]);
        }
    }

    return each.length > 1 ? each : [];
}

// Exit, on the screen that is showing.
function edExit() {
    return edBoxOf(el("chooserExit")) || edBoxOf(el("gameExit"));
}

// What the disc says in its line while a menu is arranged, when it is saying
// nothing of its own: what a check that found nothing wrong ends on, which
// is the line most discs will ever show and about as long as any.
function edTheLinesExample() {
    return checkVerdict(128, []);
}

// The line the disc talks on: where its words are, or would be. A disc at
// rest says nothing, so there is nothing to measure, and that is how the
// line came to lie over a button nobody knew it would reach (xniwo,
// 12 December 2026). Said for a moment when it is not, the screen fitted
// round it as a disc fits it, measured, and put away before anything is
// painted.
function edTheLine() {
    var line = el("stillWanted");

    if (line.style.display !== "none" && line.innerText !== "") {
        return theRoomALineIsGiven(edBoxOf(line), edBoxOf(el("underAll")));
    }

    return edWhileTheLineSays(edTheLinesExample(), function () {
        return theRoomALineIsGiven(edBoxOf(line), edBoxOf(el("underAll")));
    });
}

// Something measured while the line says these words, the screen fitted
// round them as a disc fits it, and the line put back as it was before
// anything is painted.
function edWhileTheLineSays(example, measure) {
    var line = el("stillWanted"), shown = line.style.display, words = line.innerText, got;

    line.innerText = example;
    line.style.display = "block";
    fitThePanel();
    got = measure();
    line.innerText = words;
    line.style.display = shown;
    fitThePanel();
    return got;
}

// What the checks say in the line to measure a screen round it: what a disc
// says while a game installs, which every disc with an installer says, and
// which is a line longer than the example in a panel as it comes.
function edTheWordsTheChecksMeasureBy() {
    var game = typeof DISC !== "undefined" && DISC && DISC.games ? DISC.games[edTheGameShown()] : null;

    return whatInstallingSays(game && game.name ? game.name : "the game");
}

// The line as the checks hold it against the rest, measured while it is
// said. With a place of its own, the room of three lines from there. In the
// panel, what the menu gives it: the list gives way to it, so it is the
// screen with no list to give that runs it off the panel's foot.
function edTheLineForTheChecks() {
    var line = el("stillWanted"), holds = el("underAll");

    return theLineSitsApart(DESIGN)
        ? theRoomALineIsGiven(edBoxOf(line), edBoxOf(holds))
        : theRoomALineHasInThePanel(edBoxOf(line), edBoxOf(holds));
}

// The room the line is given by the checks and by the box drawn round it,
// of where its words are and what holds them: no more than shows, since a
// long one scrolls inside what holds it, and never less than three lines.
// The example is two lines in a panel as it comes, and the first thing
// said to anybody trying a menu, that a preview has nothing to check, is
// three: measured by its example alone, the checks passed a button the
// real words then lay over by seven pixels. Seen on the test machine.
function theRoomALineIsGiven(words, holds) {
    var high;

    if (!words) {
        return null;
    }

    high = holds ? Math.min(words.height, holds.top + holds.height - words.top) : words.height;
    return { left: words.left, top: words.top, width: words.width, height: Math.max(high, 48) };
}

// The example left showing while the line is the part chosen, so there is
// something to see and take hold of, and taken away when another is. Or
// left showing whatever is chosen, when it is asked to be: xniwo,
// discwright#98, 20 December 2026, the message "disappearing when you
// click away", while the parts around it were being arranged.
function edShowTheLineWhileItIsChosen() {
    var line = el("stillWanted");

    edShowTheInstallBarWithTheLine();

    if (edTheMessageIsShown() && (line.style.display === "none" || line.innerText === "")) {
        line.innerText = edTheLinesExample();
        line.style.display = "block";
        arranging.lineIsAnExample = true;
        fitThePanel();
    } else if (!edTheMessageIsShown() && arranging.lineIsAnExample) {
        arranging.lineIsAnExample = false;

        if (line.innerText === edTheLinesExample()) {
            line.innerText = "";
            line.style.display = "none";
            fitThePanel();
        }
    }
}

// Whether the message's example is shown: while it is chosen, or always
// when it is kept showing.
function edTheMessageIsShown() {
    return edIsChosen("line") || arranging.messageShown === true;
}

// The message kept showing whatever is chosen, or shown only while it is.
// How somebody arranges, not how the menu looks: kept with the grid.
function edShowTheMessage(shown) {
    arranging.messageShown = shown === true;
    edShowTheLineWhileItIsChosen();
    edDrawChosen();
    edDrawTools();
    edKeepTheDesk();
}

// What the other three are called: with Exit while it is among them.
function edActionsWords() {
    return theDesign().exit ? "Manual, Extras, Back" : "Manual, Extras, Back, Exit";
}

// Which small button is under a point, or null.
function edIconAt(x, y) {
    var at;

    for (at = ICONS_OF_A_MENU.length - 1; at >= 0; at--) {
        if (isIn(edBoxOf(el(ICONS_OF_A_MENU[at].id)), x, y)) {
            return ICONS_OF_A_MENU[at];
        }
    }

    return null;
}

function edButtons() {
    var all = el("panel").getElementsByTagName("a"), boxes = [], at;

    for (at = 0; at < all.length; at++) {
        if ((" " + all[at].className + " ").indexOf(" btn ") >= 0) {
            boxes.push(edBoxOf(all[at]));
        }
    }

    return boxes;
}

function edHeadings() {
    var all = el("panel").getElementsByTagName("h1"), boxes = [], at;

    for (at = 0; at < all.length; at++) {
        boxes.push(edBoxOf(all[at]));
    }

    return boxes;
}

// Where the heading is put, and not where the page drew it: turned, its own
// box on the page is the one round its corners, which is what the checks want
// and not what is dragged. Turned about its middle, which stays where it was.
function edTheHeadingAsPut() {
    var all = el("panel").getElementsByTagName("h1"), boxes = [], at, box;

    for (at = 0; at < all.length; at++) {
        box = edBoxOf(all[at]);

        if (box && theDesign().headingTurned > 0) {
            box = {
                left: Math.round(box.left + (box.width - all[at].offsetWidth) / 2), top: Math.round(box.top + (box.height - all[at].offsetHeight) / 2),
                width: all[at].offsetWidth, height: all[at].offsetHeight
            };
        }

        boxes.push(box);
    }

    return theBoxAround(boxes);
}

// Whether something in the page is inside the thing with this name.
function edIsIn(node, id) {
    var steps = 0;

    while (node && steps < 8) {
        if (node.id === id) {
            return true;
        }

        node = node.parentNode;
        steps++;
    }

    return false;
}

