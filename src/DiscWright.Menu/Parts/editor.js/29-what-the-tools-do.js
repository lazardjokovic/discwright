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
    var value = el(id).value, parts = id.split("."), at, which;

    edDo(function (design) {
        var box;

        if (parts[0] === "panel") {
            box = edPanelOf(design);

            if (parts[1] === "colour") {
                box.colour = aColourOrNothing(value) || box.colour;
            } else {
                box[parts[1]] = aNumberTyped(value, box[parts[1]]);
            }
        } else if (parts[0] === "picture") {
            at = Number(arranging.part.substring(7));
            design.pictures[at][parts[1]] = aNumberTyped(value, design.pictures[at][parts[1]]);
        } else if (parts[0] === "buttons") {
            // The words and the ring may be emptied, which is as the look has them.
            box = edButtonsOf(design);
            which = parts[1] === "edge" || parts[1] === "words" || parts[1] === "lit" ? parts[1] : "colour";
            box[which] = aColourOrNothing(value) || (which === "words" || which === "lit" ? "" : box[which]);
        } else if ((parts[0] === "heading" || parts[0] === "actions" || parts[0] === "exit" || parts[0] === "line" || parts[0] === "list" || parts[0] === "listOfAGame") && design[parts[0]]) {
            design[parts[0]][parts[1]] = aNumberTyped(value, design[parts[0]][parts[1]]);
        } else if (parts[0] === "bar" && design.bar) {
            if (parts[1] === "face" || parts[1] === "track") {
                design.bar[parts[1]] = aColourOrNothing(value) || design.bar[parts[1]];
            } else {
                design.bar[parts[1]] = aNumberTyped(value, design.bar[parts[1]]);
            }
        } else if (parts[0] === "progress" && design.progress && (parts[1] === "fill" || parts[1] === "track")) {
            design.progress[parts[1]] = aColourOrNothing(value) || design.progress[parts[1]];
        } else if (parts[0] === "headingSize") {
            design.headingSize = theHeadingSizeOf(aNumberTyped(value, edHeadingSize()));
        } else if (parts[0] === "background") {
            // In hundreds, as the boxes show them.
            box = edBackgroundKept();
            box[parts[1]] = aNumberTyped(value, Math.round(box[parts[1]] * 100)) / 100;
            design.backgroundKept = theBackgroundKeptOf(box);
        } else if (parts[0] === "icon" && edIconNamed(arranging.part)) {
            box = edIconOf(design, edIconNamed(arranging.part).name);
            box[parts[1]] = aNumberTyped(value, box[parts[1]]);
        }

        // Tidied at once, so a number off the stage is put back on it.
        DISC.design = theDesignOf(DISC, true);
    });
}

// A picture turned a quarter one way or the other, from wherever it is.
function edTurnPicture(at, by) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at].turned = (((Number(design.pictures[at].turned) || 0) + by) % 360 + 360) % 360;
        }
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

// A picture kept to the main menu or to the games' screens, or shown on
// all of them, and the screen it is kept to shown, so it is not lost from
// sight the moment it is chosen. xniwo, discwright#98, 20 December 2026:
// "DW could have a different background for the main menu and game menu."
function edShowPictureOn(at, on) {
    edDo(function (design) {
        if (design.pictures[at]) {
            if (on === "list" || on === "games") {
                design.pictures[at].shownOn = on;
            } else {
                delete design.pictures[at].shownOn;
            }
        }
    });

    if (on === "list" && theScreenShowing() !== "chooserScreen") {
        edShow("chooser");
    } else if (on === "games" && theScreenShowing() === "chooserScreen") {
        edShow("game");
    }
}

// A picture made the size of the whole menu, from its top left corner: a
// background of its own, on the screens it is kept to.
function edFillTheMenuWithPicture(at) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at].left = 0;
            design.pictures[at].top = 0;
            design.pictures[at].width = STAGE_WIDE;
            design.pictures[at].height = STAGE_HIGH;
        }
    });
}

function edFlipPicture(at, which) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at][which] = design.pictures[at][which] !== true;
            design.pictures[at].turned = aFlipTurnsItBack(design.pictures[at].turned);
        }
    });
}

function edColour(id, colour) {
    edDo(function (design) {
        if (id === "panel.colour") {
            edPanelOf(design).colour = colour;
        } else if (id === "bar.face" || id === "bar.track") {
            edBarOf(design)[id.substring(4)] = colour;
        } else if (id === "progress.fill" || id === "progress.track") {
            edInstallBarOf(design)[id.substring(9)] = colour;
        } else if (id === "buttons.edge" || id === "buttons.words" || id === "buttons.lit") {
            edButtonsOf(design)[id.substring(8)] = colour;
        } else {
            edButtonsOf(design).colour = colour;
        }
    });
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

function edStep(id, by) {
    var parts = id.split(".");

    edDo(function (design) {
        var of = parts[0] === "panel" ? edPanelOf(design)
            : parts[0] === "icon" ? edIconOf(design, edIconNamed(arranging.part).name)
            : parts[0] === "progress" ? edInstallBarOf(design)
            : edButtonsOf(design);

        // A small button nobody sized starts from the size it comes in.
        if (parts[0] === "icon" && !of.size) {
            of.size = howBigAnIconComes(edIconNamed(arranging.part).ofTheWindow === true);
        }

        of[parts[1]] = Number(of[parts[1]]) + by;
        DISC.design = theDesignOf(DISC, true);
    });
}

// The window's corners cut round by so many pixels, or square for 0.
function edRoundTheCorners(to) {
    edDo(function (design) {
        design.rounded = to;
    });
}

function edAlign(what, how) {
    edDo(function (design) {
        if (what === "heading") {
            design.headingAlign = how;
        } else {
            edButtonsOf(design).align = how;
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

    // And what is said of the part chosen, which may be another size on this
    // screen and is called by what it holds here.
    edSay();
}

// Not asked first: Undo brings the arrangement back, and a box to press
// through is one more thing between somebody and what they asked for.
function edStartAgain() {
    edDo(function () { DISC.design = { pictures: [] }; });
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
        arranging.tried = edAShell().Exec("mshta.exe \"" + onTheDisc(theDisc(), "AUTORUN/menu.hta") + "\"");
    } catch (cannotOpen) {
        alert("The menu would not open: " + cannotOpen.message);
    }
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

    if (value instanceof Array) {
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

