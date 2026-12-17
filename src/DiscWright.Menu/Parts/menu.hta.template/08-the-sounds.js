// ------------------------------------------------------------- the sounds
//
// Which press makes a sound, making a player and playing it are in menu.js
// (isAButtonThatPresses, aSoundPlayer, playASound), where cscript checks them.

var sounds = { move: null, press: null };

function loadTheSounds() {
    var make = function () { return new ActiveXObject("WMPlayer.OCX"); };

    sounds.move = aSoundPlayer(onTheDisc(theDisc(), DISC.moveSound), make, DISC.soundsVolume);
    sounds.press = aSoundPlayer(onTheDisc(theDisc(), DISC.pressSound), make, DISC.soundsVolume);

    // A disc with sounds and no music has something to turn off too.
    if (sounds.move || sounds.press) {
        document.getElementById("mute").style.display = "block";
    }
}

// One of the sounds, unless the menu has been asked to be quiet.
function sound(which) {
    if (!quiet) {
        playASound(which);
    }
}

// Anything pressed, by the mouse, by Enter, by Esc or by Tab and Enter: all
// of them are a click on the button itself. The sound is for a button, so it
// goes up from whatever inside it was pressed, the words of the big button
// being a span inside its link.
function aPressWasHeard(element) {
    while (element && element.tagName) {
        if (isAButtonThatPresses(element.tagName, element.className, element.id)) {
            sound(sounds.press);
            return;
        }

        element = element.parentNode;
    }
}

