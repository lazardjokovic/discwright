// ------------------- pictures brighter, paler or softer, on the page
//
// On a disc they are changed already and nothing here is asked. On a page
// that arranges, and in Try it, each is drawn on a canvas, changed by the
// rules of 02b, and worn instead of the file. It takes a moment, so what was
// worn before stays until it is there.

// Those changed already, by what was asked, and in which order, so the
// oldest goes when there are too many: a background that moves is up to a
// hundred of them. And the files themselves, once they have arrived.
var CHANGED = { kept: {}, order: [], asked: {}, files: {} };
var MOST_CHANGED_KEPT = 220;

// The most a picture is drawn at to be changed, twice the menu each way: see
// TheBackgroundSharp. Softened it has nothing smaller to show than the menu
// itself, and that is the slow part.
function howBigItIsChangedAt(wide, high, soft, asItIs) {
    var most = soft ? 1 : 2, share = asItIs ? 1 : Math.min(1, Math.max(most * STAGE_WIDE / wide, most * STAGE_HIGH / high));

    return { wide: Math.max(1, Math.round(wide * share)), high: Math.max(1, Math.round(high * share)) };
}

// The address to wear instead of this one, or "" while it is being made, and
// then() when it is. shown is how big the picture is drawn on the menu, which
// is what a blur is measured in; asItIs is one that is shown at the size it
// has, and may not be made smaller.
//
// Kept by how far it is softened and not by how big it is drawn: a picture
// pulled by its corner is asked for at every pixel on the way, and is changed
// again only where the softening is another.
function aPictureAsChanged(address, how, shown, asItIs, then) {
    var picture = CHANGED.files[address], size, across, down, asked;

    if (!picture) {
        picture = new Image();
        CHANGED.files[address] = { waits: [then] };
        picture.onload = function () { aFileHasArrived(address, picture); };
        picture.onerror = function () { aFileHasArrived(address, { failed: true }); };
        picture.src = address;

        return "";
    }

    if (picture.waits) {
        picture.waits.push(then);

        return "";
    }

    if (picture.failed || !(picture.naturalWidth > 0)) {
        return address;
    }

    size = howBigItIsChangedAt(picture.naturalWidth, picture.naturalHeight, how.blur > 0, asItIs);
    across = howFarItIsSoftened(how.blur, size.wide / shown.wide);
    down = howFarItIsSoftened(how.blur, size.high / shown.high);
    asked = [address, how.light, how.vivid, across, down].join("|");

    if (CHANGED.kept[asked]) {
        return CHANGED.kept[asked];
    }

    // On its own, after whatever is being drawn now.
    if (!CHANGED.asked[asked]) {
        CHANGED.asked[asked] = true;
        window.setTimeout(function () { keepAChangedPicture(asked, theAddressOfAChanged(picture, how, size, across, down) || address, then); }, 0);
    }

    return "";
}

function aFileHasArrived(address, picture) {
    var waits = CHANGED.files[address].waits, at;

    CHANGED.files[address] = picture;

    // Each asks once more, and the same one asking twice asks once.
    for (at = 0; at < waits.length; at++) {
        if (at === 0 || waits[at] !== waits[at - 1]) {
            waits[at]();
        }
    }
}

function keepAChangedPicture(asked, address, then) {
    delete CHANGED.asked[asked];
    CHANGED.kept[asked] = address;
    CHANGED.order.push(asked);

    if (CHANGED.order.length > MOST_CHANGED_KEPT) {
        delete CHANGED.kept[CHANGED.order.shift()];
    }

    then();
}

// Null where this engine has no canvas, and then the picture is worn as it is.
function theAddressOfAChanged(picture, how, size, across, down) {
    var canvas, drawing, pixels;

    try {
        canvas = document.createElement("canvas");
        canvas.width = size.wide;
        canvas.height = size.high;
        drawing = canvas.getContext("2d");
        drawing.drawImage(picture, 0, 0, size.wide, size.high);
        pixels = drawing.getImageData(0, 0, size.wide, size.high);
        changeThePixels(pixels.data, size.wide, size.high, how, across, down);
        drawing.putImageData(pixels, 0, 0);

        return canvas.toDataURL("image/png");
    } catch (cannotChange) {
        return null;
    }
}

// What an added picture wears: itself, or itself changed. One still being
// made leaves what is there, and "" when nothing is.
function whatAPictureWears(picture, shown, worn) {
    var how = howAPictureIsChanged(picture.light, picture.vivid, picture.blur);

    return !how || shown === "" ? shown
        : aPictureAsChanged(shown, how, { wide: picture.width, high: picture.height }, false, wearTheDesign) || worn || "";
}

// ------------------------------------------------------- the background

function howTheBackgroundIsChanged() {
    return DESIGN ? howAPictureIsChanged(DESIGN.backgroundLight, DESIGN.backgroundVivid, DESIGN.backgroundBlur) : null;
}

// A background's picture, or each of one that moves, as it is to be worn, or
// "" while it is being made. Asked by the page as it turns them too.
function whatTheBackgroundWears(address, then) {
    var how = howTheBackgroundIsChanged(), whole = DISC.backgroundWhole && DISC.backgroundWhole.width > 0 ? DISC.backgroundWhole : null, sits;

    if (!how || !address) {
        return address;
    }

    sits = whole ? whereTheBackgroundSits(whole, DESIGN.backgroundKept || whole) : { width: STAGE_WIDE, height: STAGE_HIGH };

    return aPictureAsChanged(address, how, { wide: sits.width, high: sits.height }, !whole, then);
}
