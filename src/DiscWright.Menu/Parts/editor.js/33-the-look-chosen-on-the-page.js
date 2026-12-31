// ------------------------------------------- the rest of the look, chosen here
//
// The owner, 31 December 2026: what was chosen in "Background and look" goes
// under the part it belongs to. How big the letters are is under The
// buttons, their colour and whether there is a heading under The heading, how
// the names are written under The list, and the small buttons' shape and
// corner under those. Changed at once and undone here, like anything
// arranged. How a background fits has to be made ready by DiscWright, as
// another background has. See theLookOf, and WhatThePageSays in the app.

function edTheTextSizeOf(design) {
    return design.menuLook && design.menuLook.TextSize ? design.menuLook.TextSize : "AsItIs";
}

function edTheLookIs(says, comes) {
    var look = theDesign().menuLook;

    return look && look[says] ? look[says] : comes;
}

function edLook(says, word) {
    edDo(function (design) {
        var look = theLookOf(design.menuLook) || {}, font = theFontOf(design.menuFont), sized;

        look[says] = word;
        design.menuLook = look;

        // Each font has sizes of its own for each text size.
        if (says === "TextSize") {
            sized = edTheFontCalled(font ? font.says : DISC.font, word);
            design.menuFont = sized || design.menuFont;
        }
    });
}

// The screen drawn again when what is drawn on it has changed: the names, the
// heading, and how much of a long name fits.
function edTheLookDrawn() {
    return [DISC.look.names, DISC.look.headingHidden, DISC.look.buttonSize].join(" ");
}

function edTheLookFollows() {
    var says = edTheLookDrawn();

    if (arranging.drawnInTheLook === says) {
        return;
    }

    arranging.drawnInTheLook = says;

    if (theScreenShowing() === "chooserScreen") {
        showChooser();
    } else {
        edDrawAGamesScreen();
    }

    wearTheDesign();
}

// A row of the words one setting may have, or two for four long ones.
function edALookRow(label, says, comes, words) {
    // Three words and a scrollbar beside them: the tighter buttons.
    var html = "<div class=\"edRow" + (words.length === 3 ? " edSizes" : "") + "\"><label>" + label + "</label>", now = edTheLookIs(says, comes), at;

    for (at = 0; at < words.length; at++) {
        html += (at === 2 && words.length > 3 ? "</div><div class=\"edRow\"><label></label>" : "")
            + edB(words[at][1], "edLook('" + says + "', '" + words[at][0] + "')", now === words[at][0]);
    }

    return html + "</div>";
}

var ED_TEXT_SIZES = [["Smaller", "Smaller"], ["AsItIs", "As it is"], ["Larger", "Larger"], ["Largest", "Largest"]];

function edTheTextSizesRow() {
    var now = edTheTextSizeOf(theDesign()), at = 0;

    while (at < ED_TEXT_SIZES.length - 1 && ED_TEXT_SIZES[at][0] !== now) {
        at++;
    }

    return "<div class=\"edRow\"><label>Text size</label>" + edB("&#8211;", at > 0 ? "edLook('TextSize', '" + ED_TEXT_SIZES[at - 1][0] + "')" : "", false, at === 0)
        + "<b>" + ED_TEXT_SIZES[at][1] + "</b> &nbsp;"
        + edB("+", at < ED_TEXT_SIZES.length - 1 ? "edLook('TextSize', '" + ED_TEXT_SIZES[at + 1][0] + "')" : "", false, at === ED_TEXT_SIZES.length - 1)
        + edResetB("edLook('TextSize', 'AsItIs')", now === "AsItIs", "as it is") + "</div>"
        + "<div class=\"edNote\">The words of the whole menu, the heading's with them until it has a size of its own.</div>";
}

function edTheNamesRow() {
    return edALookRow("Names", "GameNames", "AsListed", [["AsListed", "As listed"], ["Capitals", "All capitals"], ["SmallLetters", "All small"], ["FirstCapitals", "First capitals"]]);
}

function edTheHeadingShownRow() {
    return edALookRow("Main menu", "TheHeading", "Shown", [["Shown", "Shown"], ["Hidden", "Not shown"]]);
}

function edTheShapeRow() {
    return edALookRow("Shape", "ButtonShape", "Square", [["Square", "Square"], ["Rounded", "Rounded"], ["Round", "Round"]]);
}

// Once they have been put somewhere they are where they were put.
function edTheCornerRow(design) {
    return design.corner ? "" : edALookRow("Corner", "Corner", "Top", [["Top", "Top"], ["Bottom", "Bottom"]]);
}

function edTheFitsRow() {
    var each = [["Fill", "Fill"], ["Fit", "Fit"], ["Stretch", "Stretch"], ["Tile", "Tile"]], html = "", at;

    if (!edHasABackground() || !DISC.backgroundFits) {
        return "";
    }

    for (at = 0; at < each.length; at++) {
        html += edB(each[at][1], "edFitTheBackground('" + each[at][0] + "')", DISC.backgroundFits === each[at][0]);
    }

    return "<div class=\"edRow edSizes\"><label>Fits</label>" + html + "</div>";
}

function edFitTheBackground(how) {
    if (how !== DISC.backgroundFits && edAskDiscWright("fit", how)) {
        edTell("DiscWright is getting the picture ready. This page opens again with it.");
    }
}
