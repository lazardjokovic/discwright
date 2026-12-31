// ------------------------------------------------------- the menu's parts

// The menu's parts, the checks and what is done with the whole of it: the
// column that is the same whatever is chosen.
function edThePartsTools() {
    var html = "";

    html += "<h3>Its parts</h3>";
    html += edEachPartListed(theDesign());
    html += "<div class=\"edRow\">" + edB("Add a picture...", "edAddPicture()") + "</div>";
    html += edWhatTheStripLeaves();
    html += edChecks();
    html += "<h3>The whole menu</h3>";
    html += edTheOtherSidesRow();
    html += edTheFramesRow();
    html += edTheFontsRow();
    html += edTheBackgroundsRow();
    html += "<div class=\"edRow\">" + edB("Use a part or a template...", "edUseAFile()") + "</div>";
    html += "<div class=\"edRow\">" + edB("Keep it all as a template...", "edKeepAsAFile('template')") + "</div>";
    html += "<div class=\"edRow\">" + edB("Artwork, music and extras...", "edOpenTheArtwork()") + "</div>";
    html += "<div class=\"edNote\">How the background fits, the music and the sounds are chosen there, in DiscWright's own window.</div>";
    html += "<div class=\"edRow\">" + edB("Start again", "edStartAgain()") + edB("Keys (F1)", "edShowTheKeys()") + "</div>";

    return html;
}

// A row for each part, in the order they are listed.
function edEachPartListed(design) {
    var html = "", at, noFrame = theWindowHasNoFrame(DISC.look);

    if (edHasABackground()) {
        html += edPartRow("background", "The background", edBackgroundNote());
    }

    // "as shown", where until 2.1.0 these said a part was as it comes: xniwo,
    // 12 December 2026, read that as something still to arrive. A part nobody
    // has touched is simply as the menu shows it.
    html += edPartRow("border", "The border", design.border ? "" : "none");
    html += edPartRow("panel", "The menu's panel", design.panel ? "" : "as shown");
    html += edPartRow("buttons", "The buttons", design.buttons ? "" : "as shown");
    html += edPartRow("list", "The list", design.list ? "on its own" : "in the panel");
    html += edPartRow("heading", "The heading", edTheHeadingIsNotDrawn() !== "" ? "hidden here" : design.heading ? "on its own" : "in the panel");
    // Not Exit, which is the row under it. xniwo, discwright#98, 30 December
    // 2026: it was named in both.
    html += edPartRow("actions", "Manual, Extras, Back", design.actions ? "on their own" : "in the panel");
    html += edPartRow("exit", "Exit", design.exit ? "on its own" : "with the others");
    html += edPartRow("line", "The disc's message", design.line ? "on its own" : design.lineIn === "corner" ? "in its corner" : "in the panel");
    html += edPartRow("bar", "The list's bar", design.bar ? "on its own" : "beside the list");
    html += edPartRow("corner", "The small buttons", design.corner || design.smallButtons ? "" : "as shown");

    if (noFrame) {
        html += edPartRow("windowButtons", "Close and minimise", design.windowButtons ? "" : "as shown");
    }

    for (at = 0; at < design.pictures.length; at++) {
        html += edPartRow("picture" + at, "Picture: " + edFileName(design.pictures[at].file), edWhereAPictureIsSaid(design.pictures[at]));
    }

    return html;
}

// What the page has to say of itself, over the tools, where it is in sight
// whatever is chosen: that the disc has moved on, what was just done with a
// file, and that a change could not be saved.
function edWhatThePageSays() {
    var html = edTheDiscMovedOnSays();

    if (arranging.told) {
        html += "<div class=\"edNote\" style=\"color: " + (arranging.toldBad ? "#FF8A7A" : "#9BD49B") + "\">" + edPlain(arranging.told) + "</div>";
    }

    if (arranging.unsaved) {
        html += "<div class=\"edNote\" style=\"color: #FF8A7A\">" + arranging.unsaved + "</div>";
    }

    return html;
}
