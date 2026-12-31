// A colour let through by so many parts in a hundred, both ways the page
// writes one: solid, for an engine with no rgba, and the same let through.
// At a hundred the two are the same, and at nought both are no colour at all.
function theSameColourThrough(colour, opacity) {
    var tidy = aColourOrNothing(colour) || "#000000";
    var share = aNumberWithin(opacity, 0, 100, 100);

    if (share === 0) {
        return { solid: "transparent", clear: "transparent" };
    }

    if (share === 100) {
        return { solid: tidy, clear: tidy };
    }

    return {
        solid: tidy,
        clear: "rgba("
            + parseInt(tidy.substring(1, 3), 16) + ", "
            + parseInt(tidy.substring(3, 5), 16) + ", "
            + parseInt(tidy.substring(5, 7), 16) + ", "
            + "0." + (share < 10 ? "0" : "") + share + ")"
    };
}

// The same as a style has it: the solid one first and then the one let
// through, so an engine that cannot read the second keeps the first.
function aColourLetThrough(colour, opacity) {
    var through = theSameColourThrough(colour, opacity);

    return through.solid === through.clear
        ? "background: " + through.solid + ";"
        : "background: " + through.solid + "; background: " + through.clear + ";";
}

// Where the panel sits: where its design put it, or against the edge the
// look chose and the whole height of the stage, as it always was. wide is
// the panel's own width when nobody arranged it.
function whereThePanelSits(design, look, wide) {
    if (design && design.panel) {
        return { left: design.panel.left, top: design.panel.top, width: design.panel.width, height: design.panel.height };
    }

    return { left: listIsOnTheLeft(look) ? 0 : STAGE_WIDE - wide, top: 0, width: wide, height: STAGE_HIGH };
}

// How wide a button is in a panel this wide: the panel less its padding of
// twenty-two each side. What lettersAButtonHolds cuts a name by.
function howWideAButtonIsIn(panelWidth) {
    return panelWidth - 44;
}

// The space under each button: nine pixels as it always was, or the design's.
function theGapUnderAButton(design) {
    return design && design.buttons ? design.buttons.gap : 9;
}

// Where one of the small buttons goes when a design placed them: in a row
// from where the first was put, or a column down from it. Kept on the stage
// whatever the count, so a row put near the right edge is pushed back in
// rather than run off it.
function whereADesignPutsACornerButton(design, place, howMany) {
    var step = 36, box = 30;
    var corner = design.corner;
    var left = corner.left, top = corner.top;
    var runs = step * (howMany - 1) + box;

    if (corner.column) {
        if (top + runs > STAGE_HIGH) {
            top = STAGE_HIGH - runs < 0 ? 0 : STAGE_HIGH - runs;
        }

        return { left: left, top: top + step * place };
    }

    if (left + runs > STAGE_WIDE) {
        left = STAGE_WIDE - runs < 0 ? 0 : STAGE_WIDE - runs;
    }

    return { left: left + step * place, top: top };
}

// The rules the buttons wear when a design dressed them, as the text of a
// style sheet, or nothing. Written after the page's own rules, so each of
// these wins by coming later and the page's own are untouched underneath.
//
// A button with a picture has no edge and no colour of its own: the picture
// is the button. The lit one is worn under the pointer and under the keys,
// which is how a picture shows where the keys are when there is no edge to
// ring. A dead button is the same picture, fainter.
// The widest ring a lit button wears, inside its edge: past four the words
// of a 24 pixel button are crowded.
var LIT_WIDEST = 4;

// ink is the colour the page's heading is drawn in, which is the ring's
// when the design gives it none: the page's own rule for a lit button.
function theRulesTheButtonsWear(design, ink) {
    var buttons = design ? design.buttons : null;
    var rules = "", pad;

    if (design && design.headingAlign !== "left") {
        rules += "h1 { text-align: " + design.headingAlign + "; }\n";
    }

    // A size of its own, in pixels, over the one the menu's text size gave
    // it, and its line the same few pixels taller the page's own rule is.
    if (design && design.headingSize > 0) {
        rules += "h1 { font-size: " + design.headingSize + "px; line-height: " + theHeadingLineOf(design.headingSize) + "px; }\n";
    }

    // Turned about its middle, where it stands: the room it has in the
    // panel stays what it was. Not the screen that asks where to install,
    // which nobody arranges.
    if (design && design.headingTurned > 0) {
        rules += "#discName, #gameName { -ms-transform: rotate(" + design.headingTurned + "deg); transform: rotate(" + design.headingTurned + "deg); }\n";
    }

    if (!buttons) {
        return rules;
    }

    // Ten kept clear at an end the words do not start from. With none, a
    // name too long for its button ran from one edge of it to the other,
    // over the worked ends of a button that wears a picture: seen on the
    // stone design with long names, 8 December 2026. The page cuts what
    // does not fit with three dots of its own.
    pad = buttons.align === "left" ? "padding-left: 14px; padding-right: 0;"
        : buttons.align === "right" ? "padding-left: 10px; padding-right: 14px;"
        : "padding-left: 10px; padding-right: 10px;";

    rules += ".btn { height: " + buttons.height + "px; line-height: " + buttons.height + "px; margin-bottom: "
        + buttons.gap + "px; text-align: " + buttons.align + "; " + pad + " }\n";

    // Pushed in while it is pressed, a pixel across and two down, whatever
    // it wears. One that cannot be pressed stays where it is.
    if (buttons.pushed) {
        rules += ".btn:active { -ms-transform: translate(1px, 2px); transform: translate(1px, 2px); }\n";
        rules += ".btn.dead:active { -ms-transform: none; transform: none; }\n";
    }

    if (buttons.picture) {
        rules += ".btn, .btn.next, .btn.dead { background: url(\"" + asThePageAsksForAFile(buttons.picture) + "\") no-repeat center center;"
            + " background-size: 100% 100%; border: 0 none; box-shadow: none; }\n";
        rules += ".btn.next { color: #FFFFFF; }\n";
        rules += ".btn.dead { opacity: 0.45; }\n";

        if (buttons.pictureLit) {
            rules += ".btn:hover, .btn[data-keys] { background-image: url(\"" + asThePageAsksForAFile(buttons.pictureLit) + "\"); box-shadow: none; }\n";
            rules += ".btn.dead:hover, .btn.dead[data-keys] { background-image: url(\"" + asThePageAsksForAFile(buttons.picture) + "\"); }\n";
        }

        return rules;
    }

    rules += ".btn { " + aColourLetThrough(buttons.colour, buttons.opacity)
        + (buttons.edge ? " border: 1px solid " + buttons.edge + ";" : " border: 1px solid transparent;") + " }\n";

    return rules + theRulesTheButtonsWordsAndRingWear(buttons, ink);
}

// The games' words in a colour of their own, and the ring under the pointer
// and the keys in a colour and a thickness of its own. A button the menu
// marks as the next thing to do, or that cannot be pressed, keeps its own
// colours: those rules of the page's say more than these.
function theRulesTheButtonsWordsAndRingWear(buttons, ink) {
    var rules = "", ring = buttons.lit || ink || "";

    if (buttons.words) {
        rules += ".btn { color: " + buttons.words + "; }\n";
    }

    if ((buttons.lit || buttons.litWidth > 1) && ring) {
        rules += ".btn[data-keys] { border-color: " + ring + "; box-shadow: inset 0 0 0 " + (buttons.litWidth || 1) + "px " + ring + "; }\n";
        rules += ".btn.dead[data-keys] { border-color: #1A2429; box-shadow: none; }\n";
    }

    return rules;
}

// The rules the small buttons wear when a design gave them pictures, as the
// text of a style sheet, or nothing.
//
// A small button with a picture has no edge, no backing and no character:
// the picture is the button. The character stays in the page, pushed out of
// sight, so a button whose picture did not arrive is still a thing with a
// name under the pointer. Every state the page puts a small button in is
// named here, because each has a rule of the page's own that would otherwise
// paint over the picture: the cross goes red under the pointer.
function theRulesTheIconsWear(design) {
    var rules = "", at, icon, id, size, picture;

    for (at = 0; design && design.icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = design.icons[ICONS_OF_A_MENU[at].name];

        if (!icon || !icon.picture) {
            continue;
        }

        id = "#" + ICONS_OF_A_MENU[at].id;
        size = icon.size || howBigAnIconComes(ICONS_OF_A_MENU[at].ofTheWindow === true);
        picture = "url(\"" + asThePageAsksForAFile(icon.picture) + "\")";

        rules += id + ", " + id + ":hover, " + id + "[data-keys], " + id + ".off, " + id + ".busy, " + id + ".dead"
            + " { background: " + picture + " no-repeat center center; background-size: 100% 100%;"
            + " border: 0 none; box-shadow: none; text-indent: -999px; overflow: hidden;"
            + " width: " + size + "px; height: " + size + "px; }\n";

        if (icon.pictureLit) {
            rules += id + ":hover, " + id + "[data-keys] { background-image: url(\"" + asThePageAsksForAFile(icon.pictureLit) + "\"); }\n";
        } else {
            // With no lit picture nothing showed which button the keys were
            // on: the page's ring was taken off with its edge. xniwo, 20
            // December 2026, on a minimise and a cross of his own. A ring
            // over the picture, in the colour the button's character has,
            // which is what a shadow given no colour takes. Two wide, as
            // one is lost on a picture. Not on a button that is busy or
            // dead, as on a small button without a picture.
            //
            // And the same ring under the pointer, one wide: fainter, so the
            // two can be told apart, and first, so the keys' ring is the one
            // worn when both are on a button.
            rules += id + ":hover { box-shadow: inset 0 0 0 1px; }\n";
            rules += id + "[data-keys], " + id + ":hover[data-keys], " + id + ".off[data-keys] { box-shadow: inset 0 0 0 2px; }\n";
            rules += id + ".busy:hover, " + id + ".dead:hover { box-shadow: none; }\n";
            rules += id + ".busy[data-keys], " + id + ".dead[data-keys] { box-shadow: none; }\n";
        }

        // Off, busy and dead come after lit, so the pointer over a button
        // that is off does not light it.
        if (icon.pictureOff) {
            rules += id + ".off, " + id + ".off:hover, " + id + ".off[data-keys] { background-image: url(\"" + asThePageAsksForAFile(icon.pictureOff) + "\"); }\n";
        } else {
            rules += id + ".off { opacity: 0.45; }\n";
        }

        rules += id + ".busy, " + id + ".dead { opacity: 0.45; }\n";

        if (icon.pictureLit) {
            rules += id + ".busy:hover, " + id + ".dead:hover, " + id + ".busy[data-keys], " + id + ".dead[data-keys] { background-image: " + picture + "; }\n";
        }
    }

    return rules;
}

