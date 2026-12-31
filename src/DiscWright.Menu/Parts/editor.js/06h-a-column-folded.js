// --------------------------------------- a column folded to its title, as rules
//
// xniwo, discwright#98, 30 December 2026: with two columns full of tools the
// menu had little room left round it, and nothing put them away for a while.
// So each can be folded to the title it is dragged by, one at a time or both
// at once. It is how somebody arranges, not how the menu looks: kept with the
// grid.

// Kept as "folded=parts", "folded=tools" or "folded=parts+tools": one word,
// which an older DiscWright passes over.
function whatIsFoldedInWords(folded) {
    var which = !folded ? "" : (folded.parts ? "parts" : "") + (folded.parts && folded.tools ? "+" : "") + (folded.tools ? "tools" : "");

    return which ? " folded=" + which : "";
}

function whatIsFoldedIn(word) {
    var said = /^folded=(parts|tools|parts[+]tools)$/.exec(word);

    return said ? { parts: said[1].indexOf("parts") === 0, tools: said[1].indexOf("tools") >= 0 } : null;
}

// What one press for all of them makes of them: folded while any of those
// there is open, and open once none is. With one column only the right one
// is there, and the other is left as it is.
function allFoldedOrOpen(folded, columns) {
    var fold = columns === 2 ? !(folded.parts && folded.tools) : !folded.tools;

    return { parts: columns === 2 ? fold : folded.parts, tools: fold };
}
