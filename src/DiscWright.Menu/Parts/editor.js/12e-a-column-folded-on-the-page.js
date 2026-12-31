// ----------------------------- a column folded, and all of it put back
//
// The rules are in 06h. Here is the sign on each title that folds it, and the
// one button that puts the editor back as it comes.

// The sign at the end of a column's title, as the zoom's own two.
function edTheFoldingSign(which) {
    var folded = arranging.columnsFolded[which];

    return "<a class=\"edB edFold\" href=\"#\" title=\"" + (folded ? "Open this column." : "Fold this column to its title.") + " C does it to every column.\" onclick=\"edFoldAColumn('" + which + "'); return false;\">"
        + (folded ? "+" : "&#8211;") + "</a>";
}

function edFoldAColumn(which) {
    arranging.columnsFolded[which] = !arranging.columnsFolded[which];
    edTheColumnsAreOtherwise();
}

function edFoldOrOpenAll() {
    arranging.columnsFolded = allFoldedOrOpen(arranging.columnsFolded, arranging.desk.columns);
    edTheColumnsAreOtherwise();
}

function edTheColumnsAreOtherwise() {
    edPlaceTheColumns();
    edTheZoomIsThereOrNot();
    edKeepTheDesk();
}

// Whether anything of the editor is not where it comes, or is folded.
function edIsAnythingMoved() {
    var at = arranging.columnsAt, folded = arranging.columnsFolded;

    return !!(at.parts || at.tools || folded.parts || folded.tools || arranging.menuMoved || edAnyPanelIsOut());
}

// The panels back in the columns, those open and at their edges, and the menu in the middle at the size
// that fits. Not the design, which Start again is for, nor the size of the
// window. xniwo, discwright#98, 30 December 2026: each had its own way back,
// and nothing put back the lot. A double click on a title still finds where
// its column was.
function edPutItAllBack() {
    arranging.columnsWere = { parts: arranging.columnsAt.parts || arranging.columnsWere.parts, tools: arranging.columnsAt.tools || arranging.columnsWere.tools };
    arranging.columnsAt = { parts: null, tools: null };
    arranging.columnsFolded = { parts: false, tools: false };
    arranging.panels = noPanelsOut();
    edFitTheMenu();
}
