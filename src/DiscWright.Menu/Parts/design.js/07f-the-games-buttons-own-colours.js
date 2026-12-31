// --------------------------------- the games' buttons in colours of their own
//
// Every button of the list and under it had one set of colours, so the games
// could not stand out from Exit and Manual, nor the other way round. Agreed
// 31 December 2026. The same four things the small buttons may have of their
// own, and read by the same rule: theSmallButtonsOwn. What is not said is as
// the buttons have it.
//
// The games are what is in the list of the main menu, a game's versions and
// Install all with them.
function theRulesTheGamesButtonsWear(design, ink) {
    var own = design ? theSmallButtonsOwn(design.gamesButtons) : null, buttons = design && design.buttons ? design.buttons : null;
    var says = "", ring, share;

    if (!own) {
        return "";
    }

    // A picture is the whole button, and its letters are what is left to say.
    if (!(buttons && buttons.picture)) {
        if (own.colour || own.opacity !== undefined) {
            share = own.opacity === undefined ? buttons ? buttons.opacity : 22 : own.opacity;
            says += aColourLetThrough(own.colour || (buttons ? buttons.colour : "#122026"), share) + " ";
        }

        says += own.edge ? "border: 1px solid " + own.edge + "; " : "";
    }

    says += own.words ? "color: " + own.words + "; " : "";

    if (says === "") {
        return "";
    }

    // These say more than the page's own rules for a lit button and one that
    // cannot be pressed, so those are said over again.
    ring = buttons && buttons.lit ? buttons.lit : aColourOrNothing(ink) || "#CBD6DB";

    return "#gameList .btn { " + says + "}\n"
        + (buttons && buttons.picture ? "" : "#gameList .btn[data-keys] { border-color: " + ring + "; }\n")
        + "#gameList .btn.dead, #gameList .btn.dead[data-keys] { color: #5E727A; "
        + (buttons && buttons.picture ? "" : "border-color: #1A2429; " + aColourLetThrough("#0A1114", 18) + " ") + "}\n";
}
