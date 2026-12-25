// Whether an add-on can be pressed yet.
//
// THE GAP THIS FIXES. On the menu as it was, an add-on was just another button:
// press the soundtrack installer before the game and it runs, and a patch run
// before its base is worse than that, because it half-applies to nothing and
// leaves no sign that it did.
//
// So an add-on is dead until its game is on the machine, and says so in the one
// line it has.
function canRunAddOnYet(gameIsInstalled) {
    return gameIsInstalled === true;
}

// What an add-on's line says underneath it.
//
// Empty when it can be pressed, because a button that works needs no
// explanation and a line of text under every button is a menu nobody reads.
//
// It says why, since 2026-11-14: "Install the game first, then this." under
// seven DLC asked which "this", and did not say why the buttons were grey. The
// count is of buttons, so a chain of patches folded into one Update is one.
// "game first" is held together, because the line wraps in the panel and
// "first." alone on a line of its own looked like something had fallen off.
function whatAnAddOnSays(gameIsInstalled, buttons) {
    if (canRunAddOnYet(gameIsInstalled)) {
        return "";
    }
    return buttons > 1
        ? "These add to the game, so install the game\u00a0first."
        : "This adds to the game, so install the game\u00a0first.";
}

// The number GOG gives a build, which an update's name ends in: 88294 in
// "Update 1.5.12459 (88294)". Nothing when the name ends in none.
function theBuildOfAnUpdate(name) {
    var found = /\((\d+)\)\s*$/.exec(String(name === null || name === undefined ? "" : name));

    return found ? parseInt(found[1], 10) : null;
}

// The version an update's name says, without "Update " and without the build.
function theVersionOfAnUpdate(name) {
    var said = String(name === null || name === undefined ? "" : name).replace(/^Update /, "");

    return said.replace(/\s*\(\d+\)\s*$/, "");
}

// Which of two versions is the earlier, a part at a time and a number as a
// number: below nought when the first is, above when the second is.
function whichVersionIsEarlier(one, two) {
    var a = String(one).split("."), b = String(two).split("."), i, x, y;

    for (i = 0; i < a.length || i < b.length; i++) {
        if (i >= a.length) { return -1; }
        if (i >= b.length) { return 1; }

        x = parseInt(a[i], 10);
        y = parseInt(b[i], 10);

        if (!isNaN(x) && !isNaN(y) && x !== y) {
            return x < y ? -1 : 1;
        }

        // The same number, or no number in one of them: as written, so that
        // 11833 comes before 11833a.
        if (a[i] !== b[i]) {
            return a[i] < b[i] ? -1 : 1;
        }
    }

    return 0;
}

// Which of two updates runs first.
//
// They were put in order as text until 16 December 2026, and as text
// "Update 1.10" comes before "Update 1.2": a disc rehearsed with twelve
// updates ran the tenth second and called itself "Update to 1.9". Hollow
// Knight's own four went wrong the same way, "1.5.78.11833a" last where it
// is the first. GOG's build number settles it wherever both names carry
// one, as the window trusts it first when it judges a patch against its
// installer, and otherwise the versions are compared as numbers.
function whichUpdateRunsFirst(one, two) {
    var a = theBuildOfAnUpdate(one), b = theBuildOfAnUpdate(two), byVersion;

    if (a !== null && b !== null && a !== b) {
        return a < b ? -1 : 1;
    }

    byVersion = whichVersionIsEarlier(theVersionOfAnUpdate(one), theVersionOfAnUpdate(two));

    if (byVersion !== 0) {
        return byVersion;
    }

    if (one === two) { return 0; }
    return one < two ? -1 : 1;
}

// How the add-ons of one game are ordered.
//
// Patches before everything else, and among patches the earliest version first,
// because a patch applies to the version before it and running 1.3 before 1.2
// is how somebody ends up with a game that will not start. Everything else
// keeps the order it was added in, which is the order somebody chose.
function addOnsInOrder(addOns) {
    var patches = [], others = [], i;

    for (i = 0; i < addOns.length; i++) {
        // A patch made of files keeps the place the disc gives it, whatever it
        // is called: that order is the one they are copied in.
        if (addOns[i].name.indexOf("Update ") === 0 && !isAPatchOfFiles(addOns[i])) {
            patches.push(addOns[i]);
        } else {
            others.push(addOns[i]);
        }
    }

    patches.sort(function (a, b) {
        return whichUpdateRunsFirst(a.name, b.name);
    });

    return patches.concat(others);
}

