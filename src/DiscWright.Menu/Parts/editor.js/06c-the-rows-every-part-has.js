// ------------------------------------------- the rows every part has
//
// Every part had tools of its own in an order of its own, so nothing was
// where it had been a moment ago. xniwo, discwright#98, 20 December 2026,
// asked for buttons that work for any part. So the same seven rows are drawn
// for every part, always in the same place, and a row a part has no use for
// is grey and not gone. Here is which part has a use for which.

// One of the colours or pictures a row can be turned to: what it is called,
// where in the design it is, and what leaving it out is called, where a part
// can do without.
function oneOfARow(word, id, without) {
    return { word: word, id: id, without: without || "" };
}

function theRowsAPartHas(part, design) {
    var rows = { place: false, wide: false, high: false, colours: [], solid: "", words: "", ends: "", pictures: [] };
    var dressed = !!(design.buttons && design.buttons.picture);

    if (part === "panel") {
        rows.place = rows.wide = rows.high = true;
        rows.colours = [oneOfARow("Fill", "panel.colour")];
        rows.solid = "panel.opacity";
    } else if (part === "buttons") {
        rows.words = "buttons";
        rows.pictures = [oneOfARow("Usual", "buttons.picture"), oneOfARow("Lit", "buttons.pictureLit")];

        // A picture is the whole button, so none of these would be seen.
        if (!dressed) {
            rows.colours = [oneOfARow("Fill", "buttons.colour"), oneOfARow("Edge", "buttons.edge", "No line"),
                oneOfARow("Letters", "buttons.words", "As the look"), oneOfARow("Ring", "buttons.lit", "As heading")];
            rows.solid = "buttons.opacity";
        }
    } else if (part === "list") {
        rows.place = rows.wide = rows.high = true;

        // The games' buttons alone, over what every button has.
        rows.colours = [oneOfARow("Letters", "gamesButtons.words", "As buttons")];

        if (!dressed) {
            rows.colours = [oneOfARow("Fill", "gamesButtons.colour", "As buttons"), oneOfARow("Edge", "gamesButtons.edge", "As buttons"), rows.colours[0]];
            rows.solid = "gamesButtons.opacity";
        }
    } else if (part === "heading") {
        rows.place = rows.wide = true;
        rows.words = "heading";
        rows.colours = [oneOfARow("Letters", "menu.menuInk", "As shown")];
    } else if (part === "actions" || part === "exit") {
        rows.place = rows.wide = true;
    } else if (part === "line") {
        // The install bar goes where the message goes, and is dressed here.
        rows.place = rows.wide = true;
        rows.colours = [oneOfARow("Bar", "progress.fill"), oneOfARow("Behind", "progress.track")];
        rows.ends = "progress";
    } else if (part === "bar") {
        rows.place = rows.wide = rows.high = true;
        rows.colours = [oneOfARow("Slider", "bar.face"), oneOfARow("Behind", "bar.track")];
        rows.ends = "bar";
    } else if (part === "corner" || part === "windowButtons") {
        rows.place = true;
        rows.colours = [oneOfARow("Fill", "smallButtons.colour", "As shown"), oneOfARow("Edge", "smallButtons.edge", "As shown"),
            oneOfARow("Sign", "smallButtons.words", "As shown")];
        rows.solid = "smallButtons.opacity";
    } else if (part.indexOf("icon.") === 0) {
        rows.place = true;
        rows.pictures = [oneOfARow("Usual", part + ".picture"), oneOfARow("Lit", part + ".pictureLit")];

        if (part === "icon.sound") {
            rows.pictures.push(oneOfARow("Off", part + ".pictureOff"));
        }
    } else if (part === "border") {
        rows.pictures = [oneOfARow("Itself", "border")];

        // A window that takes its border's shape has no corners to cut.
        if (!(design.border && design.shaped === true)) {
            rows.ends = "corners";
        }
    } else if (part.indexOf("picture") === 0 && design.pictures[Number(part.substring(7))]) {
        // Not one just taken off, which is still the part chosen while the
        // tools are drawn once more.
        rows.place = rows.wide = rows.high = true;
        rows.solid = part + ".opacity";
        rows.pictures = [oneOfARow("Itself", part + ".file")];
    }

    return rows;
}

// Two lists of what a row can be turned to, down to what is called the same
// in both, each then standing for both parts.
function thoseCalledTheSame(these, those) {
    var both = [], at, other;

    for (at = 0; at < these.length; at++) {
        for (other = 0; other < those.length; other++) {
            if (these[at].word === those[other].word) {
                both.push(oneOfARow(these[at].word, these[at].id + " " + those[other].id,
                    these[at].without === those[other].without ? these[at].without : ""));
            }
        }
    }

    return both;
}

// The rows several parts chosen together all have, which then work on all of
// them. A picture is chosen for one part at a time: the same file on every
// part chosen is nothing anybody asks for.
function theRowsTheyShare(parts, design) {
    var rows = theRowsAPartHas(parts.length > 0 ? parts[0] : "", design), at, its;

    for (at = 1; at < parts.length; at++) {
        its = theRowsAPartHas(parts[at], design);
        rows.place = rows.place && its.place;
        rows.wide = rows.wide && its.wide;
        rows.high = rows.high && its.high;
        rows.colours = thoseCalledTheSame(rows.colours, its.colours);
        rows.solid = rows.solid && its.solid ? rows.solid + " " + its.solid : "";
        rows.words = rows.words && its.words ? rows.words + " " + its.words : "";
        rows.ends = rows.ends && its.ends ? rows.ends + " " + its.ends : "";
        rows.pictures = [];
    }

    return rows;
}

// Which of a row's colours or pictures it is turned to: the one it was
// turned to last if this part has one called that, or its first.
function whichOfARow(each, word) {
    var at;

    for (at = 0; at < each.length; at++) {
        if (each[at].word === word) {
            return each[at];
        }
    }

    return each[0] || null;
}
