// --------------------------------------------------------------- choosing

// With one column of tools, it turns to what was chosen: but not for one
// more of several, which is as likely chosen from the parts it is showing.
function edChoose(part) {
    arranging.part = part;
    arranging.tab = part === "several" ? arranging.tab : part ? "part" : "parts";
    edDrawLines(null);
    edDrawChosen();
    edDrawTools();
    edSay();
}

function edBoxOfAPicture(at) {
    var picture = DESIGN && DESIGN.pictures[at];

    // Nowhere on a screen it is not drawn on: not found, lined up with or
    // checked against there.
    return picture && el("picture" + at) && aPictureIsOnTheScreen(picture, picturesAreOn, picturesAreOnGame) ? { left: picture.left, top: picture.top, width: picture.width, height: picture.height } : null;
}

function edDrawChosen() {
    var chosen = el("edChosen"), box;
    var handles = ["nw", "n", "ne", "e", "se", "s", "sw", "w"], at, h, show;

    edOnlyThoseStillThere();
    edShowTheLineWhileItIsChosen();
    box = arranging.part ? edBoxOfPart(arranging.part) : null;
    el("edEach").innerHTML = box ? edOutlined(edEachOf(arranging.part)) : "";

    if (!box) {
        chosen.style.display = "none";
        return;
    }

    // Red, and a whole line rather than dashes, while it is on another part
    // or off the menu: see isAPartInTheWay. Only the screen showing is
    // measured, which is a few boxes and nothing drawn again, so it keeps up
    // with a drag.
    arranging.inTheWay = edIsInTheWay(edCheckThisScreen());
    edDressChosen();

    chosen.style.left = box.left + "px";
    chosen.style.top = box.top + "px";
    chosen.style.width = box.width + "px";
    chosen.style.height = box.height + "px";
    chosen.style.display = "block";

    for (at = 0; at < handles.length; at++) {
        h = el("edH" + handles[at]);
        show = edStretchesBy(arranging.part, handles[at]);
        h.style.display = show ? "block" : "none";
        h.style.left = (handles[at].indexOf("w") >= 0 ? -5 : handles[at].indexOf("e") >= 0 ? box.width - 6 : Math.round(box.width / 2) - 5) + "px";
        h.style.top = (handles[at].indexOf("n") >= 0 ? -5 : handles[at].indexOf("s") >= 0 ? box.height - 6 : Math.round(box.height / 2) - 5) + "px";
        h.style.cursor = handles[at] + "-resize";
    }

    edPlaceTheTurningHandle(box);
}

// What a part's turn is kept in, and by which name: a picture, or the design
// for the heading. Null for everything else, which is not turned.
function edWhatIsTurned(part) {
    var picture;

    if (part === "heading") {
        return { of: theDesign(), name: "headingTurned" };
    }

    picture = part.indexOf("picture") === 0 ? theDesign().pictures[Number(part.substring(7))] : null;

    return picture ? { of: picture, name: "turned" } : null;
}

// The turning handle put where the part's turn leaves it, and shown for one
// that can be turned: a picture, or the heading. The background's turn is in
// its tools, for it has no box to hold a handle.
function edPlaceTheTurningHandle(box) {
    var h = el("edHturn"), it = edWhatIsTurned(arranging.part), to;

    if (!it) {
        h.style.display = "none";
        return;
    }

    to = whereTheTurningHandleIs(box, it.of[it.name], STAGE_WIDE, STAGE_HIGH);
    h.style.left = (to.x - box.left - 6) + "px";
    h.style.top = (to.y - box.top - 6) + "px";
    h.style.display = "block";
}

// The part in hand turned to where the pointer is. Alt turns it freely.
function edTurnThePartInHand(held, at) {
    var it = edWhatIsTurned(held.part);
    var turned = it ? howFarAPictureIsTurnedTo(held.box, at.x, at.y, window.event.altKey) : null;

    if (turned === null) {
        return;
    }

    if (turned === 0) {
        delete it.of[it.name];
    } else {
        it.of[it.name] = turned;
    }

    arranging.note = "<b>Turned " + turned + "</b> &nbsp; Degrees clockwise. It is pulled to every fifteenth. Hold Alt to turn it freely.";
    wearTheDesign();
    edDrawChosen();
    edDrawTools();
    edSay();
}

// What the part in hand is lined up with, drawn: every line it shares, from
// one box to the other, a box round each part it shares one with, and its
// own dashed box turned the lines' colour. lines are whatLinesUp's and
// others the parts they were asked about; nothing takes it all away.
//
// The pull alone was not enough to go by: it is six pixels, it is felt and
// not seen, and it said nothing of which of a dozen things had done the
// pulling.
function edDrawLines(lines, others) {
    var html = "", boxed = {}, at, p, line, box;

    for (at = 0; lines && at < lines.length; at++) {
        line = lines[at];

        if (line.across !== undefined) {
            html += edALine(Math.min(Math.floor(line.across), STAGE_WIDE - 1), line.from, 1, line.to - line.from);
        } else {
            html += edALine(line.from, Math.min(Math.floor(line.down), STAGE_HIGH - 1), line.to - line.from, 1);
        }

        for (p = 0; p < line.parts.length; p++) {
            if (!boxed[line.parts[p]]) {
                boxed[line.parts[p]] = true;
                box = others[line.parts[p]].box;
                html += "<div class=\"edWith\" style=\"left: " + box.left + "px; top: " + box.top + "px; width: " + box.width
                    + "px; height: " + box.height + "px;\"></div>";
            }
        }
    }

    el("edGuides").innerHTML = html;
    arranging.linedUp = !!html;
    edDressChosen();
}

// What the box round the part in hand wears: the lines' colour when it is
// lined up with something, and red when it is in the way.
function edDressChosen() {
    el("edChosen").className = (arranging.linedUp ? "edLinedUp" : "") + (arranging.inTheWay ? (arranging.linedUp ? " " : "") + "edInTheWay" : "");
}

// A dotted box round each of them, over everything drawn on the menu.
function edOutlined(boxes) {
    var html = "", at;

    for (at = 0; at < boxes.length; at++) {
        html += "<div class=\"edEach\" style=\"left: " + boxes[at].left + "px; top: " + boxes[at].top + "px; width: " + boxes[at].width
            + "px; height: " + boxes[at].height + "px;\"></div>";
    }

    return html;
}

function edALine(left, top, wide, high) {
    return "<div class=\"edLine\" style=\"left: " + left + "px; top: " + top + "px; width: " + wide + "px; height: " + high + "px;\"></div>";
}

// The same in words, for the line under the stage: "the heading, the middle
// of the window". Nothing when there is nothing.
function edWhatItIsLinedUpWith(lines, others) {
    var names = [], said = {}, at, p, name;

    function say(name) {
        if (!said[name]) {
            said[name] = true;
            names.push(name);
        }
    }

    function either(part) {
        return part < 0 ? "the edge of the window" : edInASentence(others[part].name);
    }

    for (at = 0; lines && at < lines.length; at++) {
        for (p = 0; !lines[at].gap && p < lines[at].parts.length; p++) {
            say(edInASentence(others[lines[at].parts[p]].name));
        }
    }

    for (at = 0; lines && at < lines.length; at++) {
        if (lines[at].gap) {
            say("the middle of the space between " + either(lines[at].between[0]) + " and " + either(lines[at].between[1]));
        }
    }

    for (at = 0; lines && at < lines.length; at++) {
        if (lines[at].stage) {
            name = lines[at].across !== undefined ? lines[at].across : lines[at].down;
            say(name === 0 || name === (lines[at].across !== undefined ? STAGE_WIDE : STAGE_HIGH) ? "the edge of the window" : "the middle of the window");
        }
    }

    return names.join(", ");
}

// Whether the list in sight is a game's own: Install or Play, with its
// add-ons under them.
function edTheListIsAGames() {
    return edWhatHoldsTheList().id === "gameOwn";
}

// How many a list's box has room for, in words: the box as it is being
// dragged, which the page has not drawn yet.
function edHowManyItWouldShow(box) {
    var many = howManyAListShows(box.height, edAboveTheList(), edHowTallAButtonIs(), theGapUnderAButton(DESIGN));

    return many + " " + whatAListCounts(many, edTheListIsAGames());
}

// A part's name as it reads in the middle of a sentence. Not edNameOf's with
// a small letter: that one names the buttons under the list by what they
// say, "Manual, Extras, Back", which among other names parted by commas
// read as three more things lined up with.
function edInASentence(part) {
    return part === "panel" ? "the panel" : part === "heading" ? "the heading" : part === "list" ? "the list"
        : part === "actions" ? "the buttons under the list" : part === "exit" ? "Exit" : part === "line" ? "the disc's message" : part === "corner" ? "the small buttons"
        : part === "windowButtons" ? "Close and Minimise" : edIconNamed(part) ? "the small button " + edIconWords(edIconNamed(part).name) : "a picture";
}

// After a part is moved by the keys: what it lines up with now, shown for a
// moment. The keys pull nothing, a pixel is a pixel, so this is how somebody
// counting them over sees that they have arrived.
function edShowWhatLinesUp(part) {
    var others = edWhatElseIsThere(part), box = edBoxOfPart(part);
    var lines = box ? whatLinesUp(box, edBoxesOf(others)) : [];

    edDrawLines(lines, others);
    edSay(box, lines, others);

    window.clearTimeout(arranging.fading);
    arranging.fading = window.setTimeout(function () {
        if (!arranging.held) {
            edDrawLines(null);
            edSay();
        }
    }, 1500);
}

