// ------------------------------------- shadows under the words and the buttons
//
// Words straight on a pale or a busy picture are hard to read, and until
// 2.6.0 the only help was a panel behind them. This engine has no shadow for
// letters, and the one effect it has makes them fuzzy on a menu drawn bigger:
// measured 31 December 2026. So a word's shadow is the same words twice more
// behind it, a pixel and two pixels off, which are as sharp as the words at
// any size and the same in a browser.
//
// Each copy is the button's own box over again, so words in the middle, on
// the right, on two lines or cut short with three dots have a shadow that is
// too. Just as wide, or a name on two lines breaks in another place in its
// shadow. That is a pixel or two past the button, so whatever asks how wide a
// name is asks without it: howWideThePageSays.

// What the words of a menu stand in.
var WHAT_CASTS_A_SHADOW = ["h1", ".hint", ".btn"];

// How far off the first and the second copy are, and how dark at the most.
var THE_COPIES_OF_A_WORD = [{ name: "before", off: 1, dark: 0.85 }, { name: "after", off: 2, dark: 0.45 }];

function theRulesOfTheWordsShadow(design, ink) {
    var strong = design ? design.wordShadow : 0, buttons, rules = "", at, on, copy, off;

    if (!(strong > 0)) {
        return "";
    }

    buttons = design.buttons;

    for (at = 0; at < WHAT_CASTS_A_SHADOW.length; at++) {
        on = WHAT_CASTS_A_SHADOW[at];
        rules += on + " { position: relative; z-index: 0; }\n";

        for (copy = 0; copy < THE_COPIES_OF_A_WORD.length; copy++) {
            off = THE_COPIES_OF_A_WORD[copy].off;

            rules += on + "[data-shade]:" + THE_COPIES_OF_A_WORD[copy].name + " { content: attr(data-shade); position: absolute; z-index: -1; top: " + off
                + "px; bottom: " + (on === ".btn" ? -off + "px" : "auto") + "; left: " + off + "px; right: " + -off + "px; padding: inherit; box-sizing: border-box; overflow: hidden; text-overflow: ellipsis; text-transform: none; color: "
                + (howLightAColourIs(theInkOver(on, buttons, ink)) >= 90 ? "#000000" : "#FFFFFF") + "; opacity: "
                + Math.round(strong * THE_COPIES_OF_A_WORD[copy].dark) / 100 + "; }\n";
        }
    }

    return rules;
}

// The colour of the letters a shadow is under. A dark letter's is pale, or
// it would only make the letter thicker.
function theInkOver(on, buttons, ink) {
    return aColourOrNothing(on === ".btn" && buttons && buttons.words ? buttons.words : ink) || "#FFFFFF";
}

// The shadow a button casts on what is under it: straight down, and drawn in
// a little, because a list cuts off whatever is drawn past its buttons' ends.
// One that cannot be pressed lies flat, and one that wears a picture has the
// picture's own. A lit button keeps its ring with it.
function theRulesOfTheButtonsShadow(design, ink) {
    var buttons = design ? design.buttons : null, casts, ring;

    if (!buttons || !(buttons.shadow > 0) || buttons.picture) {
        return "";
    }

    casts = "0 3px 4px -1px rgba(0, 0, 0, " + buttons.shadow / 100 + ")";
    ring = buttons.lit || aColourOrNothing(ink) || "#CBD6DB";

    return ".btn { box-shadow: " + casts + "; }\n"
        + ".btn[data-keys] { box-shadow: inset 0 0 0 " + (buttons.litWidth || 1) + "px " + ring + ", " + casts + "; }\n"
        + ".btn.dead, .btn.dead[data-keys] { box-shadow: none; }\n";
}

// What a button or a heading says, in the capitals it is shown in. A game's
// name is written as it was typed on a button whose own words are in capitals,
// and its shadow was in capitals behind it: seen on the test machine.
function theWordsAsTheyAreShown(box) {
    var says = box.innerText || "", inside = box.getElementsByTagName("span")[0] || box;
    var wears = inside.currentStyle || window.getComputedStyle(inside, null);

    return wears.textTransform === "uppercase" ? says.toUpperCase() : says;
}

// Whether a name too long for its button is running along it, which is done by
// moving the name inside a box of its own. The shadow is the button's and
// would stand still under it, so there is none until the name is back.
function aNameIsRunningOn(box) {
    var name = box.getElementsByTagName("span")[0];

    return !!name && name.style.display === "inline-block";
}

var theShadowsAreWatched = false;

// The words each shadow is of, told to the page. Asked again a few times a
// second, as the bar is: a button says something else while a game installs,
// and nothing tells the design.
function theWordsCastTheirShadows() {
    var tags, at, one, says;

    if (!DESIGN || !(DESIGN.wordShadow > 0)) {
        return;
    }

    if (!theShadowsAreWatched) {
        theShadowsAreWatched = true;
        window.setInterval(theWordsCastTheirShadows, 250);
    }

    tags = [document.getElementById("stage").getElementsByTagName("h1"), document.getElementById("stage").getElementsByTagName("p"),
        document.getElementById("stage").getElementsByTagName("a")];

    while (tags.length > 0) {
        one = tags.pop();

        for (at = 0; at < one.length; at++) {
            if (one[at].tagName.toLowerCase() === "h1" || /(^| )(btn|hint)( |$)/.test(one[at].className)) {
                says = theWordsAsTheyAreShown(one[at]);

                if (aNameIsRunningOn(one[at])) {
                    one[at].removeAttribute("data-shade");
                } else if (one[at].getAttribute("data-shade") !== says) {
                    one[at].setAttribute("data-shade", says);
                }
            }
        }
    }
}
