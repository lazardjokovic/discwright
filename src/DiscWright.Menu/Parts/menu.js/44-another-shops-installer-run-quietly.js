// ===========================================================================
// An installer from another shop, installed quietly.
//
// One made with Inno Setup takes the same switches as GOG's, which are made
// with it too. So the menu asks where the game goes and installs it with its
// own bar, and the disc says of which games that is so: see
// AnInnoSetupInstaller, in the app.
//
// Three things are not as they are with GOG's. Such an installer may have
// something of its own to ask, so the page has a button that opens it. Where
// the game went is looked for afterwards, because no other shop writes it
// where GOG does. And on a set of discs it opens its own window as it always
// did: what it keeps beside it has names nobody can count on.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

function isFromAnotherShop(game) {
    return !!game && game.other === 1;
}

// The page before it, with its own note. The licence is not a file in the
// game's folder as GOG's is: its own window is where it can be read.
function thePageOfAnotherShops(page, game) {
    if (isFromAnotherShop(game) && page.note) {
        page.note = "Installing accepts the game's licence. Its own installer shows it, and anything else it asks.";
    }

    return page;
}

// What is said after one, which is written of GOG's.
function saidOfAnotherShops(says, game) {
    return isFromAnotherShop(game) ? String(says).replace("GOG's own installer", "the game's own installer") : says;
}
