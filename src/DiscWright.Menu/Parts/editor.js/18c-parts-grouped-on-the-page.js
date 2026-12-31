// ------------------------------------------------------- parts grouped

// The part and whatever is grouped with it that is on the screen in sight,
// the part first. A part in no group is only itself.
function edWithItsGroup(part) {
    var names = theGroupOf(theDesign().groups, part), all = [part], at;

    for (at = 0; at < names.length; at++) {
        if (names[at] !== part && edBoxOfPart(names[at])) {
            all.push(names[at]);
        }
    }

    return all;
}

// Whether the parts chosen are one group already, all of it that is on the
// screen in sight and nothing else.
function edTheyAreOneGroup(names) {
    var its = names.length > 1 ? edWithItsGroup(names[0]) : [], at;

    for (at = 0; at < names.length; at++) {
        if (!isAmong(its, names[at])) {
            return false;
        }
    }

    return its.length > 1 && its.length === names.length;
}

function edSetTheGroups(change) {
    edDo(function (design) {
        var groups = change(design.groups || []);

        if (groups.length > 0) {
            design.groups = groups;
        } else {
            delete design.groups;
        }
    });
}

// The parts chosen made one group.
function edGroupTheChosen() {
    var names = edTheChosen();

    if (arranging.part !== "several" || edTheyAreOneGroup(names)) {
        return;
    }

    edSetTheGroups(function (groups) { return theGroupsWith(groups, names); });
}

// Every group any of the parts chosen is in, undone. The parts stay where
// they are and stay chosen.
function edUngroupTheChosen() {
    var names = [], chosen = edTheChosen(), at;

    for (at = 0; at < chosen.length; at++) {
        names = names.concat(theGroupOf(theDesign().groups, chosen[at]));
    }

    if (names.length > 0) {
        edSetTheGroups(function (groups) { return theGroupsWithout(groups, names); });
    }
}

// One part taken out of its group, which stays one while two are left.
function edTakeOutOfItsGroup(part) {
    edSetTheGroups(function (groups) { return theGroupsWithout(groups, [part]); });
}

// Group and Ungroup, for the tools of several chosen.
function edGroupRow() {
    var groups = theDesign().groups, names = edTheChosen(), at, some = false;

    for (at = 0; at < names.length; at++) {
        some = some || whichGroupIsIt(groups, names[at]) > 0;
    }

    return "<div class=\"edRow\">" + edB("Group", "edGroupTheChosen()", false, edTheyAreOneGroup(names))
        + edB("Ungroup", "edUngroupTheChosen()", false, !some) + "</div>"
        + "<div class=\"edNote\">Grouped, a press on one of them takes hold of all of them, until you ungroup them. Press one again to choose it alone. Ctrl+G groups, Ctrl+Shift+G ungroups.</div>";
}

// What is said of a part chosen alone that is in a group.
function edItsGroupTools(part) {
    var groups = theDesign().groups, names = theGroupOf(groups, part), others = [], at,
        html = "<h3>Group " + whichGroupIsIt(groups, part) + "</h3>";

    if (names.length === 0) {
        return "";
    }

    for (at = 0; at < names.length; at++) {
        if (names[at] !== part) {
            others.push(names[at].indexOf("picture") === 0
                ? edFileName(theDesign().pictures[Number(names[at].substring(7))].file)
                : edInASentence(names[at]));
        }
    }

    return html
        + "<div class=\"edNote edNow\">Grouped with " + others.join(", ") + ". Chosen alone, it moves alone.</div>"
        + "<div class=\"edRow\">" + edB("Choose the group", "edChooseThese(edWithItsGroup('" + part + "'))")
        + edB("Take it out", "edTakeOutOfItsGroup('" + part + "')") + "</div>";
}

