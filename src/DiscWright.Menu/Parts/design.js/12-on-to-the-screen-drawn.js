// ------------------------------------------- on to the screen, drawn

// A menu cut to its border's shape waits off the screen while it is cut, and
// came on to the screen straight after, before it had drawn anything: filmed
// on 11 December 2026 from a real DVD-R, the window sat there in its shape,
// white, for 0.4 seconds before the picture appeared. The first thing anybody
// saw of a disc. It now waits off the screen for every picture it shows, and
// a moment to draw them, and then comes on. Never longer than this, so a
// picture that never arrives cannot keep the menu away.
var WAITING_TO_BE_DRAWN = false;
var ON_THE_SCREEN_AT_THE_LATEST = 2000;
var A_MOMENT_TO_DRAW = 60;

// Whether a menu waiting to be drawn may come on to the screen: every picture
// it shows has arrived, or failed, or it has waited as long as it may.
function theMenuMayComeOn(waited, arrived, pictures) {
    return arrived >= pictures || waited >= ON_THE_SCREEN_AT_THE_LATEST;
}

// The address in a style's url(...), or null.
function theAddressInAStyle(style) {
    var found = /url\(\s*["']?([^"')]+)["']?\s*\)/.exec(String(style || ""));

    return found ? found[1] : null;
}

// Every picture the page shows as it is: the <img> elements, and every
// background a style gives an element, each once.
function thePicturesThePageShows() {
    var all = document.getElementsByTagName("*"), seen = {}, found = [], i, address;

    for (i = 0; i < all.length; i++) {
        address = all[i].tagName === "IMG"
            ? all[i].src
            : theAddressInAStyle(all[i].currentStyle ? all[i].currentStyle.backgroundImage : "");

        if (address && !seen[address]) {
            seen[address] = true;
            found.push(address);
        }
    }

    return found;
}

function comeOnTheScreenOnceDrawn() {
    if (!WAITING_TO_BE_DRAWN) {
        return;
    }

    var addresses = thePicturesThePageShows(), arrived = 0, began = new Date().getTime(), i, picture;

    function oneMore() {
        arrived++;
    }

    for (i = 0; i < addresses.length; i++) {
        picture = new Image();
        picture.onload = oneMore;
        picture.onerror = oneMore;
        picture.src = addresses[i];

        // Already there: a picture the browser has decoded says so at once and
        // may never call onload.
        if (picture.complete) {
            picture.onload = null;
            picture.onerror = null;
            arrived++;
        }
    }

    function look() {
        if (!theMenuMayComeOn(new Date().getTime() - began, arrived, addresses.length)) {
            window.setTimeout(look, 50);
            return;
        }

        window.setTimeout(function () {
            WAITING_TO_BE_DRAWN = false;
            putTheWindowInTheMiddle();
        }, A_MOMENT_TO_DRAW);
    }

    look();
}

