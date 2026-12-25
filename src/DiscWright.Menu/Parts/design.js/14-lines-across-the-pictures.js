// ------------------------------------------- lines across the pictures
//
// Fine dark lines across the background, the border and the pictures, as on
// an old screen. xniwo, discwright#98, 25 December 2026: "A scanline option
// could then be used for the menu background and images (affects all menus,
// perhaps not for text, or button / vector elements ...) to make up for image
// quality. A slider option for scanline strength could work with larger
// menus." So they are over what is a picture and under what is read or
// pressed: the panel, the buttons, and a picture on top, which may have
// see-through parts with the buttons in them.

// How far apart they are, in the screen's own pixels: two of the menu's own,
// whole, since a line between two pixels is a grey smear, and every third one
// another grey. Never one, which has no room for a line and a gap.
function howFarApartTheLinesAre(size) {
    return Math.max(2, Math.min(A_LINE_AND_A_GAP.length + 1, Math.round(2 * size)));
}

// A line and the gap after it, 2 to 8 pixels high, as pictures to repeat:
// black, darkest in the middle and softer towards the gap, so a wide one is
// no hard stripe. Each covers half of what is under it, taken together, so a
// menu is as bright at every size. In here rather than as files, because this
// engine has no gradients to draw them by and a disc without lines needs
// none. A test reads them back.
var A_LINE_AND_A_GAP = [
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAQCAQAAADdCbXSAAAAGUlEQVR42mNgoBj8pxCOumDUBaMuGCQuAAA5e/8BxsU4UwAAAABJRU5ErkJggg==",
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAPCAQAAAAviQWcAAAAGklEQVR42mNgoBjspxBSbsCoF0a9MOoFEAQA/Hjuwd6q1NsAAAAASUVORK5CYII=",
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAQCAQAAADdCbXSAAAAH0lEQVR42mNgoBjUUwgZ/lMIGRoohKNhMBoGo2EAhgAY+/8BNl6K6AAAAABJRU5ErkJggg==",
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAPCAQAAAAviQWcAAAAIElEQVR42mNgoBhEUAgZnlMIKTeAYi+MBuJoIA6GQAQA38fvQcOQ87kAAAAASUVORK5CYII=",
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAMCAQAAACpHXcyAAAAIUlEQVR42mNgoBg4UAgZ9lMIGf5TCCl3AcVhMBoLAx8LAMbiv0GaKmJ4AAAAAElFTkSuQmCC",
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAOCAQAAADk1dY5AAAAJElEQVR42mNgoBgYUAgZ5lAIGT5RCCk3gGIvUByIo9E4DKIRALMP3wHkQsfDAAAAAElFTkSuQmCC",
    "iVBORw0KGgoAAAANSUhEUgAAACAAAAAQCAQAAADdCbXSAAAAKklEQVR42mNgoBioUggZ6imEDLcohAz/KYSUu6CBQkh5LIymg9F0wKAKABj7/wEYtQV/AAAAAElFTkSuQmCC"
];

// How big the stage is drawn now, which only the page knows: a disc's menu
// has it from the screen, and the page that arranges from its zoom.
var THE_STAGE_IS_DRAWN_AT = 1;

function theLinesFollow(size) {
    THE_STAGE_IS_DRAWN_AT = size;
    drawTheLines();
}

// The lines, on the stage and as big as it, but drawn small again by as much
// as the stage is drawn big: a pixel of them is a pixel of the screen, or
// they would come out thick and thin by turns. They are in a box as big as
// the menu that cuts them off, because this engine goes by how big they are
// before they are drawn small when it reckons how far a page can slide.
// Made when a design first has them, so a menu without has nothing of them.
function drawTheLines() {
    var size = THE_STAGE_IS_DRAWN_AT, lines = document.getElementById("lines"), strength = DESIGN ? DESIGN.scanlines : 0, drawn;

    if (!lines && strength > 0) {
        lines = document.createElement("div");
        lines.id = "lines";
        lines.style.position = "absolute";
        lines.style.left = "0px";
        lines.style.top = "0px";
        lines.style.width = STAGE_WIDE + "px";
        lines.style.height = STAGE_HIGH + "px";
        lines.style.overflow = "hidden";
        lines.appendChild(document.createElement("div"));
        lines.firstChild.style.msTransformOrigin = "0 0";
        document.getElementById("stage").insertBefore(lines, document.getElementById("picturesOnTop"));
    }

    if (!lines) {
        return;
    }

    lines.style.display = strength > 0 ? "block" : "none";
    lines.style.opacity = String(strength / 100);

    drawn = lines.firstChild.style;
    drawn.width = Math.ceil(STAGE_WIDE * size) + "px";
    drawn.height = Math.ceil(STAGE_HIGH * size) + "px";
    drawn.msTransform = size === 1 ? "" : "scale(" + 1 / size + ")";
    drawn.backgroundImage = "url(data:image/png;base64," + A_LINE_AND_A_GAP[howFarApartTheLinesAre(size) - 2] + ")";
}
