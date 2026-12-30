# DiscWright

Turn a GOG offline installer into a real game disc. It shows the game's own icon and name in This PC, opens a menu when it goes in, and installs the game years from now on a machine that has never heard of DiscWright. A game too big for one blank becomes a set of discs, and every disc is read back and checked after it is burned. It is not only for GOG: any folder of game files goes on a disc the same way.

The way PC games came in a box.

**DiscWright is completely free and open source.** No paid version, no ads and no account.

![A burned Hollow Knight disc in This PC with the game's own icon and name, and a double-click opening its menu in the shape of its frame](docs/the-disc.gif)

## Make the menu yours

Move every part of the disc's menu with the mouse, give it a border it takes its shape from, and rename its buttons where they stand. A check looks at every screen before anything goes on a disc. [More below](#4-arrange-it-if-you-like).

![The Witcher's menu arranged: the heading renamed and made bigger, the background zoomed towards the castle, and Install renamed Begin the hunt](docs/arranging-the-menu.webp)

Keep the whole look as one file, with a still or a moving background, and put it on the next disc in one go.

![Two looks, The Witcher and Hollow Knight, each with a still and a moving background](docs/four-looks.gif)

### Or start in your browser

Nothing to install first, and nothing you choose is sent anywhere.

- **[Make a disc menu](https://discwright.com/menu-maker/)** is the page the app arranges a menu on. It saves a `.dwlook`, and DiscWright 2.4.0 or newer puts that on a disc with **Use a look...**
- **[Make a cover](https://discwright.com/cover-maker/)** is for the cover of the case and the picture on the disc, at the size they are printed.

## Download

<a href="https://apps.microsoft.com/detail/9NS2FK1N3KKC"><picture><source media="(prefers-color-scheme: dark)" srcset="https://get.microsoft.com/images/en-us%20light.svg"><img src="https://get.microsoft.com/images/en-us%20dark.svg" width="161" height="44" alt="Download from the Microsoft Store"></picture></a>

**From the [Microsoft Store](https://apps.microsoft.com/detail/9NS2FK1N3KKC).** Microsoft signs the Store copy, so Windows opens it without a warning, and the Store keeps it up to date.

**Or from GitHub, [DiscWright 2.4.0 for Windows](../../releases/latest):**

- **`DiscWright-2.4.0-setup.exe`** installs it for your user only, with no administrator prompt, and adds it to the Start menu.
- **`DiscWright-2.4.0-portable.exe`** is the same app as one file. Put it anywhere and double-click it. Nothing is installed; like the installed app, it keeps its log in `%LOCALAPPDATA%\DiscWright`.

**This page is a little ahead of 2.4.0.** These are finished and come with the next version: eight of the thirteen looks, a look put on by dropping its file on the list or double-clicking it, a part or a template taken as a ZIP, the whole arrangement put on the menu's other side in one press, the window's frame taken off where the menu is arranged, a menu file that brings its music, its sounds and its heading, **Install all**, installers of other shops run by the menu itself, games that come as an `.msi`, a choice of program for a download that holds several, a menu that says which discs of a set a game is on and why Windows would not start something, two sizes of disc in one set, the arranging page in a smaller window, its columns of tools put side by side and the whole view dragged about with the right button, colours for the small buttons alone, a panel that fades out to one side, a title bar in the colour of the page where a menu is arranged, more keys there, with F1 to show them all, and **Get help** beside the log.

Windows warns about the setup and the portable exe the first time, because they are not signed yet: press **More info**, then **Run anyway**. [Why, and what to do if it will not start at all](#what-windows-is-going-to-say).

Windows 10 or 11, 64-bit. Everything the app needs is inside it; there is nothing else to install.

The Store copy and the setup are separate installs. Both can be on one PC, each with its own Start menu entry, so pick one.

**Updating.** The Store copy updates through the Store like any other app, and its **Check for new version** opens its Store page. Elsewhere, press **Check for new version** under the app's name. When there is a newer one, the installed app offers **Update to** it: it downloads the release's installer, checks it against the checksum the release publishes, then closes, updates and opens again by itself. It only ever does that when you press it, and never while a disc is being built, burned or erased. The portable exe offers the release page instead, where you download the new one in place of the old. With winget, `winget upgrade DiscWright.DiscWright`.

**Already using the PowerShell DiscWright?** The 2.0 setup upgrades it in place, in the same Start menu entry and the same folder. Discs made with it work exactly as they did.

**Looking for the PowerShell version?** It is still maintained, on the [`powershell` branch](../../tree/powershell), and its releases are the [`v0.11.x` tags](../../releases). It installs beside this one and neither touches the other.

## Why

GOG sells DRM-free installers. You own them outright, you can back them up, and they never need the internet to install. But they sit in a folder called `setup_alan_wake_1.1_music_lang_fix_(80728).exe`, and that is not quite the same as a shelf.

Burn one with any normal ISO tool and Windows shows you `DVD RW Drive (E:)`. Burn one with DiscWright and Windows shows you the game.

## Making a disc

### 1. Add a game

Drop its GOG download folder on the window, or use **Add a game**. DiscWright reads the name out of the installer and the size of every file, and says what it will all come to.

Anything else in that folder is explained, not just listed. GOG patches are read against the installer: a patch the installer already covers arrives unticked and says why, so a disc does not carry 650 MB it will never use. A patch that adds something goes on as an add-on.

**Undo**, over the list, takes back whatever you did to it last, and Ctrl+Z does the same.

![The Hollow Knight folder goes on, and its three patches are explained as already covered by the installer](docs/add-a-game.webp)

### 2. Choose how it looks

An icon (a `.ico`, or any PNG or JPG and DiscWright makes the icon), a background picture or a plain colour behind the menu, music, a manual and an Extras folder, and a cover and a disc face to go on the disc with it.

![In What else goes on it, the game's icon is chosen, a kept look is put on in one go, and music is chosen](docs/artwork.webp)

![Dead Space's menu in a frame of steel plates lit in teal, the lamp flickering, Install lighting up under the pointer](docs/menu-dead-space.webp)

**The menu is yours to arrange.** The list of buttons sits on the left or the right, so it stays clear of a logo in your picture. Choose the font, or bring a font file of your own, or one installed on your PC, and the colour of the text. Give the main menu a heading of its own, or none, and take the window's frame off if the picture should stand alone. The manual and the extras can be rows in the list or small buttons in the corner, and the music and the menu's own sounds each have a loudness of their own.

Until the game is installed the menu's button says **Install**. On a PC that already has the game, the same disc says **Play** and offers **Uninstall**.

![Alan Wake's menu in a thin silver frame, mist moving in the light behind him, with Play and Uninstall](docs/menu-alan-wake.webp)

A background can be filled, fitted, stretched or tiled. When it is cropped, drag and zoom to choose the part that is kept.

![A Hollow Knight picture is zoomed in and dragged behind the menu until the knight stands beside the list](docs/fitting-the-background.webp)

### 3. See what it will look like

The menu opens exactly as the disc will show it, before anything is built.

![The menu opens in the shape of its frame, before anything is built](docs/preview.webp)

### 4. Arrange it, if you like

**Arrange the menu...** opens the menu in a page that fills the screen, where its parts are moved with the mouse: the panel, the heading, the list, the buttons, Exit and the small buttons. A part being moved lines up with the others, and there is a grid it can land on. One press puts the whole arrangement on the menu's other side, for a picture with its logo where the list was, and another takes the window's frame off. Give the menu a border it takes its shape from, pictures for its buttons, and pictures of your own anywhere on it. Ctrl and the wheel zoom the background, or make the heading bigger or smaller, and a double click on a button or the heading renames it where it is.

![The Witcher's list of buttons is dragged from in front of Geralt to the free side of the picture](docs/moving-the-list.webp)

A picture can be turned by the round handle above it, flipped, made see-through and hung off the menu's edge, and an animated GIF goes on moving. Scanlines, with a slider for how strong, draw the fine dark lines of an old screen across the background and the pictures, and never over the words. The two columns of tools can be dragged by their titles, up against the menu or anywhere else, and stay where they were put. The bar of a long list is a part of its own, to drag anywhere, widen, round and colour, and so is what the disc says, which rests in the bottom corner away from the buttons until you put it somewhere else.

![A picture turned by the round handle above it, then the list's bar dragged off the list, rounded and given its own colours](docs/more-to-arrange.webp)

Hold Ctrl and press several parts, or drag a box round them, and they move together. **Preview on...** shows the menu on a screen from 1366 by 768 up to 4K, at the size it would really have there. Under it you can choose how big the menu opens, from 100% to 400%, where it otherwise suits the screen by itself. Whoever has the disc can change that for themselves: Ctrl with + and -, or with the wheel, makes a finished menu bigger and smaller, and Ctrl and 0 puts it back.

![The arranging page filling the screen, several parts moved together, and Preview on... showing the menu on a 1080 and a 4K screen](docs/arranging-on-the-whole-screen.gif)

While you arrange, a box called **Before it goes on a disc** checks every screen the menu has, for every game: that Install and Play and Exit can be reached, that nothing runs off the menu and that no part sits on another. **Show** goes to anything it found. With several games, the button beside **A game's screen**, such as **1 of 3**, lists them all, so you can go to any game's screen and see how it looks. The games share one arrangement, but not every picture has to be shared: with **Shown on**, a picture goes on every screen, only on the main menu, only on the games' screens, or on **One game** you choose, for a banner or a background of its own.

![A picture kept to one game with Shown on, then the list of games: each game's screen has its own picture](docs/a-picture-for-one-game.gif)

![Exit is moved over the heading, the check says so and Show goes there, and Exit is put back](docs/the-check.webp)

Every picture is written again by DiscWright before it is shown or put on a disc, so a part or a template from somebody else cannot bring anything with it but its pixels. **Use a part or a template...** takes one as a ZIP too, with nothing to unpack first.

**Keep this look...** in What else goes on it keeps the whole look as one `.dwlook` file: the background, still or moving, the arrangement, the font, every colour and size. **Use a look...** puts it on another disc, and so does dropping the file on the list of games, or double-clicking it. A disc keeps the heading, the music and the sounds it has. Where it has none, it takes the ones the file brings.

**Looks that come with it...** shows thirteen looks that are in the app already, among them a castle at dusk, a planet in deep space, a little world of pixels and snowy mountains. Each has a border of its own, and the menu's window takes the border's shape. Use one whole, or take only its border and keep your own background, colours and font.

![The window of looks with Midnight, Parchment, Terminal, Ember and Slate side by side, Ember chosen, and Hollow Knight's menu wearing it](docs/looks-that-come-with-it.gif)

### 5. Build it then burn it

DiscWright writes the disc as a folder and as an ISO and checks every file it wrote. Then burn it, or test it first: right-click the ISO and choose **Mount**, and Windows gives you a drive with the real icon, the real name and the real menu, at no cost in discs.

![Build it: the disc is built step by step, saying how far it has got, and is ready to burn](docs/build.webp)

Every build writes a `discproject.json` beside the ISO. **Open one you built** loads it back, months later, to change one thing and build again. **Save it for later** writes the same file without building.

A game whose folder has moved since stays under the list in red, with **Find it...** and **Leave it off** beside it, and the disc is not made until each one is found or left off. When several have moved, **Find them all in one folder...** brings them back together. Saving keeps what was not found.

![Four games that moved, named in red: Find them all in one folder... brings all four back, one is taken off the list and Undo puts it back](docs/moved-games-found-and-undo.gif)

## Installed from its own menu

Put the disc in and press **Install**. The menu asks where the game goes, says how much room it needs, and installs it itself with one bar and the time left, until the button says **Play**. Windows asks once whether the installer may make changes. Add-ons and updates install the same way, and **Uninstall** takes the game off again. On a disc of several games **Install all**, under the last of them, installs every one that is not on the PC yet, one after the other, and a set asks for its discs as they are needed.

![Hollow Knight installed from two discs: Install, where it goes, one bar, disc 2 asked for and put in, and Play](docs/a-set-installs-from-the-menu.gif)

This is for GOG's current kind of installer, for folders of game files, and for a game from another shop whose installer was made with Inno Setup 5.5 or newer, as many are. For those the menu has a button for **Its own installer** too, for the licence and anything else it asks. Any other installer, an `.msi` too, and another shop's on a set of discs, opens its own window, as it would from a folder. Either way the menu then looks for where the game went, and **Play** starts it from there. **Uninstall** opens the game's own uninstaller.

## Bigger than one disc

Choose the blank you have, and a game that does not fit becomes a **set**: as many discs as it takes, numbered, each with the manual and the extras so whichever disc somebody picks up has them. Tick **Split a file too big for one disc** and a single file larger than a disc is cut across them and put back together on the way in. Burning writes the discs one after another and asks for the next blank in between.

Count the blanks you own under **More options**, and **Choose the smallest that fits** picks out of those the way that wastes least. That can be two sizes in one set: a DVD for most of the game, and a CD for the little that is left.

Put any disc of the set in and press **Install**. The menu asks once where the game goes, asks for each disc in turn, carries on by itself when it arrives, and shows one bar across all of them. A cut file is joined and checked on the way, and the copy it made is removed at the end. **Pause** stops the copying, and **Resume** carries on from there.

A game whose installer has a window of its own is copied together first, into a folder you choose, and then its installer is started.

## More than one game, and not only GOG

Add several and they go on one disc when they fit, with a chooser in the menu leading to each game's own screen. DLC, expansions, patches and mods go on the game they belong to, and stay greyed until that game is installed, because GOG's installer refuses a patch for a game that is not there several clicks into it. A game's patches fold into one **Update to 1.5.12620** button that runs them in order. An add-on kept in another folder can be attached to its game by hand. For a game that is a folder of files, **Add a patch** takes a patch that is only files to copy over it: the disc puts each in a folder of its own in the order of their versions, and one button copies them over the installed game in that order.

**When they do not fit, they share one set.** The games fill the discs in the order of your list, so three games that come to two and a half discs take three, and the window says which game lands on which disc before anything is built. Drag a game to another place and the line follows. To give each game a disc of its own, tick **Give each game a disc of its own**.

![A fourth game no longer fits one disc: the window says which game lands on which of the two, and follows a drag](docs/several-games-share-a-set.webp)

Every disc's menu lists every game. A game on the disc in the drive installs straight from it. For a game on another disc the menu says which one it is on, and **Install** asks for that disc and carries on by itself once it is in.

![A menu of four games: Hollow Knight is on disc 2, the menu asks for it, installs it once it is in, and Install turns into Play](docs/every-menu-lists-every-game.webp)

**Each game keeps its own manual and extras.** Adding a game asks about everything beside its installer: the game's manual, one of its extras, an add-on, or a file copied beside the installer with no button. It suggests the likely answer, and games added together can be answered once for all of them. On the disc, each game's screen opens its own Manual and Extras, and the list of games keeps any the disc carries for all of them.

**Some GOG downloads hold more than one game to start,** a first release beside its expansion, say. Play asks which one, by the names GOG gave them, and starts the one that is pressed. A game with one program starts straight away, as always.

**A game does not have to come from GOG.** Point DiscWright at any folder of game files and it goes on the disc as it stands, subfolders and all. Say which executable installs it, or which one starts it, and the menu gets that button; with neither, the menu copies the folder to your machine and opens it. DiscWright asks when a program looks like an installer. An installer that adds neither an entry to Windows' list of apps nor a shortcut leaves nothing to find the game by, so that one is started from Windows as usual.

![Widelands, a free game with an installer of its own: Install opens it, the menu waits, and Install turns into Play](docs/a-game-from-another-shop.webp)

## Burned and checked

DiscWright burns the ISO to the drive you choose, offers to erase a rewritable that is in the way, and then **reads every file back off the disc** and compares it with what was built. A burn that ends without an error is not the same thing as a disc holding the right bytes, and that check is the reason to burn from here rather than from a file manager.

Every disc also carries `checksums.sha256`, the same format `sha256sum` reads, so anybody can prove the disc is still good in twenty years without this program:

```
sha256sum -c checksums.sha256
```

The menu's **✓** button runs the same check from the disc itself.

**Open the log** keeps a plain text record of each day: what the drives said, every question and its answer, and every file a disc failed to read back. It stays on your PC. **Get help**, beside it, opens the [Contact page](https://discwright.com/contact/).

## What ends up on the disc

No black box. The disc is a plain folder tree any file manager can read:

```
E:\
├─ autorun.inf              the drive's icon and name, and the menu on insert
├─ Start Here.hta           opens the menu where AutoPlay is off
├─ HOLLOWKNIGHT.ico         named after the disc, so Explorer cannot show the last disc's icon
├─ checksums.sha256         every file's SHA-256, for sha256sum
├─ setup_hollow_knight_....exe
├─ ARTWORK\                 the cover and disc face exactly as given, with a READ ME
├─ AUTORUN\                 the menu, its background and its music
└─ Extras\                  the manual and whatever else you added
```

A disc of a set adds `Disc set.txt`, which lists every file of the whole set with its disc number, size and SHA-256.

**`Start Here.hta` is there because AutoPlay often is not.** Windows has switched it off on a great many machines, and there a disc looks like a folder of installers with no way in. It can be left off under **More options**.

**A USB stick works too.** Copy everything on the disc onto an empty stick. Put the stick in again and This PC shows the disc's own name and icon. Windows never opens a menu from a stick by itself, so open **Start Here** on it. Tried with a stick in FAT32, in exFAT and in NTFS.

## What Windows is going to say

Nothing, about the Store copy. The setup and the portable exe are not signed yet, so Windows treats them like any new program from the internet.

**"Windows protected your PC."** That is SmartScreen, on the first run of a program from the internet that is not code signed. DiscWright is not signed yet. **More info, then Run anyway.**

![Windows' SmartScreen warning in two steps: first press the More info link, then press Run anyway](docs/smartscreen-steps.png)

**On some new Windows 11 machines it will not start at all.** Smart App Control, on by default after a clean install of Windows 11 22H2 or later, refuses unsigned programs outright: "An Application Control policy has blocked this file". The Store copy runs there, because Microsoft signs it. A disc you made opens its menu there too, and Windows then decides about each installer on it. For the setup and the portable exe, signing is what fixes that properly, and it is planned. Until then the setting lives under **Windows Security, App and browser control, Smart App Control**, and [Microsoft's page](https://learn.microsoft.com/en-us/windows/apps/develop/smart-app-control/overview) explains what turning it off means.

## Known limitations

- **The menu needs `mshta.exe`.** It ships with Windows, but some locked down machines disable it. The icon and the name still work; only the menu is affected.
- **Disc names are limited to what Windows can show.** AutoRun reads `autorun.inf` in the system codepage, so accented Latin letters are fine and Cyrillic, Greek and Chinese are not. DiscWright shows exactly what This PC will display.
- **A GOG game on a set installs from a copy, never straight off the discs.** GOG's installer asks for its parts out of order and more than once, so the discs are copied back into one folder first, which takes that much more room while it installs.
- **Windows XP and older cannot read the disc** unless **Readable by Windows 98 and Mac OS 9** is ticked under More options, which adds the older file systems beside UDF. A game whose installer comes in parts over 2 GB cannot have them.

## How much fits

| Up to | Disc |
|---|---|
| 0.68 GB | CD-R 700 MB |
| 4.37 GB | DVD5 4.7 GB |
| 7.95 GB | DVD9 8.5 GB dual layer |
| 23.3 GB | BD-R 25 GB |
| 46.6 GB | BD-R DL 50 GB dual layer |
| 93 GB | BD-R XL 100 GB |

## Where to go

- **Show off a disc you made**: [Show and tell](../../discussions/categories/show-and-tell)
- **Ask for something**: [Ideas](../../discussions/categories/ideas)
- **Report something broken**: [Issues](../../issues), with today's file from **Open the log** if you have it
- **Write an email instead**, without a GitHub account or about something that is not for everybody to read: [Contact](https://discwright.com/contact/)
- **What changed**: the notes on each [release](../../releases), and [discwright.com](https://discwright.com) for the app with pictures

## Building it

DiscWright is C# on .NET 10, WPF for the window, IMAPI for the burning, and an HTA for the menu on the disc.

```
dotnet build
dotnet test
dotnet run --project src\DiscWright.App
```

[DEVELOPING.md](DEVELOPING.md) is where to start: building, the tests and how they are judged, and how a release is made. [READING-THE-CODE.md](READING-THE-CODE.md) is a twenty minute tour of how it fits together, [ARCHITECTURE.md](ARCHITECTURE.md) is the reasoning behind it, and [tests/by-hand](tests/by-hand) is the part of the testing that needs a person and a disc. Pull requests run the whole suite on a hosted Windows runner.

Commit messages before 2.0 end in numbers like `(csharp#161)`. Those are pull requests in the private repository where the rewrite was made, not this repository's issues. The history of the PowerShell app is on the [powershell](../../tree/powershell) branch.

## License

MIT. See [LICENSE](LICENSE).

## Not affiliated with GOG

DiscWright is an independent hobby project. It is **not affiliated with, endorsed by, or connected to GOG.com, GOG sp. z o.o., or CD PROJEKT**. "GOG" is their trademark and is used here only to describe what the tool reads.

It works with GOG offline installers because those installers are DRM-free by design. That is GOG's whole proposition, and the only reason a tool like this can exist. DiscWright circumvents nothing. Use it with games you own, to make copies for yourself.

Game names, logos and artwork shown here are the property of their respective owners, and appear only to demonstrate what the tool does. The recordings show *Hollow Knight*, made by Team Cherry, *The Witcher: Enhanced Edition*, made by CD PROJEKT RED, *Dead Space*, published by Electronic Arts, and *Alan Wake*, made by Remedy Entertainment, whose names, artwork and music belong to them, and *Widelands*, a free game by its own developers. DiscWright is not affiliated with, endorsed by or sponsored by any of them, and contains none of their games or artwork.
