// ------------------- the rows for brightness, saturation and blur
//
// The same three for an added picture and for the background: what is done
// with them is 02b and 11b, in what draws the design.

var ED_CHANGES = [
    { keys: ["light", "backgroundLight"], label: "Brightness", comes: 0, least: -100, most: 100, by: 10 },
    { keys: ["vivid", "backgroundVivid"], label: "Saturation", comes: 100, least: 0, most: 200, by: 10 },
    { keys: ["blur", "backgroundBlur"], label: "Blur", comes: 0, least: 0, most: 20, by: 1 }
];

// Which of the three a setting is, or null for any other.
function edIsOfAChange(key) {
    var at;

    for (at = 0; at < ED_CHANGES.length; at++) {
        if (ED_CHANGES[at].keys[0] === key || ED_CHANGES[at].keys[1] === key) {
            return ED_CHANGES[at];
        }
    }

    return null;
}

function edAChangeInWords(change, value) {
    return change.label === "Blur" ? (value > 0 ? value + " px" : "none") : change.comes === 0 && value > 0 ? "+" + value + "%" : String(value).replace("-", "&#8211;") + "%";
}

function edTheChangeRows(whose, keys, says) {
    var html = "", at, change, value;

    for (at = 0; at < keys.length; at++) {
        change = edIsOfAChange(keys[at]);
        value = says[keys[at]] === undefined ? change.comes : says[keys[at]];
        html += "<div class=\"edRow\"><label>" + change.label + "</label>" + edB("&#8211;", "edStep('" + whose + keys[at] + "', -" + change.by + ")", false, value <= change.least)
            + "<b>" + edAChangeInWords(change, value) + "</b> &nbsp;" + edB("+", "edStep('" + whose + keys[at] + "', " + change.by + ")", false, value >= change.most) + edResetEach(whose + keys[at]) + "</div>";
    }

    return html;
}

function edTheChangeSays(holdsStill) {
    return (holdsStill ? "<div class=\"edNote edNow\">Changed, a picture that moves holds still here and in Try it. On the disc it moves.</div>" : "")
        + "<div class=\"edNote\">The copy on the disc is made so. Your own file stays as it is.</div>";
}

function edTheBackgroundsChange() {
    return edHasABackground() ? edTheChangeRows("background.", ["backgroundLight", "backgroundVivid", "backgroundBlur"], theDesign()) + edTheChangeSays(false) : "";
}
