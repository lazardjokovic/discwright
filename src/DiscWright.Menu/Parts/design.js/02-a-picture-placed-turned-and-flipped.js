// A picture's box: as any box on the stage in its size, and free to hang off
// an edge so long as its middle stays on the menu, across and down. What
// hangs off is cut away by what holds the pictures, which is the size of
// the menu and shows nothing past its own edge: #pictures in the page.
//
// xniwo, 12 December 2026: a picture could not be put slightly off the
// menu, for a corner piece or something coming in from an edge. The owner
// agreed, for pictures only: a button half off the menu cannot be pressed.
//
// And it may be bigger than the menu, up to so many times: a wide picture
// that fills the menu keeps its shape and hangs off both sides, where one no
// wider than the menu was squeezed. MenuDesign.MostOfTheMenu.
var A_PICTURE_AT_MOST = 3;

function aPicturesBox(given) {
    var box = aBoxOnTheStage(given, 8, 8, null);

    if (!box) {
        return null;
    }

    box.width = aNumberWithin(given.width, 8, A_PICTURE_AT_MOST * STAGE_WIDE, 8);
    box.height = aNumberWithin(given.height, 8, A_PICTURE_AT_MOST * STAGE_HIGH, 8);
    box.left = aNumberWithin(given.left, -Math.floor(box.width / 2), STAGE_WIDE - Math.ceil(box.width / 2), 0);
    box.top = aNumberWithin(given.top, -Math.floor(box.height / 2), STAGE_HIGH - Math.ceil(box.height / 2), 0);
    return wearingWhatAPictureWore(box, given);
}

// What a picture wears besides its place, carried from one telling of it to
// another: how solid it is, in hundredths, how far it is turned, in degrees
// clockwise, and whether it is flipped across or down. Each said only when
// it is not as a picture comes, solid, upright and the way it was drawn, so
// a design nobody turned anything in is written as it always was.
//
// xniwo, 12 December 2026, asked for a picture to be turned, flipped and
// made see-through, and the owner for all three at once. Never quite
// nothing: a picture nobody can see cannot be found again to be chosen.
function wearingWhatAPictureWore(onto, from) {
    withTheRowsThatSay(theRowsOfAPicture(), onto, from);

    if (from.shownOn === "list" || from.shownOn === "games") { onto.shownOn = from.shownOn; }
    if (theGameAPictureIsFor(from) !== "") { onto.shownOn = "game"; onto.game = from.game; }

    return onto;
}

// The one game a picture is for, by the name the menu knows the game by, or
// nothing for a picture that is not for one. By its name and not its number:
// a game taken off or put higher in the list would hand its picture to
// another. And by the name it came with, which a game keeps however it is
// renamed. A tester, 26 December 2026: "I figured that's how you'd add
// banners/other pictures to each game separately".
var THE_LONGEST_NAME_OF_A_GAME = 300;

function theGameAPictureIsFor(picture) {
    return picture && picture.shownOn === "game" && typeof picture.game === "string" && /\S/.test(picture.game)
        && picture.game.length <= THE_LONGEST_NAME_OF_A_GAME ? picture.game : "";
}

// How far a picture is turned once it has been flipped as it is seen: the
// same amount the other way round. See edFlipPicture, which is in the page
// that arranges; here so that cscript can check the sum.
function aFlipTurnsItBack(turned) {
    return (360 - (((Number(turned) || 0) % 360) + 360) % 360) % 360;
}

// How a picture is turned and flipped, as the page's styles say it, or
// nothing for one that is neither. Flipped first and then turned, so that
// turning goes the same way round whichever way it is flipped.
function howAPictureIsTurned(picture) {
    var said = [];

    if (picture.turned) { said.push("rotate(" + picture.turned + "deg)"); }
    if (picture.flipAcross) { said.push("scaleX(-1)"); }
    if (picture.flipDown) { said.push("scaleY(-1)"); }

    return said.join(" ");
}

