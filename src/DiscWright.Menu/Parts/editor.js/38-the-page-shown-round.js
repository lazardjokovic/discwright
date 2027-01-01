// ---------------------------------------------- the page shown round
//
// Four short steps for somebody arranging a menu for the first time, as the
// main window has: xniwo, discwright#98, asked for a guide, and the owner
// chose on 31 December 2026 that this one is opened only from the question
// mark. So the line that offers it is among what the question mark brings.
//
// Everything is dimmed but what the step is about, which can be pressed: a
// guide that points at a thing and holds it down teaches that it does nothing.

// ------------------------------------------------------------- as rules

var ED_THE_WAY_ROUND = [
    { about: "menu", heading: "Take hold of the menu", words: "Click a part to choose it. Drag it to move it, or drag a yellow square to stretch it." },
    { about: "part", heading: "Change what you chose", words: "Its size, its colours and its letters are here, whichever part it is." },
    { about: "parts", heading: "The whole menu is here", words: "Every part it has, its font and its background. There are templates to start from too." },
    { about: "first", heading: "Try it, and go back", words: "Try it opens the menu as the disc will. Undo takes back any step, and every change is kept as you make it." }
];

// Where the step stands: beside what it is about, on whichever side has the
// room for all of it, or in the middle of a window that has none. at is what
// is lit, { left, top, right, bottom }.
function whereAStepStands(at, wide, high, windowWide, windowHigh) {
    var gap = 14, across = (at.left + at.right - wide) / 2, down = (at.top + at.bottom - high) / 2;
    var tries = [
        { left: at.right + gap, top: down }, { left: at.left - gap - wide, top: down },
        { left: across, top: at.bottom + gap }, { left: across, top: at.top - gap - high }
    ], each, one, left, top;

    function within(place, most) {
        return Math.max(12, Math.min(place, most - 12));
    }

    for (each = 0; each < tries.length; each++) {
        one = tries[each];
        // Along the edge it is beside it may slide, and over it not.
        left = each > 1 ? within(one.left, windowWide - wide) : one.left;
        top = each > 1 ? one.top : within(one.top, windowHigh - high);

        if (left >= 0 && top >= 0 && left + wide <= windowWide && top + high <= windowHigh) {
            return { left: Math.round(left), top: Math.round(top) };
        }
    }

    return { left: Math.max(0, Math.round((windowWide - wide) / 2)), top: Math.max(0, Math.round((windowHigh - high) / 2)) };
}

// The four sheets round what is lit, each { left, top, wide, high }.
function theDarkRound(at, wide, high) {
    var left = Math.max(0, Math.min(at.left, wide)), right = Math.max(left, Math.min(at.right, wide));
    var top = Math.max(0, Math.min(at.top, high)), bottom = Math.max(top, Math.min(at.bottom, high));

    return [
        { left: 0, top: 0, wide: wide, high: top },
        { left: 0, top: bottom, wide: wide, high: high - bottom },
        { left: 0, top: top, wide: left, high: bottom - top },
        { left: right, top: top, wide: wide - right, high: bottom - top }
    ];
}

// ---------------------------------------------------------- on the page

var ED_ROUND_STYLES = ".edDark { position: absolute; background: rgba(0, 0, 0, 0.58); font-size: 1px; overflow: hidden; z-index: 69; }" // over the panels and under every list that opens
    + "#edRound { position: absolute; box-sizing: border-box; padding: 14px 18px 10px 18px; background: #F4F5F7; color: #23272E; border: 1px solid #FFD24A; border-radius: 6px; z-index: 86;"
    + " font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 13px; line-height: 19px; text-transform: none; letter-spacing: 0; }"
    + "#edRound h2 { margin: 2px 0 4px 0; font-size: 16px; line-height: 22px; color: #1B1D21; } #edRound span { color: #5D6571; font-size: 12px; }"
    + "#edRound div { margin-top: 12px; height: 28px; } #edRound .edB { padding: 3px 14px; background: #FFFFFF; border-color: #AEB6C1; color: #23272E; }"
    + "#edRound .edB:hover { background: #E4E7EB; } #edRound .edB.on { float: right; margin-right: 0; background: #FFD24A; border-color: #E0B531; color: #1B1D21; }";

var ED_ROUND_WIDE = 340;

function edTheOfferOfTheWayRound() {
    return "<div class=\"edNote edOfRound\">New here? &nbsp;" + edB("Show me round", "edShowMeRound()") + "</div>";
}

function edShowMeRound() {
    var at, sheet;

    if (arranging.round) {
        return;
    }

    for (at = 0; at < 4; at++) {
        sheet = document.createElement("div");
        sheet.id = "edDark" + at;
        sheet.className = "edDark";
        document.body.appendChild(sheet);
    }

    sheet = document.createElement("div");
    sheet.id = "edRound";
    document.body.appendChild(sheet);

    // What is lit can be pressed, and changes size when it is.
    arranging.round = { at: 0, tab: arranging.tab, timer: window.setInterval(edPlaceTheStep, 200) };
    edGoRoundTo(0);
}

// A step on or back. After the last one it is over.
function edGoRoundTo(at) {
    var round = arranging.round, step = ED_THE_WAY_ROUND[at];

    if (!round) {
        return;
    }

    if (!step) {
        edShutTheWayRound();
        return;
    }

    round.at = at;

    // In one column the two take turns.
    if (arranging.desk.columns !== 2 && step.about !== "menu" && step.about !== "first") {
        edShowTheTab(step.about);
    }

    el("edRound").innerHTML = "<span>" + (at + 1) + " of " + ED_THE_WAY_ROUND.length + "</span><h2>" + step.heading + "</h2>" + step.words
        + "<div>" + edB(at === ED_THE_WAY_ROUND.length - 1 ? "Done" : "Next", "edGoRoundTo(" + (at + 1) + ")", true)
        + edB("Close", "edShutTheWayRound()") + (at > 0 ? edB("Back", "edGoRoundTo(" + (at - 1) + ")") : "") + "</div>";
    edPlaceTheStep();
}

function edShutTheWayRound() {
    var round = arranging.round, at;

    if (!round) {
        return;
    }

    window.clearInterval(round.timer);
    arranging.round = null;

    for (at = 0; at < 4; at++) {
        document.body.removeChild(el("edDark" + at));
    }

    document.body.removeChild(el("edRound"));

    if (arranging.tab !== round.tab) {
        edShowTheTab(round.tab);
    }
}

// What a step is about, as it is drawn now. A column folded is its title.
function edWhatIsLit(about) {
    var column, head, box;

    if (about === "menu") {
        return el("stage").getBoundingClientRect();
    }

    if (about === "first") {
        return el("edAlways").firstChild.getBoundingClientRect();
    }

    column = edTheColumn(arranging.desk.columns === 2 && about === "parts" ? "parts" : "tools");
    head = column.head.getBoundingClientRect();
    box = column.box.style.display === "none" ? head : column.box.getBoundingClientRect();

    return { left: head.left, top: head.top, right: head.right, bottom: box.bottom };
}

function edPlaceTheStep() {
    var round = arranging.round, desk = arranging.desk, step = el("edRound"), lit, dark, at, stands, wide;

    if (!round) {
        return;
    }

    // Another screen is looked at: everything it speaks of is away.
    if (arranging.preview) {
        edShutTheWayRound();
        return;
    }

    lit = edWhatIsLit(ED_THE_WAY_ROUND[round.at].about);
    dark = theDarkRound({ left: lit.left - 4, top: lit.top - 4, right: lit.right + 4, bottom: lit.bottom + 4 }, desk.wide, desk.high);

    for (at = 0; at < 4; at++) {
        edPutATool(el("edDark" + at), dark[at].left, dark[at].top, dark[at].wide, 0, 1);
        el("edDark" + at).style.height = dark[at].high + "px";
    }

    wide = Math.min(ED_ROUND_WIDE * desk.tools, desk.wide);
    stands = whereAStepStands(lit, wide, step.offsetHeight * desk.tools, desk.wide, desk.high);
    edPutATool(step, stands.left, stands.top, wide, 0, desk.tools);
}

// Enter and the arrows go through it, Esc shuts it, and no other key does
// anything to a menu that is dimmed.
function edAKeyOnTheWayRound(key) {
    var round = arranging.round;

    if (!round) {
        return false;
    }

    if (key === 27) {
        edShutTheWayRound();
    } else if (key === 13 || key === 39) {
        edGoRoundTo(round.at + 1);
    } else if (key === 37 && round.at > 0) {
        edGoRoundTo(round.at - 1);
    }

    return true;
}
