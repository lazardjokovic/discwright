// What is different in a browser's tab, where the menu is in a frame of
// tab.html and not in a window of its own. After windows.js, whose answers
// about the window these take the place of.
(function () {
    "use strict";

    var around = window.parent, asBefore = window.resizeTo;

    function give(name, how) { Object.defineProperty(screen, name, { configurable: true, get: how }); }

    // The tab is all the screen there is for it, and the browser has done the
    // scaling before anything here is measured.
    ["width", "availWidth"].forEach(function (name) { give(name, function () { return around.innerWidth; }); });
    ["height", "availHeight"].forEach(function (name) { give(name, function () { return around.innerHeight; }); });
    give("deviceXDPI", function () { return 96; });

    window.resizeTo = function (wide, high) {
        if (around.asBigAs(wide, high)) {
            asBefore(wide, high);
            return;
        }

        // A page that has the whole tab stays as big as the tab, whatever it
        // asked for. It is told so as by a window that somebody made another
        // size, and fits itself to that.
        setTimeout(function () { window.dispatchEvent(new Event("resize")); }, 0);
    };

    // The browser's own box, which is in front of this tab and not behind it.
    window.alert = function (words) { around.alert(words); };
}());
