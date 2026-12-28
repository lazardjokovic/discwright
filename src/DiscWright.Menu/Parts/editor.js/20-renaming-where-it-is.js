// ------------------------------------------------- renaming where it is
//
// The owner, 11 December 2026: "and what about renaming buttons and title on
// double click? It just tried it naturally". Double clicked, the menu's own
// buttons and its heading become a box of words in place: Enter keeps what
// was typed, Esc leaves it, and an empty box is the menu's own words again.

// What words are under a point of the menu, or null: a button of the
// menu's own, the heading, or a game's name, which is not changed here.
function edWordsAt(x, y) {
    var id, button, heading, rows, at, words = theDesign().words || null;

    function under(element) {
        return element && element.offsetWidth > 0 && isIn(edBoxOf(element), x, y);
    }

    for (id in THE_BUTTONS_OWN_WORDS) {
        button = el(id);

        if (under(button)) {
            return { what: "a button", id: id, element: button, own: THE_BUTTONS_OWN_WORDS[id], says: inTheWordsChosen(THE_BUTTONS_OWN_WORDS[id], words) };
        }
    }

    button = el("doIt");

    if (button && under(button.parentNode) && theOwnWordOf(button.getAttribute("data-own"), null)) {
        id = theOwnWordOf(button.getAttribute("data-own"), null);
        return { what: "a button", id: "doIt", element: button.parentNode, own: id, says: inTheWordsChosen(id, words) };
    }

    heading = el("discName");

    if (under(heading)) {
        return { what: "the heading", id: "discName", element: heading, says: heading.innerText };
    }

    heading = el("gameName");

    if (under(heading)) {
        return DISC.games.length > 1
            ? { what: "a game", says: heading.innerText }
            : { what: "the heading", id: "gameName", element: heading, says: heading.innerText };
    }

    rows = el("gameList") ? el("gameList").getElementsByTagName("a") : [];

    for (at = 0; at < rows.length; at++) {
        if (under(rows[at])) {
            // Install all, at the end of the list, is no game to name.
            return rows[at].id === "installAllRow" ? null : { what: "a game", says: rows[at].innerText };
        }
    }

    return null;
}

// A box of words over what was double clicked, in its own letters, holding
// the words it says now.
function edRename(words) {
    var stage = el("stage"), box = edBoxOf(words.element), style = words.element.currentStyle, input;

    edStopRenaming(false);

    input = document.createElement("input");
    input.id = "edRenaming";
    input.className = "edRenaming";
    input.value = words.says;
    input.maxLength = words.what === "the heading" ? LONGEST_HEADING : LONGEST_WORDS;
    input.style.position = "absolute";
    input.style.left = box.left + "px";
    input.style.top = box.top + "px";
    input.style.width = Math.max(box.width, 120) + "px";
    input.style.height = box.height + "px";
    input.style.fontFamily = style.fontFamily;
    input.style.fontSize = style.fontSize;
    input.style.fontWeight = style.fontWeight;
    input.style.letterSpacing = style.letterSpacing;
    input.style.zIndex = 70;

    arranging.renaming = { words: words, input: input };
    stage.appendChild(input);

    input.onkeydown = function () {
        var key = window.event.keyCode;

        window.event.cancelBubble = true;

        if (key === 13) { edStopRenaming(true); return false; }
        if (key === 27) { edStopRenaming(false); return false; }

        return !aKeyWouldLoadThePageAgain(key);
    };

    arranging.renaming.says = "<b>" + (words.what === "the heading" ? "The heading" : edHtml(words.own)) + "</b> &nbsp; Type its words. Enter keeps them, Esc leaves them as they were,"
        + " and an empty box is " + (words.what === "the heading" ? "the disc's own name." : "\"" + edHtml(words.own) + "\" again.");
    edSay();

    // A moment later: the second press of the double click is still being
    // handled, and the glass under it would take the focus straight back,
    // which would shut the box before anything was typed in it.
    window.setTimeout(function () {
        if (!arranging.renaming || arranging.renaming.input !== input) {
            return;
        }

        input.focus();
        input.select();
        input.onblur = function () { edStopRenaming(true); };
    }, 120);
}

// The box taken away, and what was typed kept when it is to be.
function edStopRenaming(keep) {
    var renaming = arranging.renaming, typed;

    if (!renaming) {
        return;
    }

    arranging.renaming = null;
    typed = renaming.input.value;
    renaming.input.onblur = null;

    if (renaming.input.parentNode) {
        renaming.input.parentNode.removeChild(renaming.input);
    }

    if (keep && typed !== renaming.words.says) {
        edDo(function (design) {
            theWordsRenamed(design, renaming.words, typed);
        });
    }

    edSay();
}

// What a rename does to a design: the heading's words, or one button's,
// where an empty box or the button's own words are no words chosen at all.
function theWordsRenamed(design, words, typed) {
    var chosen = {}, own;

    if (words.what === "the heading") {
        design.menuHeading = aHeadingAsTyped(typed);
        return design;
    }

    for (own in design.words || {}) {
        chosen[own] = design.words[own];
    }

    // Tidied as every design's words are, which is what drops an empty box
    // and the button's own words: see theWordsOfTheButtons.
    chosen[words.own] = String(typed === null || typed === undefined ? "" : typed);
    design.words = theWordsOfTheButtons(chosen);
    return design;
}

// The line under the menu, saying only this until the next press.
function edSayOnly(words) {
    arranging.note = words;
    edSay();
}

function edHtml(text) {
    return String(text === null || text === undefined ? "" : text).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

