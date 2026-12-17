// ------------------------------------------------ the lists' scrollbars
//
// A list that scrolls has a bar in the panel's own dark colour, written into
// the page for the panel as it comes. Give the panel another colour and the
// bar stayed as it was: nearly black, down the side of a cream panel. The
// owner, 13 December 2026, asked for the bar to be the menu's to dress like
// the rest. So it wears the panel's colour: the same in its track, a shade
// off it in the part that slides, and further off again in its arrows,
// darker on a light panel and lighter on a dark one.

// How light a colour is, from 0 to 255, weighed as the eye weighs it.
function howLightAColourIs(colour) {
    var said = aColourOrNothing(colour) || "#000000";

    return Math.round(0.299 * parseInt(said.substring(1, 3), 16) + 0.587 * parseInt(said.substring(3, 5), 16)
        + 0.114 * parseInt(said.substring(5, 7), 16));
}

// One colour so many parts in a hundred of the way to another.
function aColourTowards(from, to, share) {
    var a = aColourOrNothing(from) || "#000000", b = aColourOrNothing(to) || "#000000";
    var by = aNumberWithin(share, 0, 100, 0) / 100, at, part, hex = "#";

    for (at = 1; at < 7; at += 2) {
        part = Math.round(parseInt(a.substring(at, at + 2), 16) * (1 - by) + parseInt(b.substring(at, at + 2), 16) * by);
        hex += (part < 16 ? "0" : "") + part.toString(16).toUpperCase();
    }

    return hex;
}

// The rules a scrolling list's bar wears, or none for a panel in the colour
// it comes in, whose bar the page already has, and for a panel that does not
// show at all, which has no colour to follow.
function theRulesTheScrollbarsWear(design) {
    var colour = design && design.panel ? aColourOrNothing(design.panel.colour) : "", towards;

    if (!colour || colour === "#060E11" || design.panel.opacity === 0) {
        return "";
    }

    towards = howLightAColourIs(colour) >= 128 ? "#000000" : "#FFFFFF";

    return "#gameList, #addOns, #underAll { scrollbar-face-color: " + aColourTowards(colour, towards, 22) + "; scrollbar-track-color: " + colour
        + "; scrollbar-arrow-color: " + aColourTowards(colour, towards, 62) + "; scrollbar-shadow-color: " + colour
        + "; scrollbar-highlight-color: " + colour + "; scrollbar-3dlight-color: " + colour + "; scrollbar-darkshadow-color: " + colour + "; }\n";
}

// The rules that make the rest of the buttons follow the colour a design
// gave the list's, as the text of a style sheet, or nothing.
//
// A design could colour the buttons of the list and nothing else. The one to
// press next kept the menu's own dark teal and white letters, and the small
// buttons, the cross and the dash kept their nearly black box, whatever the
// design: seen on 13 December 2026 on the first light templates, a cream
// menu with one dark green button and a black square in its corner. The
// owner wants templates that come with the app, and half of them are light.
//
//   the next one   the buttons' colour a step towards its letters, and never
//                  fainter than 70 in a hundred, with the letters' colour
//                  for its edge: still the one that stands out
//   a dead one     its letters and its edge most of the way back to the colour
//   a small one    the buttons' colour, as much of it as the look's backing
//                  draws, the edge of the list's buttons, letters that can be
//                  read on it
//
// Letters are the colour taken most of the way to black on a light button and
// to white on a dark one. Nothing is written for buttons in the colour they
// come in, which the page already dresses, nor for ones that wear a picture,
// and a small button with a picture of its own is left to it. The cross stays
// red under the pointer, by the page's own rule.
function theRulesTheOtherButtonsFollow(design, drawn) {
    var buttons = design ? design.buttons : null;
    var colour = buttons ? aColourOrNothing(buttons.colour) : "";
    var towards, ink, edge, faint, rules, at, id, icon, share;

    if (!colour || colour === "#122026" || buttons.picture) {
        return "";
    }

    towards = howLightAColourIs(colour) >= 128 ? "#000000" : "#FFFFFF";
    ink = aColourTowards(colour, towards, 82);
    edge = aColourOrNothing(buttons.edge) || aColourTowards(colour, towards, 35);
    faint = aColourTowards(colour, towards, 40);
    share = aNumberWithin(drawn, 0, 100, 85);

    rules = ".btn.next { " + aColourLetThrough(aColourTowards(colour, towards, 14), Math.max(buttons.opacity, 70))
        + " border-color: " + ink + "; color: " + ink + "; }\n";
    rules += ".btn.dead { " + aColourLetThrough(colour, Math.min(buttons.opacity, 18))
        + " border-color: " + aColourTowards(colour, towards, 14) + "; color: " + faint + "; }\n";

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = design.icons ? design.icons[ICONS_OF_A_MENU[at].name] : null;

        if (icon && icon.picture) {
            continue;
        }

        id = "#" + ICONS_OF_A_MENU[at].id;
        rules += id + " { " + (share === 0 ? "" : aColourLetThrough(colour, share) + " ") + "border-color: " + edge + "; color: " + ink + "; }\n";
        rules += id + ".off, " + id + ".busy, " + id + ".dead { border-color: " + aColourTowards(colour, towards, 14) + "; color: " + faint + "; }\n";
    }

    if (!(design.icons && design.icons.minimise && design.icons.minimise.picture)) {
        rules += "#tuck:hover { background: " + aColourTowards(colour, towards, 22) + "; border-color: " + ink + "; color: " + ink + "; }\n";
    }

    return rules;
}

// How much of a small button's box the look draws, in parts of a hundred,
// read from the page's own rule for one: the look's backing is written into
// the page's style and told to nobody else. 85, as they come, when the rule
// cannot be read.
function howMuchOfASmallButtonIsDrawn() {
    var sheet, rules, at, said, parts;

    try {
        sheet = document.styleSheets[0];
        rules = sheet.rules || sheet.cssRules;

        for (at = 0; at < rules.length; at++) {
            if (String(rules[at].selectorText).toLowerCase() === ".corner") {
                said = String(rules[at].style.backgroundColor).toLowerCase();

                if (said === "transparent") {
                    return 0;
                }

                parts = /rgba\([^,]+,[^,]+,[^,]+,\s*([0-9.]+)\s*\)/.exec(said);

                return parts ? Math.round(parseFloat(parts[1]) * 100) : 100;
            }
        }
    } catch (cannotReadTheRules) {
        return 85;
    }

    return 85;
}

