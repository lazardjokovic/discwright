// ------------------------------------- the tools explained, when asked
//
// Every tool had its grey words under it, always, and they were most of what
// a column held. xniwo, discwright#98, 30 December 2026, asked for a question
// mark that brings them. One for all of them, on the title of each column and
// so in sight however far a column is scrolled: whoever wants one explained
// chooses another part next, and would have to ask again.
//
// What has to be known now, and is not an explanation, is not hidden by it:
// see edNow in the styles of 10.

function edTheHelpSign() {
    return "<a class=\"edB edHelp" + (arranging.helped ? " on" : "") + "\" href=\"#\" title=\"" + (arranging.helped ? "Take the explanations away." : "Explain the tools here.")
        + "\" onclick=\"edHelpOnOrOff(); return false;\">?</a>";
}

function edHelpOnOrOff() {
    arranging.helped = !arranging.helped;
    edPlaceTheColumns();
    edKeepTheDesk();
}
