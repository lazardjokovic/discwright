// The words on the menu's own buttons that somebody may change, double
// clicking them on the page a menu is arranged in. Asked for by the owner on
// 11 December 2026, who double clicked a button to rename it and found
// nothing happened. Only what a button says to do: what the menu says while
// it works, "Installing..." and the like, keeps its meaning.
//
// Longest first, so "Copy and play" is found before anything shorter that
// begins it.
var WORDS_A_MENU_SAYS = ["Copy and install", "Copy and play", "Install", "Manual", "Extras", "Play", "Back", "Exit"];

// The menu's buttons that always say the same, by id, with what they say.
var THE_BUTTONS_OWN_WORDS = {
    chooserManual: "Manual", chooserExtras: "Extras", chooserExit: "Exit", chooserBack: "Back",
    manual: "Manual", extras: "Extras", back: "Back", gameExit: "Exit"
};

// What a button says, in the words chosen for it: the whole of it when it is
// one of the menu's own words, or the start of it when it begins with one,
// so "Install disc 1 of 2" becomes "Begin disc 1 of 2". Anything else, and
// anything with no words chosen, as it is.
function inTheWordsChosen(says, words) {
    var text = String(says === null || says === undefined ? "" : says), i, own;

    if (!words || typeof words !== "object") {
        return text;
    }

    for (i = 0; i < WORDS_A_MENU_SAYS.length; i++) {
        own = WORDS_A_MENU_SAYS[i];

        if (typeof words[own] === "string" && words[own].length > 0
            && (text === own || text.substring(0, own.length + 1) === own + " ")) {
            return words[own] + text.substring(own.length);
        }
    }

    return text;
}

// Whether what a button says is in words somebody chose for it.
function theWordsWereChosen(says, words) {
    return inTheWordsChosen(says, words) !== String(says === null || says === undefined ? "" : says);
}

// What a style is told about the letters of a game's name: as the list in
// DiscWright's window has it, or all capitals or all small letters when the
// look asks for them. Names begun with capitals are no style's to write:
// see aGamesNameAsWritten.
//
// The menu wrote everything in capitals, whatever was typed. xniwo,
// 12 December 2026, asked for the choice, and for a week a name was in
// capitals unless somebody had typed a different one. That left the list
// saying "Doom" and the menu DOOM, and typing "Doom" changed nothing, since
// a name typed the same as the one a game came with counted as not typed:
// xniwo again, 20 December. The owner, 21 December: the menu shows a game's
// name as the list shows it, and anything else is chosen in the look.
function howAGamesNameIsWritten(look) {
    var names = look ? look.names : "";

    return names === "capitals" ? "uppercase" : names === "small" ? "lowercase" : "none";
}

// A game's name as the menu writes it: as it is, but for a look that begins
// its words with capitals. xniwo, discwright#98, 20 December 2026: "an auto
// lower case / higher case / mixed case (first word a capital) option".
function aGamesNameAsWritten(look, name) {
    var says = String(name === null || name === undefined ? "" : name);

    return look && look.names === "first" ? inFirstCapitals(says) : says;
}

// The words that stay small inside a name, unless one begins it or begins
// what follows a colon or a dash.
var WORDS_LEFT_SMALL = " a an and as at by for from in of on or the to vs with ";

// A name with its words begun with capitals. One written all in capitals or
// all in small letters says nothing of which it wants, and is written anew:
// "HEART OF DARKNESS" is "Heart of Darkness". One with both was written by
// somebody who chose, so only what begins a word is touched, and "BioShock"
// and "DOOM Eternal" stay.
function inFirstCapitals(name) {
    var anew = name === name.toUpperCase() || name === name.toLowerCase();
    var words = name.split(" "), begins = true, at, word;

    for (at = 0; at < words.length; at++) {
        word = words[at];

        if (anew) {
            words[at] = aWordWrittenAnew(word, begins);
        } else if (begins || !isLeftSmall(word)) {
            words[at] = begunWithACapital(word);
        }

        // A run of spaces is empty words, which begin nothing.
        if (word !== "") {
            begins = /[:\-]$/.test(word);
        }
    }

    return words.join(" ");
}

function isLeftSmall(word) {
    return word !== "" && WORDS_LEFT_SMALL.indexOf(" " + word + " ") >= 0;
}

// One word of a name written all in one kind of letter.
function aWordWrittenAnew(word, begins) {
    var small = word.toLowerCase(), parts, at;

    // "II", "XIV", "3D" and "S.T.A.L.K.E.R." are capitals however they came.
    if (/^x{0,2}(ix|iv|v?i{0,3})[:,]?$/.test(small) || /^\d+[a-z]$/.test(small) || /^([a-z]\.){2,}[a-z]?:?$/.test(small)) {
        return word.toUpperCase();
    }

    if (!begins && isLeftSmall(small)) {
        return small;
    }

    parts = small.split("-");

    for (at = 0; at < parts.length; at++) {
        parts[at] = begunWithACapital(parts[at]);
    }

    return parts.join("-");
}

// The first letter of a word a capital, past a bracket or a quote before it.
function begunWithACapital(word) {
    var at, letter;

    for (at = 0; at < word.length; at++) {
        letter = word.charAt(at);

        if (letter.toUpperCase() !== letter.toLowerCase()) {
            return word.substring(0, at) + letter.toUpperCase() + word.substring(at + 1);
        }

        // "3rd" begins with its figure.
        if (/\d/.test(letter)) {
            return word;
        }
    }

    return word;
}

// The same for a heading: one somebody typed as they typed it, a game's
// name standing in for it as a game's name is written, and anything else,
// which is the disc's own name, left to the menu's capitals.
function howAHeadingIsWritten(look, otherwiseIsAGamesName) {
    if (theHeadingWasTyped(look)) {
        return "none";
    }

    return otherwiseIsAGamesName === true ? howAGamesNameIsWritten(look) : "";
}

// Whether the heading over the main menu is one somebody typed, and showing.
function theHeadingWasTyped(look) {
    return !!look && look.headingHidden !== true && !!look.heading && String(look.heading).length > 0;
}

// What a style is told about the case of its letters: left alone for what
// was typed, and nothing, which leaves the menu's capitals, for the rest.
function asItWasTyped(typed) {
    return typed === true ? "none" : "";
}

// Which of the menu's own words a button says now, or begins with, chosen
// words or not, or nothing. The page that arranges asks it of a button
// double clicked.
function theOwnWordOf(says, words) {
    var text = String(says === null || says === undefined ? "" : says), i, own, chosen;

    function begins(with_) {
        return text === with_ || text.substring(0, with_.length + 1) === with_ + " ";
    }

    for (i = 0; i < WORDS_A_MENU_SAYS.length; i++) {
        own = WORDS_A_MENU_SAYS[i];
        chosen = inTheWordsChosen(own, words);

        if (begins(own) || begins(chosen)) {
            return own;
        }
    }

    return "";
}
