// ------------------------------- the font and the background, chosen here
//
// ShaMana999, discussion 352, 30 December 2026: the font and the background
// were chosen in Artwork, music and extras, and the page showed them only
// once it was opened again. The font is changed here at once, and undone
// here, like anything arranged: see theRulesOfTheFont. A background has to be
// made ready by DiscWright, so it is handed the picture and writes this page
// again with it.

// The fonts as DiscWright gave them, each with the sizes it writes it at, or
// the font of somebody's own the page was opened in, which has no name here.
function edTheFontCalled(says, size) {
    var at, sizes = says === "" ? DISC.ownSizes : null;

    for (at = 0; says !== "" && DISC.fonts && at < DISC.fonts.length; at++) {
        if (DISC.fonts[at].says === says) {
            sizes = DISC.fonts[at].sizes;
        }
    }

    sizes = sizes ? sizes[size] || sizes.AsItIs : null;

    return sizes ? theFontOf({ says: says, heading: sizes[0], button: sizes[1] }) : says === "" ? { says: "" } : null;
}

function edWearTheFont(says) {
    var font = edTheFontCalled(says, edTheTextSizeOf(theDesign()));

    if (font) {
        edDo(function (design) { design.menuFont = font; });
    }
}

// The font the menu wears, on a button that opens a list of them all. Six
// buttons had no room beside them for one of somebody's own, and the owner
// asked for this on 31 December 2026.
function edTheFontWorn() {
    return theDesign().menuFont ? theDesign().menuFont.says : DISC.font;
}

function edTheFontsRow() {
    var worn = edTheFontWorn();

    return !DISC.fonts || DISC.fonts.length === 0 ? ""
        : "<div class=\"edRow\"><label>Font</label><span id=\"edWhichFont\" title=\"Choose what the menu is written in.\">"
            + edB(edAFontInItself(worn) + " &#9662;", "edOpenTheFonts()", arranging.fonting !== null) + "</span></div>";
}

function edAFontInItself(says) {
    return "<span style=\"font-family: " + (says === "" ? YOUR_OWN_FONT : howAFontIsAskedFor(says)) + "\">" + (says === "" ? "Your own font" : says) + "</span>";
}

// The name the page's style gives a font file of the disc's own.
var YOUR_OWN_FONT = "'DiscWright Menu Font'", ED_FONTS_WIDE = 210;

// What the list holds: somebody's own first, for as long as the page was
// opened in it, then the six, and last the two ways to another.
function edTheFontsToPick() {
    var rows = DISC.font === "" ? [{ font: "" }] : [], at;

    for (at = 0; at < DISC.fonts.length; at++) {
        rows.push({ font: DISC.fonts[at].says });
    }

    rows.push({ says: "A font file of your own...", does: edChooseAFontFile });
    rows.push({ says: "One installed on this PC...", does: edChooseAnInstalledFont });

    return rows;
}

function edTheFontsDrawn() {
    var rows = edTheFontsToPick(), worn = edTheFontWorn(), html = "", at, isAFont;

    for (at = 0; at < rows.length; at++) {
        isAFont = rows[at].font !== undefined;
        html += "<a class=\"edGame" + (at === arranging.fonting ? " at" : "") + (isAFont && rows[at].font === worn ? " on" : "")
            + (!isAFont && rows[at - 1].font !== undefined ? " edAfterALine" : "") + "\" href=\"#\" onclick=\"edPickTheFont(" + at + "); return false;\">"
            + (isAFont ? edAFontInItself(rows[at].font) : rows[at].says) + "</a>";
    }

    return html;
}

function edMakeTheFonts() {
    var list = document.createElement("div");

    list.id = "edFonts";
    list.style.display = "none";
    document.body.appendChild(list);
}

// Where a list this high goes: under its button, over it when there is no
// room under it, and never past the top. Laid over the button it could not
// be shut by it: found on the website in a low window, 31 December 2026.
function whereAListGoes(top, bottom, high, room) {
    return bottom + high <= room ? bottom : Math.max(0, top - high);
}

// Shut by the same button, by a press anywhere else and by Esc.
function edOpenTheFonts() {
    var list = el("edFonts"), desk = arranging.desk, rows, at;

    if (arranging.fonting !== null) {
        edShutTheFonts();
        return;
    }

    rows = edTheFontsToPick();
    arranging.fonting = 0;

    for (at = 0; at < rows.length; at++) {
        if (rows[at].font === edTheFontWorn()) {
            arranging.fonting = at;
        }
    }

    at = el("edWhichFont").getElementsByTagName("a")[0].getBoundingClientRect();
    edLightTheFontsButton();
    list.innerHTML = edTheFontsDrawn();
    list.style.display = "block";
    edPutATool(list, at.left, 0, ED_FONTS_WIDE * desk.tools, 0, desk.tools);
    list.style.top = whereAListGoes(at.top, at.bottom, list.offsetHeight * desk.tools, desk.high) + "px";
}

function edShutTheFonts() {
    if (arranging.fonting !== null) {
        arranging.fonting = null;
        el("edFonts").style.display = "none";
        edLightTheFontsButton();
    }
}

function edShutTheFontsIfElsewhere(on) {
    while (on) {
        if (on.id === "edFonts" || on.id === "edWhichFont") {
            return;
        }

        on = on.parentNode;
    }

    edShutTheFonts();
}

// Nothing else drawn again: see edLightTheGamesButton.
function edLightTheFontsButton() {
    var button = el("edWhichFont");

    if (button) {
        button.getElementsByTagName("a")[0].className = "edB" + (arranging.fonting !== null ? " on" : "");
    }
}

function edPickTheFont(at) {
    var row = edTheFontsToPick()[at];

    edShutTheFonts();

    if (row.font !== undefined) {
        edWearTheFont(row.font);
    } else {
        row.does();
    }
}

function edKeyOnTheFonts(key) {
    if (key === 27) {
        edShutTheFonts();
    } else if (key === 13) {
        edPickTheFont(arranging.fonting);
    } else {
        arranging.fonting = theGameAKeyGoesTo(arranging.fonting, key, edTheFontsToPick().length);
        el("edFonts").innerHTML = edTheFontsDrawn();
    }
}

// The long list of those, and the box to find one by, are in the artwork's window.
function edChooseAnInstalledFont() {
    edOpenTheArtwork();
}

// DiscWright looks at the file, says why when a menu cannot wear it, and
// opens this page again in it when it can.
function edChooseAFontFile() {
    var file = edTheFileChosen(".ttf,.otf,.woff");

    if (file !== "" && edAskDiscWright("font", file)) {
        edTell("DiscWright is looking at the font. This page opens again in it.");
    }
}

function edTheBackgroundsRow() {
    var has = edHasABackground();

    return "<div class=\"edRow edSizes edBehindIt\"><label>Background</label>" + edB(has ? "Another..." : "Choose a picture...", "edChooseTheBackground()")
        + (has ? edB("Take it off", "edHandOverTheBackground('')") : "") + "</div>" + edThisGamesBackgroundsRow() + edTheVideosRow();
}

function edChooseTheBackground() {
    edAskForACheckedPicture(edHandOverTheBackground);
}

// Handed to DiscWright by its path, or by none to take it off.
function edHandOverTheBackground(file) {
    if (edAskDiscWright("background", file)) {
        edTell(file === "" ? "The background is being taken off. This page opens again without it."
            : "DiscWright is getting the picture ready. This page opens again with it.");
    }
}
