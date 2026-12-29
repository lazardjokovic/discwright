// ------------------------------------------------- several parts chosen
//
// Chosen together they are one part, called "several", so everything that
// moves a part or says where it is goes on asking after one.

// The parts chosen, one or several, by name.
function edTheChosen() {
    return arranging.part === "several" ? arranging.several : arranging.part ? [arranging.part] : [];
}

function edIsChosen(part) {
    return isAmong(edTheChosen(), part);
}

// These chosen: none, one as one always was, or several.
function edChooseThese(names) {
    if (names.length < 2) {
        edChoose(names.length === 1 ? names[0] : "");
        return;
    }

    arranging.several = names;
    edChoose("several");
}

// One more part chosen, or one fewer when it was chosen already, and what is
// grouped with it goes with it: these are the part and its group, the part
// first. A part that is not moved about, the border or the background, is
// never one of several.
function edChooseAsWell(these) {
    var names = [], had = edTheChosen(), at, out = isAmong(had, these[0]);

    for (at = 0; at < had.length; at++) {
        if (!isAmong(these, had[at]) && edMoves(had[at])) {
            names.push(had[at]);
        }
    }

    edChooseThese(out ? names : names.concat(these));
}

// Whether the key that chooses one more is held.
function edOneMoreIsHeld() {
    return !!window.event && (!!window.event.ctrlKey || !!window.event.shiftKey);
}

// A part's row pressed in the tools: that part and not its group, since the
// row is how one part of a group is come to.
function edChooseTheRow(part) {
    if (edOneMoreIsHeld() && edMoves(part)) {
        edChooseAsWell([part]);
    } else {
        edGoWhereAPictureIsShown(part);
        edChoose(part);
    }
}

// Of the parts chosen, each with the box it has now, those on the screen in
// sight. A picture taken off or kept to the other screen is not there.
function edEachChosen() {
    var names = edTheChosen(), each = [], at, box;

    for (at = 0; at < names.length; at++) {
        box = edBoxOfPart(names[at]);

        if (box) {
            each.push({ name: names[at], box: box });
        }
    }

    return each;
}

// Several chosen and some of them gone: only the others are chosen.
function edOnlyThoseStillThere() {
    var each, at, names = [];

    if (arranging.part !== "several") {
        return;
    }

    each = edEachChosen();

    for (at = 0; at < each.length; at++) {
        names.push(each[at].name);
    }

    arranging.several = names;
    arranging.part = names.length > 1 ? "several" : names.length === 1 ? names[0] : "";
}

// Of several chosen, those that have to be moved, each where it is now.
function edEachToMove() {
    var each = edEachChosen(), names = [], move = [], left, at;

    for (at = 0; at < each.length; at++) {
        names.push(each[at].name);
    }

    left = thoseNotCarried(theDesign(), names, edTheListIsAGames());

    for (at = 0; at < each.length; at++) {
        if (isAmong(left, each[at].name)) {
            move.push(each[at]);
        }
    }

    return move;
}

// Each of them put as far from where it was as they all went.
function edPutEach(each, dx, dy) {
    var at, box;

    for (at = 0; at < each.length; at++) {
        box = each[at].box;
        edPut(each[at].name, { left: box.left + dx, top: box.top + dy, width: box.width, height: box.height });
    }
}

// A press with Ctrl or Shift held: the part there is one more, and all of
// them are in hand. One already chosen is let go of only when the press ends
// where it began, so that they can be dragged by any of them. On no part, a
// box is begun, and what it takes in is added.
function edPressedForOneMore(part, at) {
    var was;

    part = part === "" || part === "border" || part === "background" ? "" : edMoves(part) ? part : "panel";

    if (!part) {
        edBeginABox(at, edTheChosen());
        return;
    }

    was = edIsChosen(part);

    if (!was) {
        edChooseAsWell(edWithItsGroup(part));
    }

    edTakeHoldOf(arranging.part, "", at, false);
    arranging.held.oneMore = true;
    arranging.held.takesOut = was ? edWithItsGroup(part) : null;
}

// A box begun on an empty place of the menu, to choose what it takes in.
// What was chosen before it goes along when it is on the screen in sight:
// Manual, Extras and Back are none of them on a main menu whose Exit stands
// by itself, and a border round nothing stopped the box being drawn.
function edBeginABox(at, had) {
    var kept = [], each;

    for (each = 0; each < had.length; each++) {
        if (edMoves(had[each]) && edBoxOfPart(had[each])) {
            kept.push(had[each]);
        }
    }

    arranging.held = { around: true, had: kept, x: at.x, y: at.y, moved: false };
    el("edGlass").setCapture();
}

// What a box drawn so far takes in, with what was chosen before it, and
// with any of a group the rest of it.
function edWhatABoxTakesIn(held, at) {
    var there = edWhatElseIsThere(""), names, all = held.had.slice(0), each, one, its;

    if (theDesign().line) {
        there.push({ name: "line", box: edTheLine() });
    }

    names = thoseNotCarried(theDesign(), thoseWhollyInside(there, theBoxBetween(held.x, held.y, at.x, at.y)), edTheListIsAGames());

    for (each = 0; each < names.length; each++) {
        its = edWithItsGroup(names[each]);

        for (one = 0; one < its.length; one++) {
            if (!isAmong(all, its[one])) {
                all.push(its[one]);
            }
        }
    }

    return all;
}

// The box as it is drawn, and a border on each part it takes in.
function edDrawTheBox(held, at) {
    var names = edWhatABoxTakesIn(held, at), boxes = [theBoxBetween(held.x, held.y, at.x, at.y)], each;

    for (each = 0; each < names.length; each++) {
        boxes.push(edBoxOfPart(names[each]));
    }

    held.takes = names;
    el("edEach").innerHTML = edOutlined(boxes);
    edSayOnly("<b>" + (names.length === 1 ? "1 part" : names.length + " parts") + "</b> &nbsp; Everything wholly inside the box is chosen when you let go.");
}

// Whether any of the parts chosen is in the way.
function edIsInTheWay(found) {
    var names = edTheChosen(), at;

    for (at = 0; at < names.length; at++) {
        if (isAPartInTheWay(names[at], found)) {
            return true;
        }
    }

    return false;
}

// Which of the parts chosen are pictures, the last first, so that taking one
// off moves none that is still to go.
function edThePicturesChosen() {
    var names = edTheChosen(), at, which = [];

    for (at = 0; at < names.length; at++) {
        if (names[at].indexOf("picture") === 0) {
            which.push(Number(names[at].substring(7)));
        }
    }

    return which.sort(function (one, other) { return other - one; });
}

function edTakeOffThePicturesChosen() {
    var which = edThePicturesChosen();

    if (which.length === 0) {
        return;
    }

    edDo(function (design) {
        var at;

        // The parts chosen go by the pictures' numbers, which are changing.
        arranging.part = "";

        for (at = 0; at < which.length; at++) {
            aPictureTakenOff(design, which[at]);
        }
    });
    edChoose("");
}

// The tools while several are chosen.
function edSeveralTools() {
    var pictures = edThePicturesChosen().length;
    var html = "<h3>Together</h3>";

    html += "<div class=\"edNote\">They move together, by the mouse or the arrow keys, and Undo puts them all back. Ctrl or Shift and a click adds a part or takes one out, on the menu or in the list of its parts.</div>";
    html += "<div class=\"edRow\">" + edB("Choose none", "edChoose('')")
        + (pictures > 0 ? edB(pictures === 1 ? "Take off the picture" : "Take off the " + pictures + " pictures", "edTakeOffThePicturesChosen()") : "") + "</div>";
    html += edGroupRow();

    return html;
}

