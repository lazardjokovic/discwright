
// ===========================================================================
// An add-on's installer that asks for a folder.
//
// GOG's own installers find the game by themselves. A patch or a mod from
// anywhere else opens a window and asks which folder the game is in, and the
// menu, which put the game there, left somebody to remember it.
//
// So while such an installer is open the line under the buttons says which
// folder to choose, and the folder is copied, so it can be pasted in.
//
// What is here only says. The copying is in menu.hta.template under the
// same name.

// The line while an add-on's own window is open. folder is where the game
// is, or nothing when that is not known, and copied is whether it was put
// where Paste takes from.
function whatAnInstallerMayAskSays(name, folder, copied) {
    var where = withoutTheLastSlash(String(folder || ""));

    // The root of a drive is where nobody keeps one game, so it is not told.
    if (where.length < 4) {
        return whatInstallingSays(name);
    }

    return "Installing " + name + ". If it asks for a folder, choose " + where
        + (copied ? " (copied, so you can paste it)." : ".");
}

// What an update is called in that line: its button's words, in a sentence.
function whatInstallingTheUpdateIs(addOns) {
    return "the update" + String(whatTheUpdateButtonSays(addOns) || "Update").substring("Update".length);
}
