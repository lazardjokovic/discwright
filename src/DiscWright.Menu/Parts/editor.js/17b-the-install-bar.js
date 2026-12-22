// ------------------------------------------------------- the install bar
//
// The owner, 18 December 2026: the progress bar "should be customizable in
// arrange menu". It has no place of its own to drag: it sits over the disc's
// message and goes where that goes, so its tools are with the message's, and
// it is drawn part full while the message is the part chosen, since a menu
// at rest shows no bar at all.

// How full the bar is drawn while it is only an example.
var ED_THE_INSTALL_BAR_SHOWS = 60;

// The install bar a design has, made the first time it is wanted as the bar
// comes, so nothing changes until something is chosen.
function edInstallBarOf(design) {
    if (!design.progress) {
        design.progress = theInstallBarOf({});
    }

    return design.progress;
}

// The bar shown part full while the message is shown, and put away when
// it is not: see edTheMessageIsShown. Shown again when a screen drawn under
// it put it away, as the message is: a page opened with the message kept
// showing had none, seen on the test machine.
function edShowTheInstallBarWithTheLine() {
    var bar = el("restoreBar"), filled = el("restoreBarIn");

    if (edTheMessageIsShown() && (!arranging.barIsAnExample || bar.style.display === "none")) {
        arranging.barIsAnExample = true;
        bar.style.display = "block";
        filled.style.width = ED_THE_INSTALL_BAR_SHOWS + "%";
        fitThePanel();
    } else if (!edTheMessageIsShown() && arranging.barIsAnExample) {
        arranging.barIsAnExample = false;
        bar.style.display = "none";
        filled.style.width = "0";
        fitThePanel();
    }
}

// The install bar's tools, under the message's.
function edTheInstallBarsTools(design) {
    var bar = design.progress, html = "<h3>The install bar</h3>";

    if (!bar) {
        return html + "<div class=\"edNote\">The bar that fills while a game installs. It sits over the message and goes wherever the message is put."
            + " It is drawn here part full for you to see.</div>"
            + "<div class=\"edRow\">" + edB("Colours of its own", "edDo(function (d) { edInstallBarOf(d); })") + "</div>";
    }

    return html + edColourRow("The bar", "progress.fill", bar.fill)
        + edColourRow("Behind it", "progress.track", bar.track)
        + edStepRow("How thick", "progress.height", bar.height, 1, " px")
        + "<div class=\"edRow\"><label>Ends</label>" + edB("Square", "edDo(function (d) { edInstallBarOf(d).round = false; })", bar.round !== true)
        + edB("Round", "edDo(function (d) { edInstallBarOf(d).round = true; })", bar.round === true) + "</div>"
        + "<div class=\"edRow\">" + edB("The usual bar", "edDo(function (d) { d.progress = null; })") + "</div>"
        + "<div class=\"edNote\">The bar that fills while a game installs. It sits over the message and goes wherever the message is put."
        + " It is drawn here part full for you to see.</div>";
}
