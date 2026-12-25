// --------------------------------------------- what is cut away, drawn

// Over a menu that takes its border's shape, everything outside the shape is
// drawn as the desk, so the menu is seen the shape it will be. Read off the
// border with the same rule the real window is cut by. And over one whose
// corners are cut round, the corners.
function edDrawTheOutside() {
    var canvas = el("edOutside"), design = theDesign(), wants, picture;

    wants = design.shaped === true && design.border ? design.border : design.rounded > 0 ? "round:" + design.rounded : "";

    if (wants === arranging.outsideOf) {
        return;
    }

    if (wants.indexOf("round:") === 0 && canvas.getContext) {
        arranging.outsideOf = wants;
        arranging.outside = whatRoundCornersCut(STAGE_WIDE, STAGE_HIGH, design.rounded);
        edPaintTheOutside(canvas.getContext("2d"), arranging.outside);
        canvas.style.display = "block";
        edDrawTools();
        return;
    }

    // Read off the checked copy, so not until there is one. Not remembered
    // as drawn, so the drawing that follows the copy's arrival reads it.
    if (wants && asThePageAsksForAFile(wants) === "") {
        return;
    }

    arranging.outsideOf = wants;

    // What the last border cut away is not what this one does: the checks
    // are drawn again without it now, and with this one's once it is read.
    if (arranging.outside) {
        arranging.outside = null;
        edDrawTools();
    }

    if (!wants || !canvas.getContext) {
        canvas.style.display = "none";
        return;
    }

    picture = new Image();

    picture.onload = function () {
        var pen = canvas.getContext("2d"), data, outside;

        // Another border chosen before this one was read: that one is drawn.
        if (arranging.outsideOf !== wants) {
            return;
        }

        try {
            pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);
            pen.drawImage(picture, 0, 0, STAGE_WIDE, STAGE_HIGH);
            data = pen.getImageData(0, 0, STAGE_WIDE, STAGE_HIGH);
            outside = whatIsOutside(STAGE_WIDE, STAGE_HIGH, function (i) { return data.data[i * 4 + 3]; });
            edPaintTheOutside(pen, outside);
            canvas.style.display = "block";
            arranging.outside = outside;
            edDrawTools();
        } catch (cannotRead) {
            canvas.style.display = "none";
        }
    };

    picture.src = asThePageAsksForAFile(wants);
}

// The desktop of a screen the menu is previewed on, red, green and blue.
var ED_THE_DESKTOP = [59, 85, 104];

// What is cut away painted as the desk, with a faint hatch so it reads as
// "not there", and everything else left clear. On a previewed screen it is
// painted as that screen's desktop, which is what is seen there.
function edPaintTheOutside(pen, outside) {
    var data = pen.createImageData(STAGE_WIDE, STAGE_HIGH), at, x, y, colour;
    var gaps = arranging.preview ? ED_THE_DESKTOP : [35, 39, 46], lines = arranging.preview ? ED_THE_DESKTOP : [58, 64, 74];

    for (at = 0; at < outside.length; at++) {
        x = at % STAGE_WIDE;
        y = (at - x) / STAGE_WIDE;

        if (outside[at] === 1) {
            colour = (x + y) % 12 < 2 ? lines : gaps;
            data.data[at * 4] = colour[0];
            data.data[at * 4 + 1] = colour[1];
            data.data[at * 4 + 2] = colour[2];
            data.data[at * 4 + 3] = 255;
        }
    }

    pen.putImageData(data, 0, 0);
}

// The same painted again, for a preview that begins or ends.
function edPaintTheOutsideAgain() {
    if (arranging.outside) {
        edPaintTheOutside(el("edOutside").getContext("2d"), arranging.outside);
    }
}

