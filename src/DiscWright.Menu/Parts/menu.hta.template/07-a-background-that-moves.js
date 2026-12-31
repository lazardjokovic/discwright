// --------------------------------------------------- a background that moves
//
// The owner, 5 December 2026: an animated WebP or GIF chosen as the background
// moves on the disc. Its pictures are JPEGs beside this page, and the stage
// wears each in turn for as long as the file said. The still background is
// what the stage wears until every picture has loaded, which from a CD can
// take a second or two, and for good if one will not load. Not an animated
// GIF of its own: that would cost the picture its colours, and Esc, the key
// for going back, stops every GIF on a page in this engine. Which picture
// comes next is thePictureAfter in menu.js, where cscript checks it.

var backdrop = { pictures: [], loaded: 0, failed: false, at: 0, rounds: 0, due: 0 };

// The background drawn at a size and a place on the stage, as design.js
// worked them out for a page that arranges and for Try it beside it: see
// whereTheBackgroundSits and TheBackgroundWhole. Here, with the rest of what
// the stage wears, and not in what draws a design: the size and the place of
// the picture only, never which picture, so a moving one goes on moving. A
// disc's background is cropped when it is built, and nothing calls this.
function frameTheBackground(at) {
    var stage = document.getElementById("stage");

    if (!stage || !at) {
        return;
    }

    // Turned, a picture cannot be what the stage itself wears: it is on a
    // sheet under everything on the stage, which is what is turned.
    turnTheBackground(stage, at);

    if (at.turned) {
        return;
    }

    stage.style.backgroundSize = Math.round(at.width) + "px " + Math.round(at.height) + "px";
    stage.style.backgroundPosition = Math.round(at.left) + "px " + Math.round(at.top) + "px";
}

// The sheet a turned background is on, made the first time one is turned and
// hidden for one that is not. What the stage wears stays there, drawn at no
// size, so everything that asks the stage for its picture still finds it.
function turnTheBackground(stage, at) {
    var sheet = document.getElementById("turnedUnder"), own;

    if (!at.turned) {
        if (sheet) { sheet.style.display = "none"; }
        return;
    }

    if (!sheet) {
        sheet = document.createElement("div");
        sheet.id = "turnedUnder";
        sheet.style.position = "absolute";
        sheet.style.left = "0px";
        sheet.style.top = "0px";
        sheet.style.width = "760px";
        sheet.style.height = "480px";
        sheet.style.overflow = "hidden";
        sheet.appendChild(document.createElement("div"));
        sheet.firstChild.style.position = "absolute";
        sheet.firstChild.style.backgroundRepeat = "no-repeat";
        stage.insertBefore(sheet, stage.firstChild);
    }

    own = sheet.firstChild.style;
    own.left = (760 - at.room.wide) / 2 + "px";
    own.top = (480 - at.room.high) / 2 + "px";
    own.width = at.room.wide + "px";
    own.height = at.room.high + "px";
    own.backgroundSize = at.width + "px " + at.height + "px";
    own.backgroundPosition = at.left + "px " + at.top + "px";
    own.msTransform = own.transform = "rotate(" + at.turned + "deg)";
    sheet.style.display = "block";
    stage.style.backgroundSize = "0px 0px";
    theSheetWearsWhatTheStageDoes();
}

function theSheetWearsWhatTheStageDoes() {
    var sheet = document.getElementById("turnedUnder"), stage = document.getElementById("stage"), wears;

    if (!sheet || sheet.style.display === "none") {
        return;
    }

    wears = stage.currentStyle.backgroundImage;

    if (sheet.firstChild.style.backgroundImage !== wears) {
        sheet.firstChild.style.backgroundImage = wears;
    }
}

function startTheBackground() {
    var names = DISC.backdropPictures;

    if (!names || names.length < 2 || names.length !== DISC.backdropTimes.length) {
        return;
    }

    loadTheNextBackdropPicture();
}

// One after another, each asked for once the last has arrived. All at once,
// the drive is sent back and forth between them: measured on 6 December 2026
// from a freshly inserted CD-R, 64 pictures asked for together took 8.7
// seconds where the disc's own check read the whole folder in about 2.
function loadTheNextBackdropPicture() {
    var names = DISC.backdropPictures, picture;

    if (backdrop.failed) {
        return;
    }

    if (backdrop.pictures.length === names.length) {
        showTheBackdropPicture(0);
        return;
    }

    picture = new Image();
    picture.onload = function () { backdrop.loaded++; loadTheNextBackdropPicture(); };
    picture.onerror = function () { backdrop.failed = true; };
    backdrop.pictures.push(picture);
    picture.src = names[backdrop.pictures.length - 1];
}

function theStageIsToWear(picture) {
    document.getElementById("stage").style.backgroundImage = picture === "" ? "" : "url(\"" + picture + "\")";
    theSheetWearsWhatTheStageDoes();
}

// A picture of the background as it is to be worn: itself, or while a menu is
// arranged and in Try it, itself made brighter, paler or softer. "" while that
// is being made, and then() when it is. A disc's are made so already.
function howThisPictureIsWorn(address, then) {
    return DESIGNED ? whatTheBackgroundWears(address, then) : address;
}

// The background worn as the design says, whenever a design is worn again,
// and its own picture back when nothing is asked of it any more.
var theBackgroundIsWornChanged = false;

function wearTheBackgroundAsItIsChanged(changed) {
    var stage = document.getElementById("stage"), turns = backdrop.due > 0, worn = stage ? stage.style.backgroundImage : "", address, wears;

    if (!stage || (!changed && !theBackgroundIsWornChanged)) {
        return;
    }

    if (turns) {
        address = DISC.backdropPictures[backdrop.at];
    } else {
        // Its own is what the page's styles give it.
        stage.style.backgroundImage = "";
        address = DESIGNED ? theAddressInAStyle(stage.currentStyle.backgroundImage) : "";
        stage.style.backgroundImage = worn;
    }

    wears = howThisPictureIsWorn(address, wearTheDesign);

    if (wears) {
        theBackgroundIsWornChanged = changed;
        theStageIsToWear(changed || turns ? wears : "");
    }
}

function showTheBackdropPicture(at) {
    var wears = howThisPictureIsWorn(DISC.backdropPictures[at], function () { howThisPictureIsWorn(DISC.backdropPictures[at], function () {}); });
    var next = theNextPictureIsDue(new Date().getTime(), backdrop.due, DISC.backdropTimes[at]);

    backdrop.at = at;
    backdrop.due = next.due;

    // Not drawn while the window is minimised, which Windows does by moving it
    // to -32000: the time goes on, so it comes back where it would have been.
    // Nor one still being made brighter or softer, while that is chosen: the
    // one before it stays, the first time round.
    if (window.screenLeft > -30000 && wears) {
        theStageIsToWear(wears);
    }

    window.setTimeout(function () {
        var next = thePictureAfter(backdrop.at, DISC.backdropPictures.length, backdrop.rounds, DISC.backdropLoops);

        if (next) {
            backdrop.rounds = next.rounds;
            showTheBackdropPicture(next.at);
        }
    }, next.wait);
}

