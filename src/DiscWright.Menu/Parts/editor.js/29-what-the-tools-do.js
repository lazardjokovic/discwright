// ----------------------------------------------------- what the tools do

// A number or a colour typed into one of the boxes.
/*
 * What a box for a number was left holding, as a number, or what the part
 * had before when it is no number at all. Letters typed into "top" used to
 * come to nothing, which the tidying then read as 0, so a slip of the hand
 * threw the panel to the top of the menu.
 */
function aNumberTyped(text, asItWas) {
    return /^ *-?[0-9]{1,6}(\.[0-9]{1,3})? *$/.test(String(text)) ? Number(text) : asItWas;
}

function edTyped(id) {
    var value = el(id).value, key = edKeyOf(id);

    edDo(function (design) {
        var box;

        if (id === "headingSize") {
            design.headingSize = theHeadingSizeOf(aNumberTyped(value, edHeadingSize()));
        } else if (id === "headingTurned") {
            design.headingTurned = aNumberTyped(value, design.headingTurned || 0);
        } else if (id === "background.turned") {
            box = edBackgroundKept();
            design.backgroundKept = aFraming(box.across, box.down, box.zoom, aNumberTyped(value, box.turned || 0));
        } else if (id.indexOf("background.") === 0) {
            // In hundreds, as the boxes show them.
            box = edBackgroundKept();
            box[key] = aNumberTyped(value, Math.round(box[key] * 100)) / 100;
            design.backgroundKept = theBackgroundKeptOf(box);
        } else if (key === "left" || key === "top" || key === "width" || key === "height") {
            if (arranging.part === "several") {
                edTypedForSeveral(design, key, value);
            } else {
                edTypedAPlace(design, arranging.part, key, value);
            }
        } else if (key === "opacity" || key === "turned") {
            edTypedANumber(design, id, value);
        } else {
            edTypedAColour(design, id, value);
        }

        // Tidied at once, so a number off the stage is put back on it.
        DISC.design = theDesignOf(DISC, true);
    });
}

// A number typed for every part a box stands for. No number at all changes
// none of them, and a blank box is one whose parts differ.
function edTypedANumber(design, ids, value) {
    var typed = aNumberTyped(value, null);

    if (typed !== null) {
        edSetEach(design, ids, typed);
    }
}

// The words, the ring, and the small and the games' buttons' own may be emptied, which is as
// they come, and
// anything else that is no colour is left as it was.
function edTypedAColour(design, ids, value) {
    var colour = aColourOrNothing(value), key = edKeyOf(ids);

    if (colour || ((key === "words" || key === "lit" || ids.indexOf("smallButtons.") === 0 || ids.indexOf("gamesButtons.") === 0) && ids.indexOf(" ") < 0)) {
        edSetEach(design, ids, colour);
    }
}

// A picture turned a quarter one way or the other, from wherever it is.
function edTurnPicture(at, by) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at].turned = (((Number(design.pictures[at].turned) || 0) + by) % 360 + 360) % 360;
        }
    });
}

// And the heading.
function edTurnTheHeading(by) {
    edDo(function (design) {
        design.headingTurned = (((design.headingTurned || 0) + by) % 360 + 360) % 360;
    });
}

// A picture flipped across or down, or put back: as it is seen, turned or
// not. A design flips a picture before it turns it, so that Turn right is
// always clockwise, and flipping one already turned is then the same flip
// with the turn the other way round. Without that, a picture turned a
// quarter and flipped across came out upside down instead, seen on the test
// machine.
// A picture drawn over everything, or behind the panel and the border.
// xniwo, discwright#98, 20 December 2026: "A way to keep the editor 'added
// image' on top".
function edPutPictureOnTop(at, onTop) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at].onTop = onTop;
        }
    });
}

// A picture made to fill the whole menu, in its own shape and from its
// middle: a background of its own, on the screens it is kept to.
function edFillTheMenuWithPicture(at) {
    edWithItsOwnSize(theDesign().pictures[at].file, function (wide, high) {
        edDo(function (design) { edPutABox(design.pictures[at], aPictureCovering(wide, high)); });
    });
}

function edPutABox(picture, box) {
    if (picture) {
        picture.left = box.left;
        picture.top = box.top;
        picture.width = box.width;
        picture.height = box.height;
    }
}

function edFlipPicture(at, which) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at][which] = design.pictures[at][which] !== true;
            design.pictures[at].turned = aFlipTurnsItBack(design.pictures[at].turned);
        }
    });
}

function edColour(ids, colour) {
    edDo(function (design) { edSetEach(design, ids, colour); });
}

// Any colour, chosen in the box Windows has for it, as the window's own
// Artwork, music and extras offers for the background. The box closed
// hands back the colour it was given, which edDo keeps as no change at all.
function edPickAColour(id, colour) {
    var chosen = edAskWindowsForAColour(colour);

    if (chosen) {
        edColour(id, chosen);
    }
}

// Windows' box, through the dialog helper the page's own engine carries.
// "" when it cannot be had, and then the colours above and the box to type
// in are what there is.
function edAskWindowsForAColour(colour) {
    var holder = el("edColourBox");

    if (!holder) {
        holder = document.createElement("div");
        holder.id = "edColourBox";
        holder.style.position = "absolute";
        holder.style.left = "-2000px";
        holder.innerHTML = "<object id=\"edColourAsker\" classid=\"clsid:3050f819-98b5-11cf-bb82-00aa00bdce0b\" width=\"0\" height=\"0\"></object>";
        document.body.appendChild(holder);
    }

    try {
        return aColourWindowsGave(el("edColourAsker").ChooseColorDlg(aColourAsWindowsTakesIt(colour)));
    } catch (noBox) {
        return "";
    }
}

// A colour as Windows' box is handed one: blue, green and red, in that
// order, in one number. Measured on the test machine, 22 December 2026:
// handed 0x3366CC, the box showed and gave back red CC, green 66, blue 33.
function aColourAsWindowsTakesIt(colour) {
    var said = /^#?([0-9A-Fa-f]{6})$/.exec(String(colour || "")), rgb;

    if (!said) {
        return 0;
    }

    rgb = parseInt(said[1], 16);

    return ((rgb & 0xFF) * 65536) + (rgb & 0xFF00) + Math.floor(rgb / 65536);
}

// A colour as the box gives one back, red, green and blue, as the page
// writes colours: #RRGGBB.
function aColourWindowsGave(given) {
    var number = Number(given), hex;

    if (isNaN(number) || number < 0 || number > 0xFFFFFF) {
        return "";
    }

    hex = "000000" + Math.floor(number).toString(16).toUpperCase();

    return "#" + hex.substring(hex.length - 6);
}

// A number a step more or less. Several that differ all become the first's,
// a step on from what it was: one press makes them the same.
function edStep(ids, by) {
    var key = edKeyOf(ids), first = ids.split(" ")[0];

    edDo(function (design) {
        var its = edWhatHolds(design, first, true)[key];

        // A small button nobody sized starts from the size it comes in, and a
        // picture nobody made see-through from all of it.
        if (key === "size" && !its) { its = howBigAnIconComes(edIconNamed(arranging.part).ofTheWindow === true); }
        if (edIsOfAChange(key) && its === undefined) { its = edAsItComes(first); }
        if (key === "opacity" && its === undefined) { its = edHowSolidItComes(first); }
        if ((key === "scanlines" || key === "wordShadow" || key === "shadow") && !its) { its = 0; }

        edSetEach(design, ids, Number(its) + by);
        DISC.design = theDesignOf(DISC, true);
    });
}

// The panel made to fade to a side, or to none.
function edFadeThePanelTo(side) {
    edDo(function (design) {
        var panel = edPanelOf(design);

        panel.fadeTo = side;
        design.panel = howThePanelFades({ left: panel.left, top: panel.top, width: panel.width, height: panel.height, colour: panel.colour, opacity: panel.opacity }, panel);
    });
}

// The window's corners cut round by so many pixels, or square for 0.
function edRoundTheCorners(to) {
    edDo(function (design) {
        design.rounded = to;
    });
}

function edAlign(whose, how) {
    edDo(function (design) {
        var each = whose.split(" "), at;

        for (at = 0; at < each.length; at++) {
            if (each[at] === "heading") {
                design.headingAlign = how;
            } else {
                edButtonsOf(design).align = how;
            }
        }
    });
}

function edCornerRuns(column) {
    edDo(function (design) {
        var box = theBoxAround(edCornerButtons()) || { left: 16, top: 16 };

        design.corner = { left: box.left, top: box.top, column: column };
    });
}

// The two screens each placed their own way, or together again as the one
// in sight has it. See placeTheScreensApart.
function edPlaceTheScreensApart(apart) {
    edDo(function (design) { placeTheScreensApart(design, apart); });
}

function edShow(which) {
    if (which === "chooser") {
        showChooser();
    } else {
        edDrawAGamesScreen();
    }

    wearTheDesign();
    edDrawChosen();
    edDrawTools();

    // What was said about the screen that is left is not so on this one. Shown
    // on another monitor, the line is about that monitor, and stays.
    arranging.note = arranging.preview ? arranging.note : "";

    // And what is said of the part chosen, which may be another size on this
    // screen and is called by what it holds here.
    edSay();
}

// Not asked first: Undo brings the arrangement back, and a box to press
// through is one more thing between somebody and what they asked for.
//
// The dark panel comes back with it, so letters chosen for a pale one go back
// to light: they could not be read on it. Letters that can stay
// as they are, and a menu with no colour chosen says nothing of one.
function edStartAgain() {
    edDo(function (design) {
        var ink = design.menuInk;

        DISC.design = edWithWhatIsTheWindows({ pictures: [] });

        if (typeof ink === "string") {
            DISC.design.menuInk = areLostOnThePanel(ink) ? LETTERS_LIGHT : ink;
        }
    });
    edChoose("");
}

// What starts the menu Try it opens. On its own so a test can stand in for it.
function edAShell() {
    return new ActiveXObject("WScript.Shell");
}

// Shuts the menu Try it opened last, if it is still open. Asked to close
// as its own cross would, so it stops its tune and lets go of the file.
function edShutWhatWasTried() {
    var tried = arranging.tried;

    arranging.tried = null;

    try {
        if (tried && tried.Status === 0) {
            tried.Terminate();
        }
    } catch (cannotShut) {
    }
}

// The menu itself, opened beside this window, as a disc would open it:
// its real size, its real frame or none, and the shape of its border.
//
// One at a time, and none left behind. xniwo, 20 December 2026: "'Try it'
// in the editor can be clicked multiple times and open several preview
// windows." Each press was another menu, and nothing ever closed one but
// the person. Left open after this page was closed, a menu playing its
// tune held the folder the next page is written to, and Arrange the menu
// then said "is in use: Access to the path ... is denied".
//
// Started so that it can be shut again, which Run does not allow: what Exec
// hands back knows whether the menu is still open and can close it.
function edTryIt() {
    edSave();
    edSaveWhatIsTried();
    edShutWhatWasTried();

    try {
        arranging.tried = edAShell().Exec("mshta.exe \"" + onTheDisc(theDisc(), "AUTORUN/" + edTheMenuToTry()) + "\"");
        edBringWhatIsTriedForward(arranging.tried, 0);
    } catch (cannotOpen) {
        alert("The menu would not open: " + cannotOpen.message);
    }
}

// The menu just opened brought in front of this page, for as long as the page
// has not once let go of the keys: a menu that opened in front took them, and
// one pressed away from since is not brought back. xniwo, discwright#98, 30
// December 2026, had it open underneath now and then.
function edBringWhatIsTriedForward(tried, looks) {
    window.setTimeout(function () {
        if (!edIsStillUnderneath(tried === arranging.tried, tried && tried.Status === 0, document.hasFocus(), looks)) {
            return;
        }

        try {
            edAShell().AppActivate(tried.ProcessID);
        } catch (cannotBeBrought) {
        }

        edBringWhatIsTriedForward(tried, looks + 1);
    }, ED_LOOKS_EVERY);
}

var ED_LOOKS_EVERY = 250;
var ED_LOOKS_AT_MOST = 24;

// Whether to go on: the same menu, still open, this page still in front, and
// no longer than six seconds.
function edIsStillUnderneath(theSame, open, thisPageIsInFront, looks) {
    return theSame && !!open && thisPageIsInFront && looks < ED_LOOKS_AT_MOST;
}

// What the menu Try it opens wears: the design just saved, with every
// picture from a drive named as the copy DiscWright wrote of it. That menu
// is drawn by the same old engine as this page, so it is never handed a
// picture as it was given either: see pictures, checked first. A WebP
// comes to it as the GIF or the PNG it was written as, which is all that
// engine can draw. Found on the test machine, 22 December 2026, adding a
// WebP: Try it showed every picture straight from where it was, and could
// show no WebP at all.
function edSaveWhatIsTried() {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");
        var writing = files.CreateTextFile(onTheDisc(theDisc(), "AUTORUN/" + THE_DESIGN_TRIED), true, true);

        writing.Write(theDesignWritten(edWithTheCheckedCopies(theDesign(), "")));
        writing.Close();
    } catch (cannotSave) {
        // Then the menu wears the design it was written with.
    }
}

// The names of what in a design is a file: the border, what the buttons
// and the small buttons wear, and each picture placed.
var ED_FILES_OF_A_DESIGN = { border: true, picture: true, pictureLit: true, pictureOff: true, file: true };

// A design, or any piece of one, with each file from a drive named as its
// checked copy, or nothing while there is none.
function edWithTheCheckedCopies(value, key) {
    var copy, at;

    if (typeof value === "string") {
        return ED_FILES_OF_A_DESIGN[key] === true && isNamedFromADrive(value) ? theCheckedCopyOf(value) : value;
    }

    // Asked this way because "instanceof Array" says no to a list another
    // window made: on the website the design comes from the page round this
    // one, and every picture placed was gone from Try it.
    if (Object.prototype.toString.call(value) === "[object Array]") {
        copy = [];

        for (at = 0; at < value.length; at++) {
            copy.push(edWithTheCheckedCopies(value[at], key));
        }

        return copy;
    }

    if (value && typeof value === "object") {
        copy = {};

        for (at in value) {
            if (value.hasOwnProperty(at)) {
                copy[at] = edWithTheCheckedCopies(value[at], at);
            }
        }

        return copy;
    }

    return value;
}

