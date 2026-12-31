
// ----------------------------------------------------- what each key does
//
// Moving a part, undoing and the zoom had keys, and all else was a button on
// one side of the page or the other. xniwo, discwright#98, 28 December 2026,
// asked for more of them: which screen is in sight, the next part, the grid,
// the message, a picture forward and back and flipped, and one that shows
// them all.

// Which of the page's own things a key does, or nothing. None of them with
// Ctrl or Alt, which are other keys' and Windows'. Shift only where it is
// the same thing the other way.
function whatAKeyIsFor(key, ctrl, alt, shift) {
    if (ctrl || alt) {
        return "";
    }

    // N as well as Tab: in a browser Tab is the browser's own, so on the
    // website it left the page's parts. xniwo, discwright#98, 30 December 2026.
    if (key === 9 || key === 78) {
        return shift ? "the part before" : "the next part";
    }

    return shift ? ""
        : key === 49 || key === 97 ? "the main menu"
        : key === 50 || key === 98 ? "a game's screen"
        : key === 71 ? "the grid"
        : key === 77 ? "the message"
        : key === 67 ? "the columns"
        : key === 33 ? "forward"
        : key === 34 ? "back"
        : key === 72 ? "across"
        : key === 86 ? "down"
        : key === 112 ? "the keys"
        : "";
}

// Every key there is, as F1 shows them: what is under each heading, the key
// and what it does.
var ED_THE_KEYS = [
    ["What is in sight", [["1", "The main menu"], ["2", "A game's screen"], ["G", "The grid: points, squares, each fainter, off"], ["M", "Keep the message shown"], ["C", "Fold the columns, or open them"],
        ["Ctrl and + or -", "The zoom"], ["Ctrl and 0", "The size that fits"], ["Right button held", "Move the whole view"]]],
    ["A part", [["N, or Tab", "The next part"], ["Shift and N", "The part before"], ["Arrow keys", "Move it a pixel, ten with Shift"], ["Ctrl and a press", "Choose one more"],
        ["Ctrl and G", "Group them"], ["Ctrl, Shift and G", "Ungroup them"], ["Right click", "What can be done with it"], ["Esc", "Choose nothing"]]],
    ["A picture", [["Page Up", "Forward, over the next one"], ["Page Down", "Back, under the one before"], ["H", "Flip it across"], ["V", "Flip it down"], ["Delete", "Take it off"]]],
    ["Anywhere", [["Ctrl and Z", "Undo"], ["Ctrl and Y", "Redo"], ["F1", "These keys, and away again"]]]
];

function edTheKeysSaid() {
    var html = "<a class=\"edB\" href=\"#\" onclick=\"edShutTheKeys(); return false;\">Close</a><h2>The keys</h2>", at, each;

    for (at = 0; at < ED_THE_KEYS.length; at++) {
        html += "<div class=\"edKeysOf\">";
        html += "<h3>" + ED_THE_KEYS[at][0] + "</h3>";

        for (each = 0; each < ED_THE_KEYS[at][1].length; each++) {
            html += "<div><b>" + ED_THE_KEYS[at][1][each][0] + "</b>" + ED_THE_KEYS[at][1][each][1] + "</div>";
        }

        html += "</div>";
    }

    return html;
}

// The one after a part in the order they are listed, and round again from
// the last to the first. From nothing chosen, or several, it is the first,
// or the last going back.
function theNextPart(parts, part, back) {
    var at, now = -1;

    for (at = 0; at < parts.length; at++) {
        now = parts[at] === part ? at : now;
    }

    return now < 0 ? parts[back ? parts.length - 1 : 0] : parts[(now + (back ? parts.length - 1 : 1)) % parts.length];
}

// The grid the key turns it to: points, then fainter, squares, then fainter,
// then none. xniwo, discwright#98, 30 December 2026: fainter was a button
// only, and the key went past it.
function theNextGrid(every, as, faint) {
    if (!(every > 0)) {
        return { as: "points", faint: false };
    }

    return !faint ? { as: as === "squares" ? "squares" : "points", faint: true } : { as: as === "squares" ? "" : "squares", faint: false };
}
