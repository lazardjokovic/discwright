// ------------------------------------------- a video behind the menu

// The row under the backgrounds. DiscWright looks at the file first, as it
// does at a picture, and says why when the menu cannot play it.
function edTheVideosRow() {
    var has = !!theDesign().video;

    return "<div class=\"edRow edSizes edBehindIt\"><label>Video</label>" + edB(has ? "Another..." : "Choose a video...", "edChooseTheVideo()")
        + (has ? edB("Take it off", "edTakeOffTheVideo()") : "") + "</div>"
        + "<div class=\"edNote\">It plays over the background, round and round and without its sound: an MP4 of H.264, up to 1920 by 1080."
        + " The background is what a PC that cannot play it shows.</div>";
}

function edChooseTheVideo() {
    var file = edTheFileChosen("video/mp4,video/x-m4v,video/quicktime,.mp4,.m4v,.mov");

    if (file === "") {
        return;
    }

    if (aVideoOfTheDesign(file, true) === "") {
        edTell(aFileOfTheDesign(file, true) === "" ? "That file's name has a character in it a menu cannot carry. Rename it and choose it again."
            : "That is not a video this menu can play. It has to be an MP4 with H.264 in it.", true);
        return;
    }

    edAskAfresh(file);
    edWhenChecked(file, function (copy) {
        if (copy) {
            edDo(function (design) { design.video = file; });
            edDrawTools();
        }
    });
}

function edTakeOffTheVideo() {
    edDo(function (design) { delete design.video; });
    edDrawTools();
}
