// An installer from another shop, installed quietly: the page's part. What is
// decided and said is in menu.js under the same name.

// The button on the page that asks where the game goes: its own installer
// instead, for its licence, its language or whatever else it asks. There
// only for a game that has one.
function showItsOwnInstaller(game) {
    document.getElementById("whereOwn").style.display = isFromAnotherShop(game) ? "" : "none";
}

// That button. The next Install asks where the game goes again.
function openItsOwnInstaller() {
    var game = quietly.game;

    hideWhereAGameGoes();
    game.quietFailed = true;
    doTheThing();
    game.quietFailed = false;
}

// Where it went, looked for as after its own window, when it is not where a
// GOG game would be found. What the line says, or nothing.
function whereAnotherShopsWentQuietly(game) {
    return isFromAnotherShop(game) ? findWhereItWent(game) : "";
}
