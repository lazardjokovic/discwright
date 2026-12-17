// --------------------------------------------- what is cut away, drawn

// Over a menu that takes its border's shape, everything outside the shape is
// drawn as the desk, so the menu is seen the shape it will be. Read off the
// border with the same rule the real window is cut by.
function edDrawTheOutside() {
    var canvas = el("edOutside"), design = theDesign(), wants, picture;

    wants = design.shaped === true && design.border ? design.border : "";

    if (wants === arranging.outsideOf) {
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
        var pen = canvas.getContext("2d"), data, outside, at, x, y;

        // Another border chosen before this one was read: that one is drawn.
        if (arranging.outsideOf !== wants) {
            return;
        }

        try {
            pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);
            pen.drawImage(picture, 0, 0, STAGE_WIDE, STAGE_HIGH);
            data = pen.getImageData(0, 0, STAGE_WIDE, STAGE_HIGH);
            outside = whatIsOutside(STAGE_WIDE, STAGE_HIGH, function (i) { return data.data[i * 4 + 3]; });

            for (at = 0; at < outside.length; at++) {
                x = at % STAGE_WIDE;
                y = (at - x) / STAGE_WIDE;

                if (outside[at] === 1) {
                    // The desk, with a faint hatch so it reads as "not there".
                    data.data[at * 4] = (x + y) % 12 < 2 ? 58 : 35;
                    data.data[at * 4 + 1] = (x + y) % 12 < 2 ? 64 : 39;
                    data.data[at * 4 + 2] = (x + y) % 12 < 2 ? 74 : 46;
                    data.data[at * 4 + 3] = 255;
                } else {
                    data.data[at * 4 + 3] = 0;
                }
            }

            pen.putImageData(data, 0, 0);
            canvas.style.display = "block";
            arranging.outside = outside;
            edDrawTools();
        } catch (cannotRead) {
            canvas.style.display = "none";
        }
    };

    picture.src = asThePageAsksForAFile(wants);
}

