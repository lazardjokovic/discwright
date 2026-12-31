// ===========================================================================
// The settings of a design that are a yes, a number or a colour and no more,
// a row each with all there is to know about it.
//
// Each used to be written out by hand where a design is tidied, written,
// kept as a part and taken from one, a dozen places, and the app has the
// same again. The ring round a lit button was in some of them and not in
// others: a template kept with it orange came back with the look's own.
//
// name   what the file calls it.
// since  the way of writing a design it came with: theFormatADesignNeeds.
// yes, colour, or least and most with usual: what it may be. onlyOf is the
//        few numbers it may be, goesRound an angle.
// part   the kind of file it is kept in besides a whole template, or "".
// quiet  a tidied design has it only when it says something.
// withIt it is taken from a panel's file as it is there, said or not.
//
// The app's rows are DesignRows.cs, and a test holds the two to each other.
// A new setting is a row here, a row there, and what draws it.
// ===========================================================================
function theRowsOfADesign() {
    return [
        { name: "rounded", since: 3, least: 0, most: ROUNDED_MOST, usual: 0, part: "border" },
        { name: "fade", since: 3, yes: true, part: "panel" },
        { name: "opensAt", since: 1, onlyOf: SIZES_A_MENU_IS_GIVEN, usual: 0, part: "" },
        { name: "scanlines", since: 4, least: 0, most: 100, usual: 0, part: "" },
        { name: "exitOnMainOnly", since: 6, yes: true, part: "panel", quiet: true, withIt: true },
        { name: "noInstallAll", since: 6, yes: true, part: "panel", quiet: true, withIt: true },
        { name: "wordShadow", since: 6, least: 0, most: 100, usual: 0, part: "panel", quiet: true, withIt: true },
        { name: "headingTurned", since: 6, least: -36000, most: 36000, usual: 0, goesRound: true, part: "panel", quiet: true, withIt: true },
        { name: "backgroundLight", since: 6, least: -100, most: 100, usual: 0, part: "", quiet: true },
        { name: "backgroundVivid", since: 6, least: 0, most: 200, usual: 100, part: "", quiet: true },
        { name: "backgroundBlur", since: 6, least: 0, most: 20, usual: 0, part: "", quiet: true }
    ];
}

function theRowsOfTheButtons() {
    return [
        { name: "words", since: 3, colour: true },
        { name: "lit", since: 3, colour: true },
        { name: "litWidth", since: 3, least: 1, most: LIT_WIDEST, usual: 1 },
        { name: "pushed", since: 3, yes: true },
        { name: "shadow", since: 6, least: 0, most: 100, usual: 0, quiet: true }
    ];
}

// The bar's, besides its place and its two colours.
function theRowsOfTheBar() {
    return [
        { name: "hollow", since: 6, yes: true, quiet: true }
    ];
}

function theRowsOfAPicture() {
    return [
        { name: "opacity", since: 2, least: 5, most: 100, usual: 100 },
        { name: "turned", since: 2, least: -36000, most: 36000, usual: 0, goesRound: true },
        { name: "flipAcross", since: 2, yes: true },
        { name: "flipDown", since: 2, yes: true },
        { name: "onTop", since: 3, yes: true },
        { name: "light", since: 6, least: -100, most: 100, usual: 0 },
        { name: "vivid", since: 6, least: 0, most: 200, usual: 100 },
        { name: "blur", since: 6, least: 0, most: 20, usual: 0 }
    ];
}

// What a row is when nobody said.
function theUsualOf(row) {
    return row.yes ? false : row.colour ? "" : row.usual;
}

// What is said of a row, within what it may be.
function aRowRead(row, from) {
    var said = from ? from[row.name] : undefined, at;

    if (row.yes) {
        return said === true;
    }

    if (row.colour) {
        return aColourOrNothing(said);
    }

    for (at = 0; row.onlyOf && at < row.onlyOf.length; at++) {
        if (row.onlyOf[at] === said) {
            return said;
        }
    }

    if (row.onlyOf) {
        return row.usual;
    }

    // A yes or a list is no number, though the engine makes one of either:
    // the app passes over them, and so does this.
    if (typeof said !== "number" && typeof said !== "string") {
        return row.usual;
    }

    said = aNumberWithin(said, row.least, row.most, row.usual);

    return row.goesRound ? ((said % 360) + 360) % 360 : said;
}

// Whether it says anything but what is usual.
function aRowSays(row, from) {
    return aRowRead(row, from) !== theUsualOf(row);
}

// Every row of a tidied thing: those that say nothing too, but the quiet.
function withEveryRow(rows, onto, from) {
    var at;

    for (at = 0; at < rows.length; at++) {
        if (!rows[at].quiet || aRowSays(rows[at], from)) {
            onto[rows[at].name] = aRowRead(rows[at], from);
        }
    }

    return onto;
}

// Only the rows that say something, which is how a file and a disc have them.
function withTheRowsThatSay(rows, onto, from) {
    var at;

    for (at = 0; at < rows.length; at++) {
        if (aRowSays(rows[at], from)) {
            onto[rows[at].name] = aRowRead(rows[at], from);
        }
    }

    return onto;
}

// Whether any of them says anything.
function theRowsSay(rows, from) {
    var at;

    for (at = 0; at < rows.length; at++) {
        if (aRowSays(rows[at], from)) {
            return true;
        }
    }

    return false;
}

// The newest way of writing any row asks for, or 1 when none says anything.
function theFormatTheRowsNeed(rows, from) {
    var newest = 1, at;

    for (at = 0; at < rows.length; at++) {
        if (rows[at].since > newest && aRowSays(rows[at], from)) {
            newest = rows[at].since;
        }
    }

    return newest;
}
