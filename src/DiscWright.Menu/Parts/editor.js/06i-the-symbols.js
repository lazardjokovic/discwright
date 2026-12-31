// ------------------------------------- the symbols beside the names
//
// A small drawing before the name of every part and every tool, so one is
// found by its shape and not only by reading. xniwo, discwright#98, 8
// December 2026: "symbols beside the tool names". Drawn by the engine from
// these lines, so they are sharp at any size, in the colour of the words they
// stand beside, and nothing is loaded for them.

// Each on 16 by 16: the lines, and after a bar what is filled.
var ED_SIGNS = {
    // the parts
    background: "M1.5 2.5h13v11h-13zM2 12l4-4.5 3 3 2-2 3 3.5|M10.5 4.5h2v2h-2z",
    video: "M1.5 3.5h13v9h-13zM6.5 5.8v4.4l4-2.2z",
    border: "M1.5 1.5h13v13h-13zM4.5 4.5h7v7h-7z",
    panel: "M1.5 2.5h13v11h-13z|M9 2.5h5.5v11H9z",
    buttons: "M2.5 2.5h11v4h-11zM2.5 9.5h11v4h-11z",
    list: "M5.5 3.5h9M5.5 8h9M5.5 12.5h9|M1.5 2.5h2v2h-2zM1.5 7h2v2h-2zM1.5 11.5h2v2h-2z",
    heading: "M2.5 5V2.5h11V5M8 2.5v11M5.5 13.5h5",
    actions: "M2.5 1.5h11v3h-11zM2.5 6.5h11v3h-11zM2.5 11.5h11v3h-11z",
    exit: "M9.5 5V2.5h-7v11h7V11M6 8h8M11.5 5.5L14 8l-2.5 2.5",
    line: "M1.5 2.5h13v8h-7l-3 3v-3h-3z",
    bar: "M5.5 1.5h5v13h-5z|M7 4h2v5H7z",
    corner: "M1.5 5.5h5v5h-5zM9.5 5.5h5v5h-5z",
    windowButtons: "M1.5 11h5M10 6l4 5M14 6l-4 5",
    picture: "M1.5 2.5h13v11h-13zM2 12.5l4-5 3 3.5 2-2 3 3.5",
    // the tools
    place: "M8 1.5v13M1.5 8h13M6 3.5l2-2 2 2M6 12.5l2 2 2-2M3.5 6l-2 2 2 2M12.5 6l2 2-2 2",
    size: "M2.5 7V2.5H7M9 13.5h4.5V9M3 3l10 10",
    colour: "M8 1.5c3 3.5 4.5 5.5 4.5 8a4.5 4.5 0 0 1-9 0c0-2.5 1.5-4.5 4.5-8z",
    solid: "M8 1.5a6.5 6.5 0 1 0 0 13a6.5 6.5 0 1 0 0-13z|M8 1.5a6.5 6.5 0 0 1 0 13z",
    words: "M1.5 3.5h13M1.5 8h8M1.5 12.5h11",
    round: "M2.5 14.5v-7a5 5 0 0 1 5-5h7",
    turned: "M13.5 8a5.5 5.5 0 1 1-2-4.2M12.5 1v3.5H9",
    flip: "M8 1.5v13M6 4.5v7H1.5zM10 4.5v7h4.5z",
    layers: "M5.5 5.5h9v9h-9zM10.5 3v-1.5h-9v9H3",
    bright: "M8 5a3 3 0 1 0 0 6a3 3 0 1 0 0-6zM8 1v1.5M8 13.5V15M1 8h1.5M13.5 8H15M3 3l1 1M12 12l1 1M13 3l-1 1M4 12l-1 1",
    vivid: "M6 5a4 4 0 1 0 0 8a4 4 0 1 0 0-8zM10 3a4 4 0 1 0 0 8a4 4 0 1 0 0-8z",
    blur: "M3 4.5h7M12 4.5h1.5M5 8h8.5M2 8h1.5M3 11.5h4.5M9.5 11.5h4",
    screens: "M1.5 2.5h13v8.5h-13zM8 11v3M5 14h6",
    nearer: "M6.5 2a4.5 4.5 0 1 0 0 9a4.5 4.5 0 1 0 0-9zM10 10l4 4M4.5 6.5h4M6.5 4.5v4",
    fits: "M1.5 5V1.5H5M11 1.5h3.5V5M14.5 11v3.5H11M5 14.5H1.5V11M5 5.5h6v5H5z",
    lines: "M1.5 3h13M1.5 6.5h13M1.5 10h13M1.5 13.5h13",
    letters: "M1.5 13L5.5 3l4 10M3 9.5h5M11.5 7.5h3M13 7.5v5.5",
    tall: "M2.5 1.5h11M2.5 14.5h11M8 4v8M6 6l2-2 2 2M6 10l2 2 2-2",
    gap: "M2.5 1.5h11v3h-11zM2.5 11.5h11v3h-11zM8 6.5v3",
    pressed: "M2.5 9.5h11v4h-11zM8 1.5v5.5M5.5 4.5L8 7l2.5-2.5",
    ring: "M1.5 4.5h13v7h-13zM4 7h8v2H4z",
    shadow: "M1.5 1.5h9v9h-9z|M12 4.5h2v9.5H4.5v-2H12z",
    fades: "M1.5 2.5h13v11h-13z|M3 4h2.5v8H3zM7 4h1.5v8H7zM10.5 4h.8v8h-.8z",
    runs: "M1.5 5h9M8 2.5L10.5 5 8 7.5M5 8.5v6M2.5 12L5 14.5 7.5 12",
    install: "M8 1.5v8M5 6.5l3 3 3-3M1.5 10.5v4h13v-4",
    up: "M8 14V2.5M3.5 7L8 2.5 12.5 7",
    down: "M8 2v11.5M3.5 9L8 13.5 12.5 9",
    fill: "M1.5 2.5h13v11h-13zM4 5l2 2M4 5h2M4 5v2M12 11l-2-2M12 11h-2M12 11V9",
    choose: "M1.5 13.5v-11H6l1.5 2h7v9z",
    off: "M3 3l10 10M13 3L3 13",
    back: "M6 3L2 7l4 4M2.5 7H10a4 4 0 0 1 0 7H8",
    rename: "M2.5 13.5l.8-3.3 8-8 2.5 2.5-8 8z",
    group: "M1.5 1.5h6v6h-6zM8.5 8.5h6v6h-6zM10 4.5h2v2M6 11.5H4v-2"
};

function edSign(name) {
    var both = (ED_SIGNS[name] || "").split("|");

    return both[0] === "" ? "" : "<svg class=\"edSign\" width=\"14\" height=\"14\" viewBox=\"0 0 16 16\"><path class=\"edDrawn\" d=\"" + both[0] + "\"/>"
        + (both[1] ? "<path class=\"edFilled\" d=\"" + both[1] + "\"/>" : "") + "</svg>";
}

// Which one a tool's name has before it. A name that is not here has none.
var ED_SIGN_OF = {
    "Place": "place", "Size": "size", "Colour": "colour", "Solid": "solid", "Words": "words", "Ends": "round", "Corners": "round", "Picture": "picture",
    "Turned": "turned", "Flip": "flip", "Drawn": "layers", "Brightness": "bright", "Saturation": "vivid", "Blur": "blur", "Shown on": "screens",
    "Zoom %": "nearer", "Across %": "place", "Fits": "fits", "Scanlines": "lines", "Background": "background", "Video": "video", "This game's": "background", "Letters": "letters", "Text size": "letters", "Font": "letters",
    "Height": "tall", "Gap": "gap", "Pressed": "pressed", "Ring": "ring", "Shadow": "shadow", "Words' shadow": "shadow", "Fades to": "fades", "How far": "fades",
    "Screens": "screens", "Runs": "runs", "Install all": "install", "On games": "screens", "Main menu": "screens", "Shows": "list", "Thick": "tall", "Window": "border", "Names": "words", "Shape": "round"
};

// Every row of a column's tools with its symbol before its name, and room for
// one where there is none, so the names begin in one line. Here once, so no
// tool has to remember to have one.
function withTheirSigns(html) {
    return String(html).replace(/(<div class="edRow[^"]*">)<label>([^<]*)<\/label>/g, function (whole, row, name) {
        return row + (ED_SIGN_OF.hasOwnProperty(name) ? edSign(ED_SIGN_OF[name]) : "<span class=\"edSign\"></span>") + "<label>" + name + "</label>";
    });
}

// A part's: every picture has the one, and the small buttons are listed by
// their own names, which are words enough.
function theSignOfAPart(part) {
    return part.indexOf("picture") === 0 ? "picture" : ED_SIGNS.hasOwnProperty(part) ? part : "";
}
