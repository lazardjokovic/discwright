
// ===========================================================================
// An add-on installed quietly.
//
// A game's extra content arrives as an installer of GOG's own, and its
// button opened that installer's window in front of the menu: Windows'
// question, a language box, a licence to tick, and a window that waited for
// Exit. The owner, on 17 December 2026, asked that an add-on install from
// the disc's menu the same way the game does.
//
// So an add-on the disc says can be installed this way is run saying
// nothing, with the game's bar and the game's words. It is asked no folder
// and told none: measured on the test machine on 18 December 2026 with Metro
// Exodus's two, each found the game's folder by itself and registered itself
// beside the game.
//
// What is here decides and says. The page's part is in menu.hta.template
// under the same name.

// Whether an add-on is installed without its own window: one the disc says
// is GOG's, of a kind that was tried. Not a second time for one whose quiet
// install has already failed while this menu was open: then it is GOG's own
// window, which can say what is wrong in its own words.
function anAddOnInstallsQuietly(addOn) {
    return !!addOn && !!addOn.runs && String(addOn.runs).length > 0 && addOn.quiet === 1 && !addOn.quietFailed;
}

// The whole command: the installer and the switches, and no folder. An
// add-on goes where its game is, and finds that for itself.
function theQuietAddOnCommand(run) {
    return setQuote(run) + " " + QUIET_SWITCHES;
}

// Whether GOG's installers have registered anything since: something that
// was not there before, or something there before with a later date on it,
// which is an add-on put on again. before and after are each what
// whatGogHasRegistered answered, the date each thing was installed by the
// number GOG knows it by.
//
// This is how an add-on is known to be installed, and never the number its
// installer leaves: measured, GOG's installers end every quiet install with
// the number of a crash, the game and its add-ons alike, with everything in
// place.
function gogHasRegisteredSomethingSince(before, after) {
    var id;

    for (id in after) {
        // Something not there before has no date before, which differs too.
        if (after.hasOwnProperty(id) && (!before || before[id] !== after[id])) {
            return true;
        }
    }

    return false;
}

// What a quiet add-on left, as {installed, says}. registered is
// gogHasRegisteredSomethingSince's answer, code the number its installer
// left and read how much it had read, which tell one that never began from
// one that broke, as they do for a game.
function whatAQuietAddOnLeft(name, registered, code, read, discOut) {
    if (registered) {
        return { installed: true, says: name + " is installed." };
    }

    // As whatAQuietInstallLeft has it for a game.
    if (discOut) {
        return {
            installed: false,
            says: name + " was not installed, because the disc was taken out. Put the disc back in, and its button tries again."
        };
    }

    if (aQuietInstallNeverBegan(code, read)) {
        return {
            installed: false,
            says: name + " was not installed, because the installer was not allowed to start or was cancelled. Its button tries again."
        };
    }

    return {
        installed: false,
        says: name + " was not installed. The installer stopped part way. Its button opens GOG's own installer, which says more."
    };
}

// What GOG's installers have registered on this machine: the date each
// thing was installed, by the number GOG knows it by. Empty when it cannot
// be asked.
function whatGogHasRegistered() {
    var UNDER_LOCAL_MACHINE = 0x80000002;
    var bases = ["SOFTWARE" + BACKSLASH + "WOW6432Node" + BACKSLASH + "GOG.com" + BACKSLASH + "Games",
                 "SOFTWARE" + BACKSLASH + "GOG.com" + BACKSLASH + "Games"];
    var there = {}, registry, at, ids, which;

    try {
        registry = wmiFor("default").Get("StdRegProv");
    } catch (noRegistry) {
        return there;
    }

    for (at = 0; at < bases.length; at++) {
        ids = keysUnder(registry, UNDER_LOCAL_MACHINE, bases[at]);

        for (which = 0; which < ids.length; which++) {
            there[at + ":" + ids[which]] = String(
                oneStringFrom(registry, UNDER_LOCAL_MACHINE, bases[at] + BACKSLASH + ids[which], "INSTALLDATE") || "");
        }
    }

    return there;
}
