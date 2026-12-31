// ------------------------------------------------------------ choosing files

// A picture asked for with Windows' own box, or nothing when it was closed.
// The box is made anew each time, because a page may not empty one.
function edAskForAPicture() {
    var holder = el("edAsk"), input, chosen;

    if (!holder) {
        holder = document.createElement("div");
        holder.id = "edAsk";
        holder.style.position = "absolute";
        holder.style.left = "-2000px";
        document.body.appendChild(holder);
    }

    holder.innerHTML = "<input type=\"file\" id=\"edAskBox\" accept=\"image/png,image/jpeg,image/gif,image/bmp,image/webp\" />";
    input = el("edAskBox");
    input.click();
    chosen = String(input.value || "");

    if (chosen === "") {
        return "";
    }

    // A WebP as well, which DiscWright turns into what the menu can show:
    // xniwo, discwright#98, 20 December 2026.
    if (!/\.(png|jpe?g|gif|bmp|webp)$/i.test(chosen)) {
        alert("That is not a picture this menu can show. A PNG, a JPEG, a GIF, a BMP or a WebP.");
        return "";
    }

    if (aFileOfTheDesign(chosen, true) === "") {
        alert("That file's name has a character in it a menu cannot carry. Rename it and choose it again.");
        return "";
    }

    return chosen;
}

// Any file of the endings given, asked for the same way, or "".
function edTheFileChosen(endings) {
    var holder = el("edAsk"), input;

    if (!holder) {
        holder = document.createElement("div");
        holder.id = "edAsk";
        holder.style.position = "absolute";
        holder.style.left = "-2000px";
        document.body.appendChild(holder);
    }

    holder.innerHTML = "<input type=\"file\" id=\"edAskBox\" accept=\"" + endings + "\" />";
    input = el("edAskBox");
    input.click();

    return String(input.value || "");
}

// A picture, handed to then once DiscWright has checked it. One it refused
// is not put in: the page has said why, and what was there stays. It is
// asked about afresh, so a picture made right under the same name is taken.
function edAskForACheckedPicture(then) {
    var file = edAskForAPicture();

    if (file) {
        edAskAfresh(file);
        edWhenChecked(file, function (copy) {
            if (copy) {
                then(file);
            }
        });
    }
}

function edChooseBorder() {
    edAskForACheckedPicture(function (file) {
        edDo(function (design) { design.border = file; });
        edChoose("border");
    });
}

// Whether the menu holds as many pictures as one can, and if so that is said.
//
// xniwo, discwright#98, 20 December 2026: "the editor was not able to add any
// additional images until I restarted. No errors, just nothing showing."
// The twenty first was put on the list of parts and left off the menu, and
// nothing said why. Asked before a file is chosen, and again once it has
// been checked, since another may have been added while it was.
function edThereIsNoRoomForAPicture() {
    if (theDesign().pictures.length < MOST_PICTURES) {
        return false;
    }

    edTell(NO_MORE_PICTURES + " Take one off to add another.", true);
    return true;
}

function edAddPicture() {
    if (edThereIsNoRoomForAPicture()) {
        return;
    }

    edAskForACheckedPicture(function (file) {
        // Placed in the middle.
        edWithItsOwnSize(file, function (wide, high) {
            var fit = aPictureBroughtToFit(wide, high);

            if (edThereIsNoRoomForAPicture()) {
                return;
            }

            edDo(function (design) {
                design.pictures.push({
                    file: file,
                    left: Math.round((STAGE_WIDE - fit.width) / 2),
                    top: Math.round((STAGE_HIGH - fit.height) / 2),
                    width: fit.width,
                    height: fit.height
                });
            });

            edChoose("picture" + (theDesign().pictures.length - 1));
        });
    });
}

// How wide and high a picture is, which only loading it says. Measured on
// the copy DiscWright wrote, like everything else this page shows.
function edWithItsOwnSize(file, then) {
    var probe = new Image();

    probe.onload = function () { then(probe.width || 100, probe.height || 100); };
    probe.onerror = function () { alert("That picture would not open."); };
    probe.src = asThePageAsksForAFile(file);
}

function edTakeOffPicture(at) {
    edDo(function (design) { aPictureTakenOff(design, at); });
    edChoose("");
}

function edReorderPicture(at, by) {
    var to = at + by;

    if (to < 0 || to >= theDesign().pictures.length) {
        return;
    }

    edDo(function (design) { aPictureMovedInTheOrder(design, at, to); });

    edChoose("picture" + to);
}

function edChooseButtonPicture(which) {
    edAskForACheckedPicture(function (file) {
        edDo(function (design) { edButtonsOf(design)[which] = file; });
    });
}

// One small button's part of a design, made saying nothing when it has none.
function edIconOf(design, name) {
    if (!design.icons || typeof design.icons !== "object") {
        design.icons = {};
    }

    if (!design.icons[name]) {
        design.icons[name] = { picture: "", pictureLit: "", pictureOff: "", size: 0 };
    }

    return design.icons[name];
}

function edChooseIconPicture(name, which) {
    edAskForACheckedPicture(function (file) {
        edDo(function (design) { edIconOf(design, name)[which] = file; });
    });
}

// A small button back in its row, wearing what it wore.
function edIconBackInItsRow(name) {
    edDo(function (design) {
        var icon = edIconOf(design, name);

        design.icons[name] = { picture: icon.picture, pictureLit: icon.pictureLit, pictureOff: icon.pictureOff, size: icon.size };
    });
}

// And as it comes: no picture, no place of its own.
function edIconAsItComes(name) {
    edDo(function (design) {
        if (design.icons) {
            design.icons[name] = null;
        }
    });
}

// The buttons' part of a design, made as the menu comes when it has none.
function edButtonsOf(design) {
    if (!design.buttons) {
        design.buttons = { height: 38, gap: 9, align: "left", picture: "", pictureLit: "", colour: "#122026", opacity: 22, edge: "#27353B",
            words: "", lit: "", litWidth: 1, pushed: false };
    }

    return design.buttons;
}

// The small buttons' own colours, to be given one. Nothing is said of them
// until then, so choosing an edge leaves the box as it was.
function edSmallButtonsOf(design) {
    if (!design.smallButtons) {
        design.smallButtons = {};
    }

    return design.smallButtons;
}

// The games' buttons' own colours, the same.
function edGamesButtonsOf(design) {
    if (!design.gamesButtons) {
        design.gamesButtons = {};
    }

    return design.gamesButtons;
}

function edPanelOf(design) {
    var box;

    if (!design.panel) {
        box = edBoxOf(el("panel"));
        design.panel = { left: box.left, top: box.top, width: box.width, height: box.height, colour: "#060E11", opacity: 58 };
    }

    return design.panel;
}

