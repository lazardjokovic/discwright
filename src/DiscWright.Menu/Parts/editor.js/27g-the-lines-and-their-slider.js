// --------------------------------- the lines, and the slider they have
//
// How strong the lines across the pictures are, with the background's own
// tools: see drawTheLines for what they are over. xniwo, discwright#98, 25
// December 2026: "A slider option for scanline strength".

var ED_LINES_BY = 5;

function edTheLinesTools() {
    var strong = theDesign().scanlines || 0;

    return "<div class=\"edRow\"><label>Scanlines</label>" + edB("&#8211;", "edStep('background.scanlines', -" + ED_LINES_BY + ")", false, strong <= 0)
        + "<b id=\"edLinesSay\">" + edHowStrongInWords(strong) + "</b> &nbsp;" + edB("+", "edStep('background.scanlines', " + ED_LINES_BY + ")", false, strong >= 100)
        + edResetEach("background.scanlines") + "</div>"
        + "<div class=\"edRow\"><span class=\"edSlide\" title=\"Drag it, or press where you want it\" onmousedown=\"edTakeTheSlider(this); return false;\" onmousemove=\"edDragTheSlider()\""
        + " onmouseup=\"edLetTheSliderGo()\" onlosecapture=\"edLetTheSliderGo()\"><span class=\"edAll\"></span><span class=\"edSoFar\" style=\"width: " + strong + "%\"></span><span class=\"edKnob\" style=\"left: " + strong + "%\"></span></span></div>"
        + "<div class=\"edNote\">Fine dark lines across the background, the border and the pictures, as on an old screen, and never over the words, the buttons or a picture on top.</div>";
}

function edHowStrongInWords(strong) {
    return strong > 0 ? strong + "%" : "none";
}

// What a slider so wide says where it is pressed, a step at a time.
function whereOnASlider(across, wide, most, by) {
    return wide > 0 ? Math.max(0, Math.min(most, Math.round(across / wide * most / by) * by)) : 0;
}

// Held, the lines follow the pointer and nothing else is drawn: the tools
// drawn again would take away the very slider that is held. One drag is one
// step to undo.
function edTakeTheSlider(slider) {
    arranging.sliding = { slider: slider, before: theDesignWritten(theDesign()) };
    slider.setCapture();
    edDragTheSlider();
}

function edDragTheSlider() {
    var held = arranging.sliding, box, to;

    if (!held) {
        return;
    }

    box = held.slider.getBoundingClientRect();
    to = whereOnASlider(edOnTheWindow().x - box.left, box.right - box.left, 100, ED_LINES_BY);
    theDesign().scanlines = to;
    DISC.design = theDesignOf(DISC, true);
    DESIGN.scanlines = to;
    drawTheLines();
    held.slider.childNodes[1].style.width = to + "%";
    held.slider.childNodes[2].style.left = to + "%";
    el("edLinesSay").innerHTML = edHowStrongInWords(to);
}

function edLetTheSliderGo() {
    var held = arranging.sliding;

    if (!held) {
        return;
    }

    // First, since letting go is told here again.
    arranging.sliding = null;
    held.slider.releaseCapture();
    edChanged(held.before);
}
