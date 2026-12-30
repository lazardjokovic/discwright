// A set whose discs are not all fed through one drive: the page's part.
//
// What decides and every word is in menu.js under the same name. What is
// here keeps the looks going, and turns the page to the disc that is found:
// WHERE is moved to it, which to all the rest of the page is a disc swapped.

// Where the menu itself was opened from, whichever disc is being read now.
function theSetsHome() {
    return theDiscIsAbove(document.URL);
}

// The set told what is beside it, once, as it is loaded.
function whatIsHereOfTheSet(set) {
    set.alsoHere = [];
    set.elsewhere = [];
    set.look = null;
    set.homesDisc = set.discIn;

    try {
        set.alsoHere = theDiscsThatAreHere(
            set.rows, set.discIn,
            sizeOfManyUnder(new ActiveXObject("Scripting.FileSystemObject"), theSetsHome(), set.rows));
    } catch (cannotLook) {
    }

    return set;
}

// A look at the other places begins, unless one is still out.
function lookElsewhereToo() {
    var places;

    if (!theOtherLookIsIn()) {
        return;
    }

    places = otherPlacesToLook(theSetsHome());
    SET.elsewhere = places.length ? SET.elsewhere : [];
    SET.look = places.length ? lookInThosePlaces(places) : null;
}

// Whether nothing is out any more, with what came back kept.
function theOtherLookIsIn() {
    if (SET.look && jobIsDone(SET.look.job)) {
        SET.elsewhere = whatThoseLooksFound(SET.look, SET.id);
        SET.look = null;
    }

    return !SET.look;
}

// Whether to go on without the other places: they have answered, or one of
// them has had five seconds and is not going to be waited for.
function theOtherPlacesHaveHadTheirTime() {
    return theOtherLookIsIn() || (new Date()).getTime() - SET.look.since > 5000;
}

// Turns to the disc to read: the wanted one wherever it is, or whatever is
// at home. Hands back its number. own is the disc a look found at home.
function turnToTheDisc(own, wanted) {
    var to;

    theOtherLookIsIn();
    to = whichDiscToRead(wanted, own, own === SET.homesDisc ? SET.alsoHere : [], SET.elsewhere);
    WHERE = to.root || theSetsHome();

    return to.number;
}

// The disc of those that can be read next without anybody doing anything,
// or 0, by the last looks.
function theDiscAtHand(wanted) {
    var to;

    theOtherLookIsIn();
    to = whichDiscToRead(wanted, SET.homesDisc, SET.alsoHere, SET.elsewhere);

    return isOneOf(wanted, to.number) && (to.root || SET.alsoHere.length) ? to.number : 0;
}

// Whether every disc a game still wants is here, more than the one in the
// drive among them: then none is going to be asked for.
function noDiscWillBeAskedFor(need) {
    var others = 0, i;

    for (i = 0; i < need.length; i++) {
        if (need[i] !== SET.discIn) {
            others++;

            if (!theDiscAtHand([need[i]])) {
                return false;
            }
        }
    }

    return others > 0;
}

// Whether all of those discs' files are under the menu's own top, and that is
// where the page is.
function theyAreAllAtHome(discs) {
    var i;

    for (i = 0; i < discs.length; i++) {
        if (!isOneOf(SET.alsoHere, discs[i])) {
            return false;
        }
    }

    return theDisc() === theSetsHome();
}

// Something a button opens is on another disc. Looked for in the other
// places first, and the button pressed again by itself once the page is
// turned to it. Said, as it always was, when it is not in any of them, or
// when that disc is where the page already is and the thing is not on it.
function findItOrSay(words, discs, again) {
    var game = showing;

    if (SET.finding) {
        return;
    }

    function ask() {
        var i;

        if (!theOtherPlacesHaveHadTheirTime()) {
            window.setTimeout(ask, 300);
            return;
        }

        SET.finding = false;

        if (showing !== game || restoring.busy) {
            return;
        }

        for (i = 0; i < SET.elsewhere.length; i++) {
            if (isOneOf(discs, SET.elsewhere[i].number) && SET.elsewhere[i].root !== WHERE) {
                WHERE = SET.elsewhere[i].root;
                theDiscInIs(SET.elsewhere[i].number);
                again();
                return;
            }
        }

        alert(words);
    }

    SET.finding = true;
    lookElsewhereToo();
    ask();
}
