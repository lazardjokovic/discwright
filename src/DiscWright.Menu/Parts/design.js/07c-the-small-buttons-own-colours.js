
// --------------------------------- the small buttons in colours of their own
//
// The small buttons took their colours from the list's, and could have none
// that the list did not have. xniwo, discwright#98, 28 December 2026, asked
// for colours of their own: a fill and how solid it is, an edge, and the
// sign inside. Each is only there when somebody chose it, and the others go
// on as they were: from the list's buttons, or as the menu comes.

// The colour a small button's box has as the menu comes.
var THE_SMALL_BUTTONS_COME_IN = "#060E11";

// What a design says of them, or nothing when it says nothing.
function theSmallButtonsOwn(given) {
    var own = {}, any = false, each = ["colour", "edge", "words"], at, colour;

    if (!given || typeof given !== "object") {
        return null;
    }

    for (at = 0; at < each.length; at++) {
        colour = aColourOrNothing(given[each[at]]);

        if (colour) {
            own[each[at]] = colour;
            any = true;
        }
    }

    if (typeof given.opacity === "number" && isFinite(given.opacity)) {
        own.opacity = aNumberWithin(given.opacity, 0, 100, 85);
        any = true;
    }

    return any ? own : null;
}

// The rules for it, after those that make the small buttons follow the
// list's, so what was chosen for them alone is what is seen. drawn is how
// much of the box the look draws. A box given a colour and nothing else has
// an edge and a sign that can be told from it; one with a picture is left to
// the picture; and the cross stays red under the pointer, by the page's own
// rule.
function theRulesTheSmallButtonsWear(design, drawn) {
    var own = design ? theSmallButtonsOwn(design.smallButtons) : null, buttons = design ? design.buttons : null;
    var follows, fill, towards, share, ink, edge, says, off, rules = "", at, icon, id;

    if (!own) {
        return "";
    }

    follows = buttons && !buttons.picture && buttons.colour !== "#122026" ? aColourOrNothing(buttons.colour) : "";
    fill = own.colour || follows || THE_SMALL_BUTTONS_COME_IN;
    towards = howLightAColourIs(fill) >= 128 ? "#000000" : "#FFFFFF";
    share = own.opacity === undefined ? aNumberWithin(drawn, 0, 100, 85) : own.opacity;
    ink = own.words || (own.colour ? aColourTowards(fill, towards, 82) : "");
    edge = own.edge || (own.colour ? aColourTowards(fill, towards, 35) : "");

    says = (own.colour || own.opacity !== undefined ? aColourLetThrough(fill, share) + " " : "")
        + (edge ? "border-color: " + edge + "; " : "") + (ink ? "color: " + ink + "; " : "");
    off = (ink ? "color: " + aColourTowards(fill, ink, 45) + "; " : "") + (edge ? "border-color: " + aColourTowards(fill, edge, 45) + "; " : "");

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = design.icons ? design.icons[ICONS_OF_A_MENU[at].name] : null;

        if (icon && icon.picture) {
            continue;
        }

        id = "#" + ICONS_OF_A_MENU[at].id;
        rules += id + " { " + says + "}\n";
        rules += off ? id + ".off, " + id + ".busy, " + id + ".dead { " + off + "}\n" : "";

        if (ICONS_OF_A_MENU[at].name === "minimise" && own.colour) {
            rules += id + ":hover { background: " + aColourTowards(fill, towards, 22) + "; }\n";
        }
    }

    return rules;
}
