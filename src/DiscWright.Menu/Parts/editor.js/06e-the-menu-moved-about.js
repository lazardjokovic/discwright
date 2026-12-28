// --------------------------------------- the menu moved about, as rules
//
// The menu stands in the middle of the room between the columns. xniwo,
// discwright#98, 28 December 2026, asked to move it anywhere there by holding
// the right button and dragging, as drawing programs do. It is moved to see
// it or to reach round it and nothing of it goes into the design, so it is
// kept with the grid and the columns: how far across and how far down, in the
// window's pixels, or null for the middle.

// At least this much of the menu is left in sight, in the tools' pixels, and
// this near the middle is the middle.
var ED_LEAST_OF_THE_MENU = 120;

// How far it may really go, of how far it was asked to.
function howFarTheMenuGoes(across, down, desk) {
    var least = ED_LEAST_OF_THE_MENU * desk.tools, near = ED_NEAR_AN_EDGE * desk.tools;

    across = Math.max(least - desk.stageLeft - desk.stageWide, Math.min(across, desk.wide - least - desk.stageLeft));
    down = Math.max(desk.toolsTop + least - desk.stageTop - desk.stageHigh, Math.min(down, desk.high - least - desk.stageTop));

    return Math.abs(across) <= near && Math.abs(down) <= near ? null : { across: Math.round(across), down: Math.round(down) };
}

// The desk with the menu moved on it, and what is said under the menu gone
// with it, but never past the foot of the window.
function theDeskWithTheMenuMoved(desk, by) {
    by = by ? howFarTheMenuGoes(by.across, by.down, desk) : null;

    if (by) {
        desk.stageLeft += by.across;
        desk.stageTop += by.down;
        desk.saysTop = Math.min(desk.saysTop + by.down, Math.max(desk.saysTop, desk.high - ED_SAYS_HIGH * desk.tools));
        desk.menuMoved = true;
    }

    return desk;
}

// Kept as "menu=-40,12", which an older DiscWright passes over.
function theMenuMovedInWords(by) {
    return by ? " menu=" + by.across + "," + by.down : "";
}

function theMenuMovedIn(word) {
    var said = /^menu=(-?\d{1,5}),(-?\d{1,5})$/.exec(word);

    return said ? { across: Number(said[1]), down: Number(said[2]) } : null;
}

