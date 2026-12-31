// ------------------------------------------- where a picture is shown

// Which screens a picture is on: all of them, the main menu, the games', or
// one game's, chosen from the same list as the game that is shown. A picture
// the size of the menu on the games' screens is a second background, and one
// on a single game's is that game's own. xniwo, discwright#98, 20 December
// 2026, for the main menu and the games; a tester, 26 December 2026, for one
// game: "I figured that's how you'd add banners/other pictures to each game
// separately".

// Which of this disc's games a picture is for, from 0, or -1.
function edWhichGameAPictureIsFor(picture) {
    var only = theGameAPictureIsFor(picture), at;

    for (at = 0; only !== "" && at < DISC.games.length; at++) {
        if (theNameAGameIsKnownBy(DISC.games[at]) === only) {
            return at;
        }
    }

    return -1;
}

// Whether a picture is on no screen this disc has: for a game that is not on
// it, or for the main menu, which a disc of one game does not have.
function edAPictureIsNowhere(picture) {
    return theGameAPictureIsFor(picture) !== "" ? edWhichGameAPictureIsFor(picture) < 0
        : picture.shownOn === "list" && DISC.games.length < 2;
}

// The row of a picture's tools. Not on a disc of one game, which has no main
// menu to tell apart, unless the picture is for a screen it does not have:
// otherwise nothing would say why it is not to be seen.
function edTheScreensOfAPicture(picture, at) {
    var many = DISC.games.length > 1, nowhere = edAPictureIsNowhere(picture), only = theGameAPictureIsFor(picture), html;

    if (!many && !nowhere) {
        return "";
    }

    html = "<div class=\"edRow\"><label>Shown on</label>" + edB("All", "edShowPictureOn(" + at + ", '')", picture.shownOn !== "list" && picture.shownOn !== "games" && only === "");

    if (many) {
        html += edB("Main menu", "edShowPictureOn(" + at + ", 'list')", picture.shownOn === "list")
            + edB("Games", "edShowPictureOn(" + at + ", 'games')", picture.shownOn === "games") + "</div>"
            + "<div class=\"edRow\"><label></label><span id=\"edPicturesGame\" title=\"Show it on one game's screen and no other.\">"
            + edB((only !== "" && !nowhere ? "Only " + edPlain(aNameCutShort(DISC.games[edWhichGameAPictureIsFor(picture)].name, 24)) : "One game") + " &#9662;", "edOpenTheGames(" + at + ")", only !== "") + "</span>";
    }

    html += "</div>";

    return !nowhere ? html
        : html + "<div class=\"edNote edNow\" style=\"color: #FFD24A\">Not shown on this disc: it is for " + (only !== "" ? edPlain(aNameCutShort(only, 60)) + ", which is not on it." : "the main menu, and a disc of one game has none.") + "</div>";
}

function aNameCutShort(name, letters) {
    return name.length > letters ? name.substring(0, letters - 3).replace(/\s+$/, "") + "..." : name;
}

// Beside a picture's name among the parts, when it is not on every screen.
function edWhereAPictureIsSaid(picture) {
    return edAPictureIsNowhere(picture) ? "not on this disc" : DISC.games.length < 2 ? ""
        : theGameAPictureIsFor(picture) !== "" ? "one game" : picture.shownOn === "list" ? "main menu" : picture.shownOn === "games" ? "games" : "";
}

// A picture put on one of them, or on all, and a screen it is on shown, so
// it is not lost from sight the moment that is chosen. game is which, from
// 0, for one game's.
function edShowPictureOn(at, on, game) {
    edDo(function (design) {
        var picture = design.pictures[at];

        if (picture) {
            delete picture.shownOn;
            delete picture.game;

            if (on === "list" || on === "games") {
                picture.shownOn = on;
            } else if (on === "game" && DISC.games[game]) {
                picture.shownOn = "game";
                picture.game = theNameAGameIsKnownBy(DISC.games[game]);
            }
        }
    });

    edGoWhereAPictureIsShown("picture" + at);
}

// To a screen a picture is on, when it is not on the one in sight. A row
// among the parts could be pressed for a picture on another screen, and
// nothing showed which one that was.
function edGoWhereAPictureIsShown(part) {
    var picture = part.indexOf("picture") === 0 ? theDesign().pictures[Number(part.substring(7))] : null;
    var onAGame = theScreenShowing() !== "chooserScreen", game;

    if (!picture || edAPictureIsNowhere(picture) || aPictureIsOnTheScreen(picture, onAGame ? "games" : "list", theNameAGameIsKnownBy(DISC.games[edTheGameShown()]))) {
        return;
    }

    if (picture.shownOn === "list") {
        edShow("chooser");
        return;
    }

    game = edWhichGameAPictureIsFor(picture);

    if (game >= 0) {
        arranging.game = game;
    }

    edShow("game");
}
