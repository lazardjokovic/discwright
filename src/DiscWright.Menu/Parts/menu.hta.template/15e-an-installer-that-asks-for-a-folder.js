
// ===========================================================================
// An add-on's installer that asks for a folder, the page's part. See the
// same name in menu.js for what it is for.
// ===========================================================================

// Copies a folder's path, so it can be pasted into the installer's window.
// False when Windows would not have it, and then nothing says it is copied.
function theFolderIsCopied(folder) {
    try {
        return window.clipboardData.setData("Text", folder) === true;
    } catch (noClipboard) {
        return false;
    }
}

// Says that an add-on's own window is open, and which folder the game is in.
function sayWhichFolderToChoose(game, name) {
    var where = whereTheGameIs(game.match || game.name);
    var folder = where ? withoutTheLastSlash(String(where.dir || "")) : "";

    sayUnderneath(whatAnInstallerMayAskSays(name, folder, folder.length > 3 && theFolderIsCopied(folder)));
}
