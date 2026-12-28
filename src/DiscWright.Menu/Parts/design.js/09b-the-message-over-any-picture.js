// ------------------------------- the disc's message over any picture
//
// What the disc says while it installs and checks is seen by nobody who
// arranges a menu until the disc is in use, and it lands over whatever picture
// is there. It was a grey made for a dark one, and over a pale picture it
// could hardly be read. The owner, 28 December 2026: it has to be readable
// without anybody choosing anything.
//
// So it wears the menu's own letters at their full strength, with a soft patch
// of the panel's colour behind them. Where those letters cannot be read on
// that colour, or the panel was made to show nothing, it is light letters on
// the dark a menu comes with. And where the panel under it already hides the
// picture enough, there is no patch: nothing shows that is not needed.
//
// A patch and not an edge drawn round each letter, which this engine has only
// one way to do, and it came out smudged. Tried on 28 December 2026.

var THE_LEAST_A_MESSAGE_IS_BACKED = 66;

// How many times lighter one thing is than another, the lighter over the
// darker, as the same rules count it.
function howFarApartInLight(one, other) {
    return (Math.max(one, other) + 0.05) / (Math.min(one, other) + 0.05);
}

// Whether letters can be read on a colour let through by so many parts in a
// hundred, over the two pictures that are hardest: all black and all white.
function canBeReadThrough(ink, colour, share) {
    var letters = theLightOf(ink);

    return howFarApartInLight(letters, theLightOf(aColourTowards("#000000", colour, share))) >= LETTERS_CAN_BE_READ_FROM
        && howFarApartInLight(letters, theLightOf(aColourTowards("#FFFFFF", colour, share))) >= LETTERS_CAN_BE_READ_FROM;
}

// What the message wears: the letters, the colour behind them, and how much of
// it, nought when the panel it stands on is enough already.
function whatTheMessageWears(design, ink, onThePanel) {
    var colour = design && design.panel ? design.panel.colour : THE_PANELS_OWN;
    var through = design && design.panel ? design.panel.opacity : 58;
    var letters = aColourOrNothing(ink) || LETTERS_LIGHT, share = THE_LEAST_A_MESSAGE_IS_BACKED;

    if (through === 0 || !canBeReadThrough(letters, colour, 100)) {
        colour = THE_PANELS_OWN;

        if (!canBeReadThrough(letters, colour, 100)) {
            letters = LETTERS_LIGHT;
        }
    } else if (onThePanel && canBeReadThrough(letters, colour, through)) {
        return { ink: letters, colour: colour, share: 0 };
    }

    while (share < 100 && !canBeReadThrough(letters, colour, share)) {
        share += 2;
    }

    return { ink: letters, colour: colour, share: share };
}

// The rules of that, over everything the page itself says of the message. The
// room round it is for the patch's soft edge, which is cut off at the edge of
// what holds the message: under the buttons only at the sides, where it takes
// none of the room the list is given.
function theRulesOfTheMessage(design, ink, sits) {
    var wears, through, apart;

    if (!design) {
        return "";
    }

    apart = theLineSitsApart(design);
    
    // A panel that fades is no backing: the words may stand where it is gone.
    wears = whatTheMessageWears(design, ink, !thePanelFades(design) && (!apart || (!!sits && isWhollyOnThePanel(design.line, sits))));
    through = theSameColourThrough(wears.colour, wears.share);

    return (apart ? "#underAll { margin: -8px; padding: 8px; }\n" : "")
        + "#stillWanted { color: " + wears.ink + "; "
        + (wears.share === 0 ? "background: transparent; box-shadow: none; }\n"
            : aColourLetThrough(wears.colour, wears.share) + " box-shadow: 0 0 6px 5px " + through.clear + "; }\n");
}
