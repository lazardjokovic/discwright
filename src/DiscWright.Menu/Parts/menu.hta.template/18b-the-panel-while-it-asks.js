// The panel as it was before the menu asked something, or nothing while it
// asks nothing or had the room: see thePanelWhileItAsks in menu.js.
var THE_PANEL_BEFORE_IT_ASKED = null;

// Called when the page that asks has been drawn, words and all.
function makeRoomForWhatIsAsked() {
    var panel = document.getElementById("panel"), page = document.getElementById("whereScreen");
    var name = document.getElementById("whereName"), under = document.getElementById("underAll");
    var was, now;

    putThePanelBack();
    was = { top: panel.offsetTop, high: panel.offsetHeight };
    now = thePanelWhileItAsks(was.top, was.high, page.offsetTop + page.offsetHeight, WINDOW_HIGH_OF_A_MENU);

    if (now.top === was.top && now.high === was.high) {
        return;
    }

    THE_PANEL_BEFORE_IT_ASKED = {
        top: panel.style.top, height: panel.style.height, nameTop: name.style.top, underTop: under.style.top
    };
    panel.style.top = now.top + "px";
    panel.style.height = now.high + "px";

    // What a design put somewhere of its own is placed from the panel's
    // corner, and stays where it was put.
    if (DESIGNED && DESIGN && DESIGN.heading) {
        name.style.top = (DESIGN.heading.top - now.top - ABOVE_THE_HEADING) + "px";
    }

    if (DESIGNED && DESIGN && DESIGN.line) {
        under.style.top = (DESIGN.line.top - now.top) + "px";
    }
}

function putThePanelBack() {
    var was = THE_PANEL_BEFORE_IT_ASKED;

    if (!was) {
        return;
    }

    THE_PANEL_BEFORE_IT_ASKED = null;
    document.getElementById("panel").style.top = was.top;
    document.getElementById("panel").style.height = was.height;
    document.getElementById("whereName").style.top = was.nameTop;
    document.getElementById("underAll").style.top = was.underTop;
}

// The page that asks put away, and the panel as it was.
function putAwayWhatWasAsked() {
    document.getElementById("whereScreen").style.display = "none";
    putThePanelBack();
}
