// How many letters a name keeps before shortEnoughForAButton cuts it: 26 on
// a button 196 wide, which is the menu as it always was, and as many more or
// fewer as the column chosen makes it wider or narrower. Since 2.0.7, xniwo,
// discwright#98, 26 November 2026, where the column's width became a choice.
// No width, or one no menu could have, is the 26 it always was: the number
// is this program's own, and a page somebody edited still cuts a name
// somewhere.
//
// Any width a menu could have is taken at its word, from the 80 of the
// narrowest list to the 760 of the menu itself. Only the column's own steps
// were, 150 to 300, until a design could make a panel or a list any width.
// Seen on 7 December 2026 with a list 380 wide: "EMBERFALL REMASTERED..." on
// a button with more than half of it empty, under game names twice as long
// written out whole.
function lettersAButtonHolds(look) {
    var wide = look ? Number(look.buttonWidth) : NaN;

    return wide >= 80 && wide <= 760 ? Math.floor(26 * wide / 196) : 26;
}

// A name short enough to sit on a button.
//
// An add-on is named after the file it came from, and a GOG installer's name
// carries its version and its build number: "Grim Fandango Remastered
// Soundtrack 2.0.0.9 (31045)" is fifty characters for a button that is one of
// three. Cut, the buttons are the same size and the list reads as a list.
//
// Cut at a word where there is one, because a name chopped mid-word looks
// like a fault rather than a choice.
function shortEnoughForAButton(name, room) {
    var text = String(name || "");
    var most = room || 26;
    var cut;

    if (text.length <= most) {
        return text;
    }

    cut = text.substring(0, most);

    // Back to the last space, unless that throws most of it away.
    if (cut.lastIndexOf(" ") > most / 2) {
        cut = cut.substring(0, cut.lastIndexOf(" "));
    }

    // Trailing punctuation before an ellipsis reads as a typo.
    while (cut.length > 0 && " .,-(".indexOf(cut.charAt(cut.length - 1)) >= 0) {
        cut = cut.substring(0, cut.length - 1);
    }

    return cut + "...";
}

// ------------------------------------------- a name too long for its button
//
// The owner, 9 December 2026: "if game name is to long maybe it should
// start moving on hover". A name too long for its button is drawn closer,
// and what still does not fit is cut: by the button's dots for a game, by
// shortEnoughForAButton for an add-on. On the button the pointer or the keys
// are on, the whole name now runs along the button and back, so all of it
// can be read. Everywhere else it is cut as it was, and a name that fits
// never moves.

// Since 31 December 2026 a name goes on as many lines first as its button is
// high enough for, two on the button the menu comes with and three on a
// taller one, and runs only when it does not fit there either. ShaMana999,
// discussion 352, the day before: "I love having the full names of games, but
// they often don't really fit well. It would be good if it allowed multiple
// rows." The button stays as high as every other, because some looks draw it
// as a picture of that size.
var MOST_LINES_OF_A_NAME = 3;

// How high each of so many lines is, and what is left clear over the first,
// on a button so high inside its border and with letters so large. Nothing
// when they do not fit it. Three lines need a little air as well: from edge to
// edge of the button the menu comes with, they read as a smudge.
function theLinesOfAName(high, letters, lines) {
    var line = Math.ceil(letters * 1.2);

    return letters > 0 && lines * line + (lines > 2 ? 4 : 0) <= high ? { line: line, above: Math.floor((high - lines * line) / 2) } : null;
}

// Still at its start a moment, so the start can be read; along at a reading
// pace until its end shows; still there a little longer; then back to the
// start to go round again.
var A_NAME_RESTS_FIRST = 900;
var A_NAME_RESTS_AT_ITS_END = 1500;
var A_NAME_RUNS_PIXELS_A_SECOND = 40;

// How often a running name is moved on, in milliseconds.
var A_NAME_IS_MOVED_EVERY = 40;

// The room left after a name's end once it has run, so its last letter is
// not against the button's edge.
var A_NAME_ENDS_CLEAR_BY = 10;

// How far a name has run, in whole pixels, so many milliseconds after it
// began, when it has so far to run.
function howFarANameHasRun(ms, far) {
    var running, round, at;

    if (!(far > 0) || !(ms > 0)) {
        return 0;
    }

    running = far / A_NAME_RUNS_PIXELS_A_SECOND * 1000;
    round = A_NAME_RESTS_FIRST + running + A_NAME_RESTS_AT_ITS_END;
    at = ms % round;

    if (at < A_NAME_RESTS_FIRST) {
        return 0;
    }

    if (at < A_NAME_RESTS_FIRST + running) {
        return Math.round((at - A_NAME_RESTS_FIRST) / 1000 * A_NAME_RUNS_PIXELS_A_SECOND);
    }

    return far;
}

// How far a name has to run for its end to show, with room after it, or
// nothing when it fits: the name is wide, and its box shows room of it.
// Two pixels over is a name that fits: the dots of a cut name are wider
// than that, and nobody reads a run of two pixels.
function howFarANameMustRun(wide, room) {
    var over = Math.ceil(wide - room);

    return over > 2 ? over + A_NAME_ENDS_CLEAR_BY : 0;
}

// Whether an element's words are a name that may run: a game's on the
// list, an add-on's, a program's Play asks about, or the patches' one button. Nothing else on a button
// is a name, and the words of the big button are fitted another way.
function isANameThatMayRun(id) {
    return /^(gameRow\d+|addOn\d+|program\d+|theUpdate)$/.test(String(id || ""));
}

// The words that run: the whole name, when the button shows it cut and
// nothing has been written over the cut since.
function whatARunningNameSays(shows, cut, whole) {
    return whole && cut === shows ? whole : shows;
}

// Written on a name that was cut to fit its button: the whole of it, and
// what it was cut to, so the whole can run and the cut come back. A name
// shown whole, or a button saying something else for the moment, has
// neither.
function rememberTheWholeName(words, whole) {
    if (!words) {
        return;
    }

    if (whole && words.innerText !== whole) {
        words.setAttribute("data-whole", whole);
        words.setAttribute("data-cut", words.innerText);
    } else {
        words.removeAttribute("data-whole");
        words.removeAttribute("data-cut");
    }
}

// What runs a name along its button. One at a time: starting on one button
// puts the last one back first. every(does, ms) repeats does and gives
// something stopEvery stops; now() is the time in milliseconds; and
// measure(words) says how wide a name is and how wide the box it is in, as
// { wide, room }. Handed in, so the page gives it the window's and its
// box's own, and cscript a clock and a ruler of its own.
//
// The name runs in a box of its own, as wide as the inside of its button
// and cutting off what it does not show, so its start goes out of sight
// where every name on the list starts. Seen on the test machine on 9
// December 2026: run along the button itself, a name went right up to the
// button's left edge and stopped ten pixels short of its right one.
//
// Measured in that box too. Without it, on a button that cuts with its
// dots, a name says it is only as wide as what shows: seen in the real menu
// the same day, a name 256 wide answered 169, and never ran.
//
// It puts everything back as it was when it stops, and stops by itself
// when its button goes, or when somebody else writes on the button: a name
// running when the screen was drawn again would otherwise put back words
// from before.
//
// The pointer starts it again at every pixel it moves on its button, so a
// name found to fit is not measured again while the button still shows it:
// an add-on's whole name would otherwise be written in and taken out again
// under the pointer at every pixel.
function aNameRunner(every, stopEvery, now, measure) {
    var on = null, fits = null;

    function theNameOn(button) {
        var all = button && button.getElementsByTagName ? button.getElementsByTagName("span") : null;

        return all && all.length > 0 && isANameThatMayRun(all[0].id) ? all[0] : null;
    }

    // Top, so its words sit on the line where they sat: a box that cuts
    // what it holds otherwise stands on the line by its bottom edge.
    function boxedIn(words, boxed) {
        words.style.display = boxed ? "inline-block" : "";
        words.style.width = boxed ? "100%" : "";
        words.style.overflow = boxed ? "hidden" : "";
        words.style.verticalAlign = boxed ? "top" : "";
        words.style.textIndent = "";
    }

    function stop() {
        var was = on;

        fits = null;

        if (!was) {
            return;
        }

        on = null;
        stopEvery(was.timer);
        boxedIn(was.words, false);

        if (was.says !== was.shows && was.words.innerText === was.says) {
            was.words.innerText = was.shows;
        }
    }

    function moveOn() {
        if (!on) {
            return;
        }

        if (!(on.button.offsetWidth > 0) || on.words.innerText !== on.says) {
            stop();
            return;
        }

        on.words.style.textIndent = -howFarANameHasRun(now() - on.began, on.far) + "px";
    }

    function start(button) {
        var words, shows, says, size, far;

        if (on && on.button === button) {
            return;
        }

        if (fits && fits.button === button && fits.words.innerText === fits.shows) {
            return;
        }

        stop();
        words = theNameOn(button);

        if (!words || !(button.offsetWidth > 0)) {
            return;
        }

        shows = words.innerText;
        says = whatARunningNameSays(shows, words.getAttribute("data-cut"), words.getAttribute("data-whole"));

        if (says !== shows) {
            words.innerText = says;
        }

        boxedIn(words, true);
        size = measure(words);
        far = howFarANameMustRun(size.wide, size.room);

        if (!(far > 0)) {
            boxedIn(words, false);

            if (says !== shows) {
                words.innerText = shows;
            }

            fits = { button: button, words: words, shows: shows };
            return;
        }

        on = { button: button, words: words, shows: shows, says: says, far: far, began: now(), timer: null };
        on.timer = every(moveOn, A_NAME_IS_MOVED_EVERY);
    }

    return {
        start: start,
        stop: stop,
        moveOn: moveOn,
        running: function () { return on ? on.button : null; }
    };
}

// The most lines a heading takes before it is cut. Found on the test machine
// on 21 December 2026: a game named with 400 letters headed the menu of a
// disc of one and filled the panel, and Install was pushed out of sight.
var MOST_LINES_OF_A_HEADING = 3;

// A heading kept to MOST_LINES_OF_A_HEADING lines: what does not fit is cut
// and ends in an ellipsis, and the whole of it is said under the pointer.
// The whole is kept on the heading too, so fitting it again after the
// window changes starts from all of it. tallIs(heading) says how tall the
// heading is drawn as it stands: the page's own offsetHeight, or a ruler of
// cscript's. A heading not drawn at all, on a screen not shown, is tall 0
// and left whole, to be fitted when it is shown.
function keepAHeadingShort(heading, whole, tallIs) {
    if (!heading) {
        return;
    }

    whole = String(whole === null || whole === undefined ? "" : whole);
    heading.setAttribute("data-whole", whole);
    heading.title = "";
    heading.innerText = "X";
    var aLine = tallIs(heading);
    heading.innerText = whole;

    if (!(aLine > 0) || whole === "") {
        return;
    }

    var most = aLine * MOST_LINES_OF_A_HEADING + aLine / 2;

    if (tallIs(heading) <= most) {
        return;
    }

    // As many letters as still fit, found by halving.
    var ends = String.fromCharCode(8230);
    var fits = 0;
    var tooMany = whole.length;

    while (tooMany - fits > 1) {
        var trying = Math.floor((fits + tooMany) / 2);
        heading.innerText = aHeadingCut(whole, trying) + ends;

        if (tallIs(heading) <= most) {
            fits = trying;
        } else {
            tooMany = trying;
        }
    }

    heading.innerText = aHeadingCut(whole, fits) + ends;
    heading.title = whole;
}

// The first so many letters of a heading, not through the middle of a
// character written as a pair, and with no space left before the ellipsis.
function aHeadingCut(whole, letters) {
    var keep = letters;

    if (keep > 0 && keep < whole.length) {
        var last = whole.charCodeAt(keep - 1);

        if (last >= 0xD800 && last <= 0xDBFF) {
            keep = keep - 1;
        }
    }

    return whole.substring(0, keep).replace(/\s+$/, "");
}
