// ------------------------------------------- panels you can pull out
//
// Any group of the tools dragged out of its column by its title, to stand
// where it is wanted. xniwo, discwright#98, 28 and 30 December 2026: a few
// tools near the menu, and the rest out of the way. The owner agreed to it
// as drawn on 31 December 2026.
//
// A panel is one of the tools' groups and nothing new: what it holds is
// written by what always wrote it, and put here instead of in its column.
// Where they are is how somebody arranges, not how the menu looks, so it is
// kept with the grid and never goes into the design.

// ------------------------------------------------------------- as rules

// Every group there is, by the name it is kept by and its heading. The one
// of whatever is chosen has another heading for every part, so it is the one
// that is none of the rest.
var ED_PANELS = { parts: "Its parts", arranging: "While arranging", checks: "Before it goes on a disc", menu: "The whole menu",
    chosen: "What is chosen", own: "Only this part", bar: "The install bar", each: "Each one", group: "Group" };

// How near two panels stick, and how far out of line they may be let go. In
// the tools' own pixels, as the columns' are.
var ED_STICKS_WITHIN = 14;
var ED_STRAIGHTENED_WITHIN = 60;

function noPanelsOut() {
    return { out: {}, order: [], stuck: [] };
}

function whichPanelIsIt(heading) {
    var name;

    for (name in ED_PANELS) {
        if (name !== "chosen" && ED_PANELS[name] === heading) {
            return name;
        }
    }

    return heading.indexOf("Group ") === 0 ? "group" : "chosen";
}

// The groups that are out taken from what a column would hold: the rest of
// it, and each of them with its heading.
function withoutThoseOut(html, out) {
    var parts = html.split("<h3>"), rest = parts[0], panels = {}, at, heading, which;

    for (at = 1; at < parts.length; at++) {
        heading = parts[at].substring(0, parts[at].indexOf("</h3>"));
        which = whichPanelIsIt(heading);

        if (!out[which]) {
            rest += "<h3>" + parts[at];
        } else {
            panels[which] = { name: panels[which] ? panels[which].name : heading, html: (panels[which] ? panels[which].html : "") + "<h3>" + parts[at] };
        }
    }

    return { rest: rest, panels: panels };
}

// Two that stick are kept as { one, other, as }: other is "under" one, or
// "beside" it, on its right. Everything held together by them, this one first.
function thoseStuckTo(which, stuck) {
    var all = [which], at, each, next;

    for (at = 0; at < all.length; at++) {
        for (each = 0; each < stuck.length; each++) {
            next = stuck[each].one === all[at] ? stuck[each].other : stuck[each].other === all[at] ? stuck[each].one : "";

            if (next && !isAmong(all, next)) {
                all.push(next);
            }
        }
    }

    return all;
}

// The one stuck to it on that side, or "". side is "one" for what is over it
// or on its left, and "other" for what is under it or on its right.
function theOneStuckOn(which, side, as, stuck) {
    var at;

    for (at = 0; at < stuck.length; at++) {
        if (stuck[at].as === as && stuck[at][side === "one" ? "other" : "one"] === which) {
            return stuck[at][side];
        }
    }

    return "";
}

// One of them taken away. What was over it and what was under it come
// together, and so do the two either side.
function withOneTakenAway(which, stuck) {
    var left = [], ways = ["under", "beside"], at, before, after;

    for (at = 0; at < stuck.length; at++) {
        if (stuck[at].one !== which && stuck[at].other !== which) {
            left.push(stuck[at]);
        }
    }

    for (at = 0; at < ways.length; at++) {
        before = theOneStuckOn(which, "one", ways[at], stuck);
        after = theOneStuckOn(which, "other", ways[at], stuck);

        if (before && after) {
            left.push({ one: before, other: after, as: ways[at] });
        }
    }

    return left;
}

// How tall each may be to fit in this much together: the tallest give way,
// all to one height, and the short ones keep theirs.
function howTallEachMayBe(highs, room) {
    var order = highs.slice(0).sort(function (one, other) { return one - other; }), left = room, most = order[order.length - 1], at, may = [];

    for (at = 0; at < order.length; at++) {
        if (order[at] * (order.length - at) > left) {
            most = left / (order.length - at);
            break;
        }

        left -= order[at];
    }

    for (at = 0; at < highs.length; at++) {
        may.push(Math.min(highs[at], most));
    }

    return may;
}

// Where every panel is drawn, in the window's pixels: { left, top, high }
// each. highs is how tall each is with all of it in sight.
//
// They are where they were put, and what is stuck to one goes by it, so one
// folded brings up what is under it. In a window with less room they give
// way: first how much of each is seen, then where they are. Its title is
// always in the window and never exactly under another's, or nobody could
// take hold of it again. What was put is not changed by it, so in a bigger
// window they are where they were.
function whereThePanelsAre(panels, highs, desk) {
    var at = {}, done = {}, taken = [], each, all;

    for (each = 0; each < panels.order.length; each++) {
        if (!done[panels.order[each]]) {
            all = thoseStuckTo(panels.order[each], panels.stuck);
            placeThoseTogether(all, panels, highs, desk, at);

            while (all.length > 0) {
                done[all.pop()] = true;
            }
        }
    }

    for (each = 0; each < panels.order.length; each++) {
        keepATitleInSight(at[panels.order[each]], desk, taken);
    }

    return at;
}

function placeThoseTogether(all, panels, highs, desk, at) {
    var wide = ED_TOOLS_WIDE * desk.tools, least = ED_LEAST_OF_A_COLUMN * desk.tools, first = all[0], tall = {}, go, each, link, next, across, down, box, left = 1e9, top = 1e9, right = -1e9, foot = -1e9;

    // From the one nothing is over and nothing is before, the highest there.
    for (each = 0; each < all.length; each++) {
        if (!theOneStuckOn(all[each], "one", "under", panels.stuck) && !theOneStuckOn(all[each], "one", "beside", panels.stuck)
            && (theOneStuckOn(first, "one", "under", panels.stuck) || theOneStuckOn(first, "one", "beside", panels.stuck) || panels.out[all[each]].top < panels.out[first].top)) {
            first = all[each];
        }
    }

    for (each = 0; each < all.length; each++) {
        if (!theOneStuckOn(all[each], "one", "under", panels.stuck)) {
            fitThoseUnderIt(all[each], panels, highs, tall, Math.max(desk.toolsTop, panels.out[first].top), desk, least);
        }
    }

    at[first] = { left: panels.out[first].left, top: panels.out[first].top, high: tall[first] };
    go = [first];

    while (go.length > 0) {
        first = go.shift();

        for (each = 0; each < panels.stuck.length; each++) {
            link = panels.stuck[each];
            next = link.one === first ? link.other : link.other === first ? link.one : "";

            if (next && !at[next]) {
                across = link.as === "beside" ? (link.one === first ? wide : -wide) : 0;
                down = link.as === "under" ? (link.one === first ? tall[first] : -tall[next]) : 0;
                at[next] = { left: at[first].left + across, top: at[first].top + down, high: tall[next] };
                go.push(next);
            }
        }
    }

    // All of them brought in together, so that they stay stuck.
    for (each = 0; each < all.length; each++) {
        box = at[all[each]];
        left = Math.min(left, box.left);
        right = Math.max(right, box.left + wide);
        top = Math.min(top, box.top);
        foot = Math.max(foot, box.top + box.high);
    }

    across = Math.max(-left, Math.min(0, desk.wide - right));
    down = Math.max(desk.toolsTop - top, Math.min(0, desk.high - foot));

    for (each = 0; each < all.length; each++) {
        at[all[each]].left += across;
        at[all[each]].top += down;
    }
}

// A panel and those under it: as tall as what is in them, or as the room
// under the first of them, down to what is worth having open.
function fitThoseUnderIt(which, panels, highs, tall, top, desk, least) {
    var those = [], full = [], needs = 0, at;

    while (which) {
        those.push(which);
        full.push(panels.out[which].folded ? ED_HEAD_HIGH * desk.tools : highs[which] || 0);
        needs += Math.min(full[full.length - 1], least);
        which = theOneStuckOn(which, "other", "under", panels.stuck);
    }

    full = howTallEachMayBe(full, Math.min(desk.high - desk.toolsTop, Math.max(desk.high - top, needs)));

    for (at = 0; at < those.length; at++) {
        tall[those[at]] = full[at];
    }
}

function keepATitleInSight(box, desk, taken) {
    var title = ED_HEAD_HIGH * desk.tools, lowest = desk.high - title, tries, each, free = false;

    box.left = Math.max(0, Math.min(box.left, desk.wide - ED_TOOLS_WIDE * desk.tools));
    box.top = Math.max(desk.toolsTop, Math.min(box.top, lowest));

    for (tries = 0; !free && tries < 40; tries++) {
        free = true;

        for (each = 0; each < taken.length; each++) {
            if (Math.abs(taken[each].left - box.left) < title && Math.abs(taken[each].top - box.top) < title - 1) {
                free = false;
                box.top = box.top + title > lowest ? desk.toolsTop + tries : box.top + title;
                break;
            }
        }
    }

    box.high = Math.min(box.high, desk.high - box.top);
    taken.push(box);
}

// What the panels in hand would stick to where they are now, or null:
// { one, other, as, across, down }, the last two how far they go to be up
// against it. The nearest there is, on a side that has nothing yet.
function whatAPanelSticksTo(inHand, at, panels, desk) {
    var wide = ED_TOOLS_WIDE * desk.tools, near = ED_STICKS_WITHIN * desk.tools, along = ED_STRAIGHTENED_WITHIN * desk.tools, best = null, each, other, left = 1e9, right = -1e9;

    for (each = 0; each < inHand.length; each++) {
        left = Math.min(left, at[inHand[each]].left);
        right = Math.max(right, at[inHand[each]].left + wide);
    }

    function tried(one, under, as, mine, gapAcross, gapDown) {
        var gap = as === "under" ? gapDown : gapAcross, off = as === "under" ? gapAcross : gapDown, far = Math.abs(gap) + Math.abs(off) / 4;

        if (Math.abs(gap) <= near && Math.abs(off) <= along && (!best || far < best.far)
            && !theOneStuckOn(one, "other", as, panels.stuck) && !theOneStuckOn(under, "one", as, panels.stuck)
            && left + gapAcross > -1 && right + gapAcross < desk.wide + 1 && at[mine].top + gapDown <= desk.high - ED_HEAD_HIGH * desk.tools && at[mine].top + gapDown > desk.toolsTop - 1) {
            best = { one: one, other: under, as: as, across: gapAcross, down: gapDown, far: far };
        }
    }

    for (each = 0; each < inHand.length; each++) {
        for (other = 0; other < panels.order.length; other++) {
            if (!isAmong(inHand, panels.order[other])) {
                triedOneWithAnother(inHand[each], panels.order[other], at[inHand[each]], at[panels.order[other]], wide, tried);
            }
        }
    }

    return best;
}

function triedOneWithAnother(mine, its, here, there, wide, tried) {
    tried(its, mine, "under", mine, there.left - here.left, there.top + there.high - here.top);
    tried(mine, its, "under", mine, there.left - here.left, there.top - here.high - here.top);
    tried(its, mine, "beside", mine, there.left + wide - here.left, there.top - here.top);
    tried(mine, its, "beside", mine, there.left - wide - here.left, there.top - here.top);
}

// Kept as "out=menu,300,420" for each, with ",folded" after it, and
// "stuck=own,under,checks": words an older DiscWright passes over.
function thePanelsInWords(panels) {
    var words = "", at, one;

    for (at = 0; at < panels.order.length; at++) {
        one = panels.out[panels.order[at]];
        words += " out=" + panels.order[at] + "," + Math.max(0, Math.round(one.left)) + "," + Math.max(0, Math.round(one.top)) + (one.folded ? ",folded" : "");
    }

    for (at = 0; at < panels.stuck.length; at++) {
        words += " stuck=" + panels.stuck[at].one + "," + panels.stuck[at].as + "," + panels.stuck[at].other;
    }

    return words;
}

// One word of them put with those read before it. Only a panel there is,
// once, and only two that are both out and not held together already.
function aPanelReadIn(word, panels) {
    var said = /^out=([a-z]+),(\d{1,5}),(\d{1,5})(,folded)?$/.exec(word);

    if (said && ED_PANELS.hasOwnProperty(said[1]) && !panels.out[said[1]]) {
        panels.out[said[1]] = { left: Number(said[2]), top: Number(said[3]), folded: !!said[4] };
        panels.order.push(said[1]);
    }

    said = /^stuck=([a-z]+),(under|beside),([a-z]+)$/.exec(word);

    if (said && panels.out[said[1]] && panels.out[said[3]] && !isAmong(thoseStuckTo(said[1], panels.stuck), said[3])
        && !theOneStuckOn(said[1], "other", said[2], panels.stuck) && !theOneStuckOn(said[3], "one", said[2], panels.stuck)) {
        panels.stuck.push({ one: said[1], other: said[3], as: said[2] });
    }
}

// ---------------------------------------------------------- on the page

var ED_PANELS_STYLES = "#edTools .edGroup h3, #edParts .edGroup h3 { cursor: move; }"
    + ".edOut { position: absolute; left: 0; top: 0; background: #2E333B; color: #D7DCE2; font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; text-transform: none; letter-spacing: 0; }"
    + " .edOut .edHead { position: relative; height: 26px; border: 1px solid #8C95A1; border-bottom-color: #4F5763; padding: 4px 34px 0 12px; }"
    + " .edOut.folded .edHead { background: #4A515D; border-color: #8C95A1; color: #FFFFFF; }"
    + " .edOutHolds { box-sizing: border-box; border: 1px solid #8C95A1; border-top: 0; overflow-x: hidden; overflow-y: auto; }"
    + " .edOut .edGroup { margin-top: 12px; } .edOut .edOfParts { margin-top: 6px; }"
    + " .edOut .edNote { display: none; } .edOut.helped .edNote { display: block; }"
    + " .edOut.ofWhatIsChosen .edRow .edB { padding: 2px 7px; margin-right: 3px; } .edOut.ofWhatIsChosen .edTight .edB, .edOut.ofWhatIsChosen .edSizes .edB { padding: 2px 4px; margin-right: 2px; }";

function edAnyPanelIsOut() {
    return arranging.panels.order.length > 0;
}

// What a column holds, less what is out, which is remembered to be drawn.
function edTheRestOf(html) {
    var found = withoutThoseOut(html, arranging.panels.out), name;

    for (name in found.panels) {
        arranging.panelsHold[name] = found.panels[name];
    }

    return found.rest;
}

// After what is left in the column, there only with something to put back.
function edThePanelsWayBack() {
    return "<div class=\"edNote\">Any group here can be dragged out by its title, to stand beside the menu.</div>"
        + (edAnyPanelIsOut() ? "<div class=\"edRow\">" + edB("Put all the panels back", "edPutThePanelsBack()") + "</div>" : "");
}

function edThePanelsBox(which) {
    var box = el("edOut_" + which), head, holds;

    if (!box) {
        box = document.createElement("div");
        box.id = "edOut_" + which;
        head = document.createElement("div");
        head.id = "edOutHead_" + which;
        head.className = "edHead";
        head.title = "Drag to move this panel and what is stuck to it. With Alt it goes alone. Double click to put it back in its column.";
        head.onmousedown = function () { edTakeAPanel(which, head); };
        head.onmousemove = edDragAPanel;
        head.onmouseup = head.onlosecapture = edLetAPanelGo;
        head.ondblclick = function () { if (window.event.srcElement.tagName !== "A") { edPutOnePanelBack(which); } };
        box.appendChild(head);
        holds = document.createElement("div");
        holds.id = "edOutHolds_" + which;
        holds.className = "edOutHolds";
        box.appendChild(holds);
        document.body.appendChild(box);
    }

    return box;
}

// What each holds, written again with the columns. One the part chosen has
// nothing for stays where it is and says so: gone, it would leave a hole
// between two it is stuck to, and come back under somebody's pointer.
function edDrawThePanels() {
    var name, box, holds;

    for (name in ED_PANELS) {
        box = el("edOut_" + name);

        if (arranging.panels.out[name]) {
            edThePanelsBox(name);
            holds = arranging.panelsHold[name];
            el("edOutHolds_" + name).innerHTML = holds ? inGroups(holds.html) : "<div class=\"edNote edNow\">Nothing here for now.</div>";
            edDrawAPanelsTitle(name, holds ? holds.name : ED_PANELS[name]);
        } else if (box) {
            box.style.display = "none";
            el("edOutHolds_" + name).innerHTML = "";
        }
    }

    arranging.panelsHold = {};
    edPlaceThePanels();
}

function edDrawAPanelsTitle(which, name) {
    var folded = arranging.panels.out[which].folded;

    el("edOutHead_" + which).innerHTML = "<span class=\"edGrip\"></span><span class=\"edOutName\">" + name + "</span><a class=\"edB edFold\" href=\"#\" title=\"" + (folded ? "Open this panel." : "Fold this panel to its title.")
        + "\" onclick=\"edFoldAPanel('" + which + "'); return false;\">" + (folded ? "+" : "&#8211;") + "</a>";
}

// How tall each is with nothing cut, in the window's pixels. Let grow to be
// measured, and scrolled back to where it was.
function edHowTallThePanelsAre() {
    var highs = {}, big = arranging.desk.tools, at, holds, down;

    for (at = 0; at < arranging.panels.order.length; at++) {
        holds = el("edOutHolds_" + arranging.panels.order[at]);
        down = holds.scrollTop;
        holds.style.display = "block";
        holds.style.maxHeight = "none";
        highs[arranging.panels.order[at]] = (ED_HEAD_HIGH + (holds.offsetHeight || 0)) * big;
        holds.wasDownAt = down;
    }

    return highs;
}

// Drawn where they are, or not at all while another screen is looked at.
// While one is in hand nothing in them changes, so they are measured once.
function edPlaceThePanels() {
    var panels = arranging.panels, big, at, box, holds, where, name;

    if (!edAnyPanelIsOut() || !arranging.desk) {
        return;
    }

    big = arranging.desk.tools;

    for (at = 0; at < panels.order.length; at++) {
        if (!el("edOut_" + panels.order[at])) {
            return;
        }

        el("edOut_" + panels.order[at]).style.display = arranging.preview ? "none" : "block";
    }

    if (arranging.preview) {
        return;
    }

    if (!arranging.pulling || !arranging.panelsHigh) {
        arranging.panelsHigh = edHowTallThePanelsAre();
    }

    where = arranging.panelsDrawn = whereThePanelsAre(panels, arranging.panelsHigh, arranging.desk);

    for (at = 0; at < panels.order.length; at++) {
        name = panels.order[at];
        box = el("edOut_" + name);
        holds = el("edOutHolds_" + name);
        box.className = "edOut" + (panels.out[name].folded ? " folded" : "") + (arranging.helped ? " helped" : "") + (isAmong(["parts", "arranging", "checks", "menu"], name) ? "" : " ofWhatIsChosen");
        box.style.zIndex = edHowFarForward(name);
        edPutATool(box, where[name].left, where[name].top, ED_TOOLS_WIDE * big, 0, big);
        holds.style.display = panels.out[name].folded ? "none" : "block";
        holds.style.maxHeight = Math.max(0, where[name].high / big - ED_HEAD_HIGH) + "px";

        if (holds.wasDownAt) {
            holds.scrollTop = holds.wasDownAt;
        }
    }
}

// Over the columns and under every list that opens. The one touched last is
// over the others, and one that is folded over any that is open.
function edHowFarForward(which) {
    var order = arranging.panels.order, folded = arranging.panels.out[which].folded, after = 0, at;

    for (at = order.length - 1; at >= 0 && order[at] !== which; at--) {
        after += arranging.panels.out[order[at]].folded === folded ? 1 : 0;
    }

    return folded ? Math.max(67, 69 - after) : Math.max(62, 66 - after);
}

function edBringThePanelForward(which) {
    var order = [], at;

    for (at = 0; at < arranging.panels.order.length; at++) {
        if (arranging.panels.order[at] !== which) {
            order.push(arranging.panels.order[at]);
        }
    }

    order.push(which);
    arranging.panels.order = order;
}

// ------------------------------------------------------------- dragged

// A press on the title of a group in a column. The column holds the pointer
// and not the title, which goes as soon as the group is out.
function edTakeAGroup(column) {
    var on = window.event.srcElement, at = edOnTheWindow(), box;

    if (arranging.keysShown || arranging.preview || window.event.button === 2 || !on || on.tagName !== "H3" || !/(^| )edGroup( |$)/.test(on.parentNode.className)) {
        return;
    }

    box = on.parentNode.getBoundingClientRect();
    window.event.returnValue = false;
    edHoldAPanel(whichPanelIsIt(String(on.innerText || on.textContent || "").replace(/^\s+|\s+$/g, "")), column, true, { left: box.left - 6 * arranging.desk.tools, top: at.y - ED_HEAD_HIGH * arranging.desk.tools / 2 });
}

function edTakeAPanel(which, head) {
    if (arranging.keysShown || window.event.button === 2 || window.event.srcElement.tagName === "A") {
        return;
    }

    edHoldAPanel(which, head, false, null);
}

function edHoldAPanel(which, holder, fresh, at) {
    arranging.pulling = { which: which, holder: holder, fresh: fresh, at: at, from: edOnTheWindow(), moved: false, sticks: null };
    holder.setCapture();
}

function edDragAPanel() {
    var held = arranging.pulling, at = edOnTheWindow(), across, down, each, one;

    if (!held) {
        return;
    }

    across = at.x - held.from.x;
    down = at.y - held.from.y;

    // A few pixels first, or a press to double click it would move it.
    if (!held.moved && Math.abs(across) <= 3 && Math.abs(down) <= 3) {
        return;
    }

    if (!held.moved) {
        held.moved = true;
        edThePanelIsOnItsWay(held, window.event.altKey === true);
    }

    for (each = 0; each < held.those.length; each++) {
        one = arranging.panels.out[held.those[each]];
        one.left = held.starts[each].left + across;
        one.top = held.starts[each].top + down;
    }

    held.sticks = window.event.altKey === true ? null
        : whatAPanelSticksTo(held.those, whereThePanelsAre(arranging.panels, arranging.panelsHigh, arranging.desk), arranging.panels, arranging.desk);

    // Seen up against it before it is let go.
    if (held.sticks) {
        for (each = 0; each < held.those.length; each++) {
            arranging.panels.out[held.those[each]].left += held.sticks.across;
            arranging.panels.out[held.those[each]].top += held.sticks.down;
        }

        arranging.panels.stuck.push(held.sticks);
        edPlaceThePanels();
        arranging.panels.stuck.pop();
    } else {
        edPlaceThePanels();
    }
}

function edThePanelIsOnItsWay(held, alone) {
    var each, box, holding;

    if (held.fresh) {
        arranging.panels.out[held.which] = { left: held.at.left, top: held.at.top, folded: false };
        arranging.panels.order.push(held.which);

        // Drawn as one that nobody holds, so that it is measured.
        holding = arranging.pulling;
        arranging.pulling = null;
        edDrawTools();
        arranging.pulling = holding;
    } else if (alone) {
        edKeepWhereTheyAreSeen(held.which);
        arranging.panels.stuck = withOneTakenAway(held.which, arranging.panels.stuck);
    }

    edBringThePanelForward(held.which);
    held.those = thoseStuckTo(held.which, arranging.panels.stuck);
    held.starts = [];

    for (each = 0; each < held.those.length; each++) {
        box = held.fresh ? held.at : arranging.panelsDrawn[held.those[each]];
        held.starts.push({ left: box.left, top: box.top });
    }
}

// Where these are drawn is where they were put, from now on. Of those held
// together only one's own place is gone by, and that is another once one of
// them is taken away.
function edKeepWhereTheyAreSeen(which) {
    var all = thoseStuckTo(which, arranging.panels.stuck), at;

    for (at = 0; at < all.length; at++) {
        arranging.panels.out[all[at]].left = arranging.panelsDrawn[all[at]].left;
        arranging.panels.out[all[at]].top = arranging.panelsDrawn[all[at]].top;
    }
}

function edLetAPanelGo() {
    var held = arranging.pulling;

    if (!held) {
        return;
    }

    // First, since letting go is told here again.
    arranging.pulling = null;
    held.holder.releaseCapture();

    if (!held.moved) {
        return;
    }

    if (held.sticks) {
        arranging.panels.stuck.push({ one: held.sticks.one, other: held.sticks.other, as: held.sticks.as });
    }

    edKeepWhereTheyAreSeen(held.which);
    edTheColumnsAreOtherwise();
}

// ------------------------------------------------- folded, and put back

function edFoldAPanel(which) {
    arranging.panels.out[which].folded = !arranging.panels.out[which].folded;
    edBringThePanelForward(which);
    edDrawTools();
    edKeepTheDesk();
}

function edPutOnePanelBack(which) {
    var order = [], at;

    for (at = 0; at < arranging.panels.order.length; at++) {
        if (arranging.panels.order[at] !== which) {
            order.push(arranging.panels.order[at]);
        }
    }

    edKeepWhereTheyAreSeen(which);
    arranging.panels.stuck = withOneTakenAway(which, arranging.panels.stuck);
    arranging.panels.order = order;
    delete arranging.panels.out[which];
    edDrawTools();
    edTheColumnsAreOtherwise();
}

function edPutThePanelsBack() {
    arranging.panels = noPanelsOut();
    edDrawTools();
    edTheColumnsAreOtherwise();
}

// Both columns take a press on a group's title.
function edMakeTheGroupsToPull() {
    var both = ["edParts", "edTools"], at;

    for (at = 0; at < both.length; at++) {
        edLetItsGroupsBePulled(el(both[at]));
    }
}

function edLetItsGroupsBePulled(column) {
    column.onmousedown = function () { edTakeAGroup(column); };
    column.onmousemove = edDragAPanel;
    column.onmouseup = column.onlosecapture = edLetAPanelGo;
}
