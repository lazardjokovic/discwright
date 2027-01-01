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

function edStepRow(label, id, value, by, unit) {
    return "<div class=\"edRow\"><label>" + label + "</label>"
        + edB("&#8211;", "edStep('" + id + "', -" + by + ")") + "<b>" + value + (unit || "") + "</b> &nbsp;" + edB("+", "edStep('" + id + "', " + by + ")")
        + edResetEach(id) + "</div>";
}

// A shadow's strength, from none to all there is.
function edShadowRow(label, id, strong) {
    // A label longer than the column of them has the room it needs.
    return "<div class=\"edRow\"><label>" + label + "</label>" + edB("&#8211;", "edStep('" + id + "', -10)", false, !(strong > 0))
        + "<b>" + edHowStrongInWords(strong) + "</b> &nbsp;" + edB("+", "edStep('" + id + "', 10)", false, strong >= 100) + edResetEach(id) + "</div>";
}

// The one under the words is the whole menu's, and offered with each part
// that has words of its own to read.
function edTheWordsShadowRow(design) {
    return edShadowRow("Words' shadow", "menu.wordShadow", design.wordShadow || 0)
        + "<div class=\"edNote\">Under the heading and what every button says, so they can be read on any picture.</div>";
}

// The tools drawn: the strip along the top, the menu's parts, and what is
// chosen. In a column each where the desk has two, and by turns in the one
// where it has not: see theDeskAt.
function edDrawTools() {
    var says = edWhatThePageSays();

    el("edAlways").innerHTML = edTheStrip();
    edDrawTheZoom();

    if (arranging.desk && arranging.desk.columns === 2) {
        el("edParts").innerHTML = says + edTheOfferOfTheWayRound() + inGroups(edTheRestOf(edThePartsTools())) + edThePanelsWayBack();
        el("edTools").innerHTML = inGroups(edTheRestOf(edTheChosensTools()));
        edDrawThePanels();
        return;
    }

    el("edTools").innerHTML = "<div class=\"edTabs\">" + edB("Parts", "edShowTheTab('parts')", arranging.tab === "parts")
        + edB("This part", "edShowTheTab('part')", arranging.tab !== "parts") + "</div>" + says + edTheOfferOfTheWayRound()
        + inGroups(edTheRestOf(arranging.tab === "parts" ? edThePartsTools() : edTheChosensTools())) + edThePanelsWayBack();

    // Those out of the other one are in sight as well.
    if (edAnyPanelIsOut()) {
        edTheRestOf(arranging.tab === "parts" ? edTheChosensTools() : edThePartsTools());
    }

    edDrawThePanels();
}

// With one column, which of the two it shows.
function edShowTheTab(which) {
    arranging.tab = which;
    edDrawTools();
    el("edTools").scrollTop = 0;
}

// What is chosen, and what can be done with it: the rows every part has,
// always in the same place, then what this part alone has, and its group.
function edTheChosensTools() {
    var part = arranging.part, html = "";

    if (!part) {
        html += "<h3>Nothing chosen</h3>";
        html += "<div class=\"edNote edNow\">Take hold of a part of the menu and put it where you want it,"
            + " or choose one from its parts. Every change is kept as you make it.</div>";
        return html;
    }

    html += "<h3>" + edWhatIsChosen(part) + "</h3>";
    html += edTheSharedRows();

    if (part === "several") {
        return html + edSeveralTools();
    }

    return html + edOnlyThisPart(part) + edItsGroupTools(part);
}

// What the tools call the part chosen, over the rows every part has.
function edWhatIsChosen(part) {
    return part === "several" ? arranging.several.length + " parts chosen"
        : part === "border" ? "The border"
        : part === "bar" ? "The list's bar"
        : part === "panel" ? "The menu's panel"
        : part === "buttons" ? "The buttons"
        : part === "heading" ? "The heading"
        : part === "line" ? "The disc's message"
        : part === "exit" ? "Exit"
        : part === "actions" ? edActionsWords()
        : part === "list" ? "The list"
        : part === "background" ? "The background"
        : part === "corner" ? "The small buttons"
        : part === "windowButtons" ? "Close and minimise"
        : edIconNamed(part) ? edIconWords(edIconNamed(part).name) : "A picture";
}

function edOnlyThisPart(part) {
    var html = "<h3>Only this part</h3>", design = theDesign();

    return html + (part === "border" ? edTheBordersOwn(design)
        : part === "bar" ? edTheBarsOwn(design)
        : part === "panel" ? edThePanelsOwn(design)
        : part === "buttons" ? edTheButtonsOwn(design)
        : part === "heading" ? edTheHeadingsOwn(design)
        : part === "line" ? edTheMessagesOwn(design)
        : part === "exit" ? edExitsOwn(design)
        : part === "actions" ? edTheActionsOwn(design)
        : part === "list" ? edTheListsOwn(design)
        : part === "background" ? edBackgroundTools()
        : part === "corner" ? edTheSmallButtonsOwn(design)
        : part === "windowButtons" ? edTheWindowsButtonsOwn(design)
        : edIconNamed(part) ? edIconTools(design, edIconNamed(part))
        : edAPicturesOwn(design, Number(part.substring(7))));
}

function edTheBordersOwn(design) {
    var html = "", noFrame = theWindowHasNoFrame(DISC.look);

    if (design.border) {
        html += "<div class=\"edRow\">" + edB("Window takes its shape", "edDo(function (d) { d.shaped = !d.shaped; })", design.shaped === true) + "</div>";
        html += "<div class=\"edNote" + (design.shaped === true && !noFrame ? " edNow" : "") + "\">" + (design.shaped !== true
            ? "Whatever is see-through from the border's edge inwards is cut out of the window, as an old installer's menu was."
            : noFrame
                ? "The hatched part is cut away. Press Try it to see the real window."
                : "Only a menu with no window frame can take a shape. Press No frame and it will.") + "</div>";
    }

    if (!(design.border && design.shaped === true)) {
        html += edTheCorners(design, noFrame);
    }

    return html + edTheFramesRow() + edKeepRow("border", !design.border)
        + "<div class=\"edNote\">A picture the size of the menu, 760 by 480, see-through where the background should show. It goes over the background and under the buttons.</div>";
}

function edTheBarsOwn(design) {
    if (design.bar) {
        return "<div class=\"edRow\"><label>Drawn</label>" + edB("Filled", "edDo(function (d) { edBarOf(d).hollow = false; })", design.bar.hollow !== true)
            + edB("Only its border", "edDo(function (d) { edBarOf(d).hollow = true; })", design.bar.hollow === true) + "</div>"
            + "<div class=\"edRow\">" + edB("Back beside the list", "edDo(function (d) { d.bar = null; })") + "</div>"
            + "<div class=\"edNote\">The menu's own bar. It moves whichever list is showing, and is only there when a list holds more than it shows."
            + (theListTheBarMoves() ? "" : " This disc's list shows everything, so it is drawn here only for you to place.")
            + " Drag it back beside the list and it is the list's own again.</div>";
    }

    return "<div class=\"edNote\">The bar beside the list is the one Windows gives it"
        + (theListTheBarMoves() ? ". Take hold of it and drag it anywhere, or give it a place of its own here."
            : ", and this disc's list shows everything, so there is none now. Give it a place of its own to put it where you like.") + "</div>"
        + "<div class=\"edRow\">" + edB("Its own place and colours", "edDo(function (d) { edBarOf(d); })") + "</div>";
}

// Which side the panel fades to, and how much of it does.
function edThePanelsFade(design) {
    var fades = design.panel ? design.panel.fadeTo || "" : "", each = [["None", ""], ["Left", "left"], ["Right", "right"], ["Up", "top"], ["Down", "bottom"]], html = "", at;

    for (at = 0; at < each.length; at++) {
        html += edB(each[at][0], "edFadeThePanelTo('" + each[at][1] + "')", fades === each[at][1]);
    }

    return "<div class=\"edRow edSizes\"><label>Fades to</label>" + html + "</div>"
        + (fades ? edStepRow("How far", "panel.fadeOver", design.panel.fadeOver, 10, "%")
            + "<div class=\"edNote\">How much of the panel the fade takes. Words that stand where it is gone are straight on the picture.</div>" : "");
}

function edThePanelsOwn(design) {
    return edThePanelsFade(design) + "<div class=\"edRow\"><label>Screens</label>" + edB("At once", "edDo(function (d) { d.fade = false; })", design.fade !== true)
        + edB("Fade", "edDo(function (d) { d.fade = true; })", design.fade === true) + "</div>"
        + "<div class=\"edNote\">How the main menu and a game's screen give way to each other. Press Try it to see it.</div>"
        + "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.panel = null; })", false, !design.panel) + "</div>"
        + edKeepRow("panel", !design.panel);
}

function edTheButtonsOwn(design) {
    var buttons = design.buttons || edButtonsOf({}), html = "";

    html += edTheTextSizesRow();
    html += edStepRow("Height", "buttons.height", buttons.height, 2, "");
    html += edStepRow("Gap", "buttons.gap", buttons.gap, 1, "");
    html += "<div class=\"edRow\"><label>Pressed</label>" + edB("Still", "edDo(function (d) { edButtonsOf(d).pushed = false; })", buttons.pushed !== true)
        + edB("Pushed in", "edDo(function (d) { edButtonsOf(d).pushed = true; })", buttons.pushed === true) + "</div>";

    if (buttons.picture) {
        html += "<div class=\"edNote\">The picture is stretched to each button. The lit one shows under the pointer and the arrow keys.</div>";
    } else {
        html += "<div class=\"edRow\"><label>Ring</label>" + edB("&#8211;", "edStep('buttons.litWidth', -1)", false, (buttons.litWidth || 1) <= 1)
            + "<b>" + (buttons.litWidth || 1) + " px</b> &nbsp;" + edB("+", "edStep('buttons.litWidth', 1)", false, (buttons.litWidth || 1) >= LIT_WIDEST)
            + edResetEach("buttons.litWidth") + "</div>";
        html += edShadowRow("Shadow", "buttons.shadow", buttons.shadow || 0);
        html += "<div class=\"edNote\">The ring is what a button wears under the pointer and the arrow keys. Letters with no colour of their own are as the look has them.</div>";
    }

    return html + edTheWordsShadowRow(design) + "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.buttons = null; })", false, !design.buttons) + "</div>"
        + edKeepRow("buttons", !design.buttons);
}

function edTheHeadingsOwn(design) {
    var html = edTheHeadingShownRow() + edTheHiddenHeadingSays();

    html += "<div class=\"edRow\">" + edNumber("Letters", "headingSize", edHeadingSize())
        + edB("&#8211;", "edSizeTheHeading(-1)", false, edHeadingSize() <= HEADING_SMALLEST)
        + edB("+", "edSizeTheHeading(1)", false, edHeadingSize() >= HEADING_LARGEST)
        + edResetB("edDo(function (d) { d.headingSize = 0; })", !(design.headingSize > 0), edTheLooksHeadingSize() + ", as the look says") + "</div>";
    html += "<div class=\"edRow\">" + edNumber("Turned", "headingTurned", design.headingTurned || 0)
        + edB("Left", "edTurnTheHeading(-90)") + edB("Right", "edTurnTheHeading(90)") + "</div>";
    html += design.heading ? "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.heading = null; })") + "</div>" : "";
    html += "<div class=\"edNote\">" + (design.headingSize > 0
        ? "Its own size, in pixels. As the look says, it would be " + edTheLooksHeadingSize() + "."
        : "The size the menu's text size gives it, in pixels.") + " Ctrl and the wheel over it make it bigger or smaller.</div>";
    html += "<div class=\"edNote\">" + (design.heading
        ? "The heading is on its own: it stays where it is put when the panel moves."
        : "The heading sits in the panel, above the buttons. Drag it out of the panel to give it a place of its own.") + "</div>";

    return html + edTheWordsShadowRow(design) + "<div class=\"edNote\">The colour is that of all the menu's words. The buttons can have one of their own.</div>";
}

function edTheMessagesOwn(design) {
    var html = "<div class=\"edRow\">", corner = !design.line && design.lineIn === "corner";

    html += edB("In its corner", "edDo(function (d) { d.line = null; d.lineIn = 'corner'; })", corner)
        + edB("Under the buttons", "edDo(function (d) { d.line = null; d.lineIn = 'panel'; })", !design.line && !corner) + "</div>";

    if (design.line) {
        html += "<div class=\"edNote\">The message is on its own, in the same place on every screen, and the list no longer gives way when the disc speaks."
            + " What it says runs down from there to the foot of the menu. What shows here is an example.</div>";
    } else {
        html += "<div class=\"edNote\">Where the disc says what it is doing: how far its check has got and what it found, and on a set which disc it wants."
            + (corner
                ? " It sits in the bottom corner away from the panel, so the buttons never move when the disc speaks, and is empty until then: what shows here is an example."
                    + " Drag it to put it anywhere else.</div>"
                : " It sits under the buttons, where the list gives way to it each time the disc speaks, and is empty until then: what shows here is an example."
                    + " Drag it to give it a place of its own.</div>");
    }

    return html + edTheInstallBarsTools(design);
}

function edExitsOwn(design) {
    var off = design.exitOnMainOnly === true;

    return "<div class=\"edRow\"><label>On games</label>" + edB("Shown", "edDo(function (d) { d.exitOnMainOnly = false; })", !off)
        + edB("Not shown", "edDo(function (d) { d.exitOnMainOnly = true; })", off) + "</div>"
        + "<div class=\"edNote\">" + (off ? "Exit is on the main menu only. A game's screen has Back, and a disc of one game, which has no Back, keeps its Exit."
            : "Exit is on the main menu and on every game's screen, beside Back.") + "</div>"
        + (design.exit
        ? "<div class=\"edRow\">" + edB("Back with the others", "edDo(function (d) { d.exit = null; })") + "</div>"
            + "<div class=\"edNote\">Exit is on its own, in the same place on every screen it is on. It stays where it is put when the panel or the others move.</div>"
        : "<div class=\"edNote\">Exit sits with Manual, Extras and Back. Drag it to give it a place of its own, the same on every screen it is on.</div>");
}

function edTheActionsOwn(design) {
    var html = "";

    if (design.actions) {
        html += "<div class=\"edRow\"><label>Runs</label>" + edB("Down", "edDo(function (d) { d.actions.row = false; })", !design.actions.row)
            + edB("Along", "edDo(function (d) { d.actions.row = true; })", design.actions.row === true) + "</div>";
        html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.actions = null; })") + "</div>";
        html += "<div class=\"edNote\">" + (design.actions.row ? "Along: the width is each button's." : "Down: the width is the box's.")
            + " A disc shows only the ones it has a use for, so leave room for " + (design.exit ? "three" : "four") + ".</div>";
    } else {
        html += "<div class=\"edNote\">These sit under the list on every screen. Drag them to give them a box of their own, anywhere on the menu, and the list gets the room they leave.</div>";
    }

    return html + "<div class=\"edNote\">The games themselves, and Install and Play, are the list, which has a place of its own to give: choose The list.</div>";
}

function edTheListsOwn(design) {
    var html = "";

    if (design.list) {
        html += "<div class=\"edRow\"><label>Shows</label>" + edB("&#8211;", "edListShows(-1)", false, edHowManyTheListShows() <= 1)
            + "<b>" + edHowManyTheListShows() + "</b> &nbsp;" + edB("+", "edListShows(1)")
            + " &nbsp;" + whatAListCounts(edHowManyTheListShows(), edTheListIsAGames()) + "</div>";

        // A game's screen may have the list somewhere else, and another
        // size: offered there, where it is seen.
        if (edTheListIsAGames() && !thisScreenHasItsOwn(design)) {
            html += "<div class=\"edRow\">" + (design.listOfAGame
                ? edB("As on the main menu", "edListOfAGameOnItsOwn(false)")
                : edB("Its own place here", "edListOfAGameOnItsOwn(true)")) + "</div>";
        }

        // Both screens' lists go back together, so it is offered where the
        // one in sight is both screens'. See edWhereItGoesBack.
        if (edWhichListIsInSight(design) === "list") {
            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.list = null; d.listOfAGame = null; })") + "</div>";
        }

        html += "<div class=\"edNote\">The list is on its own: it stays where it is put when the panel moves, "
            + (design.listOfAGame
                ? (edTheListIsAGames()
                    ? "and on a game's screen it has a place of its own. What is changed here leaves the main menu's list where it is."
                    : "and a game's screen has a place of its own for it: look at A game's screen to change that one.")
                : thisScreenHasItsOwn(design) ? "on this screen only."
                : "in the one box on the main menu and on a game's screen.")
            + " Its buttons are as wide as its box, and its scrollbar stands just to the right of them when it needs one.</div>";
    } else {
        html += "<div class=\"edRow\">" + edB("Its own box", "edListOnItsOwn()") + "</div>";
        html += "<div class=\"edNote\">The list sits in the panel, as wide as the panel's buttons and as tall as the room the panel has left. Drag it, or stretch it by a yellow square, to give it a place and a size of its own.</div>";
    }

    return html + edTheNamesRow() + edInstallAllsRow(design) + "<div class=\"edNote\">The games on the main menu, and on a game's own screen Install or Play with its add-ons under them. It scrolls when a disc has more than it shows."
        + " The colours here are for the games' buttons alone. Everything else about them is chosen under The buttons.</div>";
}

// Install all at the end of the list of games, or not. Not offered on a disc
// of one game, which never has it.
function edInstallAllsRow(design) {
    var off = design.noInstallAll === true;

    return !(DISC.games.length > 1) ? "" : "<div class=\"edRow\"><label>Install all</label>" + edB("Shown", "edDo(function (d) { d.noInstallAll = false; })", !off)
        + edB("Not shown", "edDo(function (d) { d.noInstallAll = true; })", off) + "</div>"
        + "<div class=\"edNote\">" + (off ? "The list of games ends with its last game." : "The list of games ends with a button that installs every game, while more than one is not on the machine.") + "</div>";
}

var ED_SMALL_COLOURS_SAY = "<div class=\"edNote\">The colours are for every small button, Minimise and Close with them. One with a picture shows its picture.</div>";

function edTheSmallButtonsOwn(design) {
    return edTheShapeRow() + edTheCornerRow(design) + "<div class=\"edRow\"><label>Runs</label>" + edB("In a row", "edCornerRuns(false)", !(design.corner && design.corner.column))
            + edB("In a column", "edCornerRuns(true)", !!(design.corner && design.corner.column)) + "</div>"
        + "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.corner = null; d.smallButtons = null; })", false, !design.corner && !design.smallButtons) + "</div>"
        + edKeepRow("small-buttons", !design.corner && !theIconsAsAFileHoldsThem(theDesignOf(DISC, true).icons, false, true))
        + "<div class=\"edNote\">Those the disc shows sit in this order from where the first is put, with no gap where one is missing.</div>"
        + ED_SMALL_COLOURS_SAY
        + edTheFadedSaid()
        + edEachIcon(false);
}

function edTheWindowsButtonsOwn(design) {
    return "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.windowButtons = null; })", false, !design.windowButtons) + "</div>" + ED_SMALL_COLOURS_SAY + edEachIcon(true);
}

function edAPicturesOwn(design, at) {
    var picture = design.pictures[at], html = "";

    if (!picture) {
        return "";
    }

    html += "<div class=\"edRow\">" + edNumber("Turned", "picture.turned", picture.turned || 0) + edB("Left", "edTurnPicture(" + at + ", -90)") + edB("Right", "edTurnPicture(" + at + ", 90)") + "</div>";
    html += "<div class=\"edRow\"><label>Flip</label>" + edB("Across", "edFlipPicture(" + at + ", 'flipAcross')", picture.flipAcross === true) + edB("Down", "edFlipPicture(" + at + ", 'flipDown')", picture.flipDown === true) + "</div>";
    html += "<div class=\"edRow\"><label>Drawn</label>" + edB("Behind", "edPutPictureOnTop(" + at + ", false)", picture.onTop !== true)
        + edB("On top", "edPutPictureOnTop(" + at + ", true)", picture.onTop === true) + "</div>";

    html += edTheChangeRows("picture.", ["light", "vivid", "blur"], picture)
        + edTheChangeSays(/\.(gif|webp)$/i.test(picture.file) && howAPictureIsChanged(picture.light, picture.vivid, picture.blur) !== null);
    html += edTheScreensOfAPicture(picture, at);
    html += "<div class=\"edRow\">" + edB("Fill the menu", "edFillTheMenuWithPicture(" + at + ")") + edB("Forward", "edReorderPicture(" + at + ", 1)", false, at === design.pictures.length - 1)
        + edB("Back", "edReorderPicture(" + at + ", -1)", false, at === 0) + "</div>";
    html += edKeepRow("picture", false, at);

    return html + "<div class=\"edNote\">Solid is out of 100: less lets what is under it show through. Turned is in degrees, clockwise.</div>"
        + "<div class=\"edNote\">A corner keeps its shape; hold Shift to stretch it freely. " + (picture.onTop === true
            ? "This one is drawn over everything; the pointer goes through it to what is under it."
            : "Pictures sit over the background and under the border.") + "</div>";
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

    return (shown === 0 ? "<div class=\"edNote edNow\">This disc has no small buttons, so its menu shows none.</div>" : "")
        + "<div class=\"edRow\">" + edB("Show the unused ones", "edShowTheOthers(" + !on + ")", on) + "</div>"
        + "<div class=\"edNote edNow\">Not on this disc, so " + (on ? "they are drawn faded, and Try it leaves them out. They are here only for placing the row for a disc that has them" : "they are not drawn here either, and the row is laid out without them, as Try it shows it") + ":<br>" + said.join("<br>") + "</div>";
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
    html += "<div class=\"edRow\">" + edB("Keep the icons as a file...", "edKeepAsAFile('icons')", false, !theIconsAsAFileHoldsThem(tidy.icons, true, false) && !tidy.smallButtons) + "</div>";

    return html;
}

// One small button's own choices.
function edIconTools(design, which) {
    var tidy = theDesignOf(DISC, true), icon = (tidy.icons ? tidy.icons[which.name] : null) || { picture: "", pictureLit: "", pictureOff: "", size: 0 };
    var name = which.name, html = "";

    if (!which.ofTheWindow && edIsFaded(name)) {
        html += "<div class=\"edNote edNow\">Not on this disc. " + whyThisDiscHasNoUseFor(DISC, name) + " It can still be placed and dressed, for a disc that has it"
            + (edIsDrawn(which.id) ? "." : ": tick Show the unused ones, under The small buttons, to see it while you do.") + "</div>";
    }

    if (icon.picture) {
        html += edStepRow("Size", "icon.size", icon.size || howBigAnIconComes(which.ofTheWindow === true), 2, "");
        html += "<div class=\"edNote\">The picture is the whole button: square, and see-through wherever the menu should show."
            + (name === "sound" && !icon.pictureOff ? " With no picture for off, the same one is shown fainter." : "") + "</div>";
    } else {
        html += "<div class=\"edNote\">With no picture it is drawn as it always was.</div>";
    }

    html += sitsApart(icon)
        ? "<div class=\"edRow\">" + edB("Back with the others", "edIconBackInItsRow('" + name + "')") + "</div>"
        : "<div class=\"edNote\">It sits with the others. Drag it and it gets a place of its own.</div>";

    return html + "<div class=\"edRow\">" + edB("As shown", "edIconAsItComes('" + name + "')", false, !(tidy.icons && tidy.icons[which.name])) + "</div>";
}

function edPartRow(part, words, note) {
    var group = whichGroupIsIt(theDesign().groups, part);

    if (group > 0) {
        note += (note ? ", " : "") + "group " + group;
    }

    return "<a class=\"edPart" + (edIsChosen(part) ? " on" : "") + "\" href=\"#\" data-part=\"" + part + "\" onclick=\"edChooseTheRow('" + part + "'); return false;\">"
        + (note ? "<span>" + note + "</span>" : "") + edSign(theSignOfAPart(part)) + words + "</a>";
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
        words = "Click a part of the menu to choose it, or hold Ctrl and click several. Drag to move, drag a yellow square to stretch, and the arrow keys move a pixel at a time. Hold the right button and drag to move the whole view.";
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
    var html = "";

    if (rounded > 0) {
        html += "<div class=\"edRow\"><label>Corners</label>" + edB("&#8211;", "edRoundTheCorners(" + Math.max(1, rounded - 4) + ")", false, rounded <= 1)
            + "<b>" + rounded + " px</b> &nbsp;" + edB("+", "edRoundTheCorners(" + (rounded + 4) + ")", false, rounded >= ROUNDED_MOST)
            + edResetB("edRoundTheCorners(ED_ROUND_COMES)", rounded === ED_ROUND_COMES, ED_ROUND_COMES + " px") + "</div>";
    }

    html += "<div class=\"edNote" + (rounded > 0 && !noFrame ? " edNow" : "") + "\">" + (rounded === 0
        ? "The window's corners cut round, for a menu with no window frame."
        : noFrame
            ? "The hatched corners are cut away. Press Try it to see the real window."
            : "Only a menu with no window frame has its corners cut. Press No frame and it will. With a frame, Windows rounds them itself.") + "</div>";

    return html;
}

function edNameOf(part) {
    return part === "several" ? arranging.several.length + " parts" : part === "panel" ? "The menu's panel" : part === "buttons" ? "The buttons" : part === "heading" ? "The heading"
        : part === "list" ? "The list" : part === "bar" ? "The list's bar"
        : part === "corner" ? "The small buttons" : part === "windowButtons" ? "Close and minimise" : part === "border" ? "The border"
        : part === "actions" ? edActionsWords() : part === "exit" ? "Exit" : part === "line" ? "The disc's message" : part === "background" ? "The background" : edIconNamed(part) ? edIconWords(edIconNamed(part).name) : "A picture";
}

