// -------------------------------------------------------- parts grouped
//
// Parts somebody grouped, chosen and moved as one from then on. xniwo,
// discwright#98, 20 December 2026: "Also consider a manual group-ungroup
// option." Only the page that arranges asks after them: a disc draws every
// part where it is, grouped or not, and does not carry them.
//
// A group is its parts' names with a space between, "panel picture0", and
// every part is in one group at the most.
var PARTS_THAT_GROUP = ["panel", "heading", "list", "actions", "exit", "line", "bar", "corner", "windowButtons"];

// The groups of a design tidied: only parts there are, each once, and no
// group of fewer than two. became says which picture each picture given has
// become, since one whose file is not taken moves up all that follow it.
function theGroupsOf(given, became) {
    var groups = [], had = {}, at, each, names, kept, name;

    for (at = 0; Object.prototype.toString.call(given) === "[object Array]" && at < given.length; at++) {
        names = String(given[at]).split(" ");
        kept = [];

        for (each = 0; each < names.length; each++) {
            name = aPartThatGroups(names[each], became);

            if (name && !had["a " + name]) {
                had["a " + name] = true;
                kept.push(name);
            }
        }

        if (kept.length > 1) {
            groups.push(kept.join(" "));
        }
    }

    return groups;
}

function aPartThatGroups(name, became) {
    var at, picture = /^picture(\d{1,2})$/.exec(name);

    if (picture) {
        at = became[Number(picture[1])];
        return at === undefined || at < 0 ? "" : "picture" + at;
    }

    for (at = 0; at < PARTS_THAT_GROUP.length; at++) {
        if (PARTS_THAT_GROUP[at] === name) {
            return name;
        }
    }

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if ("icon." + ICONS_OF_A_MENU[at].name === name) {
            return name;
        }
    }

    return "";
}

