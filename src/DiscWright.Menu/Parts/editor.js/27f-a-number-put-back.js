// ----------------------------------------------- a number put back

// The last in every row with a minus and a plus: the number as it comes, in
// one press. xniwo, discwright#98, 25 December 2026: "A 'Default', 'Reset',
// or '100%' button next to any - and + zoom function in the menu". The
// heading and the background had one each, called two things and a row below
// the numbers they were for, and the others had none. How many the list
// shows has none still: a list comes as tall as the panel has room for, which
// Back in the panel gives it again.
//
// Grey when the number is already as it comes. Its hint says which that is.
function edResetB(does, already, to) {
    return "<span title=\"Back to " + to + "\">" + edB("Reset", does, false, already) + "</span>";
}

// What a number comes as, in a menu nobody arranged.
function edAsItComes(id) {
    var key = edKeyOf(id);

    // A picture is all there until it is made see-through.
    return edIsOfAChange(key) ? edIsOfAChange(key).comes
        : key === "size" ? howBigAnIconComes(edIconNamed(arranging.part).ofTheWindow === true)
        : id.indexOf("picture") === 0 || id === "smallButtons.opacity" || id === "gamesButtons.opacity" ? edHowSolidItComes(id)
        : key === "fadeOver" ? A_PANEL_FADES_OVER
        : key === "scanlines" || key === "wordShadow" || key === "shadow" ? 0
        : edWhatHolds({ pictures: [] }, id, false)[key];
}

// The same for a row that stands for several parts: each to its own.
function edReset(ids) {
    edDo(function (design) {
        var each = ids.split(" "), at;

        for (at = 0; at < each.length; at++) {
            // How solid the small buttons come is the look's to say, so
            // nothing said of it is what puts them back.
            if (each[at] === "smallButtons.opacity") {
                delete edSmallButtonsOf(design).opacity;
            } else if (each[at] === "gamesButtons.opacity") {
                delete edGamesButtonsOf(design).opacity;
            } else {
                edSetEach(design, each[at], edAsItComes(each[at]));
            }
        }

        DISC.design = theDesignOf(DISC, true);
    });
}

function edResetEach(ids) {
    var each = ids ? ids.split(" ") : [], at, as = [], already = true, now;

    if (!ids) {
        return edB("Reset", "", false, true);
    }

    for (at = 0; at < each.length; at++) {
        // A small button nobody sized says 0 of itself.
        now = edValueOfEach(each[at]);
        now = now === "" && edIsOfAChange(edKeyOf(each[at])) ? edAsItComes(each[at]) : now || (edKeyOf(each[at]) === "size" ? edAsItComes(each[at]) : 0);
        already = already && now === edAsItComes(each[at]);
        as.push(edAsItComes(each[at]));
    }

    return edResetB("edReset('" + ids + "')", already, as.join(" and "));
}
