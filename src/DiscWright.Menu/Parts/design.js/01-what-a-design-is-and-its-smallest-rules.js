// A menu's design: where its parts sit and what they wear, when somebody
// arranged them.
//
// This file is beside a page only when there is something for it to do: on a
// disc whose menu was arranged, and beside a preview somebody is arranging.
// A disc nobody arranged does not carry it, and its page asks for none of
// it: every call into this file from the page is behind DESIGNED, which is
// whether this file was read.
//
// It is apart from menu.js so that a change to how a design is drawn cannot
// disturb installing, playing or checking a disc, and so that menu.js stays
// what the Linux port lifts. It leans on menu.js for onTheDisc and the
// corner buttons' own rules, and on the page for DISC and DESIGN.
//
// The top half is rules with no page in them, which cscript checks. The
// bottom half puts them on the page.
//
// JScript, as menu.js is. No let, no const, no JSON, no trailing commas.

// A menu's design is where its parts sit and what they wear, when somebody
// arranged them rather than choosing from the lists: a border over the
// picture, the panel anywhere and any size, pictures placed about it, the
// buttons wearing a picture of their own. The prototype of December 2026,
// after xniwo's "preview as an editor", discwright#98.
//
// Everything a page does with a design goes through theDesignOf first, so
// nothing a file says reaches the page as anything but a number inside the
// stage, one of a few words, a colour of six figures or the name of a file
// beside the page. A disc with no design, which is every disc before this,
// answers null and is drawn exactly as it always was.

var STAGE_WIDE = 760;
var STAGE_HIGH = 480;

// A whole number between two others, or what it is otherwise.
function aNumberWithin(value, least, most, otherwise) {
    var number = Math.round(Number(value));

    if (value === null || value === undefined || value === "" || isNaN(number)) {
        return otherwise;
    }

    return number < least ? least : number > most ? most : number;
}

// A colour as the page writes one: a hash and six figures, in capitals, or
// nothing at all.
function aColourOrNothing(text) {
    var said = String(text === null || text === undefined ? "" : text);

    return /^#[0-9A-Fa-f]{6}$/.test(said) ? said.toUpperCase() : "";
}

// A colour as a page says it is wearing it: a disc's as it was written, and a
// browser's as "rgb(27, 40, 56)".
function aColourAsWritten(said) {
    var parts = /^rgba?\((\d+), *(\d+), *(\d+)/.exec(String(said || "")), text = "#", at;

    if (!parts) {
        return String(said || "");
    }

    for (at = 1; at <= 3; at++) {
        text += (Number(parts[at]) < 16 ? "0" : "") + Number(parts[at]).toString(16);
    }

    return text.toUpperCase();
}

// One of a few words, or the first of them.
function oneWordOf(said, words) {
    var word = String(said === null || said === undefined ? "" : said).toLowerCase(), at;

    for (at = 0; at < words.length; at++) {
        if (words[at] === word) {
            return word;
        }
    }

    return words[0];
}

// The name of a file of the design, or nothing. On a disc it is a name this
// program wrote, under the page's own folder: letters, figures, a dot, a dash
// and a slash, never two dots together and never a drive. While somebody is
// arranging the menu it may be any picture on their machine, and then the
// only thing kept out is what would end the quotes it is written in.
function aFileOfTheDesign(name, anywhere) {
    var said = String(name === null || name === undefined ? "" : name);

    if (said === "" || said.length > 400) {
        return "";
    }

    if (anywhere) {
        return /["'<>\r\n]/.test(said) ? "" : said;
    }

    return /^[A-Za-z0-9_\-\/]+\.[A-Za-z0-9]+$/.test(said) && said.indexOf("..") < 0 && said.charAt(0) !== "/" ? said : "";
}

// The video behind the menu, or nothing: a file of the design that is one.
// AVideoForTheMenu.Endings.
function aVideoOfTheDesign(name, anywhere) {
    var said = aFileOfTheDesign(name, anywhere);

    return /\.(mp4|m4v|mov)$/i.test(said) ? said : "";
}

// A box on the stage, kept on it: never narrower or shorter than it may be,
// never wider or taller than the stage, and never off its edge.
function aBoxOnTheStage(given, leastWide, leastHigh, otherwise) {
    if (!given || typeof given !== "object") {
        return otherwise || null;
    }

    var wide = aNumberWithin(given.width, leastWide, STAGE_WIDE, otherwise ? otherwise.width : leastWide);
    var high = aNumberWithin(given.height, leastHigh, STAGE_HIGH, otherwise ? otherwise.height : leastHigh);

    return {
        left: aNumberWithin(given.left, 0, STAGE_WIDE - wide, 0),
        top: aNumberWithin(given.top, 0, STAGE_HIGH - high, 0),
        width: wide,
        height: high
    };
}

