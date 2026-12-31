// ------------------------------- the rows every part has, on the page

// What holds one setting of a design, from its name with a dot in it: the
// panel, the buttons, a picture. Made if it is to be changed, and only looked
// at otherwise, so that choosing a part changes nothing of the design.
function edWhatHolds(design, id, make) {
    var name = id.substring(0, id.lastIndexOf("."));

    if (name === "picture") { name = arranging.part; }
    if (name === "panel") { return make ? edPanelOf(design) : design.panel || { colour: "#060E11", opacity: 58 }; }
    if (name === "bar") { return make ? edBarOf(design) : design.bar || theColoursABarComesIn(design); }
    if (name === "progress") { return make ? edInstallBarOf(design) : design.progress || theInstallBarOf({}); }
    if (name === "smallButtons") { return make ? edSmallButtonsOf(design) : design.smallButtons || {}; }
    if (name === "gamesButtons") { return make ? edGamesButtonsOf(design) : design.gamesButtons || {}; }
    if (name === "background" || name === "menu") { return design; }
    if (name === "icon") { return edIconOf(design, edIconNamed(arranging.part).name); }
    if (name.indexOf("picture") === 0) { return design.pictures[Number(name.substring(7))]; }

    return make ? edButtonsOf(design) : design.buttons || edButtonsOf({});
}

function edKeyOf(id) {
    return id.substring(id.lastIndexOf(".") + 1);
}

// How solid something is that says nothing of it: a picture is all there, and
// a small button's box as much as the look draws, and a game's button as
// much as every button.
function edHowSolidItComes(id) {
    return id.indexOf("smallButtons.") === 0 ? howMuchOfASmallButtonIsDrawn()
        : id.indexOf("gamesButtons.") === 0 ? (theDesign().buttons || edButtonsOf({})).opacity : 100;
}

// What a setting is now, for every part it stands for, or nothing when they
// differ. A picture nobody made see-through has no number of its own.
function edValueOfEach(ids) {
    var each = ids.split(" "), design = theDesign(), at, its, first;

    for (at = 0; at < each.length; at++) {
        its = edWhatHolds(design, each[at], false)[edKeyOf(each[at])];
        its = its === undefined && edKeyOf(each[at]) === "opacity" ? edHowSolidItComes(each[at]) : its;

        if (at === 0) {
            first = its;
        } else if (its !== first) {
            return "";
        }
    }

    return first === undefined ? "" : first;
}

// One setting made the same for every part it stands for.
function edSetEach(design, ids, value) {
    var each = ids.split(" "), at;

    for (at = 0; at < each.length; at++) {
        edWhatHolds(design, each[at], true)[edKeyOf(each[at])] = value;
    }
}

// Whose place in the design a part's is, or nothing while it sits with the
// others and has none.
function edOwnPlaceOf(design, part) {
    var icon = edIconNamed(part);

    if (part === "list") { return design[edWhichListIsInSight(design)] || null; }
    if (icon) { return design.icons && sitsApart(design.icons[icon.name]) ? design.icons[icon.name] : null; }
    if (part.indexOf("picture") === 0) { return design.pictures[Number(part.substring(7))] || null; }

    return design[part] || null;
}

// Where a part is and how big, as its boxes show it: the design's own word
// where it has one, and otherwise where the page has drawn it.
function edWhereItIs(part) {
    var own = part === "several" ? null : edOwnPlaceOf(theDesign(), part), box = edBoxOfPart(part), key, both = {};

    if (!own && !box) {
        return null;
    }

    for (key in { left: 1, top: 1, width: 1, height: 1 }) {
        both[key] = own && own[key] !== undefined ? own[key] : box ? box[key] : "";
    }

    return both;
}

// A place or a size typed. A part that sat with the others gets a place of
// its own by it, as it does when it is dragged; until then its boxes would
// only show what could not be changed.
function edTypedAPlace(design, part, key, value) {
    var own = edOwnPlaceOf(design, part), box;

    if (!own) {
        box = edBoxOfPart(part);

        if (!box || aNumberTyped(value, null) === null) {
            return;
        }

        edPut(part, box);
        own = edOwnPlaceOf(design, part);
    }

    own[key] = aNumberTyped(value, own[key]);
}

// The same for several: a place moves them all together, and a size is the
// same for each. A blank box is one whose parts differ, left as it was.
function edTypedForSeveral(design, key, value) {
    var each = edEachToMove(), chosen = edTheChosen(), around = edBoxOfPart("several"), typed = aNumberTyped(value, null), go, at;

    if (typed === null || !around) {
        return;
    }

    if (key === "left" || key === "top") {
        go = howFarTheyMayGo(each, key === "left" ? typed - around.left : 0, key === "top" ? typed - around.top : 0);
        edPutEach(each, go.x, go.y);
        return;
    }

    for (at = 0; at < chosen.length; at++) {
        edTypedAPlace(design, chosen[at], key, value);
    }
}

// How wide or high several parts are, when they are all the same.
function edSizeOfEach(key) {
    var chosen = edTheChosen(), at, its, first = "";

    for (at = 0; at < chosen.length; at++) {
        its = edWhereItIs(chosen[at]);

        if (!its || (at > 0 && its[key] !== first)) {
            return "";
        }

        first = its[key];
    }

    return first;
}

// ---------------------------------------------------------- the rows drawn

function edRowOf(has, label, html) {
    return "<div class=\"edRow" + (has ? "" : " edNone") + " edTight\"><label>" + label + "</label>" + html + "</div>";
}

// A number in a row, with a word before it, or an empty box nobody can type
// in where the part has no such thing.
function edBoxFor(word, id, value, has) {
    return "<span class=\"edOf\">" + word + "</span><input class=\"n\" id=\"" + id + "\" value=\"" + (has ? value : "") + "\""
        + (has ? " onchange=\"edTyped('" + id + "')\"" : " disabled=\"disabled\"") + " /> ";
}

function edTheSharedRows() {
    var part = arranging.part, design = theDesign(), rows = theRowsTheyShare(edTheChosen(), design), where = rows.place ? edWhereItIs(part) : null;
    var several = part === "several", colour = whichOfARow(rows.colours, arranging.colourShown), html = "", ids, value, at;

    html += edRowOf(where, "Place", edBoxFor("left", part + ".left", where ? where.left : "", !!where) + edBoxFor("top", part + ".top", where ? where.top : "", !!where));
    html += edRowOf(where && rows.wide, "Size", edBoxFor("wide", part + ".width", where ? several ? edSizeOfEach("width") : where.width : "", !!where && rows.wide)
        + edBoxFor("high", part + ".height", where ? several ? edSizeOfEach("height") : where.height : "", !!where && rows.high));

    // Which colour, the colour itself, and some to choose from.
    html += edRowOf(colour, "Colour", colour ? edEachOfARow(rows.colours, colour, "colourShown") : edB("Fill", "", false, true));
    ids = colour ? colour.id : "";
    value = colour ? edValueOfEach(ids) : "";
    html += edRowOf(colour, "", "<input class=\"c\" id=\"" + (ids || "edNoColour") + "\" value=\"" + value + "\"" + (colour ? " onchange=\"edTyped('" + ids + "')\"" : " disabled=\"disabled\"") + " /> "
        + edB("Any...", "edPickAColour('" + ids + "', '" + value + "')", false, !colour)
        + (colour && colour.without ? edB(colour.without, "edColour('" + ids + "', '')", false, value === "") : ""));
    html += "<div class=\"edRow" + (colour ? "" : " edNone") + "\">";

    for (at = 0; at < ED_COLOURS.length; at++) {
        html += "<a class=\"edSw\" href=\"#\" style=\"background: " + ED_COLOURS[at] + "\"" + (colour ? " title=\"" + ED_COLOURS[at] + "\"" : "")
            + " onclick=\"" + (colour ? "edColour('" + ids + "', '" + ED_COLOURS[at] + "'); " : "") + "return false;\"></a>";
    }

    html += "</div>";
    html += edRowOf(rows.solid, "Solid", edBoxFor("", rows.solid || "edNotSolid", rows.solid ? edValueOfEach(rows.solid) : "", !!rows.solid)
        + edB("&#8211;", "edStep('" + rows.solid + "', -10)", false, !rows.solid) + edB("+", "edStep('" + rows.solid + "', 10)", false, !rows.solid)
        + edResetEach(rows.solid));
    html += edRowOf(rows.words, "Words", edTheWordsRow(design, rows.words));
    html += edRowOf(rows.ends, rows.ends === "corners" ? "Corners" : "Ends", edTheEndsRow(design, rows.ends));

    return html + edThePicturesRow(design, rows.pictures);
}

// The names of what a row can be turned to, the one it is turned to lit.
function edEachOfARow(each, now, kept) {
    var html = "", at;

    for (at = 0; at < each.length; at++) {
        html += edB(each[at].word, "arranging." + kept + " = '" + each[at].word + "'; edDrawTools()", each[at] === now);
    }

    return html;
}

function edHowItsWordsStand(design, what) {
    return what === "heading" ? design.headingAlign || "left" : (design.buttons || edButtonsOf({})).align;
}

function edTheWordsRow(design, whose) {
    var each = whose.split(" "), how = whose ? edHowItsWordsStand(design, each[0]) : "", at;

    for (at = 1; at < each.length; at++) {
        how = how === edHowItsWordsStand(design, each[at]) ? how : "";
    }

    return edB("Left", "edAlign('" + whose + "', 'left')", how === "left", !whose) + edB("Middle", "edAlign('" + whose + "', 'center')", how === "center", !whose)
        + edB("Right", "edAlign('" + whose + "', 'right')", how === "right", !whose);
}

function edIsRound(design, what) {
    return what === "corners" ? design.rounded > 0 : !!(design[what] && design[what].round === true);
}

function edTheEndsRow(design, whose) {
    var each = whose.split(" "), round = 0, at;

    for (at = 0; whose && at < each.length; at++) {
        round += edIsRound(design, each[at]) ? 1 : 0;
    }

    return edB("Square", "edMakeRound('" + whose + "', false)", !!whose && round === 0, !whose)
        + edB("Round", "edMakeRound('" + whose + "', true)", !!whose && round === each.length, !whose);
}

// How round corners are when they are first made round, in pixels.
var ED_ROUND_COMES = 12;

function edMakeRound(whose, round) {
    edDo(function (design) {
        var each = whose.split(" "), at;

        for (at = 0; at < each.length; at++) {
            if (each[at] === "corners") {
                design.rounded = round ? design.rounded || ED_ROUND_COMES : 0;
            } else {
                (each[at] === "bar" ? edBarOf(design) : edInstallBarOf(design)).round = round;
            }
        }
    });
}

// The picture row, and under it the name of the file: last, so that a long
// name moves nothing.
function edThePicturesRow(design, pictures) {
    var now = whichOfARow(pictures, arranging.pictureShown), file, icon = edIconNamed(arranging.part), key, usual, choose, take = "", at;

    if (!now) {
        return edRowOf(false, "Picture", edB("Choose...", "", false, true));
    }

    key = edKeyOf(now.id);

    if (now.id === "border") {
        file = design.border;
        choose = "edChooseBorder()";
        take = "edDo(function (d) { d.border = ''; d.shaped = false; })";
    } else if (icon) {
        usual = design.icons && design.icons[icon.name] || {};
        file = usual[key];
        choose = "edChooseIconPicture('" + icon.name + "', '" + key + "')";
        take = "edTakeOffWhatItWears('" + icon.name + "', '" + key + "')";
    } else if (now.id.indexOf("buttons.") === 0) {
        usual = design.buttons || {};
        file = usual[key];
        choose = "edChooseButtonPicture('" + key + "')";
        take = "edTakeOffWhatItWears('', '" + key + "')";
    } else {
        at = Number(arranging.part.substring(7));
        file = design.pictures[at].file;
        choose = "edChooseAnotherPicture(" + at + ")";
        take = "edTakeOffPicture(" + at + ")";
    }

    // One for when it is lit or off has the usual one under it.
    return edRowOf(true, "Picture", (pictures.length > 1 ? edEachOfARow(pictures, now, "pictureShown") : "")
            + edB(file ? "Another..." : "Choose...", choose, false, !!usual && key !== "picture" && !usual.picture))
        + (file ? "<div class=\"edNote edFile edFileOf\">" + edFileName(file) + "</div><div class=\"edRow\"><label></label>" + edB("Take it off", take) + "</div>" : "");
}

// What the buttons or a small button wear, taken off: the usual one takes
// the others with it, which are only ever seen in its place.
function edTakeOffWhatItWears(icon, key) {
    edDo(function (design) {
        var wears = icon ? edIconOf(design, icon) : edButtonsOf(design);

        wears[key] = "";

        if (key === "picture") {
            wears.pictureLit = "";

            if (icon) {
                wears.pictureOff = "";
                wears.size = 0;
            }
        }
    });
}

// Another file for a picture already placed, which stays where it is and as
// it was turned.
function edChooseAnotherPicture(at) {
    edAskForACheckedPicture(function (file) {
        // Taken off while the check was waited for, there is nothing to change.
        if (theDesign().pictures[at]) {
            edDo(function (design) { design.pictures[at].file = file; });
        }
    });
}
