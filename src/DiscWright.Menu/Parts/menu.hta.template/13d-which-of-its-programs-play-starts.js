// Which of its programs Play starts, asked: the page's part.
//
// The page every question is asked on, with a button for each program where
// Install and Change folder are otherwise. What is asked about and every
// word is in menu.js under the same name.
var choosing = {
    asking: false,      // the page on screen is this one's
    game: null,         // whose programs
    dir: "",            // the folder it is in
    asWas: null,        // what Play starts when nothing is asked
    programs: [],       // theProgramsOfTheCopy's answer
    from: 0,            // the first of them on the page
    many: 0             // and how many, with More when that is not all
};

// Play, pressed: whether it asks first. asWas is what it would have started.
function playAsksWhichProgram(game, where, asWas) {
    var programs = whyNothingRuns() ? [] : theProgramsOfTheCopy(where);

    if (programs.length === 0) {
        return false;
    }

    choosing.asking = true;
    choosing.game = game;
    choosing.dir = where.dir;
    choosing.asWas = asWas;
    choosing.programs = programs;
    choosing.from = 0;
    drawWhichProgram();

    return true;
}

function drawWhichProgram() {
    choosing.many = howManyProgramsAreShown(choosing.programs.length, choosing.from, function (many) {
        var page = document.getElementById("whereScreen"), panel = document.getElementById("panel");

        drawSoManyPrograms(many);

        // makeRoomForWhatIsAsked has given the panel what the window has.
        return !(panel.offsetTop + page.offsetTop + page.offsetHeight > WINDOW_HIGH_OF_A_MENU - 14);
    });

    drawSoManyPrograms(choosing.many);
}

function drawSoManyPrograms(many) {
    var rows = "", all = choosing.programs.length, at, button;

    for (at = choosing.from; at < choosing.from + many; at++) {
        rows += "<a class=\"btn" + (at === 0 ? " next" : "") + "\" href=\"#\" onclick=\"playThisProgram(" + at
            + "); return false;\"><span id=\"program" + at + "\"></span></a>";
    }

    if (many < all) {
        rows += "<a class=\"btn\" id=\"morePrograms\" href=\"#\" onclick=\"moreProgramsOfIt(); return false;\">More...</a>";
    }

    document.getElementById("whichOnes").innerHTML = rows;
    document.getElementById("whichOnes").style.display = "block";
    document.getElementById("whereGo").style.display = "none";
    document.getElementById("whereChange").style.display = "none";

    for (at = choosing.from; at < choosing.from + many; at++) {
        document.getElementById("program" + at).innerText = choosing.programs[at].name;
    }

    drawWhereAGameGoes(choosing.game, {
        headline: "Play", says: whichProgramSays(choosing.game.name, choosing.programs), go: "", note: "", short: false
    });

    for (at = choosing.from; at < choosing.from + many; at++) {
        button = document.getElementById("program" + at).parentNode;
        button.title = choosing.programs[at].name;
        fitTheWordsOf(button);
        onTwoLinesWhenItDoesNotFit(button);
    }
}

// More, pressed.
function moreProgramsOfIt() {
    choosing.from = theNextProgramsFrom(choosing.programs.length, choosing.from, choosing.many);
    drawWhichProgram();
}

// The button stays as high as every other, because some looks draw it as a
// picture of that size, and the words get smaller.
function onTwoLinesWhenItDoesNotFit(button) {
    var how = howWideItsWordsWantToBe(button) > button.clientWidth ? theTwoLinesOfAButton(button.clientHeight) : null;

    if (how) {
        button.style.whiteSpace = "normal";
        button.style.wordWrap = "break-word";
        button.style.letterSpacing = "0";
        button.style.lineHeight = how.line + "px";
        button.style.fontSize = how.size + "px";
        button.style.paddingTop = how.above + "px";
    }
}

// Back to the game's own screen, as it was.
function hideWhichProgram() {
    choosing.asking = false;
    document.getElementById("whichOnes").style.display = "none";
    document.getElementById("whichOnes").innerHTML = "";
    document.getElementById("whereGo").style.display = "";
    document.getElementById("whereChange").style.display = "";
    putAwayWhatWasAsked();
    document.getElementById("gameScreen").style.display = "block";
    document.getElementById("stillWanted").style.display = "block";
    fitThePanel();
}

// One of them, pressed: started, and the menu gets out of its way as it
// does after Play. The one Play always started is started as it always was.
function playThisProgram(at) {
    var program = choosing.programs[at], run, wrong;

    if (!choosing.asking || !program) {
        return;
    }

    run = theGamesFolder(choosing.dir, program.run);

    if (program.first && run.toLowerCase() === String(choosing.asWas.run).toLowerCase()) {
        wrong = startIt(choosing.asWas.run, choosing.asWas.from, choosing.asWas.args);
    } else {
        wrong = startIt(run, whereAProgramStarts(choosing.dir, program), program.args);
    }

    hideWhichProgram();

    if (wrong) {
        alert(wrong);
        return;
    }

    window.close();
}
