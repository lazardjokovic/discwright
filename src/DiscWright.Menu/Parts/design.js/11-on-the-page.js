// ------------------------------------------------------- on the page
//
// Where the parts sit and what they wear when somebody arranged them: the
// rules are above (theDesignOf and what follows it), where cscript
// checks them, and here is only putting them on the page. Called once when
// the page starts and again, while somebody is arranging, after every change,
// so the menu they are looking at is drawn by the same lines a disc is.

// The panel as the page's own style left it, kept the first time so a
// design taken away again leaves the menu as it comes.
var PANEL_AS_IT_COMES = null;

// A design saved beside a preview is the one it wears. Arranging a menu
// saves here, and the menu opened to try it reads what was saved for it, so
// what is tried is what was just arranged and not what the page was written
// with. Never on a disc: a disc's design is the one it was built with.
//
// The page that arranges reads design.json, which names every picture where
// it is on the machine. The menu opened to try it reads THE_DESIGN_TRIED,
// which names each as the copy DiscWright checked, so neither is handed a
// picture as it was given: see edSaveWhatIsTried.
var THE_DESIGN_TRIED = "tried.json";

function takeTheDesignSavedBesideThePage() {
    if (DISC.onADisc === true) {
        return;
    }

    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");
        var saved = onTheDisc(theDisc(), "AUTORUN/" + (typeof ARRANGING !== "undefined" && ARRANGING ? "design.json" : THE_DESIGN_TRIED));

        if (!files.FileExists(saved)) {
            return;
        }

        var reading = files.OpenTextFile(saved, 1, false, -1);
        var text = reading.ReadAll();
        reading.Close();

        // Read, never run: see whatAFileSays.
        var said = whatAFileSays(text);

        if (said && typeof said === "object") {
            DISC.design = said;
        }
    } catch (cannotRead) {
        // The design the page was written with, then.
    }
}

// A colour and how much of it, on an element: solid for an engine with no
// rgba, and the same let through for one that has it.
function wearAColour(element, colour, opacity, fades) {
    var through = theSameColourThrough(colour, opacity);

    element.style.background = through.solid;

    if (through.clear !== through.solid) {
        try {
            element.style.background = through.clear;
        } catch (noSuchColourHere) {
        }
    }

    // Not on an engine older than the pictures it is drawn as.
    if (fades && !(document.documentMode < 9)) {
        element.style.background = aPanelsFadeAsAPicture(fades) + " no-repeat 0 0";
        element.style.backgroundSize = "100% 100%";
    }
}

// The colour the heading is drawn in, which a lit button's ring is unless
// the design gives it one, or nothing when the page cannot say.
function theHeadingsInk() {
    try {
        return aColourAsWritten(document.getElementById("discName").currentStyle.color);
    } catch (noHeading) {
        return "";
    }
}

function wearTheDesign() {
    var panel = document.getElementById("panel");
    var border = document.getElementById("border");
    var held = document.getElementById("pictures");
    var heldOnTop = document.getElementById("picturesOnTop") || held;
    var drawn = [];
    var rules = document.getElementById("designRules");
    var under = document.getElementById("underAll");
    var sits, at, picture, shown;

    if (PANEL_AS_IT_COMES === null) {
        PANEL_AS_IT_COMES = {
            width: panel.offsetWidth,
            paddingTop: panel.style.paddingTop,
            buttonWidth: DISC.look ? DISC.look.buttonWidth : ""
        };
    }

    DESIGN = theDesignOf(DISC, DISC.onADisc !== true);
    tellTheFactsOfTheLook(DISC.look, DESIGN);
    sits = whereThePanelSits(DESIGN, DISC.look, PANEL_AS_IT_COMES.width);
    DESIGN = withTheLineInItsCorner(DESIGN, sits, !(DESIGN && DESIGN.corner) && cornerIsAtTheBottom(DISC.look));

    // A menu nobody arranged has its line put in the corner by the page
    // itself, on the element, which wins over any rule: once the menu is
    // arranged the line is the design's, and stayed as far from the panel
    // as it began, off the menu when the panel was put on the left.
    if (DESIGN && under && under.className === "inItsCorner") {
        under.className = "";
        under.style.left = "";
        under.style.top = "";
        under.style.width = "";
    }

    panel.style.right = "auto";
    panel.style.left = sits.left + "px";
    panel.style.top = sits.top + "px";
    panel.style.width = sits.width + "px";
    panel.style.height = sits.height + "px";

    if (DESIGN && DESIGN.panel) {
        wearAColour(panel, DESIGN.panel.colour, DESIGN.panel.opacity, thePanelFades(DESIGN) ? DESIGN.panel : null);

        // Wherever it was put, it is not under the window's own cross.
        panel.style.paddingTop = "28px";

        if (DISC.look) {
            DISC.look.buttonWidth = String(howWideAButtonIsIn(sits.width));
        }
    } else {
        panel.style.background = "";
        panel.style.paddingTop = PANEL_AS_IT_COMES.paddingTop;

        if (DISC.look) {
            DISC.look.buttonWidth = PANEL_AS_IT_COMES.buttonWidth;
        }
    }

    // In a box of its own the list's buttons are as wide as the box, and a
    // long name is cut to fit that and not the panel. The names that are
    // cut are a game's add-ons, so the box is a game's screen's.
    if (DESIGN && DESIGN.list && DISC.look) {
        DISC.look.buttonWidth = String(theListsBoxOn(DESIGN, true).width);
    }

    putTheAddOnNoteIn(whatHoldsTheAddOnNote(DESIGN));

    // Asked by what is shown, not by the name in the design: in the page that
    // arranges a menu the same name is first nothing, while its copy is
    // checked, and then the copy.
    if (DESIGN && DESIGN.border && (shown = asThePageAsksForAFile(DESIGN.border)) !== "") {
        if (border.getAttribute("data-wears") !== shown) {
            border.src = shown;
            border.setAttribute("data-wears", shown);
        }

        border.style.display = "block";
    } else {
        border.style.display = "none";
        border.setAttribute("data-wears", "");
    }

    // The video behind it all, which the page itself keeps going.
    if (typeof playTheVideoBehind === "function") {
        playTheVideoBehind(DESIGN && DESIGN.video ? asThePageAsksForAFile(DESIGN.video) : "");
    }

    // The pictures placed about it. Each keeps its element from one drawing
    // to the next, and is asked for again only when it is another picture:
    // made anew on every move of a drag, a picture flickered as it went.
    // A picture on top is drawn in a layer of its own over everything else,
    // the rest under the border and the panel, each in the order the design
    // has them. Moved between the two when it changes over, never made anew.
    keepThePicturesOf(held, drawn);

    if (heldOnTop !== held) {
        keepThePicturesOf(heldOnTop, drawn);
    }

    for (at = 0; DESIGN && at < DESIGN.pictures.length; at++) {
        picture = drawn[at];

        if (!picture) {
            picture = document.createElement("img");
        }

        picture.id = "picture" + at;

        if (picture.parentNode !== (DESIGN.pictures[at].onTop === true ? heldOnTop : held)) {
            (DESIGN.pictures[at].onTop === true ? heldOnTop : held).appendChild(picture);
        }

        showAPictureOrNot(picture, DESIGN.pictures[at]);

        picture.style.left = DESIGN.pictures[at].left + "px";
        picture.style.top = DESIGN.pictures[at].top + "px";
        picture.style.width = DESIGN.pictures[at].width + "px";
        picture.style.height = DESIGN.pictures[at].height + "px";

        // Solid, upright and unflipped unless the design says otherwise.
        // Both names for the turning: this engine knows the first, and
        // anything newer the second.
        picture.style.opacity = DESIGN.pictures[at].opacity ? String(DESIGN.pictures[at].opacity / 100) : "";
        picture.style.msTransform = howAPictureIsTurned(DESIGN.pictures[at]);
        picture.style.transform = howAPictureIsTurned(DESIGN.pictures[at]);
    }

    thePicturesInTheirOrder(held);

    if (heldOnTop !== held) {
        thePicturesInTheirOrder(heldOnTop);
    }

    try {
        if (rules.styleSheet) {
            // The letters first and alone, because a lit button's ring is
            // read off the heading as it is then drawn. Their font before
            // everything, so a heading with a size of its own keeps it.
            rules.styleSheet.cssText = theRulesOfTheFont(DESIGN) + theRulesOfTheShape(DESIGN) + theRulesOfLettersPutBack(DESIGN);
            rules.styleSheet.cssText = theRulesOfTheFont(DESIGN) + theRulesOfTheShape(DESIGN) + theRulesOfLettersPutBack(DESIGN) + theRulesOfTheWordsShadow(DESIGN, theHeadingsInk()) + theRulesTheButtonsWear(DESIGN, theHeadingsInk()) + theRulesTheIconsWear(DESIGN) + theRulesOfWhatSitsApart(DESIGN, sits)
                + theRulesOfExitOnMainOnly(DESIGN, DISC.games ? DISC.games.length : 1) + theRulesOfNoInstallAll(DESIGN)
                + theRulesOfABackingBroughtAlong(DESIGN, sits) + theRulesTheScrollbarsWear(DESIGN)
                + theRulesTheOtherButtonsFollow(DESIGN, howMuchOfASmallButtonIsDrawn()) + theRulesTheSmallButtonsWear(DESIGN, howMuchOfASmallButtonIsDrawn()) + theRulesTheBarWears(DESIGN)
                + theRulesTheGamesButtonsWear(DESIGN, theHeadingsInk()) + theRulesOfTheButtonsShadow(DESIGN, theHeadingsInk())
                + theRulesTheInstallBarWears(DESIGN) + theRulesOfTheMessage(DESIGN, theHeadingsInk(), sits);
        }
    } catch (cannotWriteRules) {
        // The buttons as they come, then: a menu all the same.
    }

    placeTheCornerButtons();
    placeTheWindowsButtons();
    theBarIsThere();
    theWordsCastTheirShadows();
    drawTheLines();

    // And the lists fitted again to a panel that may be another size. Not
    // before a screen is showing, which the first call is.
    try {
        fitThePanel();
    } catch (nothingToFitYet) {
    }

    // The menu's own buttons in the words chosen for them: see putTheWordsOn,
    // beside the buttons it names.
    if (typeof putTheWordsOn === "function") {
        putTheWordsOn();
    }

    // And the background framed, when it was given whole: see
    // frameTheBackground, beside the rest of what the stage wears.
    if (DISC.backgroundWhole && DISC.backgroundWhole.width > 0 && DISC.backgroundWhole.height > 0) {
        frameTheBackground(whereTheBackgroundSits(DISC.backgroundWhole, DESIGN && DESIGN.backgroundKept ? DESIGN.backgroundKept : DISC.backgroundWhole));
    }

    // Brighter, paler or softer, on a page that arranges and in Try it: which
    // picture the stage wears is the page's own to say.
    if (typeof wearTheBackgroundAsItIsChanged === "function") {
        wearTheBackgroundAsItIsChanged(howTheBackgroundIsChanged() !== null);
    }
}

// The cross and the dash of a menu with no frame, where a design put them,
// or where they always sit.
function placeTheWindowsButtons() {
    var shut = document.getElementById("shut");
    var tuck = document.getElementById("tuck");

    if (DESIGN && DESIGN.windowButtons) {
        tuck.style.right = "auto";
        shut.style.right = "auto";
        tuck.style.left = DESIGN.windowButtons.left + "px";
        shut.style.left = (DESIGN.windowButtons.left + 28) + "px";
        tuck.style.top = DESIGN.windowButtons.top + "px";
        shut.style.top = DESIGN.windowButtons.top + "px";
    } else {
        tuck.style.left = "";
        shut.style.left = "";
        tuck.style.right = "";
        shut.style.right = "";
        tuck.style.top = howFarDownTheWindowsButtonsSit(DISC.look, DESIGN) + "px";
        shut.style.top = howFarDownTheWindowsButtonsSit(DISC.look, DESIGN) + "px";
    }

    placeTheIconsThatSitApart();
}

// Each small button a design put somewhere of its own, put there. After the
// row and the pair are laid out, which leave these out: see anIconSitsApart.
function placeTheIconsThatSitApart() {
    var at, icon, button;

    for (at = 0; DESIGN && DESIGN.icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = DESIGN.icons[ICONS_OF_A_MENU[at].name];
        button = document.getElementById(ICONS_OF_A_MENU[at].id);

        if (button && sitsApart(icon)) {
            button.style.right = "auto";
            button.style.left = icon.left + "px";
            button.style.top = icon.top + "px";
        }
    }
}

// The window cut to the outline of its border, the way an old installer's
// menu was. A page cannot do that itself, so a small program beside it does:
// it is told the window's title, which is made up here and worn for a
// moment so there is exactly one window it can mean. The window waits off
// the screen until it has its shape, so nobody sees the square it began as.
//
// Nothing turns on it. Where the helper will not run, on a machine too old
// for it or one that refuses a program nobody signed, the menu is the same
// menu in a square window.
function takeTheShapeOfTheBorder() {
    if (!SHAPED) {
        return;
    }

    cutTheWindowToItsShape();

    // Still off the screen: it comes on once it is drawn, from start(), by
    // comeOnTheScreenOnceDrawn below.
    SHAPED = false;
    WAITING_TO_BE_DRAWN = true;
}

// The cutting itself, once as the menu opens and again whenever the window
// is another size, see cutTheWindowAgain. Answers whether the window has its shape: the helper
// says 0 when it was cut.
function cutTheWindowToItsShape() {
    var was = document.title, title = "DiscWright " + new Date().getTime(), cut = false;

    try {
        document.title = title;
        cut = new ActiveXObject("WScript.Shell").Run(
            theLineThatShapesTheWindow(
                onTheDisc(theDisc(), "AUTORUN/shape.exe"),
                title,
                whatTheWindowIsCutTo(DESIGN, DISC.look, theDisc())),
            0, true) === 0;
    } catch (cannotShape) {
    }

    document.title = was;

    return cut;
}

// ------------------------------------------------- a screen faded in

// How long a screen takes to fade in, and how often it is drawn meanwhile.
// A quarter of a second: long enough to be seen, short enough that nobody
// waits for it. The page is IE9's, which has no transitions of its own.
var A_SCREEN_FADES_FOR = 250;
var A_FADE_IS_DRAWN_EVERY = 25;

// How much of a screen is seen so many milliseconds into its fade: none at
// the start, all of it once the fade is over, and never more or less.
function howMuchOfAFadingScreenIsSeen(since, lasting) {
    if (!(lasting > 0) || !(since < lasting)) {
        return 1;
    }

    return since > 0 ? since / lasting : 0;
}

// The fade going on, so that another stops it rather than both drawing.
var fading = { timer: 0, screen: null };

// The screen just shown faded in, on a disc whose design asked. xniwo,
// discwright#98, 20 December 2026: "A visual selection effect for when you
// go back and fourth between menu screens ... eg a simple fade". Only when
// one screen gives way to the other: the first screen of all is shown once
// the window is, and fading it then would be fading an empty window.
function fadeTheScreenIn(id) {
    var screen = document.getElementById(id), began = new Date().getTime();

    if (fading.timer) {
        window.clearInterval(fading.timer);
        fading.screen.style.opacity = "";
        fading.timer = 0;
    }

    if (!screen || !DESIGN || DESIGN.fade !== true || ARRANGING) {
        return;
    }

    fading.screen = screen;
    screen.style.opacity = "0";
    fading.timer = window.setInterval(function () {
        var seen = howMuchOfAFadingScreenIsSeen(new Date().getTime() - began, A_SCREEN_FADES_FOR);

        screen.style.opacity = seen >= 1 ? "" : String(seen);

        if (seen >= 1) {
            window.clearInterval(fading.timer);
            fading.timer = 0;
        }
    }, A_FADE_IS_DRAWN_EVERY);
}

// The pictures a layer holds, kept by the place in the design their name
// says, and those the design no longer has taken away. A picture keeps its
// element from one drawing to the next: made anew on every move of a drag,
// it flickered as it went.
function keepThePicturesOf(held, drawn) {
    var at, picture, place;

    for (at = held.children.length - 1; at >= 0; at--) {
        picture = held.children[at];
        place = Number(String(picture.id).replace(/^picture/, ""));

        if (DESIGN && place >= 0 && place < DESIGN.pictures.length && !drawn[place]) {
            drawn[place] = picture;
        } else {
            held.removeChild(picture);
        }
    }
}

// The pictures of a layer in the order the design has them, put back in it
// when one came over from the other layer behind one that comes after it.
function thePicturesInTheirOrder(held) {
    var at, place, last = -1, inOrder = true, pictures = [];

    for (at = 0; at < held.children.length; at++) {
        place = Number(String(held.children[at].id).replace(/^picture/, ""));
        inOrder = inOrder && place > last;
        last = place;
        pictures[place] = held.children[at];
    }

    for (at = 0; !inOrder && at < pictures.length; at++) {
        if (pictures[at]) {
            held.appendChild(pictures[at]);
        }
    }
}

// ------------------------------------------- a picture kept to some screens

// Which screens are showing, as far as the pictures go: "list" for the main
// menu, "games" for a game's screen and everything that follows from it.
// The main menu until the page says otherwise.
var picturesAreOn = "list";

// And whose screen it is, by the name the menu knows the game by.
var picturesAreOnGame = "";

// Whether a picture is drawn on the screen showing: one kept to the main
// menu or to the games' screens only there, every other one everywhere.
// xniwo, discwright#98, 20 December 2026: "DW could have a different
// background for the main menu and game menu." One for a game is drawn on
// that game's screen and no other.
function aPictureIsOnTheScreen(picture, on, game) {
    var only = theGameAPictureIsFor(picture);

    if (only !== "") {
        return on === "games" && only === game;
    }

    return !picture || picture.shownOn !== "list" && picture.shownOn !== "games" || picture.shownOn === on;
}

// A picture's element shown on its screens, and wearing its file.
//
// One game's picture is fetched when that game's screen is shown and let go
// of when it is left. Measured under mshta on 31 December 2026: sixty of
// 3840 by 2160 cost nothing while they are not shown, 33 MB each from the
// moment they are, and that is kept when they are hidden again. Going
// through the games of a full disc came to two gigabytes.
function showAPictureOrNot(element, picture) {
    var on = aPictureIsOnTheScreen(picture, picturesAreOn, picturesAreOnGame), shown;

    element.style.display = on ? "" : "none";

    if (!on && theGameAPictureIsFor(picture) !== "") {
        if (element.getAttribute("data-wears")) {
            element.removeAttribute("src");
            element.setAttribute("data-wears", "");
        }

        return;
    }

    shown = whatAPictureWears(picture, asThePageAsksForAFile(picture.file), element.getAttribute("data-wears"));

    if (shown !== "" && element.getAttribute("data-wears") !== shown) {
        element.src = shown;
        element.setAttribute("data-wears", shown);
    }

    element.style.visibility = shown === "" ? "hidden" : "visible";
}

// What a game is known by whatever it is called on the menu.
function theNameAGameIsKnownBy(game) {
    return String(game.match || game.name || "");
}

// The page has gone to another screen: the pictures kept to it are drawn,
// and those kept to the other are not. "list", or "games" and which game.
function thePicturesAreOn(on, game) {
    var at, picture;

    picturesAreOn = on === "games" ? "games" : "list";
    picturesAreOnGame = on === "games" && game ? theNameAGameIsKnownBy(game) : "";

    for (at = 0; DESIGN && at < DESIGN.pictures.length; at++) {
        picture = document.getElementById("picture" + at);

        if (picture) {
            showAPictureOrNot(picture, DESIGN.pictures[at]);
        }
    }

    // And everything else, when this screen has places of its own.
    // Before the screen is filled, so its names are cut to its own buttons.
    if (typeof DISC !== "undefined" && putThePlacesInFront(DISC.design, picturesAreOn === "games", picturesAreOnGame)) {
        wearTheDesign();
    }
}

// ------------------------------------------- the pointer through a picture on top

// What the pointer is really over: through a picture drawn on top of the
// menu to whatever is under it, so that a button under a picture is still a
// button. The menu's page is IE9's, where a picture cannot be told to let
// the pointer through (pointer-events is for drawings there, not pages), so
// the layer is taken off the page for a moment and the page asked again. Not
// made unseen: each picture says it is seen, and a child that says so is
// seen inside a parent that is not, which on the test machine left the
// pointer on the picture. x and y are where in the window, as the page's
// event says them.
function throughAPictureOnTop(element, x, y) {
    var over = document.getElementById("picturesOnTop"), under;

    if (!element || !over || element.parentNode !== over || !document.elementFromPoint) {
        return element;
    }

    over.style.display = "none";
    under = document.elementFromPoint(x, y);
    over.style.display = "";

    return under || element;
}

// A press on a picture on top is a press on what is under it. Not while the
// menu is arranged, where a press on a picture chooses the picture.
function aPressGoesThroughAPictureOnTop() {
    var e = window.event, under;

    if (ARRANGING || !e) {
        return true;
    }

    under = throughAPictureOnTop(e.srcElement, e.clientX, e.clientY);

    if (under && under !== e.srcElement && under.click) {
        under.click();
    }

    return false;
}
