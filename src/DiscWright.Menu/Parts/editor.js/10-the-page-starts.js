// -------------------------------------------------------------- the page
//
// From here on everything touches the page, and nothing here can be run
// under cscript. It was driven in the real mshta instead: see the prototype's
// write-up.

var arranging = {
    part: "",          // which part is chosen: "panel", "buttons", "list", "heading", "corner", "windowButtons", "border", "picture0"...
    several: [],       // the parts chosen while part is "several", by name
    held: null,        // a drag in hand
    linedUp: false,    // the part in hand shares a line with another: see edDrawLines
    inTheWay: false,   // the part in hand is on another or off the menu: see isAPartInTheWay
    fading: 0,         // the timer that takes away what the keys showed lining up
    undo: [],          // designs as text, oldest first
    redo: [],
    outsideOf: "",     // which border the cut-away drawing was made from
    outside: null,     // what that border cuts away, one to a pixel as whatIsOutside gives it, or null
    checked: null,     // what the checks last found, see edChecks
    checkedFor: "",    // what they went by when they found it, see edWhatTheChecksGoBy
    checking: null,    // the timer that has them look again, see edCheckSoon
    game: 0,           // which game's screen is shown when a game's is, see edTheGameShown
    picking: null,     // the game the list of games is on while it is open, or null: see edOpenTheGames
    fonting: null,     // the row the list of fonts is on while it is open, or null: see edOpenTheFonts
    pickingFor: null,  // the picture a game is chosen for in that list, or null when it is which game to show
    cutFor: "",        // how wide a button was when a game's screen last cut its add-ons' names to fit one
    size: 1,           // how big the menu is drawn: see theDeskAt
    desk: null,        // where everything is at that size on this screen: see theDeskAt
    room: "",          // the screen's room when it was placed, as edTheRoom says it
    colourShown: "",   // which of its colours the tools show, by what it is called: see whichOfARow
    pictureShown: "",  // and which of its pictures
    preview: null,     // another screen the menu is looked at on, and what to go back to: see edPreviewOn
    tab: "parts",      // with one column of tools, whether it shows the menu's "parts" or the "part" chosen
    grid: 0,           // how far apart the grid's lines are while it is on, and 0 while it is off
    gridAs: "points",  // the grid drawn as "points" where its lines cross, or as "squares"
    gridFaint: false,  // the grid drawn fainter
    columnsAt: { parts: null, tools: null }, // where each column was moved to, or null at its own edge: see whereAColumnIs
    columnsWere: { parts: null, tools: null }, // and where it was before it was put back at its edge
    columnsFolded: { parts: false, tools: false }, // whether each is folded to its title: see edFoldAColumn
    helped: false,     // what explains the tools shown with them: see edHelpOnOrOff
    round: null,       // the step of the way round being shown, { at, tab, timer }: see 38
    windowMade: null,  // the inside of the window as somebody made it, or null filling the screen: see theRoomThereIs
    windowBefore: null, // and before this last time, see edSettleTheWindow
    windowMadeAt: 0,   // when, until it is settled
    asking: false,     // laying the desk out in a window whose edge is in somebody's hand
    menuMoved: null,   // how far the menu was moved from the middle, or null there: see howFarTheMenuGoes
    menuHeld: null,    // the menu being moved: see edTakeTheMenu
    menuPressed: 0,    // when the right button was last pressed
    offered: null,     // where a right click opened what can be done with a part, or null: see edOfferWhatCanBeDone
    renames: null,     // and where on the menu it was, for Rename
    column: null,      // the column being dragged: see edTakeAColumn
    messageShown: false, // the disc's message shown whatever is chosen, and not only while it is: see edShowTheMessage
    movedOn: false,    // the disc has changed in DiscWright's window since this page was written: see edLookWhetherTheDiscMovedOn
    tried: null,       // the menu Try it opened last, to be shut before the next and with this page: see edTryIt
    panels: noPanelsOut(), // the groups pulled out of the columns, and which are stuck to which: see whereThePanelsAre
    panelsHold: {},    // what each of them holds, from when the columns are written to when they are
    panelsHigh: null,  // how tall each is with all of it in sight
    panelsDrawn: {},   // and where each was last drawn
    pulling: null,     // the one being dragged: see edHoldAPanel
    fits: 1,           // the size of those that fits the screen best: see edLookWhichSizesFit
    sizes: [1]         // the sizes the screen has room for, read once when arranging starts
};

var ED_COLOURS = ["#060E11", "#000000", "#FFFFFF", "#1B2A30", "#2A1A0E", "#3A2B12", "#0C2B2E", "#2B0F14", "#101C3A", "#E8D9B0"];

function el(id) {
    return document.getElementById(id);
}

// The design as it stands, never null while arranging.
function theDesign() {
    if (!DISC.design || typeof DISC.design !== "object") {
        DISC.design = {};
    }

    // The places of the screen in sight in front, whatever brought the
    // design here: Undo and a template bring one as a file has it.
    putThePlacesInFront(DISC.design, picturesAreOn === "games", picturesAreOnGame);

    // Where the line rests is said in a word from the first, as the design
    // came: unsaid, it would go by whether anything else is arranged, and
    // the first picture dropped on a menu as it comes would send the line
    // from its corner back under the buttons. See theDesignOf.
    if (!DISC.design.line && DISC.design.lineIn !== "corner" && DISC.design.lineIn !== "panel") {
        DISC.design.lineIn = theDesignOf(DISC, true).lineIn;
    }

    if (!DISC.design.pictures) {
        DISC.design.pictures = [];
    }

    return DISC.design;
}

function startArranging() {
    var sheet = document.createStyleSheet();
    var stage = el("stage");
    var glass, tools, says, pick, grid, at, kept, handles = ["nw", "n", "ne", "e", "se", "s", "sw", "w"], html = "";

    sheet.cssText =
        "#edGlass { position: absolute; left: 0; top: 0; width: 760px; height: 480px; z-index: 50; background: url(about:blank); cursor: default; }"
        + ".edRenaming { background: #0B1418; color: #FFFFFF; border: 1px solid #FFD24A; padding: 0 6px; box-sizing: border-box; margin: 0; } .edRenaming::-ms-clear { display: none; }"
        + "#edOutside { position: absolute; left: 0; top: 0; z-index: 40; display: none; }"
        + "#edGrid { position: absolute; left: 0; top: 0; z-index: 45; display: none; }"
        + "#edChosen { position: absolute; border: 1px dashed #FFD24A; display: none; box-sizing: border-box; }"
        + ".edHandle { position: absolute; width: 9px; height: 9px; background: #FFD24A; border: 1px solid #23272E; font-size: 1px; }"
        + "#edChosen.edLinedUp { border-color: #FF4AD2; }"
        // In the way wins over lined up: a part can be both, and being on
        // another part is the one that stops a disc being right.
        // Two pixels and a wash of the same red over the part: one red pixel
        // was lost among the lines of what it was lined up with, seen on the
        // test machine.
        + "#edChosen.edInTheWay { border: 2px solid #FF5A4A; background: rgba(255, 90, 74, 0.25); }"
        + "#edChosen.edInTheWay .edHandle { background: #FF5A4A; }"
        + "#edChosen #edHturn, #edChosen.edInTheWay #edHturn { width: 11px; height: 11px; border-radius: 7px; background: #7FD4FF; cursor: crosshair; }"
        + "#edGuides { position: absolute; left: 0; top: 0; width: 0; height: 0; }"
        + "#edEach { position: absolute; left: 0; top: 0; width: 0; height: 0; }"
        + ".edEach { position: absolute; border: 1px dotted #FFD24A; outline: 1px solid rgba(0, 0, 0, 0.5); box-sizing: border-box; font-size: 1px; z-index: 58; }"
        // A dark edge either side of each line and round each box: one
        // pixel of the lines' colour alone was lost on a bright picture,
        // and on one with that colour in it could not be seen at all.
        + ".edLine { position: absolute; background: #FF4AD2; outline: 1px solid rgba(0, 0, 0, 0.5); font-size: 1px; z-index: 60; }"
        + ".edWith { position: absolute; border: 1px solid #FF4AD2; outline: 1px solid rgba(0, 0, 0, 0.5); background: rgba(255, 74, 210, 0.1);"
        + " box-sizing: border-box; font-size: 1px; z-index: 59; }"
        // Undo, Redo and Try it, and how the menu is looked at, in a strip
        // along the top that never scrolls. xniwo, discwright#98, 20
        // December 2026: they went out of view as the tools grew, and could
        // be bigger.
        + "#edAlways { position: absolute; left: 0; top: 0; padding: 8px 0 0 14px; box-sizing: border-box;"
        + " background: #262A31; color: #D7DCE2; border-bottom: 1px solid #4F5763; font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px;"
        + " text-transform: none; letter-spacing: 0; white-space: nowrap; overflow: hidden; z-index: 60; }"
        + "#edAlways .edBit { display: inline-block; height: 28px; margin-right: 11px; padding-right: 8px; border-right: 1px solid #4F5763; }"
        + "#edAlways .edLast { border-right: 0; margin-right: 0; padding-right: 0; }"
        + "#edAlways label { display: inline-block; margin-right: 7px; color: #AEB6C1; }"
        + "#edAlways .edBit .edB { padding: 3px 7px; margin-right: 3px; }"
        + "#edAlways .edFirst .edB { padding: 4px 14px; font-size: 13px; font-weight: bold; margin-right: 6px; }"
        + "#edAlways .edB.go { background: #FFD24A; border-color: #FFD24A; color: #1B1D21; }"
        + "#edAlways .edB.go:hover { background: #FFE07A; }"
        // The games of the disc, opened under their button on the strip.
        + "#edAlways #edWhichGame .edB { padding: 3px 6px; margin-right: 0; }"
        + "#edGames, #edFonts, #edOffers { position: absolute; left: 0; top: 0; box-sizing: border-box; padding: 4px 0; background: #262A31; color: #D7DCE2; border: 1px solid #8C95A1;"
        + " font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; text-transform: none; letter-spacing: 0; overflow-x: hidden; overflow-y: auto; z-index: 70;"
        + " scrollbar-face-color: #4A515D; scrollbar-track-color: #1F2329; scrollbar-arrow-color: #AEB6C1; scrollbar-shadow-color: #1F2329; scrollbar-highlight-color: #1F2329; scrollbar-3dlight-color: #1F2329; scrollbar-darkshadow-color: #1F2329; }"
        + ".edGame { display: block; padding: 5px 14px; line-height: 17px; color: #FFFFFF; text-decoration: none; cursor: default; word-wrap: break-word; }"
        + ".edAfterALine { margin-top: 4px; padding-top: 8px; border-top: 1px solid #555C68; }"
        + ".edGame:hover, .edGame.at { background: #4A515D; } .edGame.on { background: #FFD24A; color: #1B1D21; } .edGame.on.at { background: #FFE07A; }"
        // What a right click offers: the same rows, with what is grey and the numbers among them. Over the columns as well.
        + "#edOffers { z-index: 80; } #edOffers .edGame { padding: 4px 12px; } #edOffers .edGame.off, #edOffers .edGame.off:hover { background: transparent; color: #7A828E; }"
        + " .edOffered { padding: 2px 12px; white-space: nowrap; line-height: 20px; } .edOffered label { display: inline-block; width: 90px; color: #FFFFFF; } .edOffered b { display: inline-block; width: 42px; text-align: center; font-weight: normal; }"
        + " .edOffered .edB { margin: 0; padding: 0 7px; } #edOffers .edAfterALine { margin-top: 4px; padding-top: 6px; }"
        // The symbols, in the colour of the words they stand before.
        + ".edSign { display: inline-block; width: 14px; height: 14px; margin-right: 5px; vertical-align: -2px; overflow: hidden; } .edSign .edDrawn { fill: none; stroke: currentColor; stroke-width: 1.3; } .edSign .edFilled { fill: currentColor; stroke: none; }"
        + " #edOffers .edSign { margin-right: 8px; } .edPart .edSign { margin-right: 7px; }"
        // One column on the right for what is chosen, and one on the left
        // for the menu's parts where there is room: see theDeskAt.
        + "#edTools, #edParts { position: absolute; left: 0; top: 0; background: #2E333B; color: #D7DCE2;"
        + " font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; text-transform: none; letter-spacing: 0; overflow-x: hidden; overflow-y: auto; }"
        // Over whatever is on the menu, which can be moved under them.
        + "#edTools, #edParts, .edHead { z-index: 60; }"
        // The title a column is dragged by, and a column that was: up in front, with an edge of its own to tell it from the menu under it.
        + ".edHead { position: absolute; left: 0; top: 0; box-sizing: border-box; padding: 5px 0 0 13px; background: #262A31; color: #AEB6C1; border-bottom: 1px solid #4F5763; cursor: move;"
        + " font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; text-transform: none; letter-spacing: 0; white-space: nowrap; overflow: hidden; }"
        + ".edHead:hover { color: #FFFFFF; } .edHead .edB { position: absolute; right: 5px; top: 1px; padding: 0 8px; line-height: 19px; } .edHead .edFold { width: 12px; padding: 0 5px; text-align: center; } .edHead .edHelp { right: 33px; width: 12px; padding: 0 5px; text-align: center; } .edHead .edBackOne { right: 61px; } .edHead.folded .edBackOne { right: 33px; }"
        + ".edGrip { display: inline-block; width: 2px; height: 10px; margin: 0 9px -1px 0; border-left: 2px dotted #8C95A1; border-right: 2px dotted #8C95A1; }"
        + ".edHead.moved { z-index: 61; border: 1px solid #8C95A1; border-bottom-color: #4F5763; padding: 4px 0 0 12px; } .edHead.folded { border: 1px solid #8C95A1; padding: 4px 0 0 12px; color: #D7DCE2; }"
        + "#edTools.moved, #edParts.moved { z-index: 61; box-sizing: border-box; border: 1px solid #8C95A1; border-top: 0; padding-bottom: 6px; }"
        + ".edTabs { padding: 12px 0 0 6px; } .edTabs .edB { width: 122px; margin-right: 4px; padding: 3px 0; box-sizing: border-box; text-align: center; font-weight: bold; }"
        // A group is a box with its heading on its top edge, the way a
        // window's own groups are drawn. It is drawn in the margin the rows
        // already had: 6 outside it, its edge, and 7 inside are the 14 a
        // row came in by from each side, so everything in a group sits
        // exactly where it sat before.
        + ".edGroup { margin: 18px 6px 6px 6px; padding: 0 0 4px 0; border: 1px solid #4F5763; border-radius: 4px; }"
        + ".edGroup .edRow, .edGroup .edNote { margin-left: 7px; margin-right: 7px; }"
        + ".edGroup .edPart { padding-left: 7px; padding-right: 7px; }"
        + ".edGroup .edFileOf { margin-left: 89px; }"
        // A table, not an inline block, so the heading is as wide as its
        // words and still a block: on a line of its own its line's height
        // would not let the negative margin pull the first row up to it.
        + ".edGroup h3 { display: table; position: relative; top: -9px; margin: 0 0 -6px 8px; padding: 0 6px; background: #2E333B;"
        + " font-size: 12px; line-height: 16px; font-weight: bold; color: #FFFFFF; }"
        // The parts are what a menu is arranged by, and their box looked like
        // the rest: xniwo, discwright#98, 28 December 2026. Its name is a bar
        // in the darker gold, so it is not taken for a part that is chosen.
        + ".edOfParts { border-color: #C8A951; background: #363C46; } .edOfParts .edPart { color: #FFFFFF; } .edOfParts .edPart span { color: #A9B1BC; }"
        + " .edOfParts h3 { display: block; top: 0; margin: 0 0 4px 0; padding: 5px 8px; background: #C8A951; color: #1B1D21; font-size: 14px; }"
        + ".edPart { display: block; padding: 5px 14px; color: #D7DCE2; text-decoration: none; cursor: default; }"
        + ".edPart:hover { background: #3A404A; }"
        + ".edPart.on, .edOfParts .edPart.on { background: #FFD24A; color: #1B1D21; }"
        + ".edPart span { float: right; color: #8C95A1; }"
        + ".edPart.on span, .edOfParts .edPart.on span { color: #5A4A10; }"
        + ".edRow { margin: 5px 14px; line-height: 22px; }"
        + ".edRow { white-space: nowrap; } .edRow input + label { padding-left: 4px; } .edRow label { display: inline-block; min-width: 61px; padding-right: 4px; box-sizing: border-box; color: #AEB6C1; }"
        + ".edRow .edOf { margin-right: 4px; color: #8C95A1; }"
        + ".edSlide { display: inline-block; position: relative; width: 100%; height: 16px; cursor: pointer; } .edSlide .edAll, .edSlide .edSoFar { position: absolute; left: 0; top: 6px; height: 4px; background: #555C68; font-size: 1px; }"
        + ".edSlide .edAll { width: 100%; } .edSlide .edSoFar { background: #FFD24A; } .edSlide .edKnob { position: absolute; top: 1px; width: 8px; height: 14px; margin-left: -4px; background: #FFD24A; font-size: 1px; }"
        // A row the part chosen has no use for: grey, and where it always is.
        + ".edNone label, .edNone .edOf { color: #5D6571; } .edRow.edNone input { border-color: #40464F; background: #2E333B; } .edNone .edSw { opacity: 0.25; }"
        + ".edRow input.n { width: 44px; height: 18px; border: 1px solid #555C68; background: #1F2329; color: #FFFFFF; font-family: inherit; font-size: 12px; padding: 1px 3px; }"
        + ".edRow input.c { width: 54px; height: 18px; border: 1px solid #555C68; background: #1F2329; color: #FFFFFF; font-family: Consolas, monospace; font-size: 12px; padding: 1px 3px; }"
        + ".edB { display: inline-block; padding: 2px 9px; margin: 0 4px 4px 0; border: 1px solid #5B6370; background: #3A404A; color: #FFFFFF; text-decoration: none; cursor: default; line-height: 18px; }"
        + ".edB:hover { background: #4A515D; }"
        + ".edB.on { background: #FFD24A; border-color: #FFD24A; color: #1B1D21; }"
        + ".edB.off { color: #7A828E; border-color: #454B55; background: #2E333B; }"
        + ".edSizes label { min-width: 47px; } .edSizes .edB { padding: 2px 5px; margin-right: 2px; } #edTools .edRow .edB { padding: 2px 7px; margin-right: 3px; } #edTools .edTight .edB, #edTools .edSizes .edB { padding: 2px 4px; margin-right: 2px; }"
        + ".edBehindIt label { min-width: 67px; } .edRow input + label { min-width: 0; }"
        + ".edSw { display: inline-block; width: 16px; height: 16px; margin: 0 3px -3px 0; border: 1px solid #8C95A1; font-size: 1px; }"
        + ".edNote { margin: 6px 14px; color: #8C95A1; line-height: 16px; }"
        // What only explains is there when it is asked for: see 12f. What has
        // to be known now says edNow, and is there always.
        + "#edTools .edNote, #edParts .edNote { display: none; }"
        + " #edTools.helped .edNote, #edParts.helped .edNote, .edNote.edNow, .edNote.edCheck, .edNote.edFile { display: block !important; }"
        + ".edFile { color: #FFD24A; word-wrap: break-word; }"
        // A check: a tick or a cross, and what it found. The cross is the
        // red the tools already say a problem in.
        + ".edCheck { color: #D7DCE2; } .edCheck b { display: inline-block; width: 14px; font-weight: bold; }"
        + ".edCheck b.ok { color: #7FD18B; } .edCheck b.no { color: #FF8A7A; } .edCheck .edB { margin: 0 0 0 4px; padding: 0 6px; }"
        // The name of a file chosen in the row above it: up against that row, in under its buttons, with a rule down its side,
        // and well clear of the row after. xniwo, discwright#98, 8 December 2026: the names "are closer to the next option to add a
        // file, so perhaps moving them closer to what they relate to may help, or using a small divider".
        + ".edFileOf { margin: -3px 14px 12px 96px; padding-left: 6px; border-left: 2px solid #8A7226; }"
        + "#edBehind { position: absolute; z-index: -1; }"
        + "#edScreen { position: absolute; z-index: -2; display: none; overflow: hidden; outline: 1px solid #8C95A1; }"
        // The zoom, along the foot of the column on the right.
        + "#edZoom { position: absolute; left: 0; top: 0; display: none; box-sizing: border-box; padding-top: 1px; background: #262A31; color: #D7DCE2;"
        + " border-top: 1px solid #4F5763; font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; text-transform: none; letter-spacing: 0; z-index: 60; }"
        // Its label no wider than its word: the five buttons fill the row, and a row
        // wider than its column slid the whole page sideways once it was pressed.
        + "#edZoom label { width: 40px; min-width: 0; }"
        + "#edZoom b { display: inline-block; width: 44px; margin-right: 4px; text-align: center; color: #FFFFFF; }"
        + "#edSays { position: absolute; left: 0; top: 0; color: #AEB6C1; font-family: 'Segoe UI', Tahoma, sans-serif;"
        + " font-size: 12px; line-height: 17px; text-transform: none; letter-spacing: 0; }"
        // Over the menu it was moved down to, it needs something behind it.
        + "#edSays.moved { background: #23272E; padding: 2px 0; z-index: 59; } #edSays b { color: #FFFFFF; }"
        + ".edOpens { margin-bottom: 4px; white-space: nowrap; } .edOpens label { display: inline-block; margin-right: 7px; } .edOpens .edB { padding: 1px 7px; margin-right: 3px; }"
        + "#edSays .edLinedUpWith { color: #FF8AE2; }"
        // Every key there is, which F1 shows over all of it, two groups beside each other.
        + "#edKeys { position: absolute; left: 0; top: 0; box-sizing: border-box; padding: 14px 18px 10px 18px; overflow: auto; z-index: 90; background: #262A31; color: #D7DCE2;"
        + " border: 1px solid #8C95A1; font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; line-height: 18px; text-transform: none; letter-spacing: 0; }"
        + "#edKeys h2 { margin: 0 0 6px 0; font-size: 16px; color: #FFFFFF; } #edKeys .edB { float: right; margin: 0; }"
        + "#edKeys h3 { margin: 6px 0 3px 0; font-size: 12px; color: #C8A951; } #edKeys .edKeysOf { display: inline-block; width: 285px; vertical-align: top; }"
        + "#edKeys b { display: inline-block; width: 112px; color: #FFFFFF; font-weight: normal; }"
        + ED_PANELS_STYLES + ED_ROUND_STYLES;

    // Behind the menu, in the colour the page had: see edTellTheDeskFromTheMenu.
    tools = document.createElement("div");
    tools.id = "edBehind";
    document.body.appendChild(tools);
    edTellTheDeskFromTheMenu(tools, document.body);

    // What is cut away from a window that takes its border's shape.
    pick = document.createElement("canvas");
    pick.id = "edOutside";
    pick.width = STAGE_WIDE;
    pick.height = STAGE_HIGH;
    stage.appendChild(pick);

    // The grid, over the menu and under the sheet that takes the presses.
    grid = document.createElement("canvas");
    grid.id = "edGrid";
    grid.width = STAGE_WIDE;
    grid.height = STAGE_HIGH;
    stage.appendChild(grid);

    // A sheet over the whole menu that takes every press, so a button being
    // arranged is not a button being pressed. It needs something behind it:
    // in this engine a box of nothing lets a press fall through.
    glass = document.createElement("div");
    glass.id = "edGlass";

    html = "<div id=\"edChosen\">";

    for (at = 0; at < handles.length; at++) {
        html += "<div class=\"edHandle\" id=\"edH" + handles[at] + "\"></div>";
    }

    // The one a picture is turned by. A handle like the rest, so a press on
    // it is taken as theirs is, and round and blue so it is not one of them.
    html += "<div class=\"edHandle\" id=\"edHturn\" title=\"Drag to turn the picture. Alt turns it freely.\"></div>";
    html += "</div><div id=\"edGuides\"></div><div id=\"edEach\"></div>";
    glass.innerHTML = html;
    stage.appendChild(glass);

    glass.onmousedown = edPressed;
    glass.onmousemove = edMoved;
    glass.onmouseup = edLetGo;
    glass.onlosecapture = function () { edLetGo(); edLetTheMenuGo(); };
    glass.ondblclick = edPressedTwice;

    tools = document.createElement("div");
    tools.id = "edAlways";
    document.body.appendChild(tools);

    tools = document.createElement("div");
    tools.id = "edParts";
    document.body.appendChild(tools);

    tools = document.createElement("div");
    tools.id = "edTools";
    document.body.appendChild(tools);
    edMakeTheHeads();
    edMakeTheGroupsToPull();

    tools = document.createElement("div");
    tools.id = "edZoom";
    document.body.appendChild(tools);

    tools = document.createElement("div");
    tools.id = "edScreen";
    document.body.appendChild(tools);

    says = document.createElement("div");
    says.id = "edSays";
    document.body.appendChild(says);
    edMakeTheGames();
    edMakeTheFonts();
    edMakeTheOffers();
    edMakeTheKeys();

    document.onkeydown = edKey;
    document.onmousewheel = edWheel;
    document.onmousedown = edPressedAnywhere;
    document.onmousemove = edDragTheMenu;
    document.onmouseup = edLetTheMenuGo;

    // The menu Try it opened goes when this page goes, and what the menu's
    // own page does as it closes is still done.
    window.onunload = function () {
        edShutWhatWasTried();
        theCopyGoesWithTheMenu();
    };
    document.title = "Arranging the menu of " + DISC.game;

    // Only the small buttons this disc will show, as Try it shows them. See
    // edShowTheSmallButtons, and theSmallButtonsShownWhileArranging for why.
    arranging.showTheOthers = false;
    edShowTheSmallButtons();

    edWithWhatIsTheWindows(theDesign());

    kept = edReadTheDeskKept();
    arranging.windowMade = arranging.windowBefore = theWindowForThisScreen(theDeskKeptIn(kept, []).windowMade, screen.availWidth, screen.availHeight);
    edLookWhichSizesFit();
    kept = theDeskKeptIn(kept, arranging.sizes);
    arranging.messageShown = kept.message;
    arranging.panels = kept.panels;
    arranging.columnsAt = kept.columnsAt;
    arranging.columnsFolded = kept.folded;
    arranging.menuMoved = kept.menuMoved;
    arranging.helped = kept.helped;
    edPlaceTheDesk(kept.size || arranging.fits);
    window.onresize = edTheWindowWasResized;
    window.setInterval(edKeepTheDeskFillingItsWindow, 1000);
    edLookWhetherTheDiscMovedOn();

    theDesign();
    wearTheDesign();
    arranging.drawnInTheLook = edTheLookDrawn();
    edChoose("");
    edDrawTheOutside();

    if (kept.grid > 0) {
        arranging.gridAs = kept.as;
        arranging.gridFaint = kept.faint;
        edGrid(kept.grid);
    }

    edGoWhereThePageWas();
}

// A design with the six things beside it that are DiscWright's window's, as
// the page was opened with them: the heading, the colour chosen for the
// letters, their font, the rest of the look, whether the menu has a window frame, and how the background is framed. Said from the first save on, so that one changed here and then
// undone, or started again, goes back in the window as well. Left out, a
// framing taken back said nothing, and the disc kept the one taken back.
// See edRename, and WhatThePageSays in the app.
function edWithWhatIsTheWindows(design) {
    var whole = DISC.backgroundWhole;

    design.menuHeading = DISC.look && DISC.look.heading ? String(DISC.look.heading) : "";

    // Said when there is none too, or one chosen here and undone stayed.
    design.menuInk = DISC.ink ? String(DISC.ink) : "";

    if (theLookOf(DISC.menuLook)) {
        design.menuLook = theLookOf(DISC.menuLook);
    }

    if (edTheFontCalled(DISC.font, edTheTextSizeOf(design))) {
        design.menuFont = edTheFontCalled(DISC.font, edTheTextSizeOf(design));
    }

    design.menuFrame = theWindowHasNoFrame(DISC.look) ? "none" : "window";

    if (whole) {
        design.backgroundKept = aFraming(whole.across, whole.down, whole.zoom, whole.turned);
    }

    return design;
}

// The desk its own colour, and the menu the one the page had. A menu with no
// picture and no colour of its own shows the page's through, and the desk
// was meant to be another by a rule in the sheet above, which this engine
// never painted: seen on the test machine, 22 December 2026, with the window
// filling the screen and nothing to say where the menu ended. A sheet behind
// the menu wears the page's old colour, and not the stage: what the stage
// wears is the background's own business, which moves by it.
function edTellTheDeskFromTheMenu(behind, page) {
    behind.style.backgroundColor = page.currentStyle.backgroundColor;
    page.style.backgroundColor = "#23272E";
}

// The room the screen has now, to tell when it has changed.
function edTheRoom() {
    return screen.availWidth + " by " + screen.availHeight;
}

// Once a second: the desk put back as it was, when Windows has made the
// window another size under it, or the screen has become another size round
// it, at the biggest size the screen now has room for if the one it was at
// no longer fits. Seen on the test machine, 20 December 2026: with the
// scaling changed to 150% and back, the page was left two thirds its size,
// and the tools beyond the edge of its window. A window with nothing inside,
// minimised, is left until it is back.
function edKeepTheDeskFillingItsWindow() {
    var desk = arranging.desk, inside = document.documentElement;

    edSettleTheWindow();

    if (!desk || !(inside.clientWidth > 0) || (edTheRoom() === arranging.room
            && !theWindowWasMadeAnotherSize(inside.clientWidth, inside.clientHeight, desk.wide, desk.high))) {
        return;
    }

    // On another screen, a size made by hand is kept only where it has room.
    if (edTheRoom() !== arranging.room) {
        arranging.windowMade = arranging.windowBefore = theWindowForThisScreen(arranging.windowMade, screen.availWidth, screen.availHeight);
    }

    edLookWhichSizesFit();

    if (arranging.preview) {
        arranging.preview.size = Math.min(arranging.preview.size, arranging.sizes[arranging.sizes.length - 1]);
        edPlaceTheDesk(arranging.preview.size);
        edDrawThePreview();
        return;
    }

    edPlaceTheDesk(Math.min(arranging.size, arranging.sizes[arranging.sizes.length - 1]));
    edDrawChosen();
    edDrawTools();
}

// The menu drawn at this size, the tools and the words put about it, and the
// window made to fill the screen if it does not already. Another size alone
// leaves the window as it is, where somebody may have moved it to.
//
// Drawn bigger by a transform and not by zoom, so that nothing inside the
// menu is laid out again: every part keeps its own pixels, and only what is
// read off the screen is turned back into them, in edBoxOf and edPoint.
function edPlaceTheDesk(size) {
    var desk = edTheDeskAt(size), stage = el("stage"), says = el("edSays"), inside = document.documentElement;
    var stays = arranging.windowMade !== null && arranging.desk !== null && arranging.room === edTheRoom();

    // Another screen is looked at in the middle.
    desk = theDeskWithTheMenuMoved(desk, arranging.preview ? null : arranging.menuMoved);
    says.className = desk.menuMoved ? "moved" : "";
    arranging.size = size;
    arranging.desk = desk;
    arranging.room = edTheRoom();
    stage.style.left = desk.stageLeft + "px";
    stage.style.top = desk.stageTop + "px";
    stage.style.msTransformOrigin = "0 0";
    stage.style.msTransform = size === 1 ? "" : "scale(" + size + ")";
    theLinesFollow(size);
    edPutATool(el("edBehind"), desk.stageLeft, desk.stageTop, desk.stageWide, desk.stageHigh, 1);
    edPutATool(el("edAlways"), 0, 0, desk.wide, ED_STRIP_HIGH * desk.tools, desk.tools);
    edPlaceTheColumns();
    edPlaceTheZoom();
    edPutATool(says, desk.stageLeft, desk.saysTop, desk.stageWide, 0, desk.tools);
    edDrawTheHandlesAt(howBigAHandleIsDrawn(size));

    if (arranging.asking || !theWindowWasMadeAnotherSize(inside.clientWidth, inside.clientHeight, desk.wide, desk.high)) {
        return;
    }

    // The page's own fitting, told what to fit. It adds the frame to the
    // window the page has now, so the window is first asked for the inside
    // alone, as the head of the page does.
    WINDOW_WIDE = desk.wide;
    WINDOW_HIGH = desk.high;

    try {
        window.resizeTo(desk.wide, desk.high);
    } catch (cannotResize) {
    }

    // One somebody put where it is stays there, made a little bigger. In the
    // middle again it left the half of the screen, or the screen, it was on.
    fitTheWindow(stays);
}

// A column, the strip or the words put where the screen wants them, drawn
// this big: laid out in its own pixels, as the menu is, and drawn bigger. A
// height of 0 is as tall as what is in it.
function edPutATool(tool, left, top, wide, high, big) {
    tool.style.left = left + "px";
    tool.style.top = top + "px";
    tool.style.width = (wide / big) + "px";
    tool.style.height = high > 0 ? (high / big) + "px" : "auto";
    tool.style.msTransformOrigin = "0 0";
    tool.style.msTransform = big === 1 ? "" : "scale(" + big + ")";
}

// Every handle drawn this big, about its own middle, so where each stands
// is worked out the same at any size.
function edDrawTheHandlesAt(big) {
    var handles = ["nw", "n", "ne", "e", "se", "s", "sw", "w", "turn"], at;

    for (at = 0; at < handles.length; at++) {
        el("edH" + handles[at]).style.msTransform = big === 1 ? "" : "scale(" + big + ")";
    }
}

