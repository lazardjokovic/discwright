DiscWright for Linux
====================

DiscWright turns a GOG offline installer into a real game disc. In a Windows
PC it shows the game's own icon and name, opens a menu when it goes in, and
installs the game. This is the program that makes the disc, on Linux.

To put it on this computer, in a terminal in this folder:

    ./install.sh

That copies DiscWright into your home folder and adds it to the application
menu. It needs no password and touches nothing outside your account. To take
it out again:

    ./install.sh --uninstall

Keep this folder for that, or download it again. DiscWright updates itself
when you press Update in its window.

To try it without installing anything, run the program where it is:

    ./DiscWright

DiscWright makes its disc images and writes its discs with xorriso, which
most distributions do not install by default. install.sh says so if it is
missing:

    Ubuntu, Debian, Mint:  sudo apt install xorriso
    Fedora:                sudo dnf install xorriso
    Arch, Manjaro:         sudo pacman -S libisoburn

It needs nothing else on a desktop. It draws its window with four libraries
every desktop already has (fontconfig, X11, ICE and SM), so on a system with
no desktop on it one may be missing. install.sh says which and what to
type, and so does DiscWright itself when it is started from a terminal.

See what it will look like shows the disc's menu with WebKitGTK, which Ubuntu
has already. Where it is missing, DiscWright uses your browser.

    Debian, Mint, Kubuntu: sudo apt install libwebkit2gtk-4.1-0
    Fedora:                sudo dnf install webkit2gtk4.1
    Arch, Manjaro:         sudo pacman -S webkit2gtk-4.1

DiscWright's licence is in LICENSE.txt. The one file also carries .NET,
Avalonia, Skia, HarfBuzz and the Inter typeface, each under its own licence:
those are in THIRD-PARTY-NOTICES.txt.

https://discwright.com
