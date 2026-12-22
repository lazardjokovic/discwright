// --------------------------------------------------------------- the tools

function edB(words, does, on, off) {
    return "<a class=\"edB" + (on ? " on" : "") + (off ? " off" : "") + "\" href=\"#\" onclick=\"" + (off ? "" : does) + "; return false;\">" + words + "</a>";
}

function edNumber(label, id, value) {
    return "<label>" + label + "</label><input class=\"n\" id=\"" + id + "\" value=\"" + value + "\" onchange=\"edTyped('" + id + "')\" /> ";
}

function edFileName(path) {
    var name = String(path || "").split(BACKSLASH).join("/").split("/").pop();

    return name.replace(/&/g, "&amp;").replace(/</g, "&lt;");
}

// A colour typed, one of the page's own, or any at all from Windows' own
// box: xniwo, discwright#98, 20 December 2026, "A custom colour picker for
// editor components such as panel, button, bar. Similar to the colour picker
// now in the artwork menu".
function edColourRow(label, id, colour) {
    var html = "<div class=\"edRow\"><label>" + label + "</label><input class=\"c\" id=\"" + id + "\" value=\"" + colour + "\" onchange=\"edTyped('" + id + "')\" /> "
        + edB("Any colour...", "edPickAColour('" + id + "', '" + colour + "')") + "</div><div class=\"edRow\">", at;

    for (at = 0; at < ED_COLOURS.length; at++) {
        html += "<a class=\"edSw\" href=\"#\" style=\"background: " + ED_COLOURS[at] + "\" title=\"" + ED_COLOURS[at]
            + "\" onclick=\"edColour('" + id + "', '" + ED_COLOURS[at] + "'); return false;\"></a>";
    }

    return html + "</div>";
}

// The games' words and the ring a lit button wears: each as the look has it
// until a colour is chosen, and the ring as thick as asked. Only for buttons
// without a picture, whose lit picture is the whole of how they light.
function edTheButtonsWordsAndRing(buttons) {
    var html = "<h3>Letters and ring</h3>";

    html += edColourRow("Letters", "buttons.words", buttons.words || "");
    html += "<div class=\"edRow\">" + edB("As the look has them", "edDo(function (d) { edButtonsOf(d).words = ''; })", false, !buttons.words) + "</div>";
    html += edColourRow("Lit ring", "buttons.lit", buttons.lit || "");
    html += "<div class=\"edRow\">" + edB("As the heading", "edDo(function (d) { edButtonsOf(d).lit = ''; })", false, !buttons.lit) + "</div>";
    html += "<div class=\"edRow\"><label>Ring</label>" + edB("&#8211;", "edStep('buttons.litWidth', -1)", false, (buttons.litWidth || 1) <= 1)
        + "<b>" + (buttons.litWidth || 1) + " px</b> &nbsp;" + edB("+", "edStep('buttons.litWidth', 1)", false, (buttons.litWidth || 1) >= LIT_WIDEST) + "</div>";
    html += "<div class=\"edNote\">The ring is what a button wears under the pointer and the arrow keys.</div>";

    return html;
}

function edStepRow(label, id, value, by, unit) {
    return "<div class=\"edRow\"><label>" + label + "</label>"
        + edB("&#8211;", "edStep('" + id + "', -" + by + ")") + "<b>" + value + (unit || "") + "</b> &nbsp;" + edB("+", "edStep('" + id + "', " + by + ")") + "</div>";
}

function edDrawTools() {
    var design = theDesign(), part = arranging.part, html = "", at, box, buttons, picture, sizes, which;
    var noFrame = theWindowHasNoFrame(DISC.look);

    html += "<h2>Arrange the menu</h2>";
    html += "<div class=\"edNote\">Take hold of a part of the menu and put it where you want it. Every change is kept as you make it.</div>";
    html += edTheDiscMovedOnSays();
    html += "<h3>While arranging</h3>";

    if (DISC.games.length > 1) {
        html += "<div class=\"edRow\">" + edB("The main menu", "edShow('chooser')", theScreenShowing() === "chooserScreen")
            + edB("A game's screen", "edShow('game')", theScreenShowing() !== "chooserScreen") + "</div>";
        html += "<div class=\"edRow edSizes\"><label>Placed</label>" + edB("Together", "edPlaceTheScreensApart(false)", !design.onAGame)
            + edB("Each its own way", "edPlaceTheScreensApart(true)", !!design.onAGame) + "</div>";
        html += "<div class=\"edNote\">" + (!design.onAGame
            ? "The main menu and a game's screen share their places: a part moved on one moves on the other."
            : "The panel, the heading, the list and its bar, the buttons under it, the small buttons and the disc's message are moved here for "
                + (theScreenShowing() === "chooserScreen" ? "the main menu only." : "the games' screens only.")
                + " The border, the pictures and how the buttons look are the same on both. Together again keeps the places of the screen in sight.") + "</div>";
    }

    sizes = arranging.sizes;

    if (sizes.length > 1) {
        html += "<div class=\"edRow edSizes\"><label>Drawn at</label>";

        for (at = 0; at < sizes.length; at++) {
            html += edB(aSizeInWords(sizes[at]), "edResize(" + sizes[at] + ")", sizes[at] === arranging.size);
        }

        html += "</div>";
    }

    html += "<div class=\"edRow edSizes\"><label>Grid</label>" + edB("Off", "edGrid(0)", !(arranging.grid > 0))
        + edB("Points", "edGrid(" + GRID_EVERY + ", 'points')", arranging.grid > 0 && arranging.gridAs !== "squares")
        + edB("Squares", "edGrid(" + GRID_EVERY + ", 'squares')", arranging.grid > 0 && arranging.gridAs === "squares") + "</div>";

    html += "<div class=\"edRow edSizes\"><label>Message</label>" + edB("When chosen", "edShowTheMessage(false)", !arranging.messageShown)
        + edB("Always", "edShowTheMessage(true)", arranging.messageShown) + "</div>";

    if (arranging.grid > 0) {
        html += "<div class=\"edRow edSizes\"><label></label>" + edB("Fainter", "edGridFaint(" + !arranging.gridFaint + ")", arranging.gridFaint) + "</div>";
        html += "<div class=\"edNote\">Every " + arranging.grid + " pixels. A part dragged or stretched lands on it, unless an edge"
            + " or another part pulls it first. The arrow keys still go a pixel at a time, and with Shift one step of the grid.</div>";
    }

    html += edChecks();

    html += "<h3>Its parts</h3>";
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
    html += edPartRow("actions", edActionsWords(), design.actions ? "on their own" : "in the panel");
    html += edPartRow("exit", "Exit", design.exit ? "on its own" : "with the others");
    html += edPartRow("line", "The disc's message", design.line ? "on its own" : design.lineIn === "corner" ? "in its corner" : "in the panel");
    html += edPartRow("bar", "The list's bar", design.bar ? "on its own" : "beside the list");
    html += edPartRow("corner", "The small buttons", design.corner ? "" : "as shown");

    if (noFrame) {
        html += edPartRow("windowButtons", "Close and minimise", design.windowButtons ? "" : "as shown");
    }

    for (at = 0; at < design.pictures.length; at++) {
        html += edPartRow("picture" + at, "Picture: " + edFileName(design.pictures[at].file), "");
    }

    html += "<div class=\"edRow\">" + edB("Add a picture...", "edAddPicture()") + "</div>";
    html += "<div class=\"edRow\">" + edB("Use a part or a template...", "edUseAFile()") + "</div>";

    if (arranging.told) {
        html += "<div class=\"edNote\" style=\"color: " + (arranging.toldBad ? "#FF8A7A" : "#9BD49B") + "\">" + edPlain(arranging.told) + "</div>";
    }

    // ---- what is chosen
    if (part === "several") {
        html += edSeveralTools();
    } else if (part) {
        html += edItsGroupTools(part);
    }

    if (part === "border") {
        html += "<h3>The border</h3>";
        html += "<div class=\"edNote\">A picture the size of the menu, 760 by 480, see-through where the background should show. It goes over the background and under the buttons.</div>";

        if (design.border) {
            html += "<div class=\"edNote edFile\">" + edFileName(design.border) + "</div>";
        }

        html += "<div class=\"edRow\">" + edB(design.border ? "Choose another..." : "Choose a picture...", "edChooseBorder()")
            + (design.border ? edB("Take it off", "edDo(function (d) { d.border = ''; d.shaped = false; })") : "") + "</div>";

        if (design.border) {
            html += "<div class=\"edRow\">" + edB("The window takes its shape", "edDo(function (d) { d.shaped = !d.shaped; })", design.shaped === true) + "</div>";
            html += "<div class=\"edNote\">" + (design.shaped !== true
                ? "Whatever is see-through from the border's edge inwards is cut out of the window, as an old installer's menu was."
                : noFrame
                    ? "The hatched part is cut away. Press Try it to see the real window."
                    : "Only a menu with no window frame can take a shape. Choose \"No window frame\" for the menu and it will.") + "</div>";
        }

        if (!(design.border && design.shaped === true)) {
            html += edTheCorners(design, noFrame);
        }

        html += edKeepRow("border", !design.border);
    } else if (part === "bar") {
        html += "<h3>The list's bar</h3>";

        if (design.bar) {
            html += "<div class=\"edRow\">" + edNumber("Left", "bar.left", design.bar.left) + edNumber("Top", "bar.top", design.bar.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "bar.width", design.bar.width) + edNumber("Height", "bar.height", design.bar.height) + "</div>";
            html += edColourRow("The slider", "bar.face", design.bar.face);
            html += edColourRow("Behind it", "bar.track", design.bar.track);
            html += "<div class=\"edRow\"><label>Ends</label>" + edB("Square", "edDo(function (d) { edBarOf(d).round = false; })", design.bar.round !== true)
                + edB("Round", "edDo(function (d) { edBarOf(d).round = true; })", design.bar.round === true) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back beside the list", "edDo(function (d) { d.bar = null; })") + "</div>";
            html += "<div class=\"edNote\">The menu's own bar. It moves whichever list is showing, and is only there when a list holds more than it shows."
                + (theListTheBarMoves() ? "" : " This disc's list shows everything, so it is drawn here only for you to place.")
                + " Drag it back beside the list and it is the list's own again.</div>";
        } else {
            html += "<div class=\"edNote\">The bar beside the list is the one Windows gives it"
                + (theListTheBarMoves() ? ". Take hold of it and drag it anywhere, or give it a place of its own here."
                    : ", and this disc's list shows everything, so there is none now. Give it a place of its own to put it where you like.") + "</div>";
            html += "<div class=\"edRow\">" + edB("A place and colours of its own", "edDo(function (d) { edBarOf(d); })") + "</div>";
        }
    } else if (part === "panel") {
        box = edBoxOf(el("panel"));
        html += "<h3>The menu's panel</h3>";
        html += "<div class=\"edRow\">" + edNumber("Left", "panel.left", box.left) + edNumber("Top", "panel.top", box.top) + "</div>";
        html += "<div class=\"edRow\">" + edNumber("Width", "panel.width", box.width) + edNumber("Height", "panel.height", box.height) + "</div>";
        html += edColourRow("Colour", "panel.colour", design.panel ? design.panel.colour : "#060E11");
        html += edStepRow("How solid", "panel.opacity", design.panel ? design.panel.opacity : 58, 10, "%");
        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.panel = null; })", false, !design.panel) + "</div>";
        html += "<div class=\"edRow\"><label>Screens</label>" + edB("At once", "edDo(function (d) { d.fade = false; })", design.fade !== true)
            + edB("Fade", "edDo(function (d) { d.fade = true; })", design.fade === true) + "</div>";
        html += "<div class=\"edNote\">How the main menu and a game's screen give way to each other. Press Try it to see it.</div>";
        html += edKeepRow("panel", !design.panel);
    } else if (part === "buttons") {
        buttons = design.buttons || { height: 38, gap: 9, align: "left", picture: "", pictureLit: "", colour: "#122026", opacity: 22, edge: "#27353B",
            words: "", lit: "", litWidth: 1, pushed: false };
        html += "<h3>The buttons</h3>";
        html += edStepRow("Height", "buttons.height", buttons.height, 2, "");
        html += edStepRow("Gap", "buttons.gap", buttons.gap, 1, "");
        html += "<div class=\"edRow\"><label>Words</label>" + edB("Left", "edAlign('buttons', 'left')", buttons.align === "left")
            + edB("Middle", "edAlign('buttons', 'center')", buttons.align === "center") + edB("Right", "edAlign('buttons', 'right')", buttons.align === "right") + "</div>";
        html += "<div class=\"edRow\"><label>Pressed</label>" + edB("Still", "edDo(function (d) { edButtonsOf(d).pushed = false; })", buttons.pushed !== true)
            + edB("Pushed in", "edDo(function (d) { edButtonsOf(d).pushed = true; })", buttons.pushed === true) + "</div>";
        html += "<div class=\"edRow\"><label>Picture</label>" + edB(buttons.picture ? "Another..." : "Choose...", "edChooseButtonPicture('picture')")
            + (buttons.picture ? edB("Take it off", "edDo(function (d) { edButtonsOf(d).picture = ''; edButtonsOf(d).pictureLit = ''; })") : "") + "</div>";

        if (buttons.picture) {
            html += "<div class=\"edNote edFile edFileOf\">" + edFileName(buttons.picture) + "</div>";
            html += "<div class=\"edRow\"><label>When lit</label>" + edB(buttons.pictureLit ? "Another..." : "Choose...", "edChooseButtonPicture('pictureLit')")
                + (buttons.pictureLit ? edB("Take it off", "edDo(function (d) { edButtonsOf(d).pictureLit = ''; })") : "") + "</div>";

            if (buttons.pictureLit) {
                html += "<div class=\"edNote edFile edFileOf\">" + edFileName(buttons.pictureLit) + "</div>";
            }

            html += "<div class=\"edNote\">The picture is stretched to each button. The lit one shows under the pointer and the arrow keys.</div>";
        } else {
            html += edColourRow("Colour", "buttons.colour", buttons.colour);
            html += edStepRow("How solid", "buttons.opacity", buttons.opacity, 10, "%");
            html += "<div class=\"edRow\"><label>Edge</label>" + edB("A line", "edDo(function (d) { edButtonsOf(d).edge = '#27353B'; })", buttons.edge !== "")
                + edB("None", "edDo(function (d) { edButtonsOf(d).edge = ''; })", buttons.edge === "") + "</div>";

            if (buttons.edge !== "") {
                html += edColourRow("Its colour", "buttons.edge", buttons.edge);
            }

            html += edTheButtonsWordsAndRing(buttons);
        }

        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.buttons = null; })", false, !design.buttons) + "</div>";
        html += edKeepRow("buttons", !design.buttons);
    } else if (part === "heading") {
        html += "<h3>The heading</h3>";
        html += edTheHiddenHeadingSays();
        html += "<div class=\"edRow\"><label>Words</label>" + edB("Left", "edAlign('heading', 'left')", (design.headingAlign || "left") === "left")
            + edB("Middle", "edAlign('heading', 'center')", design.headingAlign === "center") + edB("Right", "edAlign('heading', 'right')", design.headingAlign === "right") + "</div>";
        html += "<div class=\"edRow\">" + edNumber("Size", "headingSize", edHeadingSize())
            + edB("&#8211;", "edSizeTheHeading(-1)", false, edHeadingSize() <= HEADING_SMALLEST)
            + edB("+", "edSizeTheHeading(1)", false, edHeadingSize() >= HEADING_LARGEST) + "</div>";
        html += "<div class=\"edRow\">" + edB("As the look says", "edDo(function (d) { d.headingSize = 0; })", false, !(design.headingSize > 0)) + "</div>";
        html += "<div class=\"edNote\">" + (design.headingSize > 0
            ? "Its own size, in pixels. As the look says, it would be " + edTheLooksHeadingSize() + "."
            : "The size the menu's text size gives it, in pixels.") + " Ctrl and the wheel over it make it bigger or smaller.</div>";

        if (design.heading) {
            html += "<div class=\"edRow\">" + edNumber("Left", "heading.left", design.heading.left) + edNumber("Top", "heading.top", design.heading.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "heading.width", design.heading.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.heading = null; })") + "</div>";
            html += "<div class=\"edNote\">The heading is on its own: it stays where it is put when the panel moves.</div>";
        } else {
            html += "<div class=\"edNote\">The heading sits in the panel, above the buttons. Drag it out of the panel to give it a place of its own.</div>";
        }

        html += "<div class=\"edNote\">What it says and its colour are chosen where the menu's other choices are.</div>";
    } else if (part === "line") {
        html += "<h3>The disc's message</h3>";

        if (design.line) {
            html += "<div class=\"edRow\">" + edNumber("Left", "line.left", design.line.left) + edNumber("Top", "line.top", design.line.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "line.width", design.line.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("In its corner", "edDo(function (d) { d.line = null; d.lineIn = 'corner'; })")
                + edB("Under the buttons", "edDo(function (d) { d.line = null; d.lineIn = 'panel'; })") + "</div>";
            html += "<div class=\"edNote\">The message is on its own, in the same place on every screen, and the list no longer gives way when the disc speaks."
                + " What it says runs down from there to the foot of the menu. What shows here is an example.</div>";
        } else if (design.lineIn === "corner") {
            html += "<div class=\"edRow\">" + edB("Under the buttons", "edDo(function (d) { d.line = null; d.lineIn = 'panel'; })") + "</div>";
            html += "<div class=\"edNote\">Where the disc says what it is doing: how far its check has got and what it found, and on a set which disc it wants."
                + " It sits in the bottom corner away from the panel, so the buttons never move when the disc speaks, and is empty until then: what shows here is an example."
                + " Drag it to put it anywhere else.</div>";
        } else {
            html += "<div class=\"edRow\">" + edB("In its corner", "edDo(function (d) { d.line = null; d.lineIn = 'corner'; })") + "</div>";
            html += "<div class=\"edNote\">Where the disc says what it is doing: how far its check has got and what it found, and on a set which disc it wants."
                + " It sits under the buttons, where the list gives way to it each time the disc speaks, and is empty until then: what shows here is an example."
                + " Drag it to give it a place of its own.</div>";
        }

        html += edTheInstallBarsTools(design);
    } else if (part === "exit") {
        html += "<h3>Exit</h3>";

        if (design.exit) {
            html += "<div class=\"edRow\">" + edNumber("Left", "exit.left", design.exit.left) + edNumber("Top", "exit.top", design.exit.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "exit.width", design.exit.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back with the others", "edDo(function (d) { d.exit = null; })") + "</div>";
            html += "<div class=\"edNote\">Exit is on its own, in the same place on every screen. It stays where it is put when the panel or the others move.</div>";
        } else {
            html += "<div class=\"edNote\">Exit sits with Manual, Extras and Back. Drag it to give it a place of its own: it is on every screen, so one place serves them all.</div>";
        }
    } else if (part === "actions") {
        html += "<h3>" + edActionsWords() + "</h3>";

        if (design.actions) {
            html += "<div class=\"edRow\">" + edNumber("Left", "actions.left", design.actions.left) + edNumber("Top", "actions.top", design.actions.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "actions.width", design.actions.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("Down", "edDo(function (d) { d.actions.row = false; })", !design.actions.row)
                + edB("Along", "edDo(function (d) { d.actions.row = true; })", design.actions.row === true) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.actions = null; })") + "</div>";
            html += "<div class=\"edNote\">" + (design.actions.row ? "Along: the width is each button's." : "Down: the width is the box's.")
                + " A disc shows only the ones it has a use for, so leave room for " + (design.exit ? "three" : "four") + ".</div>";
        } else {
            html += "<div class=\"edNote\">These sit under the list on every screen. Drag them to give them a box of their own, anywhere on the menu, and the list gets the room they leave.</div>";
        }

        html += "<div class=\"edNote\">The games themselves, and Install and Play, are the list, which has a place of its own to give: choose The list.</div>";
    } else if (part === "list") {
        html += "<h3>The list</h3>";
        html += "<div class=\"edNote\">The games on the main menu, and on a game's own screen Install or Play with its add-ons under them. It scrolls when a disc has more than it shows.</div>";

        if (design.list) {
            which = edWhichListIsInSight(design);
            html += "<div class=\"edRow\">" + edNumber("Left", which + ".left", design[which].left) + edNumber("Top", which + ".top", design[which].top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", which + ".width", design[which].width) + edNumber("Height", which + ".height", design[which].height) + "</div>";
            html += "<div class=\"edRow\"><label>Shows</label>" + edB("&#8211;", "edListShows(-1)", false, edHowManyTheListShows() <= 1)
                + "<b>" + edHowManyTheListShows() + "</b> &nbsp;" + edB("+", "edListShows(1)")
                + " &nbsp;" + whatAListCounts(edHowManyTheListShows(), edTheListIsAGames()) + "</div>";

            // A game's screen may have the list somewhere else, and another
            // size: offered there, where it is seen.
            if (edTheListIsAGames() && !design.onAGame) {
                html += "<div class=\"edRow\">" + (design.listOfAGame
                    ? edB("The same place as on the main menu", "edListOfAGameOnItsOwn(false)")
                    : edB("A place of its own on a game's screen", "edListOfAGameOnItsOwn(true)")) + "</div>";
            }

            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.list = null; d.listOfAGame = null; })") + "</div>";
            html += "<div class=\"edNote\">The list is on its own: it stays where it is put when the panel moves, "
                + (design.listOfAGame
                    ? (edTheListIsAGames()
                        ? "and on a game's screen it has a place of its own. What is changed here leaves the main menu's list where it is."
                        : "and a game's screen has a place of its own for it: look at A game's screen to change that one.")
                    : design.onAGame ? "on this screen only."
                    : "in the one box on the main menu and on a game's screen.")
                + " Its buttons are as wide as its box, and its scrollbar stands just to the right of them when it needs one.</div>";
        } else {
            html += "<div class=\"edRow\">" + edB("Give it a box of its own", "edListOnItsOwn()") + "</div>";
            html += "<div class=\"edNote\">The list sits in the panel, as wide as the panel's buttons and as tall as the room the panel has left. Drag it, or stretch it by a yellow square, to give it a place and a size of its own.</div>";
        }

        html += "<div class=\"edNote\">How its buttons look is chosen under The buttons.</div>";
    } else if (edIconNamed(part)) {
        html += edIconTools(design, edIconNamed(part));
    } else if (part === "background") {
        html += edBackgroundTools();
    } else if (part === "corner") {
        html += "<h3>The small buttons</h3>";
        html += "<div class=\"edRow\">" + edB("In a row", "edCornerRuns(false)", !(design.corner && design.corner.column))
            + edB("In a column", "edCornerRuns(true)", !!(design.corner && design.corner.column)) + "</div>";
        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.corner = null; })", false, !design.corner) + "</div>";
        html += edKeepRow("small-buttons", !design.corner && !theIconsAsAFileHoldsThem(theDesignOf(DISC, true).icons, false, true));
        html += "<div class=\"edNote\">Those the disc shows sit in this order from where the first is put, with no gap where one is missing.</div>";
        html += edTheFadedSaid();
        html += edEachIcon(false);
    } else if (part === "windowButtons") {
        html += "<h3>Close and minimise</h3>";
        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.windowButtons = null; })", false, !design.windowButtons) + "</div>";
        html += edEachIcon(true);
    } else if (part.indexOf("picture") === 0) {
        at = Number(part.substring(7));
        picture = design.pictures[at];

        if (picture) {
            html += "<h3>A picture</h3>";
            html += "<div class=\"edNote edFile\">" + edFileName(picture.file) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Left", "picture.left", picture.left) + edNumber("Top", "picture.top", picture.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "picture.width", picture.width) + edNumber("Height", "picture.height", picture.height) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Solid", "picture.opacity", picture.opacity || 100) + edNumber("Turned", "picture.turned", picture.turned || 0) + "</div>";
            // Two rows of two. In one row the four were 295 pixels wide in
            // tools with 263 to give, and a row does not wrap: Flip down
            // showed a third of itself at every size the page is drawn at.
            html += "<div class=\"edRow\">" + edB("Turn left", "edTurnPicture(" + at + ", -90)") + edB("Turn right", "edTurnPicture(" + at + ", 90)") + "</div>";
            html += "<div class=\"edRow\">" + edB("Flip across", "edFlipPicture(" + at + ", 'flipAcross')", picture.flipAcross === true) + edB("Flip down", "edFlipPicture(" + at + ", 'flipDown')", picture.flipDown === true) + "</div>";
            html += "<div class=\"edNote\">Solid is out of 100: less lets what is under it show through. Turned is in degrees, clockwise.</div>";
            html += "<div class=\"edRow\"><label>Drawn</label>" + edB("Behind", "edPutPictureOnTop(" + at + ", false)", picture.onTop !== true)
                + edB("On top", "edPutPictureOnTop(" + at + ", true)", picture.onTop === true) + "</div>";
            // Kept to one screen. A picture the size of the menu on the
            // games' screens is a second background. Not on a disc of one
            // game, which has no main menu to tell apart.
            if (DISC.games.length > 1) {
                html += "<div class=\"edRow\"><label>Shown on</label>" + edB("All", "edShowPictureOn(" + at + ", '')", picture.shownOn !== "list" && picture.shownOn !== "games")
                    + edB("Main menu", "edShowPictureOn(" + at + ", 'list')", picture.shownOn === "list")
                    + edB("Games", "edShowPictureOn(" + at + ", 'games')", picture.shownOn === "games") + "</div>";
            }

            html += "<div class=\"edRow\">" + edB("Fill the menu", "edFillTheMenuWithPicture(" + at + ")") + "</div>";
            html += "<div class=\"edRow\">" + edB("Forward", "edReorderPicture(" + at + ", 1)", false, at === design.pictures.length - 1)
                + edB("Back", "edReorderPicture(" + at + ", -1)", false, at === 0) + edB("Take it off", "edTakeOffPicture(" + at + ")") + "</div>";
            html += edKeepRow("picture", false, at);
            html += "<div class=\"edNote\">A corner keeps its shape; hold Shift to stretch it freely. " + (picture.onTop === true
                ? "This one is drawn over everything; the pointer goes through it to what is under it."
                : "Pictures sit over the background and under the border.") + "</div>";
        }
    }

    html += "<h3>The whole menu</h3>";
    html += "<div class=\"edRow\">" + edB("Start again", "edStartAgain()") + "</div>";
    html += "<div class=\"edRow\">" + edB("Keep it all as a template...", "edKeepAsAFile('template')") + "</div>";
    html += "<div class=\"edRow\">" + edB("Artwork, music and extras...", "edOpenTheArtwork()") + "</div>";
    html += "<div class=\"edNote\">The background picture, the font, the music and the sounds are chosen there, in DiscWright's own window.</div>";

    if (arranging.unsaved) {
        html += "<div class=\"edNote\" style=\"color: #FF8A7A\">" + arranging.unsaved + "</div>";
    }

    el("edTools").innerHTML = inGroups(html);

    if (el("edAlways")) {
        el("edAlways").innerHTML = edUndoRedoAndTryIt();
    }
}

// How tall the strip that holds Undo, Redo and Try it is, over the tools.
var TOOLS_ALWAYS_HIGH = 44;

// Undo, Redo and Try it, bigger than the other tools and always in view:
// Try it in the colour of a part chosen, as the one that shows the menu.
function edUndoRedoAndTryIt() {
    return edB("Undo", "edUndo()", false, arranging.undo.length === 0) + edB("Redo", "edRedo()", false, arranging.redo.length === 0)
        + "<a class=\"edB go\" href=\"#\" onclick=\"edTryIt(); return false;\">Try it</a>";
}

// What each small button is called in the tools.
function edIconWords(name) {
    return name === "sound" ? "Sound" : name === "check" ? "Check the disc" : name === "manual" ? "The disc's manual"
        : name === "extras" ? "The disc's extras" : name === "open" ? "Open the disc" : name === "minimise" ? "Minimise" : "Close";
}

// The small buttons this disc will not show, each with why, and the switch
// that brings them back faded, under the row's own choices. Hidden unless it
// is on, so the page and Try it show the same row.
function edTheFadedSaid() {
    var said = [], at, name, on = arranging.showTheOthers === true, shown = 0;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        name = ICONS_OF_A_MENU[at].name;

        if (!ICONS_OF_A_MENU[at].ofTheWindow) {
            if (edIsFaded(name)) {
                said.push("<b>" + edIconWords(name) + "</b>: " + whyThisDiscHasNoUseFor(DISC, name));
            } else {
                shown++;
            }
        }
    }

    if (said.length === 0) {
        return "";
    }

    return (shown === 0 ? "<div class=\"edNote\">This disc has no small buttons, so its menu shows none.</div>" : "")
        + "<div class=\"edRow\">" + edB("Show buttons this disc does not have", "edShowTheOthers(" + !on + ")", on) + "</div>"
        + "<div class=\"edNote\">Not on this disc, so " + (on ? "they are drawn faded, and Try it leaves them out. They are here only for placing the row for a disc that has them" : "they are not drawn here either, and the row is laid out without them, as Try it shows it") + ":<br>" + said.join("<br>") + "</div>";
}

// What a small button's row in the list says beside its name.
function theWayAnIconIsSaid(hasAPicture, onItsOwn, faded) {
    var said = [];

    if (hasAPicture) { said.push("a picture"); }
    if (onItsOwn) { said.push("on its own"); }
    if (faded) { said.push("not on this disc"); }

    return said.join(", ");
}

// Under a row's own choices: each button of it, to choose alone, and the
// pictures of all of them kept as a set.
function edEachIcon(ofTheWindow) {
    var html = "<h3>Each one</h3>", at, icon, tidy = theDesignOf(DISC, true);

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if ((ICONS_OF_A_MENU[at].ofTheWindow === true) === ofTheWindow) {
            icon = tidy.icons ? tidy.icons[ICONS_OF_A_MENU[at].name] : null;
            html += edPartRow("icon." + ICONS_OF_A_MENU[at].name, edIconWords(ICONS_OF_A_MENU[at].name),
                theWayAnIconIsSaid(!!(icon && icon.picture), sitsApart(icon), !ofTheWindow && edIsFaded(ICONS_OF_A_MENU[at].name)));
        }
    }

    html += "<div class=\"edNote\">Press one on the menu again to choose it alone. Drag it and it leaves the others for a place of its own.</div>";
    html += "<div class=\"edRow\">" + edB("Keep the icons as a file...", "edKeepAsAFile('icons')", false, !theIconsAsAFileHoldsThem(tidy.icons, true, false)) + "</div>";

    return html;
}

// One small button's own choices.
function edIconTools(design, which) {
    var tidy = theDesignOf(DISC, true), icon = (tidy.icons ? tidy.icons[which.name] : null) || { picture: "", pictureLit: "", pictureOff: "", size: 0 };
    var name = which.name, html = "<h3>" + edIconWords(name) + "</h3>";

    if (!which.ofTheWindow && edIsFaded(name)) {
        html += "<div class=\"edNote\">Not on this disc. " + whyThisDiscHasNoUseFor(DISC, name) + " It can still be placed and dressed, for a disc that has it"
            + (edIsDrawn(which.id) ? "." : ": tick Show buttons this disc does not have, under The small buttons, to see it while you do.") + "</div>";
    }

    html += "<div class=\"edRow\"><label>Picture</label>" + edB(icon.picture ? "Another..." : "Choose...", "edChooseIconPicture('" + name + "', 'picture')")
        + (icon.picture ? edB("Take it off", "edDo(function (d) { var i = edIconOf(d, '" + name + "'); i.picture = ''; i.pictureLit = ''; i.pictureOff = ''; i.size = 0; })") : "") + "</div>";

    if (icon.picture) {
        html += "<div class=\"edNote edFile edFileOf\">" + edFileName(icon.picture) + "</div>";
        html += "<div class=\"edRow\"><label>When lit</label>" + edB(icon.pictureLit ? "Another..." : "Choose...", "edChooseIconPicture('" + name + "', 'pictureLit')")
            + (icon.pictureLit ? edB("Take it off", "edDo(function (d) { edIconOf(d, '" + name + "').pictureLit = ''; })") : "") + "</div>";

        if (icon.pictureLit) {
            html += "<div class=\"edNote edFile edFileOf\">" + edFileName(icon.pictureLit) + "</div>";
        }

        if (name === "sound") {
            html += "<div class=\"edRow\"><label>When off</label>" + edB(icon.pictureOff ? "Another..." : "Choose...", "edChooseIconPicture('sound', 'pictureOff')")
                + (icon.pictureOff ? edB("Take it off", "edDo(function (d) { edIconOf(d, 'sound').pictureOff = ''; })") : "") + "</div>";

            if (icon.pictureOff) {
                html += "<div class=\"edNote edFile edFileOf\">" + edFileName(icon.pictureOff) + "</div>";
            }
        }

        html += edStepRow("Size", "icon.size", icon.size || howBigAnIconComes(which.ofTheWindow === true), 2, "");
        html += "<div class=\"edNote\">The picture is the whole button: square, and see-through wherever the menu should show."
            + (name === "sound" && !icon.pictureOff ? " With no picture for off, the same one is shown fainter." : "") + "</div>";
    } else {
        html += "<div class=\"edNote\">With no picture it is drawn as it always was.</div>";
    }

    if (sitsApart(icon)) {
        html += "<div class=\"edRow\">" + edNumber("Left", "icon.left", icon.left) + edNumber("Top", "icon.top", icon.top) + "</div>";
        html += "<div class=\"edRow\">" + edB("Back with the others", "edIconBackInItsRow('" + name + "')") + "</div>";
    } else {
        html += "<div class=\"edNote\">It sits with the others. Drag it and it gets a place of its own.</div>";
    }

    html += "<div class=\"edRow\">" + edB("As shown", "edIconAsItComes('" + name + "')", false, !(tidy.icons && tidy.icons[which.name])) + "</div>";

    return html;
}

function edPartRow(part, words, note) {
    var group = whichGroupIsIt(theDesign().groups, part);

    if (group > 0) {
        note += (note ? ", " : "") + "group " + group;
    }

    return "<a class=\"edPart" + (edIsChosen(part) ? " on" : "") + "\" href=\"#\" onclick=\"edChooseTheRow('" + part + "'); return false;\">"
        + (note ? "<span>" + note + "</span>" : "") + words + "</a>";
}

// The line under the menu: what is chosen and where it is.
function edSay(box, lines, others) {
    var part = arranging.part, at, words, sharing;

    // While words are being typed, how to type them, whatever was chosen
    // around them.
    if (arranging.renaming) {
        el("edSays").innerHTML = arranging.renaming.says;
        return;
    }

    if (arranging.note) {
        el("edSays").innerHTML = arranging.note;
        return;
    }

    at = box || (part ? edBoxOfPart(part) : null);
    sharing = edWhatItIsLinedUpWith(lines, others);

    if (part === "heading" && at) {
        words = "<b>The heading</b> &nbsp; " + at.left + ", " + at.top + " &nbsp; " + at.width + " by " + at.height
            + " &nbsp; " + edHeadingSize() + " pixels" + ((DISC.design || {}).headingSize > 0 ? "" : ", as the look says")
            + (sharing ? " &nbsp; &nbsp; <span class=\"edLinedUpWith\">Lined up with " + sharing + ".</span>" : " &nbsp; &nbsp; Ctrl and the wheel: bigger or smaller.");
    } else if (part === "background") {
        words = "<b>The background</b> &nbsp; " + edBackgroundSaid()
            + (DISC.backgroundWhole ? " &nbsp; &nbsp; Ctrl and the wheel zoom it where the pointer is. Drag where no other part is to move it." : "");
    } else if (!part) {
        words = "Click a part of the menu to choose it, or hold Ctrl and click several. Drag to move, drag a yellow square to stretch, and the arrow keys move a pixel at a time.";
    } else if (!at) {
        words = "<b>" + edNameOf(part) + "</b>";
    } else {
        words = "<b>" + edNameOf(part) + "</b> &nbsp; " + at.left + ", " + at.top + " &nbsp; " + at.width + " by " + at.height
            + (part === "list" ? ", room for " + edHowManyItWouldShow(at) : "")
            + (sharing ? " &nbsp; &nbsp; <span class=\"edLinedUpWith\">Lined up with " + sharing + ".</span>"
                : edMoves(part) ? " &nbsp; &nbsp; Alt: no pull to " + (arranging.grid > 0 ? "the grid, to " : "") + "edges or to other parts."
                    + " Shift with an arrow: ten at a time." : "");
    }

    el("edSays").innerHTML = words;
}

// How round the window's corners are cut, under the border's own tools: a
// window cut to its border has its corners from that, so not there.
function edTheCorners(design, noFrame) {
    var rounded = design.rounded > 0 ? design.rounded : 0;
    var html = "<div class=\"edRow\"><label>Corners</label>" + edB("Square", "edRoundTheCorners(0)", rounded === 0)
        + edB("Round", "edRoundTheCorners(" + (rounded || 12) + ")", rounded > 0) + "</div>";

    if (rounded > 0) {
        html += "<div class=\"edRow\"><label>Size</label>" + edB("&#8211;", "edRoundTheCorners(" + Math.max(1, rounded - 4) + ")", false, rounded <= 1)
            + "<b>" + rounded + " px</b> &nbsp;" + edB("+", "edRoundTheCorners(" + (rounded + 4) + ")", false, rounded >= ROUNDED_MOST) + "</div>";
    }

    html += "<div class=\"edNote\">" + (rounded === 0
        ? "The window's corners cut round, for a menu with no window frame."
        : noFrame
            ? "The hatched corners are cut away. Press Try it to see the real window."
            : "Only a menu with no window frame has its corners cut. Choose \"No window frame\" for the menu and it will. With a frame, Windows rounds them itself.") + "</div>";

    return html;
}

function edNameOf(part) {
    return part === "several" ? arranging.several.length + " parts" : part === "panel" ? "The menu's panel" : part === "buttons" ? "The buttons" : part === "heading" ? "The heading"
        : part === "list" ? "The list" : part === "bar" ? "The list's bar"
        : part === "corner" ? "The small buttons" : part === "windowButtons" ? "Close and minimise" : part === "border" ? "The border"
        : part === "actions" ? edActionsWords() : part === "exit" ? "Exit" : part === "line" ? "The disc's message" : part === "background" ? "The background" : edIconNamed(part) ? edIconWords(edIconNamed(part).name) : "A picture";
}

