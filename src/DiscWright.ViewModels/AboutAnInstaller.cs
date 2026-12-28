using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// Whether the one program picked out of a folder starts the game or installs
/// it: when that is asked, in which words, and what the answer makes of the
/// folder.
/// </summary>
/// <remarks>
/// Asked while the game is added, because it changes what the game is. Only
/// when it could be either: a program called like an installer, one that says
/// it is, or one that is nearly all the folder holds. The game in the middle
/// of its own data is asked nothing about.
/// </remarks>
public static class AboutAnInstaller
{
    public static GameFolder Asked(GameFolder game, IFileFacts? facts, Func<AQuestion, bool>? ask)
    {
        if (game.Installer is not null || game.LauncherCandidates is not [ListedFile program])
        {
            return game;
        }

        // Picked out of several, a 32 bit one and a 64 bit one as a rule. It
        // installs, and is never the game.
        if (AnInstallerFromAnotherShop.IsAWindowsInstaller(program))
        {
            return game.InstalledBy(program);
        }

        if (ask is null)
        {
            return game;
        }

        bool looksLikeOne = AnInstallerFromAnotherShop.IsCalledOne(program.Name)
            || facts?.SaysItInstalls(System.IO.Path.Combine(game.Path, program.RelativePath)) == true;

        if (!looksLikeOne && !AnInstallerFromAnotherShop.IsNearlyAllThereIs(game, program))
        {
            return game;
        }

        // The likely answer is the one offered first, and it is not always
        // the same one of the two.
        return ask(TheQuestion(program.Name, looksLikeOne)) == looksLikeOne ? game.InstalledBy(program) : game;
    }

    /// <summary>The words, with whichever answer is likely first.</summary>
    public static AQuestion TheQuestion(string program, bool looksLikeOne)
    {
        const string Installs = "It installs the game";
        const string Starts = "It is the game";

        return new AQuestion(
            $"Does {program} install the game?",
            $"If it does, the menu's Install button opens {program} in its own window, and when it is done the menu "
                + "looks for where the game went, so that Play starts it. If it is the game itself, Install copies the "
                + "folder to the PC and Play starts it from there.",
            looksLikeOne ? Installs : Starts,
            looksLikeOne ? Starts : Installs)
        {
            IfClosed = AnAnswer.TheLikelyOne,
        };
    }
}
