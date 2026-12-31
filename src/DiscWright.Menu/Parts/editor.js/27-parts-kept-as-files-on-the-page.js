// ------------------------------------------------- parts kept as files
//
// The rules are at the top of this file (aPartToKeep, aDesignWithAPart).
// Here is asking which file, reading it and writing it.

// Something said in the tool column about the last part used or kept.
function edTell(words, bad) {
    arranging.told = words;
    arranging.toldBad = bad === true;

    // A picture that cannot be checked is said while the page still starts,
    // before there are tools to say it in, and the page stopped there with
    // nothing arranged: seen on the test machine, 25 December 2026. Kept, it
    // is said when the tools are first drawn.
    if (!el("edTools")) {
        return;
    }

    edDrawTools();

    // It is said above the parts. With twenty pictures among them the column
    // is scrolled down to Add a picture, and why one was refused would be
    // said where nobody is looking.
    if (bad) {
        el(arranging.desk && arranging.desk.columns === 2 ? "edParts" : "edTools").scrollTop = 0;
    }
}

// Text as the page can show it, whatever is in it.
function edPlain(text) {
    return String(text).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

// Which part of the menu a kind of file is, to choose it once it is used.
function edPartOfKind(kind) {
    return kind === "small-buttons" ? "corner"
        : kind === "picture" ? "picture" + (theDesign().pictures.length - 1)
        : kind === "template" ? ""
        : kind === "icons" ? "corner"
        : kind;
}

// A part's file asked for with Windows' own box, or nothing when it was closed.
function edAskForAPartsFile() {
    var holder = el("edAsk"), input;

    if (!holder) {
        holder = document.createElement("div");
        holder.id = "edAsk";
        holder.style.position = "absolute";
        holder.style.left = "-2000px";
        document.body.appendChild(holder);
    }

    holder.innerHTML = "<input type=\"file\" id=\"edAskBox\" accept=\".json,.zip\" />";
    input = el("edAskBox");
    input.click();

    return String(input.value || "");
}

// What a file holds, as text. Read as UTF-8, which is what a part is kept
// in, and again as UTF-16 when that is plainly what it was: the design
// saved beside a preview is.
function edRead(path) {
    var stream = new ActiveXObject("ADODB.Stream"), text;

    stream.Type = 2;
    stream.Charset = "utf-8";
    stream.Open();
    stream.LoadFromFile(path);

    if (stream.Size > MOST_A_DESIGNS_FILE_HOLDS * 2) {
        stream.Close();
        return "";
    }

    text = stream.ReadText();

    if (text.indexOf(String.fromCharCode(0)) >= 0) {
        stream.Position = 0;
        stream.Charset = "unicode";
        text = stream.ReadText();
    }

    stream.Close();

    return text;
}

// A part or a whole template taken from a file into this menu. One change,
// which Undo takes back like any other.
function edUseAFile() {
    var file = edAskForAPartsFile();

    if (!file) {
        return;
    }

    if (/\.zip$/i.test(file)) {
        edTakeOutOfAZip(file, function (inside) { edUseThePartIn(inside, theNameAlone(file)); });
    } else if (/\.dwlook$/i.test(file)) {
        edTell("That is a whole look, with its background and font. Use it from Artwork, music and extras, or drop it on DiscWright's list of games.", true);
    } else if (/\.json$/i.test(file)) {
        edUseThePartIn(file, theNameAlone(theFolderOf(file)));
    } else {
        edTell("That is not a part of a menu. A part's file ends in .json or .zip.", true);
    }
}

// The same once its own file is known. from is what it is said to be from.
function edUseThePartIn(file, from) {
    var got, files, at;

    try {
        got = aDesignWithAPart(theDesign(), whatAFileSays(edRead(file)), theFolderOf(file));
    } catch (cannotRead) {
        edTell("That file would not open: " + cannotRead.message, true);
        return;
    }

    if (got.refused) {
        edTell(got.refused, true);
        return;
    }

    // Every picture it names has to be beside it, or the menu would be
    // arranged around a picture that is not there.
    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        for (at = 0; at < got.files.length; at++) {
            if (!files.FileExists(got.files[at])) {
                edTell("That part names a picture that is not beside it: " + theNameAlone(got.files[at]), true);
                return;
            }

            // A picture this size is not a part of a 760 by 480 menu, and
            // every one of them is read off a disc before the menu shows.
            if (files.GetFile(got.files[at]).Size > MOST_A_PARTS_PICTURE_WEIGHS) {
                edTell("A picture of that part is too big for a menu: " + theNameAlone(got.files[at]), true);
                return;
            }
        }
    } catch (cannotLook) {
        edTell("The part's pictures could not be looked for: " + cannotLook.message, true);
        return;
    }

    // What is not the design's stays as it is on this menu: a part says
    // nothing of its heading, its letters' colour or font, its window's frame
    // or how its background is framed.
    edDo(function (design) {
        got.design.menuHeading = design.menuHeading;
        got.design.menuInk = design.menuInk;
        got.design.menuFont = design.menuFont;
        got.design.menuLook = design.menuLook;
        got.design.menuFrame = design.menuFrame;
        got.design.backgroundKept = design.backgroundKept;
        DISC.design = got.design;
    });
    arranging.told = (got.kind === "template" ? "The whole menu is from " : "Took the " + got.kind.replace("-", " ") + " from ") + from + ". Undo puts it back as it was.";
    arranging.toldBad = false;
    edChoose(edPartOfKind(got.kind));
}

// One part, or the whole arrangement, kept as a folder of its own: the
// file that says what it is and its pictures beside it. In a new folder
// each time, so nothing that is already there is ever written over.
function edKeepAsAFile(kind, at) {
    var part = aPartToKeep(theDesign(), kind, at), chosen, base, into, files, count = 1, each, writing;

    if (!part) {
        edTell("There is nothing of that arranged yet to keep.", true);
        return;
    }

    try {
        chosen = new ActiveXObject("Shell.Application").BrowseForFolder(0, "Where to keep it. A new folder is made there for it.", 81);

        if (!chosen) {
            return;
        }

        base = String(chosen.Self.Path);

        if (base.charAt(base.length - 1) === "\\") {
            base = base.substring(0, base.length - 1);
        }

        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!files.FolderExists(base)) {
            edTell("That is not a folder something can be kept in.", true);
            return;
        }

        do {
            into = base + "\\DiscWright " + part.kind + " " + count;
            count++;
        } while (files.FolderExists(into) || files.FileExists(into));

        files.CreateFolder(into);

        for (each = 0; each < part.files.length; each++) {
            files.CopyFile(part.files[each].from, into + "\\" + part.files[each].as, false);
        }

        // Plain ASCII, which what is written always is: read the same by
        // anything, whatever codepage it has.
        writing = files.CreateTextFile(into + "\\" + part.kind + ".json", false, false);
        writing.Write(part.text);
        writing.Close();

        edTell("Kept in " + into);
    } catch (cannotKeep) {
        edTell("It could not be kept: " + cannotKeep.message, true);
    }
}

// The button that keeps a part, under that part's own choices.
function edKeepRow(kind, nothingYet, at) {
    return "<div class=\"edRow\">" + edB("Keep this as a file...", "edKeepAsAFile('" + kind + "'" + (at === undefined ? "" : ", " + at) + ")", false, nothingYet) + "</div>";
}

