// What a menu finds here where Windows would be.
//
// DiscWright's menu and the page it is arranged in are written for the engine
// inside Windows, and run here as they are. This comes before the first of
// their scripts and stands in for what they ask Windows for: its files, its
// window, a file to choose, the player. Each is asked of DiscWright, which the
// page waits for, as it waits for Windows there. DiscWright's side is
// WhatThePageAsks, with the same names.
//
// The website's own copy of these pages has one of these too, whose files are
// only names in the browser's memory. Here they are real files.
(function () {
    "use strict";

    var KEY = location.pathname.split("/")[1];

    function asked(what, withThese) {
        var line = new XMLHttpRequest();

        line.open("POST", "/" + KEY + "/ask/" + what, false);

        try {
            line.send(JSON.stringify(withThese));
            return JSON.parse(line.responseText);
        } catch (nobodyThere) {
            throw new Error("DiscWright is not open any more");
        }
    }

    // The engine hangs up on an answer that takes ten seconds, and somebody
    // looking for a file takes longer. So DiscWright says "not yet" in time,
    // and is asked for the same answer again.
    function ask(what) {
        var back = asked(what, Array.prototype.slice.call(arguments, 1));

        while (back.later !== undefined) {
            back = asked("again", [back.later]);
        }

        if (back.wrong !== undefined) {
            throw new Error(back.wrong);
        }

        return back.answer;
    }

    window.askDiscWrightHere = ask;

    window.addEventListener("error", function (e) {
        try {
            ask("broke", e.message + " (" + String(e.filename || "").split("/").pop() + ":" + e.lineno + ":" + e.colno + ")");
        } catch (nobodyThere) {
        }
    });

    // Every Windows plays an MP4 and not every Linux does. The menu then shows
    // its background and says nothing, as it should on a disc. Here somebody is
    // looking whether their video is right.
    document.addEventListener("error", function (e) {
        if (e.target.tagName === "VIDEO" && e.target.error && e.target.error.code > 2) {
            try { ask("noVideo", "\\\\linux\\" + decodeURIComponent(new URL(e.target.currentSrc).pathname.split("/").slice(3).join("\\"))); } catch (nobodyThere) { }
        }
    }, true);

    function give(on, name, how) {
        how.configurable = true;
        Object.defineProperty(on, name, how);
    }

    // ------------------------------------------------------------ the page's address
    //
    // It works out which folder it is in from its own address. That is the one
    // it has on the disk, on a computer called linux: see PathsInThePage.
    var HERE = location.pathname.split("/").slice(3).join("/");

    give(document, "URL", { get: function () { return "file://linux/" + HERE; } });

    // Where this engine finds a file the page calls file://linux/...
    window.whereThatFileIsHere = function (address) {
        var ours = /^file:\/\/linux\/(.*)$/i.exec(String(address));

        return ours ? "/" + KEY + "/file/" + ours[1].split("/").map(function (each) {
            return encodeURIComponent(decodeURIComponent(each));
        }).join("/") : address;
    };

    // ------------------------------------------------------------ files

    function aTextWritten(path, inTwoBytes) {
        var text = "";

        return {
            Write: function (words) { text += words; },
            WriteLine: function (words) { text += (words === undefined ? "" : words) + "\r\n"; },
            Close: function () { ask("write", path, text, inTwoBytes === true); }
        };
    }

    function aTextRead(path) {
        var left = ask("read", path);

        return {
            get AtEndOfStream() { return left === ""; },
            ReadAll: function () { var all = left; left = ""; return all; },
            ReadLine: function () {
                var end = /\r?\n/.exec(left), line = end ? left.substring(0, end.index) : left;

                left = end ? left.substring(end.index + end[0].length) : "";
                return line;
            },
            Close: function () {}
        };
    }

    var THINGS = {
        "scripting.filesystemobject": function () {
            return {
                FileExists: function (path) { return ask("fileIsThere", path); },
                FolderExists: function (path) { return ask("folderIsThere", path); },
                CreateFolder: function (path) { ask("makeAFolder", path); },
                GetParentFolderName: function (path) { return String(path).replace(/\\[^\\]*$/, ""); },
                BuildPath: function (folder, name) { return String(folder).replace(/\\$/, "") + "\\" + name; },
                CreateTextFile: function (path, over, inTwoBytes) { return aTextWritten(path, inTwoBytes); },
                OpenTextFile: function (path, how) {
                    if (how !== undefined && how !== 1) { throw new Error("Only reading"); }
                    return aTextRead(path);
                },
                DeleteFile: function (path) { ask("delete", path); },
                MoveFile: function (from, to) { ask("moveAFile", from, to); },
                CopyFile: function (from, to, over) { ask("copyAFile", from, to, over !== false); },
                GetFile: function (path) { return { Size: ask("sizeOfAFile", path) }; }
            };
        },

        "wscript.shell": function () {
            return {
                ExpandEnvironmentStrings: function (words) {
                    return String(words).replace(/%[A-Za-z]+%/g, function (name) { return ask("folder", name); });
                },

                // The menu "Try it" opens, by the line that opens one on Windows.
                Exec: function (line) {
                    var menu = /^mshta(?:\.exe)?\s+"([^"]+)"/i.exec(line), which;

                    if (!menu) { throw new Error("Nothing is started from here"); }

                    which = ask("open", menu[1]);

                    return {
                        ProcessID: which,
                        get Status() { return ask("isOpen", which) ? 0 : 1; },
                        Terminate: function () { ask("close", which); }
                    };
                },
                Run: function (line) {
                    var folder = /^explorer\.exe "([^"]+)"$/i.exec(line);

                    if (/shape\.exe"? /i.test(line)) { return ask("cut", line) ? 0 : 1; }
                    if (folder) { ask("openAFolder", folder[1]); return 0; }

                    throw new Error("Nothing is started from here");
                },
                AppActivate: function (which) { ask("bringForward", Number(which) || 0); return true; }
            };
        },

        "shell.application": function () {
            return {
                BrowseForFolder: function (over, title) {
                    var chosen = ask("chooseAFolder", String(title || ""));

                    return chosen === null ? null : { Self: { Path: chosen } };
                }
            };
        },

        "adodb.stream": function () {
            var text = "";

            return {
                Open: function () {},
                Close: function () {},
                LoadFromFile: function (path) { text = ask("read", path); },
                get Size() { return text.length; },
                ReadText: function () { return text; }
            };
        },

        // The engine's own player. It lets nothing be heard before something on
        // the page is pressed, so a tune refused then begins with the first press.
        "wmplayer.ocx": function () {
            var heard = new Audio(), wanted = false;

            function begin() {
                var begun = wanted ? heard.play() : null;

                if (begun) { begun.then(null, function () {}); }
            }

            ["mousedown", "keydown"].forEach(function (kind) {
                document.addEventListener(kind, function () {
                    if (heard.loop && heard.paused) { begin(); }
                }, true);
            });

            return {
                settings: {
                    autoStart: false,
                    setMode: function (what, on) { if (what === "loop") { heard.loop = on; } },
                    set volume(at) { heard.volume = Math.max(0, Math.min(1, at / 100)); }
                },
                controls: {
                    play: function () { wanted = true; begin(); },
                    pause: function () { wanted = false; heard.pause(); },
                    stop: function () { wanted = false; heard.pause(); },
                    set currentPosition(at) { heard.currentTime = at; }
                },
                set URL(path) {
                    heard.preload = "auto";
                    heard.src = window.whereThatFileIsHere("file:" + String(path).split("\\").map(encodeURIComponent).join("/"));
                }
            };
        }
    };

    window.ActiveXObject = function ActiveXObject(name) {
        var make = THINGS[String(name).toLowerCase()];

        if (!make) { throw new Error(name + " is not on Linux"); }

        return make();
    };

    // ------------------------------------------------------------ the window

    var SCREEN = ask("screen");

    give(screen, "width", { get: function () { return SCREEN.wide; } });
    give(screen, "height", { get: function () { return SCREEN.high; } });
    give(screen, "availWidth", { get: function () { return SCREEN.roomWide; } });
    give(screen, "availHeight", { get: function () { return SCREEN.roomHigh; } });
    give(screen, "deviceXDPI", { get: function () { return Math.round(96 * SCREEN.scaled); } });
    give(screen, "logicalXDPI", { get: function () { return 96; } });

    // Asked again at most five times a second: a timer of the menu looks now and
    // then whether its window was put away.
    var place = null, askedAt = 0;

    function where() {
        if (!place || Date.now() - askedAt > 200) {
            place = ask("place");
            askedAt = Date.now();
        }

        return place;
    }

    ["screenLeft", "screenX"].forEach(function (name) { give(window, name, { get: function () { return where().left; } }); });
    ["screenTop", "screenY"].forEach(function (name) { give(window, name, { get: function () { return where().top; } }); });

    // A window here is made bigger a moment after it was asked for, and the page
    // measures it in the very next line: it took the old size for a frame that
    // had eaten some of the new one, and asked for more. So until the engine
    // says what it became, it is what was asked for.
    var becoming = null, forget = null;

    function itIsWhatItIs() { becoming = null; clearTimeout(forget); }

    window.addEventListener("resize", itIsWhatItIs, true);
    window.resizeTo = function (wide, high) {
        ask("resize", wide, high);
        itIsWhatItIs();
        becoming = { clientWidth: Math.round(wide), clientHeight: Math.round(high) };
        forget = setTimeout(itIsWhatItIs, 1000);
    };
    ["clientWidth", "clientHeight"].forEach(function (name) {
        var measured = Object.getOwnPropertyDescriptor(Element.prototype, name).get;

        give(document.documentElement, name, { get: function () { return becoming ? becoming[name] : measured.call(this); } });
    });
    window.moveTo = function (left, top) { ask("move", left, top); place = null; };
    window.close = function () { ask("shut"); };
    window.alert = function (words) { ask("say", String(words)); };

    // What is asked for is the inside, so a page that measures its frame finds
    // none: see Resize in IAmThePagesWindow.
    [["outerWidth", "clientWidth"], ["outerHeight", "clientHeight"]].forEach(function (pair) {
        give(window, pair[0], { get: function () { return document.documentElement[pair[1]]; } });
    });

    // ------------------------------------------------------------ what only that engine has

    give(HTMLStyleElement.prototype, "styleSheet", {
        get: function () {
            var sheet = this;

            return {
                set cssText(text) { sheet.textContent = window.theBarsHere(text); },
                get cssText() { return sheet.textContent; }
            };
        }
    });
    document.createStyleSheet = function () { return document.head.appendChild(document.createElement("style")).styleSheet; };
    give(Element.prototype, "currentStyle", { get: function () { return getComputedStyle(this); } });
    [["msTransform", "transform"], ["msTransformOrigin", "transformOrigin"]].forEach(function (pair) {
        give(CSSStyleDeclaration.prototype, pair[0], {
            set: function (value) { this[pair[1]] = value; },
            get: function () { return this[pair[1]]; }
        });
    });

    // The colours of a scroll bar, which that engine has names of its own for.
    window.theBarsHere = function (text) {
        return String(text).replace(/scrollbar-face-color:\s*([^;]+);\s*scrollbar-track-color:\s*([^;]+);/g, function (all, face, track) {
            return all + " scrollbar-color: " + face + " " + track + ";";
        });
    };

    // There it is the words as they were written. Here they would come back in
    // the capitals they are drawn in.
    var words = Object.getOwnPropertyDescriptor(HTMLElement.prototype, "innerText");

    give(HTMLElement.prototype, "innerText", { set: words.set, get: function () { return this.textContent; } });

    Element.prototype.attachEvent = function (name, does) { this.addEventListener(name.slice(2), does); };
    document.attachEvent = function (name, does) { document.addEventListener(name.slice(2), does); };

    // The wheel, asked directly: no engine of today takes an answer from the old
    // handler, and Ctrl with the wheel would zoom the whole page as well.
    var turned = null;

    give(document, "onmousewheel", { set: function (does) { turned = does; }, get: function () { return turned; } });

    if (!("wheelDelta" in WheelEvent.prototype)) {
        give(WheelEvent.prototype, "wheelDelta", { get: function () { return -Math.sign(this.deltaY) * 120; } });
    }

    document.addEventListener("wheel", function (e) {
        if (e.ctrlKey) { e.preventDefault(); }
        if (turned && turned.call(document) === false) { e.preventDefault(); }
    }, { passive: false });

    // Dragging goes on outside the page, as it does there. Let go where the page
    // heard nothing of it, the pointer comes back with no button down, and what
    // was held is let go.
    var finger = null, holding = null, lost = new WeakMap();

    document.addEventListener("pointerdown", function (e) { finger = e.pointerId; }, true);
    Element.prototype.setCapture = function () {
        holding = this;
        try { this.setPointerCapture(finger); } catch (theButtonIsUp) { }
    };
    Element.prototype.releaseCapture = function () {
        holding = null;
        try { this.releasePointerCapture(finger); } catch (itWasLetGo) { }
    };
    give(HTMLElement.prototype, "onlosecapture", {
        set: function (does) { lost.set(this, does); },
        get: function () { return lost.get(this) || null; }
    });
    document.addEventListener("mousemove", function (e) {
        var was = holding;

        if (!was || !e.isTrusted || e.buttons !== 0) { return; }

        holding = null;
        if (lost.get(was)) { lost.get(was).call(was); }
    }, true);

    // The right button takes hold of the view while a menu is arranged, and the
    // engine's own list would open over it. In a box somebody types in it may.
    document.addEventListener("contextmenu", function (e) {
        if (e.target.tagName !== "INPUT") { e.preventDefault(); }
    });
}());
