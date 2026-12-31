
// --------------------------------------------------- a video behind the menu
//
// xniwo, discwright#98, asked for one, and the owner agreed on 31 December
// 2026 to an MP4 of H.264, without its sound. It lies over the background and
// under everything else, and is in sight only while it really plays: a PC
// that cannot play it, a Windows without its media part among them, shows the
// background, which is why a menu with a video still has one.
//
// What it is to do is whatTheVideoIsToDo in menu.js, asked twice a second.
var videoBehind = { wears: "", failed: false, timer: null };

function theVideosSheet() {
    var sheet = document.getElementById("videoUnder"), stage;

    if (!sheet) {
        stage = document.getElementById("stage");
        sheet = document.createElement("div");
        sheet.id = "videoUnder";
        sheet.style.position = "absolute";
        sheet.style.left = "0px";
        sheet.style.top = "0px";
        sheet.style.width = "760px";
        sheet.style.height = "480px";
        sheet.style.overflow = "hidden";
        sheet.style.visibility = "hidden";
        stage.insertBefore(sheet, document.getElementById("pictures"));
    }

    return sheet;
}

// Its file let go of, and the background seen again. An element with no file
// may still hold the last one, so it is asked to load nothing first.
function letTheVideoGo() {
    var sheet = document.getElementById("videoUnder"), video = sheet ? sheet.firstChild : null;

    if (!video) {
        return;
    }

    sheet.style.visibility = "hidden";

    try {
        video.pause();
        video.removeAttribute("src");
        video.load();
    } catch (hasNone) {
        // One that never played anything has nothing to let go of.
    }

    sheet.removeChild(video);
}

function beginTheVideo() {
    var sheet = theVideosSheet(), video = document.createElement("video");

    if (typeof video.play !== "function" && typeof video.play !== "object") {
        videoBehind.failed = true;
        return;
    }

    video.muted = true;
    video.volume = 0;
    video.loop = true;
    video.setAttribute("playsinline", ""); // a phone would play it over the whole screen, on the website's copy of this page
    video.style.position = "absolute";

    video.onloadedmetadata = function () {
        var at = howAVideoCovers(video.videoWidth, video.videoHeight);

        video.style.left = at.left + "px";
        video.style.top = at.top + "px";
        video.style.width = at.width + "px";
        video.style.height = at.height + "px";
    };

    // Not before its first picture is there: until then it is a black box.
    video.onplaying = function () {
        if (sheet.firstChild === video) {
            sheet.style.visibility = "visible";
        }
    };

    // Not tried again until it is chosen again, or the disc has been away.
    video.onerror = function () {
        if (sheet.firstChild === video) {
            videoBehind.failed = true;
            letTheVideoGo();
        }
    };

    sheet.appendChild(video);
    video.src = videoBehind.wears;
}

function theDriveIsWantedForSomething() {
    return restoring.busy === true || restoring.installing === true || restoring.wanting > 0 || checking === true;
}

function lookAfterTheVideo() {
    var sheet = document.getElementById("videoUnder"), video = sheet ? sheet.firstChild : null;
    var does = whatTheVideoIsToDo(window.screenLeft < -30000, theDriveIsWantedForSomething()), begun;

    if (does === "let go" || videoBehind.wears === "") {
        letTheVideoGo();
        videoBehind.failed = videoBehind.failed && does !== "let go";
    } else if (!video) {
        if (!videoBehind.failed && does === "play") {
            beginTheVideo();
            lookAfterTheVideo();
        }

        return;
    } else if (does === "pause" && !video.paused) {
        video.pause();
    } else if (does === "play" && video.paused) {
        begun = video.play();

        // Newer engines answer with a promise, and complain of one nobody
        // hears when the video goes before it began.
        if (begun && typeof begun.then === "function") {
            begun.then(function () {}, function () {});
        }
    }
}

// Handed the video's address each time a design is worn, or "" for none.
function playTheVideoBehind(address) {
    if (address !== videoBehind.wears) {
        letTheVideoGo();
        videoBehind.wears = address;
        videoBehind.failed = false;
    }

    if (address === "") {
        return;
    }

    lookAfterTheVideo();

    if (!videoBehind.timer) {
        videoBehind.timer = window.setInterval(lookAfterTheVideo, 500);
    }
}
