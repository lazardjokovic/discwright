// ------------------------------------------------- a part that came zipped
//
// A part taken from a website or sent by somebody is a ZIP, and this page
// cannot look inside one. So it is asked for the way a picture is: its name
// goes into the folder DiscWright reads, and DiscWright takes the part out
// into a folder of its own and answers with where its file is. From there it
// is a part like any other. The app's half is APartInAZip.

// A ZIP takes longer than a picture: it is read whole, off whatever it is on.
var A_ZIP_WAITS = 60000;

// Asks for a ZIP to be taken out, and calls then with the part's own file.
function edTakeOutOfAZip(zip, then) {
    var files, folder, number, writing, since = (new Date()).getTime();

    pictureChecks.asked++;
    number = pictureChecks.asked;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = edCheckingFolder("asked");

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        // Written under another name and then given its own, as a picture's is.
        writing = files.CreateTextFile(folder + BACKSLASH + number + ".tmp", true, true);
        writing.Write(zip);
        writing.Close();
        files.MoveFile(folder + BACKSLASH + number + ".tmp", folder + BACKSLASH + number + ".txt");
    } catch (cannotAsk) {
        edTell("DiscWright could not be asked to open that ZIP. Unpack it first, and choose the .json file in it.", true);
        return;
    }

    edTell("Opening " + theNameAlone(zip) + "...");

    function look() {
        var answer = edCheckingFolder("checked") + BACKSLASH + number, reading, where = "";

        if (files.FileExists(answer + ".no")) {
            edTell(edWhyItWasRefused(files, answer + ".no"), true);
            return;
        }

        if (files.FileExists(answer + ".part")) {
            try {
                reading = files.OpenTextFile(answer + ".part", 1, false, -1);
                where = reading.ReadLine();
                reading.Close();
            } catch (cannotRead) {
                edTell("That ZIP was opened, and what was in it could not be read: " + cannotRead.message, true);
                return;
            }

            then(where);
            return;
        }

        if ((new Date()).getTime() - since > A_ZIP_WAITS) {
            edTell("DiscWright did not open that ZIP. Arrange the menu from DiscWright's window, or unpack it first and choose the .json file in it.", true);
            return;
        }

        window.setTimeout(look, 250);
    }

    window.setTimeout(look, 250);
}
