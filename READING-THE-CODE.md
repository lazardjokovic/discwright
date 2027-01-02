# Reading the code

The map of the program, then a walk around its middle. `ARCHITECTURE.md` is the plan and the reasoning; this is what actually exists, and where to find each thing.

Open `DiscWright.slnx` in Visual Studio and keep this file open beside it. Double-click it in Solution Explorer and it opens in a tab like anything else.

## The big picture

The program is two halves, built on one rule.

**The one rule: arrows point inward, and the middle points at nothing.** `DiscWright.Core` holds the rules, such as whether it fits, where a set is cut, what a folder is and what a refusal says. It knows no disc, no file, no window and no COM. Everything else may use `Core`, and `Core` uses nothing of ours. That is why the tests over it need no disc and no window, and why `Core` targets plain `net10.0` while the edges target `net10.0-windows`: a Windows API is literally out of its reach. `TheArchitecture` reads the project files and fails if any arrow points the wrong way.

**Underneath, the edges.** Each kind of contact with the outside world is in its own project, behind an interface `Core` declares: `Staging` lays a disc out in a folder, `Menu` writes the menu's files, `Imaging` makes the ISO, `Burning` speaks to the drive, `Platform` reads the real machine, and `Machine` holds the part of that which is the same on every system. They arrive together in one record, `TheMachine`, when the app starts, and the tests hand in stand-ins instead. Changing how burning works changes `Burning` and nothing else.

**On top, the areas.** Everything the window knows and can do lives in `DiscWright.ViewModels`, with no window in it. Since 9 December 2026 it is being taken apart into **areas**, one per feature, each in its own folder under `src/DiscWright.ViewModels/Areas`. Each area owns its own settings and decisions, has its own panel in the window and its own tests, and never reaches into another area. `MakeADisc` is the **main piece**: it makes the areas, hands each what it needs and joins them, and nothing more.

```
              DiscWright.App            the window: MainWindow and its dialogs,
                    |                   each panel bound to its own area
                    v
              MakeADisc                 the main piece: makes the areas, joins them
                    |
   +-------+--------+-------+--------+---------+----------+---------+
   |       |        |       |        |         |          |         |
 games  renaming  the     artwork  music,    drives,   building,  preview,
 list   order,    menu's           sounds,   burning   sets       arranging
        add-ons   look             extras
   |       |        |       |        |         |          |         |
   +-------+--------+-------+--------+---------+----------+---------+
                    |          the areas never reach each other
                    v
              DiscWright.Core           the rules
                    ^
      +--------+----+----+--------+--------+
   Staging   Menu   Imaging  Burning  Platform     the edges, behind interfaces
```

Until an area has moved out, its code is still inside `MakeADisc`, and the map below says so. The map is the list of what is left to move as much as it is a map.

## Where each feature lives

Kept current by every change that moves or adds an area. `TheAreasStayApart` fails if an area folder is not in this table, or if the table names one that is not there.

| Feature | Its area | Its panel | Its tests |
|---|---|---|---|
| The games list: adding folders and what else was in them, taking a row or a game off, clearing out what is left unticked | `Areas/AddingAndTakingOff`, handed the games on it; the screen names the disc and the folder from the first game, carries the ticks and says what changed | `TheListOfGames`, the list; `WhatElseIsInThere` | `TakingFoldersOnTests`, `NothingInAFolderIsLeftOutSilently`, `AddingTheSameFolderAgain`, `TheTreeOfWhatGoesOnIt`, `WhatADropMeans` |
| A folder looked through away from the window before it is taken on, with the files so far, the seconds and a Stop | `Areas/LookingThroughAFolder`, which hands back a disk that already knows what was found, so a folder of games is walked once; the real walk that can be watched and stopped is `WindowsFileSystem` | `LookingThrough`, shown by `MainWindow` only once the wait is noticed | `LookingThroughWhatWasAdded`, `TheGamesInsideAFolder` |
| The order of the games: the arrows, dragging a game or an add-on, sorting from the list of ways or by a heading | `Areas/TheOrder`, handed the games on it; the screen builds a game's branch again and says what changed | `TheListOfGames`, the list's arrows, Sort and headings | `TheOrderOfTheGames`, `ByTheHeadings` |
| Checking that every file is still there, when asked | `Areas/CheckingTheFiles`, joined to the screen by `AFileCheckOnTheScreen`; what is looked at and what is said is `WhatIsStillThere` | `CheckTheFiles`, placed by `TheListOfGames` | `CheckingThatTheFilesAreThere` |
| Undo and Redo on the games list: whatever changed it last, taken back whole and done again | `Areas/UndoOnTheList`, shown the list by the screen after every change; it compares it with the last time, so nothing has to tell it that something is a step. The red rows and whose order it is are handed to it by their areas as `AsItStood` | `UndoAndRedo`, over the list, and Ctrl+Z and Ctrl+Y | `UndoOnTheListOfGames` |
| Renaming a game in place: F2, a double click, Rename on its right click | `Areas/Renaming`, handed the games on it; the screen says whether anything is running and works out what a new name changed | `TheListOfGames`, the list | `RenamingAGameOnTheList` |
| Several versions of a game under one button of the menu, each with a button behind it | `Areas/SeveralVersions`, handed the games on it; the screen reads the list again | `ThePickedGamesOwn` and a game's right click on `TheListOfGames`, both opening `OneButtonForSeveralWindow` | `SeveralVersionsOnTheList` and `SeveralVersionsUnderOneButton` |
| Attaching to the picked game: its own manuals and extras, add-on installers, a patch made of files, a manual made an extra or back | `Areas/AttachingToAGame`, handed the games on it; the screen builds the game's branch again | `ThePickedGamesOwn`, the links under the list | `TheAddOns`, `AttachingAnAddOnByHand`, `APatchMadeOfFiles` |
| The menu's look: list side, font, text size, column, frame, small buttons, loudness | `Areas/TheMenusLook` | `WhatElseGoesOnIt`, the menu's part | `TheMenusFont`, `TheMenusTextSize`, `TheMenusColumnWidth`, `TheMenusSmallButtons`, `HowLoudTheMenuIs`, `TheMenusHeading` |
| Artwork: icon, background, cover, disc face, the menu's font file | `Areas/TheArtwork`; the cover maker is a page on the site, `WhereCoversAreMade` | `WhatElseGoesOnIt`, with `MakeACoverLink` | `PuttingTheArtworkOn`, `AColourBehindTheMenu`, `HowTheBackgroundFits`, `AMovingBackground`, `TheIconNamedAfterTheDisc` |
| Music, sounds, the manual and extras; an OGG goes on as a WAV, `OggAsAWave` over the reader in `Core/Ogg` | `Areas/TheMusicAndExtras` | `WhatElseGoesOnIt` | `TheMenusSounds`, `TheMusicThePickerOffers`, `AnOggForTheMenu`, `TheManualsThePickerOffers`, `TheExtras`, `EachGameHasItsOwn` |
| The blanks somebody owns, and the line under the size | `Areas/TheBlanksOwned` | `TheDiscItself`, More options and the size | `TheBlanksSomebodyHas` |
| The disc's name and icon on a Linux desktop | `Areas/TheNameOnLinux`, offered where DiscWright runs on Linux; the files are written by `WriteTheLinuxNameStep` | `TheDiscItself`, More options, in the Linux window only | `TheNameOnALinuxDesktop`, `ADiscNamedForLinux` |
| The drives as the window sees them: which writer, what is in it, the trays | `Areas/TheDrives` | `TheDiscItself`, Which drive and the line under the size | `TheDiscThatIsActuallyIn`, `WhatTheDrivesMeanToTheWindow`, `TheMainWindowWithoutAWindow` |
| Erasing a disc on its own | `Areas/ErasingADisc` | `TheFoot`, Erase a disc | `ErasingADiscOnItsOwn` |
| Burning one disc or a set | `Areas/BurningADisc`, with `SettlingOnADrive` handed to it and to erasing; a program of somebody's own is asked for by Windows, `OpeningWith` | `TheFoot`, with `BurnWithLink`, hidden for now | `SettlingOnADriveToWriteTo`, `BurningOneDiscAndWatchingIt`, `WalkingThroughASet`, `BurningWithAnotherProgram` |
| Copying a disc or a set to a USB stick, and reading it back | `Areas/CopyingToAStick`, joined to the screen by `AStickOnTheScreen`; what goes on and what stops it is `WhatGoesOnAStick`, the stick is `WindowsSticks` and the image `WindowsImageOpener` | `TheStickLine`, placed by `TheFoot` | `CopyingADiscToAStick`, `AStickForReal` |
| Closing the window while something runs: a build, a burn, an erase or a copy to a stick | `Areas/ClosingDuringARun`, handed everything that runs by `ClosingOnTheScreen`; each of those words its own question as an `IRunThatCanBeLeft`, a burn in `WhatClosingABurnAsks` | `BeforeItCloses`, which hears the window close, and `TheFoot`, which closes it once the run is over | `ClosingInTheMiddleOfARun`, `CopyingADiscToAStick` |
| Building and stopping a build | `Areas/BuildingTheDisc` | `TheFoot` | `BuildingADisc`, `StoppingFromTheWindow`, `KeepingOnlyTheImage`, `AskingBeforeBuildingOver` |
| Sets, and how the games are shared across them | `Areas/ThePlan`, which `Reconsider` on the screen tells what was planned | `TheFoot` | `SeveralGamesOnOneSet`, `ADiscCheckedAgainstItsOwnList` |
| The preview and arranging the menu | `Areas/ThePreview`, asking the plan through the screen; what is arranged comes back to the screen's options | `TheListOfGames` for the two buttons, `MainWindow` for following the page | `SeeingTheMenuFirst`, `OnePreviewOnScreen`, `TheArrangingPageOnItsScreen`, `WhereTheArrangingPageWas`, `ArrangingTheMenu` |
| Saving a project for later, without building | `Areas/SavingForLater`; the screen says whether anything is worth saving, and where | `TheTopLine`, the third button | `SavingItForLater`, `TheProjectFileComesBack` |
| What a project opened again named that did not come back, and finding the games that moved | `Areas/WhatOpeningFound`, handed what opening found by the screen, which opens it; which folder a game is in now is `WhereTheGamesAreNow` | `NotWhereItWasLeft`, the red rows and the amber line under the list | `TheNewsAfterOpening`, `FindingGamesThatMoved` |
| A menu's whole look kept as a `.dwlook` file, and used again | `Areas/KeepingALook`, made by the window it sits in and handed the screen's own doors by `ALookOnTheScreen`, so the screen does not grow; the files are `ALookFile` and `LooksAsFiles` | `WhatElseGoesOnIt`, under the title, and `ALookHandedOver` for one dropped on the list | `KeepingAndUsingALook`, `ALookKeptAsAFile`, `ALookFileOnDisk`, `WhatADropMeans` |
| The looks DiscWright comes with, each with a border of its own | `Areas/TheLooksThatComeWithIt`, which holds the files and their small pictures inside the program; the window writes one out and hands it to `Areas/KeepingALook`, whole or border only | `LooksThatComeWithIt`, opened from `WhatElseGoesOnIt`, under the title | `TheLooksThatComeWithTheApp` |
| Opening a project, starting a new disc | `MakeADisc`, because both set the whole screen and every area in it | `TheTopLine`, its buttons | `ReopeningAProject`, `TheProjectFileComesBack` |
| The program's own look, light or dark, not the menu's | `ChoosingTheLook`, already apart | `TheTopLine`, `HowItDresses` | `TheLookSomebodyChose`, `TheSystemsOwnLook` |
| DiscWright opened while it is open: only one window, and the folders it was opened with | `Areas/OpenedAgain` keeps the folders until they can be added; whether one is open is `OnlyOneOpen`, asked first thing in `App` | nothing of its own, `WhenItIsOpenedAgain` joins it to `MainWindow` | `OnlyOneAtATime` |
| What is new, said once after an update | `Areas/TheNewsSaidOnce`, which holds the words for one version; which version was opened last is `ANoteOfTheVersion`, read first thing in `App` | `TheNewsLine`, placed by `TheTopLine` | `WhatIsNewIsSaidOnce` |
| The short guide: offered once, four steps, opened any time | `Areas/TheShortGuide`, which holds the words, the steps and where the bubble stands; how far the offer got is `ANoteOfTheGuide` | `TheGuideLine` and `TheGuideLink`, placed by `TheTopLine`; `TheGuideOnTheWindow` dims the window and holds `TheGuideBubble` | `TheShortGuideShowsAWayRound` |
| The tick to be told of a new version as it opens | `Areas/ToldOfANewVersion`, handed the look itself by `App`; kept by `ANoteOfBeingTold` | `TheVersionTick`, placed by `TheTopLine` | `BeingToldOfANewVersion` |
| Updating the app | `Areas/UpdatingThisCopy` | `TheTopLine`, the news line | `AskingIfThereIsANewerOne`, `UpdatingFromTheApp` |

One thing is shared and is not an area: **the work**, `TheWork`, beside `MakeADisc`. It holds whether something is running, what it says it is doing, how far it has got and what went wrong, because the window shows one run at a time in one bar and one line. The window binds to it as `Work.Doing`, and the parts that run things are handed it. Its tests are `TheWorkIsShared`.

A second is shared the same way: **the games on it**, `TheGamesOnIt`, beside `MakeADisc`. It holds what was found, the tree of ticks over it, what will be written and the row that is picked, because the window shows one list of games and every part that changes them changes that one. The screen holds it as `OnIt`, and the window still binds to the screen's `Games` and `WhatGoesOnIt`, which read it. Its tests are `TheGamesOnItAreShared`.

## Where each part of the menu lives

The disc's menu and the page it is arranged on are four files, and each is kept as a folder of parts under `src/DiscWright.Menu/Parts`, joined when the menu's project is built:

| The file | What it is | Parts |
|---|---|---|
| `menu.js` | Everything the menu decides, with no page in it, so `cscript` can run it in the tests. On every disc. | 48 |
| `menu.hta.template` | The menu's page: the block written for each disc, the page's own script, the styles and the page. On every disc, as `menu.hta`. | 44 |
| `design.js` | Drawing a menu somebody arranged. Only on a disc whose menu was arranged. | 27 |
| `editor.js` | The arranging page. Never on a disc. | 71 |

The engine that draws the page is Internet Explorer's, which cannot ask for one script from another, so a disc has to get whole files. Joined at the build, it gets the same ones it got when each was one file, and what is read here is files of a size that can be read.

**Each folder has `in-this-order.txt`.** It lists the parts in the order they are joined and says above each, in plain words, what it is for. That list is the detailed map: open it first. A part's name begins with a number, which is its place, so a folder listed by name reads in the order it is joined.

The table below goes the other way, from a feature to the parts that hold it in each file, by their numbers. `TheMenusFilesAreJoined` fails if a part is in none of its rows, or if a row names a part that is not there.

| What it does | `menu.js` | `menu.hta.template` | `design.js` | `editor.js` |
|---|---|---|---|---|
| Starting up, the window, its size and its title | 01 | 01, 02, 05, 06 | | |
| A window with no frame, dragged; the way into the disc and the disc's own things | 11 | 03 | | |
| Which screen opens, what a button stands for, and pressing it | 03, 07, 09 | 10, 12, 13 | | |
| Is the game already installed | 05, 06, 18 | 12 | | |
| A game installed quietly, without GOG's window | 26 | 13b, 18, 21 | | |
| A folder of game files installed like a game | 16, 23, 27 | 13c, 18 | | |
| A game found by the folder it went in | 37, 43 | 13b | | |
| An installer from another shop, installed quietly | 26, 37, 44 | 13b, 13e | | |
| Which of its programs Play starts, when a download is two games | 41, 42 | 13d, 18 | | |
| An add-on installed quietly, without GOG's window | 28 | 15b | | |
| An update installed quietly: the patches one after the other, without GOG's windows | 34 | 15c | | |
| A patch made of files, copied over a game that is a folder of files: several as one button, in their order | 38 | 15d | | |
| An add-on's installer that asks for a folder: which to choose, copied to paste | 39 | 15e | | |
| A set installed quietly, asked once where the game goes | 29 | 20b | | |
| A folder of game files on a set, installed like a game | 30 | 20c | | |
| A game on several discs, installed as one thing: one bar, one word | 31 | 20d | | |
| A set found wherever its discs are: all on one USB stick, a folder each, or the next one in another drive | 21b | 19b | | |
| Uninstalling a game from the menu | 32 | 20e | | |
| Another shop's installer: finding where the game went, and its own uninstaller | 37 | 20g | | |
| Every game on a disc installed in one go | 40 | 11, 20h | | |
| Several versions of a game under one button | 40, 45 | 05b, 09, 10, 11, 11b, 16, 20h | | |
| An install paused and carried on | 33 | 20f | | |
| The panel given room while the menu asks something | 36 | 18b | | |
| The menu drawn bigger on a big screen, and again when the screen changes under it; as big as it was told to open; made bigger by the keys | 35 | 01, 02, 02b, 03, 04, 06, 09 | | 10, 31 |
| Add-ons, and the updates as one button in their order | 04, 08, 18 | 12, 15 | | |
| A list of games: its room, scrolling, and its bar | 02, 14 | 04, 05, 11 | 07, 08 | 04, 15, 17 |
| The first button of every screen at one height, however many lines a heading takes | 02b | 05b, 11 | | |
| What the disc says, readable over any picture | | 22 | 09b | |
| Start again puts letters too dark for the menu's own panel back to light | | | 07b | 10, 29 |
| A panel that fades out to one side | | | 04, 05b, 09b, 11 | 05, 08d, 21, 28, 29 |
| Shadows under the words and the buttons; the games' buttons in colours of their own | | 09, 11, 12 | 04, 07e, 07f, 11 | 05, 06c, 07, 24, 27d, 27f, 28, 29 |
| The heading and the background turned | | 07 | 01b, 04, 05, 06b, 13 | 02, 05, 10, 14, 16, 18, 21, 28, 29, 30 |
| A picture or the background brighter, paler or softer | | 07 | 01b, 02b, 11, 11b | 27f, 27m, 28, 29, 30 |
| The small buttons in colours of their own | | | 04, 07c, 11 | 05, 06c, 07, 24, 27d, 28 |
| The install bar as a part of a design: its colours, thickness and ends | | | 08b | 17b |
| The keyboard and the pointer over a button | 12 | 09 | | |
| Sounds, music, and a background that moves | 13 | 07, 08, 21 | | |
| The manual, the extras and the small corner buttons | 10, 15 | 14 | 03 | |
| A folder of game files copied off the disc to play | 16 | 13 | | |
| Names too long for a button, on more lines or running along it, and words somebody typed | 17, 18, 25 | 10, 12 | 13 | 20 |
| A set of discs: its file, the copy, the swap, the join, the install | 19, 20, 21, 22, 23 | 16, 17, 18, 19, 20 | | |
| The disc check | 24 | 21 | | |
| The styles and the page itself | | 22, 23 | | |
| An arranged menu drawn: the design read, colours, what sits apart, Exit on the main menu only, no Install all, files, coming on to the screen | 41 | | 01, 01b, 02, 04, 05, 06, 06b, 09, 11, 12, 13 | |
| Lines across the pictures, and how strong they are | | 02 | 14 | 27g, 31 |
| Arranging: dragging, snapping, stretching, turning, what lines up | | | 02 | 01, 02, 03, 08, 18, 19, 21 |
| Arranging: the page, its size, the grid, where it was, what it asks of DiscWright | | | | 06, 10, 11, 12, 13 |
| Arranging: several parts chosen and moved at once, and grouped | | | 06c | 08b, 08c, 18b, 18c, 19, 21, 22 |
| Arranging: finding the parts on the page | | | | 14, 15, 16, 17 |
| Arranging: a design written down, parts kept as files, undo and the keys | 41 | | | 05, 07, 22, 27 |
| Arranging: pictures checked first, choosing files, what is cut away | | | | 23, 24, 25 |
| Arranging: "Before it goes on a disc", the checks | | | | 09, 26 |
| Arranging: the tools in their strip and columns, and the background zoomed | | | 13 | 06c, 27b, 27c, 27d, 27e, 27f, 28, 29, 30 |
| Arranging: which game's screen is shown, and the list to choose another | | | | 26, 27b, 27h |
| Arranging: which screens a picture is on, one game's among them | | | 02, 11 | 27h, 27i |
| Arranging: a background for each game, a picture that fills the menu in its own shape | | | 02, 11 | 04, 29, 34 |
| Arranging: a layout for each game | | 05b | 04, 06b | 05, 07, 08d, 27b, 27k, 35 |
| Arranging: panels pulled out of the columns | | | | 12, 12b, 12e, 28, 36 |
| A video behind the menu | 13b | 07b | 01, 04, 11 | 05, 07, 23, 32, 37 |
| Arranging: the page shown round, four steps | | | | 22, 28, 38 |
| Arranging: a part of a menu that came as a ZIP, taken out by `APartInAZip` | | | | 27, 27j |
| Arranging: the whole menu on its other side | | | | 08d, 27c, 27k |
| Arranging: the window with a frame or none, and Try it the same way | | | 04 | 05, 10, 22, 27c, 27l, 28, 29 |
| Arranging: the font worn at once, and another picture behind the menu | | | 04, 07d, 11 | 05, 10, 11, 27, 27c, 30, 32 |
| Arranging: the letters' size and colour, the names, the heading left out, the small buttons' shape and corner, how the background fits | | | 04, 07b, 07g, 11 | 05, 06c, 10, 22, 27, 28, 30, 33 |
| Arranging: the two columns of tools, dragged by their titles, folded to them and put back | | | | 06d, 06h, 12b, 12e |
| Arranging: the question mark that explains the tools | | | | 12b, 12f |
| Arranging: the symbols, and what a right click offers | | | | 06i, 12c, 27n |
| Arranging: the menu moved about by the right button | | | | 06e, 12c |
| Arranging: the window made smaller | | | | 06f, 12d |
| Arranging: what each key is for, and F1, which shows them all | | | | 06g, 22, 22b |
| Arranging: the menu looked at on another screen | 35 | | | 06b, 31 |

**Changing the menu.** Find the row, then the part, in `in-this-order.txt`. The tests run and read the joined files, as built, through `TheMenusFiles`, so nothing in a test names a part.

- **A change that is meant to change the menu** changes the checksums in `tests/fixtures/the-menus-files-joined.txt`, and the reference discs when the file is one a disc carries. Run the suite once with `DISCWRIGHT_WRITE_THE_DISCS=1`, and read what was written again before committing it.
- **A move between parts** must leave those checksums exactly as they were. That is the whole proof that it changed nothing, and it is why a move is never in the same pull request as a change.
- **A new part** is a file in the folder and a line in `in-this-order.txt` with words above it saying what it is for. The build refuses a part that is not on the list, a part on the list that is not there, and a part listed twice. Give it a number that sorts where it is joined, `12b-` between `12-` and `13-`.
- **One trap.** A part is not a script of its own: the parts of one file share everything, as they did when they were one file, and a part cut from the middle of the page's script begins and ends in the middle of it. Nothing may be added between two parts that was not there before.

## How a change is made

- **Adding a feature:** find its row above. It goes in that area, its panel and its tests. If it belongs to no row, it is a new area: a folder under `Areas`, a panel, tests, and a row here. Nothing new goes into `MakeADisc` or `MainWindow`, and a test holds their sizes so they can only shrink.
- **Changing one:** inside its area. If the change seems to need a second area, what the two share belongs in `Core` or is handed to both by the main piece. An area never takes another area.
- **Removing one:** delete the area's folder, its panel, its tests and its row, and the one line in `MakeADisc` that makes it.
- **Moving code** between places changes nothing it does, and is never in the same pull request as a change. Two tests prove a move: `TheWindowStaysJoinedUp` follows every binding in the window, and `TheDiscsAsTheyComeOut` builds four discs and compares every byte.

Every area's own file opens by saying, in plain words, **what it is for, what it owns, what it reads and what it never does**. Read those four first and you have the area. The why and the history come after.

### The rules every change follows

Decided on 17 December 2026, when the menu's files had been cut into parts. Most were already kept; here they are in one place, each with what holds it. A rule a test holds cannot be broken without the build saying so. The two that are habits are marked, because nothing else will catch them.

| | The rule | What holds it |
|---|---|---|
| 1 | **A move is never a change.** A pull request that moves code changes nothing else, and what the discs carry comes out as it was. | `TheDiscsAsTheyComeOut`, `TheMenusFilesAreJoined`, `TheWindowStaysJoinedUp` |
| 2 | **A feature lives in one area.** Nothing new goes into `MakeADisc`, `MainWindow` or any file held to a size. What fits no area is a new area: a folder, tests, and a row on the map. | `TheAreasStayApart`: the sizes, the map |
| 3 | **Areas never reach each other.** What two share goes in `Core`, or the main piece hands it to both. | `TheAreasStayApart.No_area_reaches_into_another_or_into_the_main_piece` |
| 4 | **The machine stays behind an interface.** No area and no rule touches the drive, the disk or Windows itself. | `TheArchitecture` |
| 5 | **The menu decides in `menu.js` and draws in the page.** What can be decided without a page goes in `menu.js`, where `cscript` runs it in a test. `menu.js` never names the page. | `TheMenusFilesAreJoined.The_script_that_decides_never_reaches_for_the_page`, and the tests of `TheMenuScript` |
| 6 | **A part of the menu is on the list and on the map**, with words saying what it is for. | `TheMenusFilesAreJoined`, and the build |
| 7 | **Nothing a part of the menu offers is renamed or taken away before all four folders of `Parts` are searched for it.** The parts of a file are one script, and the page, `design.js` and `editor.js` call into `menu.js` too. Nothing compiles them, so a name that is gone is found only when it is used. | **A habit**, but for one half of it: `TheMenusFilesAreJoined.No_name_is_declared_twice_at_the_top_of_the_menus_scripts` catches a name given to two things. A name taken away is still found only by the tests that run the scripts. |
| 8 | **A test is seen to fail before it is trusted.** Break the code on purpose, watch the right test fail, put it back. Say which results came from a developer's PC and which from CI. | **A habit.** |
| 9 | **A file held to a size only gets smaller.** One at its size loses lines before it gains any. | `TheAreasStayApart.The_main_pieces_only_ever_get_smaller` |
| 10 | **A setting of a menu's design that is a yes, a number or a colour is one row in `DesignRows` and one in `design.js`, 01b.** Tidying, comparing, reading, writing, the disc, the format and templates all go by the rows. | `TheSettingsThatAreOneRow` |

One thing is known not to follow the rules yet, and is no excuse for a second: the window's XAML is one file and not a panel an area.

## The order to read in, for the middle

| | File | Why here |
|---|---|---|
| 1 | `tests/ThePlanner.cs` | The specification, in sentences |
| 2 | `Core/Outcome.cs` | Why a refusal is not an exception |
| 3 | `Core/Refusal.cs` | Why a "no" is a type and not a string |
| 4 | `Core/Media.cs` + `Medium.cs` | Data staying data |
| 5 | `Core/ByteSize.cs` | One decision, made once |
| 6 | `Core/DiscPlanner.cs` | Where a disc is cut, the heart of the rules |
| 7 | `tests/TheArchitecture.cs` | The rule, guarding itself |

Everything not in that list is a record of three or four fields with a comment saying why those fields and not others. Read them when you meet them.

---

## 1. `ThePlanner.cs` — start with the tests

Read the test **names** first, ignoring the bodies:

```
Fills_each_disc_before_starting_the_next
Starts_the_pieces_of_a_cut_file_on_a_disc_of_their_own
Lets_the_files_after_a_cut_share_the_last_piece_disc
Puts_the_extras_on_the_last_disc_where_the_slack_is
Refuses_a_file_bigger_than_a_disc_and_names_it
```

That list is what the program promises. If a promise is missing from it, the program does not make that promise.

The tests use a made-up ten-byte disc, so a test can say `Files(6, 5)` and you can see at a glance that it needs two discs. Real capacities are tested separately in `TheMediaTable`; nothing here depends on their awkward sizes.

**The thing to notice:** not one test touches a file, a folder or a disc. That is the whole payoff of keeping `Core` pure.

---

## 2. `Outcome.cs` — one thing or the other

A method that can refuse returns `Outcome<T>`, which is either `Ok` carrying the answer or `No` carrying a `Refusal`.

```csharp
switch (DiscPlanner.Plan(request))
{
    case Outcome<DiscLayout>.Ok(var layout): Build(layout); break;
    case Outcome<DiscLayout>.No(var refusal): Show(refusal); break;
}
```

You cannot reach the layout without dealing with the refusal, because it is not there until you have looked.

**Why not an exception:** a file too big for a disc is an *answer*, not a failure. v1 threw one and it arrived in front of the words "The build failed:", in front of a sentence calmly explaining that one file was too big.

**The thing to notice:** the constructor is `private`, so only the two cases nested inside it can exist. Nothing anywhere else can add a third.

---

## 3. `Refusal.cs` — a no with its homework done

```csharp
public sealed record Refusal(string Headline, string Because, IReadOnlyList<Figure> Figures, Remedy? Remedy);
```

A type rather than a string, because **a type has fields somebody has to fill in**. Every refusal names the thing, gives both numbers, and offers a way out. Left as a string, the second and third quietly stop happening the first time anyone is in a hurry.

`RemedyKind` lists what the **window can do**, not why the refusal happened: `ChangeMedium`, `EnableSet`, `ChangeOption`, `FocusField`, `PickFolder`, `Nothing`. Framed as reasons it grows a case per refusal for ever; framed as capabilities it is closed, because a window can only be asked to do so many things.

**A known wrinkle, and a fair thing to pick on:** `EnableSet` and `ChangeOption` overlap, because making it a set *is* turning an option on. The two will collapse into one the day a refusal needs to name *which* option it means, which needs a field that does not exist yet. No refusal uses either today, so it is written down rather than guessed at.

See `Refusals.cs` for all four refusals the app can currently make, in one file so the whole voice of the program can be read in one sitting.

---

## 4. `Media.cs` — adding a disc size is one row

```csharp
public static readonly Medium Dvd5 = new("DVD5", "DVD5 4.7 GB", Gib(4.37));
```

Six rows, no branches anywhere. Adding BD-XL or anything else is a line.

**The thing to notice:** `4.37`, not `4.7`. A DVD5 is *sold* as 4.7 GB and *holds* 4.37 GiB. Planning against the number on the box produces a disc that fails at 99 per cent. The sold figure survives only as part of the name.

`Medium` carries **no** `Rewritable` flag and **no** file-size ceiling, and both omissions are deliberate. The tiers are target sizes; whether the disc in the tray is blank or rewritable is read off the drive at burn time. A file-size ceiling belongs to the filesystem, which is why `FileSystems.cs` exists: 6 GB is impossible on ISO9660 and fine on UDF, on the same disc.

---

## 5. `ByteSize.cs` — one decision, made once

Every size a person reads comes from `ByteSize.Describe`. Binary units labelled the way Explorer labels them, because every size somebody compares against came out of Explorer. Being technically right would put our `4.37 GiB` next to Explorer's `4.37 GB` for the same file and leave them wondering which is lying.

Gigabytes get two decimals for a real reason: 4.37 and 4.7 are two different discs, and one decimal prints them as 4.4 and 4.7.

**The thing to notice:** it formats in the machine's own culture, so a Serbian machine reads `4,37 GB`, and there is a test pinning exactly that. That is also why `InvariantGlobalization` is deliberately off for the whole solution. Contrast it with `DiscPlanner`, which formats piece numbers in the **invariant** culture: those are file names, and a file name that changes with the machine's language is a file the join cannot find.

---

## 6. `DiscPlanner.cs` — the only real logic

**Put a breakpoint here.** On this line:

```csharp
long take = Math.Min(room, file.Bytes - offset);
```

Then right-click `Cuts_a_file_too_big_for_one_disc_when_it_is_allowed_to` → **Debug**. Watch `offset` walk 0, 10, 20 as a 25-byte file becomes three pieces on a ten-byte disc. That loop is the entire cutting algorithm.

The shape of the file, top to bottom:

1. **Room** is the disc's capacity minus what the menu and artwork take on every disc. If that leaves nothing, refuse.
2. **Walk the files in order.** First fit: fill a disc, start another. Nothing is reordered to save a disc, because the order is the person's.
3. **A file bigger than a whole disc** is refused by name, or cut if cutting was allowed.
4. **The extras** go on the last disc, where the slack is.

Three decisions in there are not obvious and each has a comment saying why:

- **Pieces start on a fresh disc**, so they run in order and somebody holding disc 3 can see which piece is on it without doing arithmetic.
- **The last piece keeps its slack**, so files after it share its disc instead of starting another.
- **The extras go last, not first.** First fit fills every disc before the last one to the brim, so putting the extras at the front would push a file onto a disc that did not need to exist.

**It is told nothing about games.** It takes a flat list of files. Deciding which games belong on which disc is the layer above it, `WhatWouldBeMade`. Several games that do not fit on one disc share one set there, in the order of the list, or get a disc each when that is asked for, and `ARCHITECTURE.md` explains why.

---

## 7. `TheArchitecture.cs` — the rule guarding itself

Five tests that read the `.csproj` files and fail if the dependency rule is broken.

**The thing to notice:** it reads the *project files*, not the compiled assemblies. `Assembly.GetReferencedAssemblies` lists only what the compiler actually needed, so a project could reference another, use nothing from it yet, and pass. A dependency on paper is already a dependency.

---

## Five things to do rather than read

| | Do this | What you learn |
|---|---|---|
| 1 | **Test → Test Explorer**, Run All | all of them green, in about half a minute |
| 2 | Debug `Cuts_a_file_too_big_for_one_disc_when_it_is_allowed_to` | the cutting loop, one step at a time |
| 3 | Change `PartSuffix` from `".dwpart"` to `".part"`, Run All | **a good many go red**, `ThePlanner` and `TheDiscsAsTheyComeOut` among them. Undo. |
| 4 | Rename a private field from `_was` to `was` | VS underlines it, and the build refuses it |
| 5 | Set `DiscWright.App` as startup, press `F5` | the window, with every area joined up in `MakeADisc` |

Number 3 is the important one. A test suite nobody has watched fail is not known to test anything.

## How to review it rather than tour it

Questions worth asking, because the answers should be "no" and if one is "yes" it is worth saying so:

- **Does a comment restate the code?** A comment here should say *why*, and where there was a surprise it should record what was actually measured. `// loop over the files` is worth less than nothing.
- **Does a test assert the same formula on both sides?** One did. It compared `Gib(0.68)` against the capacity computed by `Gib(0.68)`, so a wrong formula passed happily. It is now literal byte counts.
- **Is a name doing two jobs?** `Manager`, `Helper`, `Utils`, `Data`, `Info` are all absent on purpose. If one appears, the class is doing more than one thing.
- **Can a refusal forget its numbers?** It should not be able to, because `Refusal` has fields for them.
- **Is anything in `Core` that needs a machine to run?** It should be impossible, but say so if you spot it.

Push back on anything that reads oddly. Several of the better decisions in here came from something looking wrong on a second reading.

## What is deliberately missing

So you are not looking for it:

- **A menu's screens as files of their own on the disc.** Since 17 December 2026 the menu's four files are kept as parts and joined at the build: see "Where each part of the menu lives". What a disc carries is still one page and one script holding every screen, because the engine that draws it cannot ask for one script from another, and because the Linux port lifts the joined template word for word.
- **One table of the menu's settings.** A new setting of the look still travels through several files by hand. Declaring each once, with its name in the project file, its default and where the page reads it, comes after the areas.

## A PowerShell to C# phrasebook

The constructs you will actually meet in these files, against what you already write every day.

| PowerShell | C# here | Note |
|---|---|---|
| `@{ Ok = $true; Why = '' }` | `record` | Immutable, compared by value, prints itself readably |
| `$script:MediaTypes` | `public static readonly` | Shared, set once |
| `function Get-Room($s) { }` | `static long Room(PlanRequest r) { }` | Types stated, not inferred at runtime |
| `[string]$path` | `string path` | Same idea, checked at compile time |
| `$x -eq $null` | `x is null` | And `string?` means "may be null", `string` means "never" |
| `@($files)` | `IReadOnlyList<PlanFile>` | A list the caller cannot change behind your back |
| `@(1, 2, 3)` | `[1, 2, 3]` | Collection expression. `[.. list]` copies one |
| `$files \| Where-Object { $_.Ok }` | `files.Where(f => f.Ok)` | `=>` is `{ $_ ... }` with a name for `$_` |
| `$files \| ForEach-Object { $_.Bytes }` | `files.Select(f => f.Bytes)` | |
| `if ($s -match 'x')` | `if (thing is Outcome<T>.No no)` | Pattern matching, and it binds a variable |
| `return @{ Ok = $false; Why = '...' }` | `return Refusals.ThatOneFileIsBiggerThanADisc(...)` | A type instead of a loose hashtable |
| `throw 'too big'` | `return` a `Refusal` | Exceptions are for programming errors only |
| `$sb.ToString()` | `$"{a} and {b}"` | String interpolation, same `$` |
| `#` comment | `//` comment, `///` doc comment | `///` shows up in IntelliSense when you hover |

One habit that transfers directly: v1 is full of comments explaining *why* a thing is the way it is, with the measurement that caused it. That style is the house style here too, and it is the most valuable thing in either codebase.

---

**Keeping this honest:** when a file in the tour changes shape, this file changes with it. A tour that describes code that no longer exists is worse than no tour.
