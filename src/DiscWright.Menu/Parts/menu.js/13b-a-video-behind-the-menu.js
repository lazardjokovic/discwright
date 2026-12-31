
// ------------------------------------------- a video behind the menu

// Where a video this size is drawn so it covers the menu, its own shape kept
// and its middle in the menu's middle.
function howAVideoCovers(wide, high) {
    var by = wide > 0 && high > 0 ? Math.max(760 / wide, 480 / high) : 0;
    var box = { width: Math.ceil(wide * by - 0.001), height: Math.ceil(high * by - 0.001) };

    if (by === 0) {
        return { left: 0, top: 0, width: 760, height: 480 };
    }

    box.left = Math.round((760 - box.width) / 2);
    box.top = Math.round((480 - box.height) / 2);
    return box;
}

// What the video is to do now: "play", "pause" while nobody can see it, or
// "let go" of its file while the drive is wanted for something else. A disc
// is read in one place at a time, and one being changed is not in the drive.
function whatTheVideoIsToDo(outOfSight, theDriveIsWanted) {
    return theDriveIsWanted ? "let go" : outOfSight ? "pause" : "play";
}
