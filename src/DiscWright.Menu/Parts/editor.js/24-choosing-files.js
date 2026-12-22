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

function edChooseBorder() {
    var file = edAskForAPicture();

    if (file) {
        edDo(function (design) { design.border = file; });
        edChoose("border");
    }
}

function edAddPicture() {
    var file = edAskForAPicture(), probe;

    if (!file) {
        return;
    }

    // Its own size, which only loading it says. Placed in the middle.
    probe = new Image();

    probe.onload = function () {
        var fit = aPictureBroughtToFit(probe.width || 100, probe.height || 100);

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
    };

    probe.onerror = function () {
        alert("That picture would not open.");
    };

    // Measured on the copy DiscWright wrote, once it has, like everything
    // else this page shows. A picture it refused is never placed: the page
    // has said why.
    edAskAfresh(file);
    edWhenChecked(file, function (copy) {
        if (copy) {
            probe.src = asThePageAsksForAFile(file);
        }
    });
}

function edTakeOffPicture(at) {
    edDo(function (design) { design.pictures.splice(at, 1); });
    edChoose("");
}

function edReorderPicture(at, by) {
    var to = at + by;

    if (to < 0 || to >= theDesign().pictures.length) {
        return;
    }

    edDo(function (design) {
        var moved = design.pictures.splice(at, 1)[0];
        design.pictures.splice(to, 0, moved);
    });

    edChoose("picture" + to);
}

function edChooseButtonPicture(which) {
    var file = edAskForAPicture();

    if (file) {
        edDo(function (design) { edButtonsOf(design)[which] = file; });
    }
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
    var file = edAskForAPicture();

    if (file) {
        edDo(function (design) { edIconOf(design, name)[which] = file; });
    }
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

function edPanelOf(design) {
    var box;

    if (!design.panel) {
        box = edBoxOf(el("panel"));
        design.panel = { left: box.left, top: box.top, width: box.width, height: box.height, colour: "#060E11", opacity: 58 };
    }

    return design.panel;
}

