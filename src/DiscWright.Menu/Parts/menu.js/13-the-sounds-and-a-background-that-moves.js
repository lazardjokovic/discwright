// ===========================================================================
// The menu's own sounds.
//
// One for going to another button, by the pointer or the arrow keys, and one
// for pressing one: xniwo, discwright#98, 30 November 2026, "add your own
// menu sound effects". Silent unless the disc carries one, the owner's
// choice, so every disc made before is as quiet as it was.
// ===========================================================================

// Whether something pressed is a button that does something: a link of the
// list, a small corner button, or the window's own minimise and close. A
// dead or busy one is not, and makes no sound, because nothing happens.
function isAButtonThatPresses(tagName, className, id) {
    var classes = " " + String(className || "") + " ";

    if (classes.indexOf(" dead ") >= 0 || classes.indexOf(" busy ") >= 0) {
        return false;
    }

    if (tagName === "A" && classes.indexOf(" btn ") >= 0) {
        return true;
    }

    return classes.indexOf(" corner ") >= 0 || id === "shut" || id === "tuck";
}

// Which picture of a moving background comes after this one, and how many
// times it has been round by then, or null when it has played as many times
// as its file says and stays on its last picture. A loop count of nought is
// for ever, as GIF and WebP both mean it.
function thePictureAfter(at, count, roundsDone, loops) {
    if (at + 1 < count) {
        return { at: at + 1, rounds: roundsDone };
    }

    if (loops > 0 && roundsDone + 1 >= loops) {
        return null;
    }

    return { at: 0, rounds: roundsDone + 1 };
}

// When the next picture of a moving background is due, and how long to wait
// for it, given when this one was due and how long it shows. Counted from
// when each was due rather than from when the last was drawn: measured on
// 5 December 2026, waiting the picture's own time after drawing it ran
// xniwo's 100 ms pictures at 109, a tenth slow. A menu that fell more than a
// second behind, a machine that stalled, starts counting again from now
// rather than racing through the pictures it missed.
function theNextPictureIsDue(now, due, shows) {
    if (!due || now - due > 1000) {
        due = now;
    }

    return { due: due + shows, wait: Math.max(10, due + shows - now) };
}

// How loud a player is to play, out of its 100: what the disc asks for when
// that is a whole number from 0 to 100, and what the menu always played at
// when it is anything else, or nothing, as on a disc made before there was a
// choice. xniwo, discwright#98, 8 December 2026: "Volume control for
// music/menu effects within settings".
function theVolume(asked, asItWas) {
    if (typeof asked !== "number" || isNaN(asked) || asked < 0 || asked > 100 || Math.floor(asked) !== asked) {
        return asItWas;
    }

    return asked;
}

// A player for one sound, ready and waiting, or null for none: no sound on
// the disc, or no Windows Media Player on the machine, which leaves the menu
// silent and everything else about it working.
//
// A player of its own for each sound, not the music's: a second Windows Media
// Player was measured under mshta on 1 December 2026 to start a short sound
// 15 milliseconds after it was asked, 40 the first time, and the music went
// on under it.
function aSoundPlayer(where, makeAPlayer, volume) {
    var player;

    if (!where || String(where).length === 0) {
        return null;
    }

    try {
        player = makeAPlayer();
        player.settings.autoStart = false;
        player.settings.volume = theVolume(volume, 80);
        player.URL = String(where);
        return player;
    } catch (noPlayer) {
        return null;
    }
}

// Plays a sound from its start, cutting short the one before: a held arrow
// is a sound for each button, not a queue of them. One that will not play is
// not worth a word.
function playASound(player) {
    if (!player) {
        return;
    }

    try {
        player.controls.stop();
        player.controls.currentPosition = 0;
        player.controls.play();
    } catch (wentWrong) {
    }
}

// Cuts a sound short, when the menu is asked to be quiet.
function stopASound(player) {
    if (!player) {
        return;
    }

    try {
        player.controls.stop();
    } catch (wentWrong) {
    }
}

