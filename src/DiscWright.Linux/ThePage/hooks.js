// What Linux does in its own way, after the page's own scripts, whose
// functions these take the place of.
(function () {
    "use strict";

    var ask = window.askDiscWrightHere, asBefore = window.asThePageAsksForAFile, tell = window.edTell;

    // A menu as it comes has no design, and brings none of these.
    if (asBefore) {
        window.asThePageAsksForAFile = function (name) { return window.whereThatFileIsHere(asBefore(name)); };
    }

    // A file box here hands over a name and no folder. So the desktop's own file
    // window is asked for, and the page waits for it as it does on Windows.
    function aFileChosen(endings) { return ask("chooseAFile", endings) || ""; }

    window.edTheFileChosen = aFileChosen;
    window.edAskForAPartsFile = function () { return aFileChosen(".json,.zip"); };
    window.edAskForAPicture = function () {
        var chosen = aFileChosen("image/png,image/jpeg,image/gif,image/bmp,image/webp");

        if (chosen && !/\.(png|jpe?g|gif|bmp|webp)$/i.test(chosen)) {
            alert("That is not a picture this menu can show. A PNG, a JPEG, a GIF, a BMP or a WebP.");
            return "";
        }

        if (chosen && window.aFileOfTheDesign(chosen, true) === "") {
            alert("That file's name has a character in it a menu cannot carry. Rename it and choose it again.");
            return "";
        }

        return chosen;
    };

    // Said as somebody here knows the place.
    window.edTell = tell && function (words, bad) {
        tell(String(words).replace(/\\\\linux(\\[^<>"]*)/gi, function (all, path) { return path.split("\\").join("/"); }), bad);
    };

    window.tuckAway = function () { ask("putAway"); };
}());
