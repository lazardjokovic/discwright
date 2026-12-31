// ----------------------------------- the rest of the look, chosen while arranging
//
// How big the letters are, how the games' names are written, whether the main
// menu has a heading, and the shape and corner of the small buttons are
// DiscWright's window's to choose, in Artwork, music and extras. The owner
// agreed on 31 December 2026 that each is chosen here too, under the part it
// belongs to, and shown at once.
//
// Said beside the design as menuLook, in the words a look's own file has,
// and only from the page that arranges and to the menu Try it opens. A disc is
// written with whatever the window then has.

// Each setting: every word it may have, and for one the page is told in its
// facts what it is called there and what it is for each of the words.
var WHAT_A_LOOK_SAYS = [
    { says: "TextSize", each: ["Smaller", "AsItIs", "Larger", "Largest"] },
    { says: "GameNames", each: ["AsListed", "Capitals", "SmallLetters", "FirstCapitals"], fact: "names", is: ["listed", "capitals", "small", "first"] },
    { says: "TheHeading", each: ["Shown", "Hidden"], fact: "headingHidden", is: [false, true] },
    { says: "ButtonShape", each: ["Square", "Rounded", "Round"] },
    { says: "Corner", each: ["Top", "Bottom"], fact: "corner", is: ["top", "bottom"] }
];

// How round the small buttons are, and how round the two of a window with no
// frame: the same figures as DiscWright's MenuButtonShapes.
var HOW_ROUND_A_SHAPE_IS = { Square: ["0", "0"], Rounded: ["6px", "5px"], Round: ["50%", "50%"] };

function whereAWordIs(each, word) {
    var at;

    for (at = 0; at < each.length; at++) {
        if (each[at] === word) {
            return at;
        }
    }

    return -1;
}

// What the page may say of the look: the settings above in their own words,
// or nothing when it says none of them.
function theLookOf(given) {
    var kept = {}, any = false, at, one;

    for (at = 0; given && typeof given === "object" && at < WHAT_A_LOOK_SAYS.length; at++) {
        one = WHAT_A_LOOK_SAYS[at];

        if (whereAWordIs(one.each, given[one.says]) >= 0) {
            kept[one.says] = given[one.says];
            any = true;
        }
    }

    return any ? kept : null;
}

// The page's facts as the look chosen has them. The size of a button's letters
// comes with the font, which has a size of its own for each text size.
function tellTheFactsOfTheLook(facts, design) {
    var chosen = design ? theLookOf(design.menuLook) : null, font = design ? theFontOf(design.menuFont) : null, at, one;

    if (!facts) {
        return;
    }

    for (at = 0; chosen && at < WHAT_A_LOOK_SAYS.length; at++) {
        one = WHAT_A_LOOK_SAYS[at];

        if (one.fact && chosen[one.says]) {
            facts[one.fact] = one.is[whereAWordIs(one.each, chosen[one.says])];
        }
    }

    if (font && font.button > 0) {
        facts.buttonSize = font.button;
    }
}

// The rules that give the small buttons the shape chosen, over the one the
// page was written with.
function theRulesOfTheShape(design) {
    var chosen = design ? theLookOf(design.menuLook) : null, round = chosen ? HOW_ROUND_A_SHAPE_IS[chosen.ButtonShape] : null;

    return !round ? "" : ".corner { border-radius: " + round[0] + "; }\n#shut, #tuck { border-radius: " + round[1] + "; }\n";
}
