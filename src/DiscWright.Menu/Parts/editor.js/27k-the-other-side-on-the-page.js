// The button that puts the menu on its other side: see
// 08d-the-menu-on-the-other-side.js for what goes where.

// How many of Manual, Extras, Back and Exit a screen has, in sight or not,
// which is how long they are when they stand in a row. Exit is not one of
// them once it has a place of its own.
function edHowManyInARow(id, places) {
    var all = el(id).getElementsByTagName("a"), many = 0, at;

    for (at = 0; at < all.length; at++) {
        if (all[at].style.display !== "none" && !(places.exit && /Exit$/.test(all[at].id))) {
            many++;
        }
    }

    return Math.max(1, many);
}

// What only the page knows of the menu: how wide the panel comes, how many
// buttons stand in each row, and where Close and Minimise are.
function edAsItIsDrawn(design) {
    var onAGame = edTheListIsAGames(), other = design.onAGame || design, small = edCornerButtons(true), many = 0, at;

    for (at = 0; at < small.length; at++) {
        many += small[at] ? 1 : 0;
    }

    return {
        look: DISC.look,
        panelWide: PANEL_AS_IT_COMES.width,
        small: Math.max(1, many),
        inFront: edHowManyInARow(onAGame ? "gameBelow" : "chooserBelow", design),
        behind: edHowManyInARow(onAGame ? "chooserBelow" : "gameBelow", other),

        // For any other screen's places: the main menu's when those are the
        // ones waiting, and all the rest are games'.
        below: function (places) {
            return edHowManyInARow(design.gameInFront === true && places === design.onAGame ? "chooserBelow" : "gameBelow", places);
        },
        close: theBoxAround(edWindowButtons())
    };
}

// Which side the button would put the list on, or nothing.
function edTheSideToGoTo() {
    var side = theSideOf(theBoxTheListIsIn(theDesign(), DISC.look, PANEL_AS_IT_COMES.width));

    return side === "" ? "" : side === "left" ? "right" : "left";
}

function edPutItOnTheOtherSide() {
    edDo(function (design) { theMenuOnTheOtherSide(design, edAsItIsDrawn(design)); });
}

// Its row among what is done with the whole menu. None for a list in the
// middle, which has no other side.
function edTheOtherSidesRow() {
    var side = edTheSideToGoTo();

    return side === "" ? ""
        : "<div class=\"edRow\">" + edB("Put the list on the " + side, "edPutItOnTheOtherSide()") + "</div>"
            + "<div class=\"edNote\">" + (theDesign().oneGameInFront ? "On this game's screen alone. Pictures stay where they are." : "Everything else changes sides with it.") + "</div>";
}
