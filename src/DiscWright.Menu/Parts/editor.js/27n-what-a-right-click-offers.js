// ------------------------------------------- what a right click offers
//
// The things done to a part most, where the pointer is. xniwo,
// discwright#98, 12 December 2026, asked for a picture to be turned, flipped
// and made brighter or softer from a right click. The tools of the part are
// beside the menu as they were, and each of these is one of them.
//
// Held and moved, the right button moves the view, and pressed twice it puts
// it back: see 12c, which asks here only for a press that was neither.

var ED_OFFERS_WIDE = 214;

// One thing offered. on is lit, for what is so already, and off is grey.
function anOffer(sign, words, does, on, off) {
    return { sign: sign, words: words, does: does, on: on === true, off: off === true };
}

// A number with a minus and a plus, which leaves the list open.
function aNumberOffered(sign, words, id, by) {
    return { sign: sign, words: words, id: id, by: by };
}

// How a part goes back to where it comes, and what that is called. Nothing
// for one that is there already, or has nowhere to go back to.
function theWayBackOf(part, design) {
    var inThePanel = "Back in the panel";

    return part === "heading" && design.heading ? { words: inThePanel, does: "d.heading = null;" }
        : part === "actions" && design.actions ? { words: inThePanel, does: "d.actions = null;" }
        : part === "list" && design.list && edWhichListIsInSight(design) === "list" ? { words: inThePanel, does: "d.list = null; d.listOfAGame = null;" }
        : part === "exit" && design.exit ? { words: "Back with the others", does: "d.exit = null;" }
        : part === "line" && design.line ? { words: "Back in its corner", does: "d.line = null; d.lineIn = 'corner';" }
        : part === "bar" && design.bar ? { words: "Back beside the list", does: "d.bar = null;" }
        : part === "corner" && design.corner ? { words: "Back where they come", does: "d.corner = null;" }
        : part === "windowButtons" && design.windowButtons ? { words: "Back where they come", does: "d.windowButtons = null;" }
        : part === "panel" && design.panel ? { words: "As shown", does: "d.panel = null;" }
        : part === "buttons" && design.buttons ? { words: "As shown", does: "d.buttons = null;" }
        : null;
}

// Everything offered for a part, a line between one kind and the next.
function theOffersFor(part, design, canBeRenamed) {
    var all = [], at = Number(part.substring(7)), picture = part.indexOf("picture") === 0 ? design.pictures[at] : null, back = theWayBackOf(part, design), icon = edIconNamed(part);

    if (part === "several") {
        return [[anOffer("group", "Group", "edGroupTheChosen()", false, edTheyAreOneGroup(edTheChosen())), anOffer("off", "Ungroup", "edUngroupTheChosen()", false, !edAnyIsInAGroup())]];
    }

    if (canBeRenamed) {
        all.push([anOffer("rename", "Rename", "edRenameWhatWasPressed()")]);
    }

    if (picture) {
        all.push([anOffer("turned", "Turn right", "edTurnPicture(" + at + ", 90)"), anOffer("back", "Turn left", "edTurnPicture(" + at + ", -90)"),
            anOffer("flip", "Flip across", "edFlipPicture(" + at + ", 'flipAcross')", picture.flipAcross === true), anOffer("flip", "Flip down", "edFlipPicture(" + at + ", 'flipDown')", picture.flipDown === true)]);
        all.push([anOffer("layers", "On top of everything", "edPutPictureOnTop(" + at + ", " + (picture.onTop !== true) + ")", picture.onTop === true),
            anOffer("up", "Forward", "edReorderPicture(" + at + ", 1)", false, at === design.pictures.length - 1), anOffer("down", "Back", "edReorderPicture(" + at + ", -1)", false, at === 0),
            anOffer("fill", "Fill the menu", "edFillTheMenuWithPicture(" + at + ")")]);
        all.push([aNumberOffered("solid", "Solid", part + ".opacity", 10), aNumberOffered("bright", "Brightness", part + ".light", 10),
            aNumberOffered("vivid", "Saturation", part + ".vivid", 10), aNumberOffered("blur", "Blur", part + ".blur", 1)]);
        all.push([anOffer("choose", "Another...", "edChooseAnotherPicture(" + at + ")"), anOffer("off", "Take it off", "edTakeOffPicture(" + at + ")")]);
    } else if (part === "background") {
        if (DISC.backgroundWhole) {
            all.push([anOffer("turned", "Turn right", "edTurnTheBackground(90)"), anOffer("back", "Turn left", "edTurnTheBackground(-90)")]);
        }

        all.push([aNumberOffered("bright", "Brightness", "background.backgroundLight", 10), aNumberOffered("vivid", "Saturation", "background.backgroundVivid", 10),
            aNumberOffered("blur", "Blur", "background.backgroundBlur", 1)]);
        all.push([anOffer("choose", "Another...", "edChooseTheBackground()"), anOffer("off", "Take it off", "edHandOverTheBackground('')")]);
    } else if (part === "heading") {
        all.push([anOffer("up", "Bigger", "edSizeTheHeading(1)", false, edHeadingSize() >= HEADING_LARGEST), anOffer("down", "Smaller", "edSizeTheHeading(-1)", false, edHeadingSize() <= HEADING_SMALLEST),
            anOffer("turned", "Turn right", "edTurnTheHeading(90)"), anOffer("back", "Turn left", "edTurnTheHeading(-90)")]);
    } else if (part === "border") {
        all.push([anOffer("choose", design.border ? "Another..." : "Choose...", "edChooseBorder()"), anOffer("off", "Take it off", "edDo(function (d) { d.border = ''; d.shaped = false; })", false, !design.border)]);
    } else if (part === "panel") {
        all.push([aNumberOffered("solid", "Solid", "panel.opacity", 10)]);
    } else if (part === "list" && !design.list) {
        all.push([anOffer("list", "Its own box", "edListOnItsOwn()")]);
    } else if (icon) {
        all.push([anOffer("choose", "A picture for it...", "edChooseIconPicture('" + icon.name + "', 'picture')")]);

        if (anIconSitsApart(design, icon.id)) {
            all.push([anOffer("back", "Back with the others", "edIconBackInItsRow('" + icon.name + "')")]);
        }
    }

    if (back) {
        all.push([anOffer("back", back.words, "edDo(function (d) { " + back.does + " })")]);
    }

    return all;
}

function edAnyIsInAGroup() {
    var names = edTheChosen(), at;

    for (at = 0; at < names.length; at++) {
        if (whichGroupIsIt(theDesign().groups, names[at]) > 0) {
            return true;
        }
    }

    return false;
}

// ------------------------------------------------------------- the list

function edMakeTheOffers() {
    var list = document.createElement("div");

    list.id = "edOffers";
    list.style.display = "none";
    document.body.appendChild(list);
}

// The button let go where it was pressed: on a part of the menu, or on its
// row among the parts. The part is chosen, unless it is one of several that
// are, and what it can do opens beside the pointer.
function edOfferWhatCanBeDone(on, at) {
    var part = edThePartOfARow(on), point;

    if (part === "") {
        if (!edIsIn(on, "stage")) {
            return;
        }

        point = edPoint();
        part = edPartAt(point.x, point.y) || (edHasABackground() ? "background" : "border");
        part = edMoves(part) || part === "background" || part === "border" || part === "buttons" ? part : "panel";
    }

    if (part !== arranging.part && !(arranging.part === "several" && edIsChosen(part))) {
        edChoose(part);
    }

    arranging.renames = point || null;
    arranging.offered = { at: at, point: point || null };
    edDrawTheOffers();
}

// Which part a row among the parts is for, or "" anywhere else.
function edThePartOfARow(on) {
    while (on && on.getAttribute) {
        if (on.getAttribute("data-part")) {
            return on.getAttribute("data-part");
        }

        on = on.parentNode;
    }

    return "";
}

function edDrawTheOffers() {
    var list = el("edOffers"), desk = arranging.desk, words, offers, high;

    if (!arranging.offered) {
        return;
    }

    words = arranging.offered.point ? edWordsAt(arranging.offered.point.x, arranging.offered.point.y) : null;
    offers = theOffersFor(arranging.part, theDesignOf(DISC, true), !!words && words.what !== "a game" && arranging.part !== "several");

    if (offers.length === 0) {
        edShutTheOffers();
        return;
    }

    list.innerHTML = edTheOffersSaid(offers);
    list.style.display = "block";
    edPutATool(list, 0, 0, ED_OFFERS_WIDE * desk.tools, 0, desk.tools);
    high = list.offsetHeight * desk.tools;

    // Beside the pointer, and wholly in the window.
    edPutATool(list, Math.max(0, Math.min(arranging.offered.at.x + 2, desk.wide - ED_OFFERS_WIDE * desk.tools - 4)),
        Math.max(0, Math.min(arranging.offered.at.y + 2, desk.high - high - 4)), ED_OFFERS_WIDE * desk.tools, 0, desk.tools);
}

function edTheOffersSaid(offers) {
    var html = "", at, each, its, line;

    for (at = 0; at < offers.length; at++) {
        for (each = 0; each < offers[at].length; each++) {
            its = offers[at][each];
            line = at > 0 && each === 0 ? " edAfterALine" : "";
            html += its.id ? edANumberOfferedSaid(its, line)
                : "<a class=\"edGame" + line + (its.on ? " on" : "") + (its.off ? " off" : "") + "\" href=\"#\" onclick=\"" + (its.off ? "" : "edShutTheOffers(); " + its.does + "; ") + "return false;\">"
                    + edSign(its.sign) + its.words + "</a>";
        }
    }

    return html;
}

function edANumberOfferedSaid(its, line) {
    var change = edIsOfAChange(edKeyOf(its.id)), now = edValueOfEach(its.id), least = change ? change.least : 0, most = change ? change.most : 100;

    now = now === "" ? edAsItComes(its.id) : now;

    return "<div class=\"edOffered" + line + "\"><label>" + edSign(its.sign) + its.words + "</label>"
        + edB("&#8211;", "edStep('" + its.id + "', -" + its.by + "); edDrawTheOffers()", false, now <= least) + "<b>" + (change ? edAChangeInWords(change, now) : now + "%") + "</b>"
        + edB("+", "edStep('" + its.id + "', " + its.by + "); edDrawTheOffers()", false, now >= most) + "</div>";
}

function edShutTheOffers() {
    if (arranging.offered) {
        arranging.offered = null;
        el("edOffers").style.display = "none";
    }
}

// Any press beside it shuts it and is still the press it was, and so does
// the right button wherever it is pressed: the second of two is the view's.
function edShutTheOffersIfElsewhere(on, button) {
    if (arranging.offered && (button === 2 || !edIsIn(on, "edOffers"))) {
        edShutTheOffers();
    }
}

// The words where the button was pressed, in a box to type in.
function edRenameWhatWasPressed() {
    var words = arranging.renames ? edWordsAt(arranging.renames.x, arranging.renames.y) : null;

    if (words) {
        edRename(words);
    }
}
