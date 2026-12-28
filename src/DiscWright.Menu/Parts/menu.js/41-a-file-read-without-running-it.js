// What a file of a design says, read without running a word of it.
//
// A design's file is text somebody else may have written: a part of a menu
// or a whole template, passed from hand to hand. The quick way to read one
// in this engine is to run it, and a file that is run can do anything the
// person at the keyboard can. So it is read here a character at a time, and
// the only things that can come out are numbers, yes and no, text, lists and
// things with names. Anything else in the file, and the answer is null.
//
// Kept small on purpose as well: no file of a design is long, deep or has a
// thousand of anything, and one that is was not made by arranging a menu.
var MOST_A_DESIGNS_FILE_HOLDS = 200000;
var DEEPEST_A_DESIGNS_FILE_GOES = 8;
var MOST_IN_ONE_LIST = 100;

function whatAFileSays(text) {
    var said = String(text === null || text === undefined ? "" : text);
    var at = 0, deep = 0, value;

    function no() {
        throw new Error("not a design");
    }

    function space() {
        while (at < said.length && " \t\r\n".indexOf(said.charAt(at)) >= 0) {
            at++;
        }
    }

    function word(spelt, means) {
        if (said.substr(at, spelt.length) !== spelt) {
            no();
        }

        at += spelt.length;

        return means;
    }

    function number() {
        var found = /^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+\-]?[0-9]+)?/.exec(said.substr(at, 40));

        if (!found) {
            no();
        }

        at += found[0].length;

        return Number(found[0]);
    }

    function words() {
        var out = "", c, hex;

        at++;

        while (true) {
            if (at >= said.length) {
                no();
            }

            c = said.charAt(at++);

            if (c === "\"") {
                return out;
            }

            if (c.charCodeAt(0) < 32) {
                no();
            }

            if (c !== "\\") {
                out += c;
                continue;
            }

            c = said.charAt(at++);

            if (c === "u") {
                hex = said.substr(at, 4);

                if (!/^[0-9A-Fa-f]{4}$/.test(hex)) {
                    no();
                }

                out += String.fromCharCode(parseInt(hex, 16));
                at += 4;
            } else if (c === "\"" || c === "\\" || c === "/") {
                out += c;
            } else if (c === "n") {
                out += "\n";
            } else if (c === "r") {
                out += "\r";
            } else if (c === "t") {
                out += "\t";
            } else if (c === "b") {
                out += "\b";
            } else if (c === "f") {
                out += "\f";
            } else {
                no();
            }
        }
    }

    function anything() {
        var c, thing, name, held, count = 0;

        space();
        c = said.charAt(at);

        if (c === "{" || c === "[") {
            if (++deep > DEEPEST_A_DESIGNS_FILE_GOES) {
                no();
            }

            at++;
            thing = c === "{" ? {} : [];
            space();

            if (said.charAt(at) === (c === "{" ? "}" : "]")) {
                at++;
                deep--;

                return thing;
            }

            while (true) {
                if (++count > MOST_IN_ONE_LIST) {
                    no();
                }

                if (c === "{") {
                    space();

                    if (said.charAt(at) !== "\"") {
                        no();
                    }

                    name = words();
                    space();

                    if (said.charAt(at++) !== ":") {
                        no();
                    }

                    held = anything();

                    // A plain name only, and never one every thing already
                    // has, like toString: a file does not get to replace those.
                    // With single spaces inside it, because a button's new
                    // words are kept under its old ones, "Copy and play".
                    if (name.length <= 40 && /^[A-Za-z][A-Za-z0-9]*( [A-Za-z0-9]+)*$/.test(name) && Object.prototype[name] === undefined) {
                        thing[name] = held;
                    }
                } else {
                    thing.push(anything());
                }

                space();
                held = said.charAt(at++);

                if (held === (c === "{" ? "}" : "]")) {
                    deep--;

                    return thing;
                }

                if (held !== ",") {
                    no();
                }
            }
        }

        if (c === "\"") {
            return words();
        }

        if (c === "t") {
            return word("true", true);
        }

        if (c === "f") {
            return word("false", false);
        }

        if (c === "n") {
            return word("null", null);
        }

        return number();
    }

    if (said.length > MOST_A_DESIGNS_FILE_HOLDS) {
        return null;
    }

    // The mark some programs put at the start of a file.
    if (said.charCodeAt(0) === 65279) {
        at = 1;
    }

    try {
        value = anything();
        space();

        if (at !== said.length) {
            no();
        }
    } catch (notADesign) {
        return null;
    }

    return value;
}

