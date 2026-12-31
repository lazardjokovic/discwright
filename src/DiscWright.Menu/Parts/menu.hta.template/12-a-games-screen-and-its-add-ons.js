// One game's own screen.
function showGame(index) {
    var game = gameAt(DISC.games, index);

    if (!game) {
        showChooser();
        return;
    }

    // Another game's screen says nothing of the last one's.
    if (index !== showing) {
        forgetWhatAGameSaid();
    }

    // Which one the buttons are about. Without this the one big button has no
    // idea what it is for, which is how it came to do nothing at all.
    showing = index;

    var cameFromTheList = document.getElementById("chooserScreen").style.display === "block";

    document.getElementById("chooserScreen").style.display = "none";
    document.getElementById("gameScreen").style.display = "block";

    // Faded in from the main menu, when the design asked, and with the
    // pictures kept to the games' screens or to this game's.
    if (DESIGNED) {
        thePicturesAreOn("games", game);
    }

    if (cameFromTheList && DESIGNED) {
        fadeTheScreenIn("gameScreen");
    }
    // Headed with the game, unless this screen is the whole of the menu,
    // which it is on a disc of one, and then with what was asked for.
    if (DISC.games.length < 2) {
        headTheMainMenu("gameName", game.name, true);
    } else {
        document.getElementById("gameName").style.textTransform = howAGamesNameIsWritten(DISC.look);
        keepAHeadingShort(document.getElementById("gameName"), aGamesNameAsWritten(DISC.look, game.name), howTallItIsDrawn);
    }

    if (SET) {
        // What another game's screen left is not this one's: the button
        // that removes a copy removes the copy of the game it was offered
        // for, and on a set several games share that is not always this one.
        if (DISC.games.length > 1) {
            document.getElementById("removeTheCopy").style.display = "none";
        }

        showTheSet(game);
        offerTheCopyThatIsThere(game);
    } else {
        sayOnTheBigButton(whatTheBigButtonSays(game));
    }

    showAddOnsOf(game);

    // Only what this disc can honour. A Manual button on a disc with no manual
    // is a promise discovered by somebody who has already burned it. The
    // game's own, and the disc's only on a disc of one game: see theManualFor.
    document.getElementById("manual").style.display = theManualFor(game, DISC) ? "block" : "none";
    document.getElementById("extras").style.display = theExtrasFor(game, DISC) ? "block" : "none";

    // Only offered when there is somewhere to go back to.
    document.getElementById("back").style.display = DISC.games.length > 1 ? "block" : "none";

    // The disc's own small buttons belong to the main menu, which this is
    // only on a disc of one game.
    showTheDiscsOwn(false);

    fitTheAddOns();
}

// A game's add-ons get the room above Manual, Extras, Back and Exit, and
// scroll past it, the way the list of games does: see chooserListRoom. A base
// game with seven DLC installers ran Exit off the bottom of the panel, and the
// page itself never scrolls, so nothing under the add-ons could be reached
// (a reader on Reddit, 2026-11-14). Measured after everything around them is
// shown or hidden, so it is called again whenever Remove the copy comes or
// goes above them.
var addOnButtons = [];

function fitTheAddOns() {
    // The buttons whose words change, made to hold them, before the room
    // under them is shared out.
    fitTheWordsOf(document.getElementById("doIt").parentNode);
    fitTheWordsOf(document.getElementById("removeTheCopy"));

    fitAboveWhatIsBelow("addOns", "gameBelow");

    // And each add-on's, whose names are somebody else's and as long as
    // they like: drawn closer before the button's dots cut them. Since
    // 2.0.7, with the column's width a choice. After the list has its height,
    // because a scrollbar that has to stay inside it takes 17 pixels of it.
    for (var i = 0; i < addOnButtons.length; i++) {
        fitTheWordsOf(document.getElementById(addOnButtons[i]).parentNode);
    }
}

// A button made to hold its words: see HOW_WORDS_ARE_SQUEEZED in menu.js.
// Tried loosest first every time, so a short word after a long one gets
// its letters back. wide says how wide the words want to be, and is the
// button's own answer unless a test hands in another.
function fitTheWordsOf(box, wide) {
    if (!box || !box.style) {
        return;
    }

    var wants = wide || howWideItsWordsWantToBe;

    // A name that may run is drawn closer only when that makes it fit.
    var words = box.getElementsByTagName ? box.getElementsByTagName("span")[0] : null;
    var isAName = !!words && isANameThatMayRun(words.id);
    var cut;

    if (isAName) {
        backOnOneLine(box);

        // The whole of a name that was cut to so many letters, if it fits
        // on one line or on more, and the cut again if it does not.
        cut = words.getAttribute && words.getAttribute("data-whole") ? words.innerText : null;

        if (cut !== null) {
            words.innerText = words.getAttribute("data-whole");

            if (squeezeTheWordsOf(box, wants, true) || onMoreLinesIfItFits(box, words)) {
                rememberTheWholeName(words, null);
                return;
            }

            words.innerText = cut;
        }
    }

    if (!squeezeTheWordsOf(box, wants, isAName) && isAName) {
        onMoreLinesIfItFits(box, words);
    }
}

// The letters drawn as close as it takes, and whether the words fit then.
function squeezeTheWordsOf(box, wants, isAName) {
    var how = (isAName ? theSqueezeForAName : theSqueezeThatFits)(function (how) {
        var at = atTheSizeChosen(how, DISC.look);

        box.style.letterSpacing = at.spacing;
        box.style.fontSize = at.size;

        return !(wants(box) > box.clientWidth);
    });

    how = atTheSizeChosen(how, DISC.look);
    box.style.letterSpacing = how.spacing;
    box.style.fontSize = how.size;

    return !(wants(box) > box.clientWidth);
}

// A name on two lines of its button, or on three, with its letters as close as
// it takes, when all of it fits there. Left on one line at its own size when
// not: see theLinesOfAName. A word wider than the button is not broken in the
// middle.
function onMoreLinesIfItFits(box, words) {
    var lines, at, how;

    for (lines = 2; lines <= MOST_LINES_OF_A_NAME; lines++) {
        for (at = 0; at < HOW_WORDS_ARE_SQUEEZED.length; at++) {
            how = atTheSizeChosen(HOW_WORDS_ARE_SQUEEZED[at], DISC.look);
            box.style.letterSpacing = how.spacing;
            box.style.fontSize = how.size;
            how = theLinesOfAName(box.clientHeight, box.currentStyle ? parseInt(box.currentStyle.fontSize, 10) : 0, lines);

            if (!how) {
                continue;
            }

            box.style.whiteSpace = "normal";
            box.style.lineHeight = how.line + "px";
            box.style.paddingTop = how.above + "px";

            if (!(howWideThePageSays(box) > box.clientWidth) && words.offsetHeight < (lines + 0.5) * how.line) {
                return true;
            }
        }
    }

    backOnOneLine(box);
    box.style.letterSpacing = "";
    box.style.fontSize = "";

    return false;
}

function backOnOneLine(box) {
    box.style.whiteSpace = "";
    box.style.lineHeight = "";
    box.style.paddingTop = "";
}

// How wide a button would have to be for its words. Words that start from the
// middle or the right have room kept clear on their right as well, and the
// page counts words that run into that room as fitting while it cuts them
// with three dots: "UNINSTA..." on the test machine, 22 December 2026. So the
// room of both sides is put on the left while it is measured.
function howWideItsWordsWantToBe(box) {
    var now = box.currentStyle, left = now ? parseInt(now.paddingLeft, 10) || 0 : 0, right = now ? parseInt(now.paddingRight, 10) || 0 : 0;
    var kept, wide;

    if (right === 0) {
        return howWideThePageSays(box);
    }

    kept = { left: box.style.paddingLeft, right: box.style.paddingRight };
    box.style.paddingLeft = (left + right) + "px";
    box.style.paddingRight = "0";
    wide = howWideThePageSays(box);
    box.style.paddingLeft = kept.left;
    box.style.paddingRight = kept.right;

    return wide;
}

//
// Without the shadow under its words, which is two pixels past them: counted
// in, every name that just fitted was squeezed. See theRulesOfTheWordsShadow.
function howWideThePageSays(box) {
    var shade = box.getAttribute ? box.getAttribute("data-shade") : null, wide;

    if (typeof shade !== "string") {
        return box.scrollWidth;
    }

    box.removeAttribute("data-shade");
    wide = box.scrollWidth;
    box.setAttribute("data-shade", shade);

    return wide;
}

// The add-ons of one game, under it, and DEAD until the game is installed.
//
// Whether it is installed is a question for the machine the disc is in, and
// menu.js asks it: GOG writes what it installs into the registry, and the disc
// remembers the name it was registered under.
function showAddOnsOf(game) {
    var list = document.getElementById("addOns");
    var chain = theUpdateChain(game.addOns || []);
    var others = theOtherAddOns(game.addOns || []);
    var installed = isInstalled(game);

    // Dead before the game is installed, and all of them while one of them
    // is installing or a game is uninstalled: one at a time.
    var dead = anAddOnMayStart(installed, anAddOnHasToWait()) ? '' : ' dead';
    var names = [], says, html = "", i;

    // The patches are one button, since 2026-11-09: four patch buttons
    // asked the person holding the disc to know the order, and the order
    // is the menu's job. The chain runs by itself, oldest first.
    if (chain.length > 0) {
        html += '<a class="btn' + dead + '" href="#" onclick="runTheUpdate(); return false;">'
             + '<span id="theUpdate"></span></a>';
    }

    for (i = 0; i < others.length; i++) {
        html += '<a class="btn' + dead + '" href="#" onclick="runTheAddOn(' + i + '); return false;">'
             + '<span id="addOn' + i + '"></span></a>';
    }

    list.innerHTML = html;

    // Which buttons fitTheAddOns makes hold their words: these, and no
    // others, since an add-on that is gone has no button to fit.
    addOnButtons = [];

    if (chain.length > 0) {
        addOnButtons.push("theUpdate");
    }

    for (i = 0; i < others.length; i++) {
        addOnButtons.push("addOn" + i);
    }

    // Set as text afterwards, for the same reason the chooser does: the name
    // came from somebody else's file.
    if (chain.length > 0) {
        document.getElementById("theUpdate").innerText =
            shortEnoughForAButton(whatTheUpdateButtonSays(game.addOns || []), lettersAButtonHolds(DISC.look));
        rememberTheWholeName(document.getElementById("theUpdate"), whatTheUpdateButtonSays(game.addOns || []));
        document.getElementById("theUpdate").parentNode.title = whatTheUpdateChainIs(game.addOns || []);
    }

    for (i = 0; i < others.length; i++) {
        names.push(others[i].name);
    }

    says = whatTheAddOnButtonsSay(names, game.name);

    for (i = 0; i < others.length; i++) {
        // The one that is installing says so, as the game's own button does.
        document.getElementById("addOn" + i).innerText =
            addOnRunning !== null && addOnRunning.game === game && addOnRunning.which === i
            ? "Installing\u2026"
            : shortEnoughForAButton(says[i], lettersAButtonHolds(DISC.look));
        rememberTheWholeName(
            document.getElementById("addOn" + i),
            addOnRunning !== null && addOnRunning.game === game && addOnRunning.which === i ? null : says[i]);
        document.getElementById("addOn" + i).parentNode.title =
            others[i].patches ? whatThePatchesAre(others[i].patches) : others[i].name;
    }

    var buttons = (chain.length > 0 ? 1 : 0) + others.length;
    var line = buttons > 0 ? whatAnAddOnSays(installed, buttons) : "";
    document.getElementById("addOnNote").innerText = line;
    document.getElementById("addOnNote").style.display = line === "" ? "none" : "block";
}

