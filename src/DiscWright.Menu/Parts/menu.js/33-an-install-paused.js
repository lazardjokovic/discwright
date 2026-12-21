
// ===========================================================================
// An install paused, and carried on.
//
// The owner, on 18 December 2026: pause and resume. A game on several discs
// is at work for a long time, and whoever is installing it may want the
// drive, or the PC, for something else in the middle.
//
// What is paused is the reading of the discs, which is most of that time.
// A copy could be stopped since 2.0.6, and what was copied stayed, so Install
// carried on from it. Since the set is installed as one thing that is a
// pause, and it is called one: Pause under the bar, the bar left standing
// where it was, and Resume on the button, which asks nothing again. The file
// that was being read when Pause was pressed is read again from its start,
// so the bar waits a moment before it moves on.
//
// GOG's installer, the last part of the bar, is not paused. Measured on the
// test machine the same day with Hollow Knight: frozen from outside for 45
// seconds it read nothing, carried on when it was let go, and left the same
// game, 1,800 files and 5,268,582,263 bytes. But the menu cannot freeze it.
// The installer runs as administrator once Windows has asked, the menu does
// not, and Windows refused the menu's own try with "Access is denied". So
// there is no Pause while the installer runs, rather than one that asks
// Windows' question a second time.
// ===========================================================================

// What the big button says on a set that was paused.
var A_PAUSED_SET_SAYS_ON_ITS_BUTTON = "Resume";

// Whether the set on screen is paused: at work as one thing for the game on
// screen, stopped by hand, not at work again, and the game not installed in
// the meantime.
function aSetIsPausedAsOne(asOneIsOn, itsGameIsOnScreen, stoppedByHand, busy, installed) {
    return !!(asOneIsOn && itsGameIsOnScreen && stoppedByHand && !busy && !installed);
}

// What the small button under the bar says while a disc is read: Pause for
// a set installed as one thing, and Stop, as it always said, for a copy
// that is only a copy. ending is from the press until the copy has ended.
function whatStoppingACopyIsCalled(asOne, ending) {
    if (!asOne) {
        return "Stop";
    }

    return ending ? "Pausing\u2026" : "Pause";
}

// How the small button under the bar stands, as {shown, live}. copying is
// whether a disc is being read now, asOneBusy whether a set installed as
// one thing is at work, ending from the press until the copy has ended.
//
// It used to be there only while a disc was read. Seen on 20 December 2026
// with a set whose discs read in seconds: the pointer was on its way to
// Pause when the disc ended, the button went, Exit moved up into its place
// and took the press, and the menu closed in the middle of an install. So
// while a set installs as one thing the button keeps its place, greyed
// when there is nothing to pause, and Exit stays where it was.
//
// And while it is paused, the same, for the same reason. Seen on the
// owner's PC the same morning: Pause pressed, the button went, and Exit
// was under the pointer where Pause had been. A second press there, which
// is what a hand does when the first seemed to do nothing, closes the menu.
function howTheSmallButtonStands(copying, asOneBusy, ending, paused) {
    return { shown: !!(copying || asOneBusy || paused), live: !!(copying && !ending) };
}

// The line under a paused set's bar.
function whatAPausedSetSays(percent) {
    return "Paused" + (percent > 0 ? " at " + percent + "%" : "") + ". Resume carries on from there.";
}
