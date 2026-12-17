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

    stage.style.backgroundSize = Math.round(at.width) + "px " + Math.round(at.height) + "px";
    stage.style.backgroundPosition = Math.round(at.left) + "px " + Math.round(at.top) + "px";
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

function showTheBackdropPicture(at) {
    var next = theNextPictureIsDue(new Date().getTime(), backdrop.due, DISC.backdropTimes[at]);

    backdrop.at = at;
    backdrop.due = next.due;

    // Not drawn while the window is minimised, which Windows does by moving it
    // to -32000: the time goes on, so it comes back where it would have been.
    if (window.screenLeft > -30000) {
        document.getElementById("stage").style.backgroundImage = "url(\"" + DISC.backdropPictures[at] + "\")";
    }

    window.setTimeout(function () {
        var next = thePictureAfter(backdrop.at, DISC.backdropPictures.length, backdrop.rounds, DISC.backdropLoops);

        if (next) {
            backdrop.rounds = next.rounds;
            showTheBackdropPicture(next.at);
        }
    }, next.wait);
}

