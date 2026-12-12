// seat map page: asks the controller for one showing's seats, lets the visitor pick them, then goes to the details step (owner: divyesh)
// nothing is booked here. the booking and all its rules (seat still free, age, points) happen in BookingService at the confirm step.
// the seats are placed at fixed spots, the same sizes as the approved design, so the neon light can run along each row

const GUEST_DOB_KEY = "guest_date_of_birth";

// the choice is kept only in this browser tab, for the details and confirm steps
const DRAFT_KEY = "booking_draft";

// sizes from the design: gap between seats, between rows, left edge, top edge, aisle width, seat size
const SEAT_STEP = 42;
const ROW_STEP = 50;
const LEFT = 34;
const TOP = 120;
const AISLE = 26;
const SEAT_W = 34;
const SEAT_H = 32;

// the art at the top of the summary card, the same set as the film pages
const POSTER_ART = [
    "radial-gradient(circle at 72% 30%,#ffd9a0 0 4%,rgba(255,170,90,.35) 10%,transparent 30%),linear-gradient(175deg,#3b2468,#120d29 70%)",
    "radial-gradient(ellipse at 30% 100%,rgba(255,80,60,.45),transparent 55%),linear-gradient(175deg,#2a0a10,#0c0306)",
    "radial-gradient(circle at 50% 35%,#e8f0ff 0 2%,rgba(180,200,255,.3) 7%,transparent 24%),linear-gradient(180deg,#0a1530,#02040a)",
    "linear-gradient(180deg,transparent 58%,#06110c 59%),linear-gradient(180deg,#3d6b5a,#132a22)",
    "radial-gradient(circle at 60% 70%,rgba(255,160,60,.55),transparent 38%),linear-gradient(170deg,#4a2410,#120602)",
    "linear-gradient(180deg,transparent 62%,#05050f 63%),radial-gradient(circle at 25% 25%,#c9b8ff 0 3%,transparent 12%),linear-gradient(180deg,#2b2b6a,#0a0a1c)"
];

let seat_map = null;
const chosen = [];

// ---------- words ----------

function whenText(starts_at) {
    const date = new Date(starts_at);
    return date.toLocaleDateString("en-GB", { weekday: "short", day: "numeric", month: "short" })
        + ", " + date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
}

function money(amount) {
    return "Rs " + amount.toLocaleString("en-GB");
}

function drawHead(map) {
    const when = whenText(map.startsAt);
    document.title = map.filmTitle + ", pick your seats · Île Cinema";
    document.getElementById("showing-title").textContent = map.filmTitle;
    document.getElementById("showing-when").textContent = when + ", Screen " + map.screenId + ", " + money(map.price) + " a seat";
    document.getElementById("hall-when").textContent = "Screen " + map.screenId + ", " + when;
    document.getElementById("summary-art").style.background = POSTER_ART[map.filmId % POSTER_ART.length];
    document.getElementById("seat-back").href = "/film.html?id=" + encodeURIComponent(map.filmId);
    document.getElementById("seat-back-text").textContent = "Back to " + map.filmTitle;
}

function drawLock(map) {
    const lock = document.getElementById("seat-lock");
    lock.textContent = "";
    lock.appendChild(document.createTextNode(map.lockMessage + ". "));
    if (map.needsBirthDate) {
        const link = makeElement("a", "", map.viewer === "member" ? "Add your date of birth in your account" : "Give your date of birth");
        link.href = map.viewer === "member" ? "/account.html" : "/";
        lock.appendChild(link);
    }
    lock.hidden = false;
    document.getElementById("seats-layout").hidden = true;
}

// ---------- where each seat goes ----------

// two aisles, like the design: 3 seats, aisle, the middle block, aisle, the last 3
function seatX(index, per_row) {
    const first_aisle = 3;
    const second_aisle = per_row - 3;
    let x = LEFT + index * SEAT_STEP;
    if (per_row > 6 && index >= first_aisle) {
        x += AISLE;
    }
    if (per_row > 6 && index >= second_aisle) {
        x += AISLE;
    }
    return x;
}

function rowLetter(row_index) {
    return String.fromCharCode("A".charCodeAt(0) + row_index);
}

// ---------- the seats ----------

function makeSeat(code, row, number, is_taken) {
    const seat = makeElement("button", "seat");
    seat.type = "button";
    seat.dataset.code = code;
    seat.appendChild(makeElement("span", "back"));
    seat.appendChild(makeElement("span", "cushion"));
    seat.appendChild(makeElement("span", "arm left"));
    seat.appendChild(makeElement("span", "arm right"));

    if (is_taken) {
        seat.disabled = true;
        seat.appendChild(makeElement("span", "mark", "×"));
        seat.setAttribute("aria-label", "Row " + row + " seat " + number + ", taken");
    } else {
        seat.setAttribute("aria-pressed", "false");
        seat.setAttribute("aria-label", "Row " + row + " seat " + number);
        seat.addEventListener("click", () => toggleSeat(seat));
    }
    return seat;
}

function drawSeats(map) {
    const grid = document.getElementById("seat-grid");
    const floor = document.getElementById("hall-floor");
    grid.textContent = "";

    const width = seatX(map.seatsPerRow - 1, map.seatsPerRow) + SEAT_W + 34;
    const height = TOP + map.rows * ROW_STEP;
    floor.style.width = width + "px";
    floor.style.height = height + "px";

    for (let r = 0; r < map.rows; r++) {
        const row = rowLetter(r);
        const y = TOP + r * ROW_STEP;

        for (const x of [4, width - 24]) {
            const letter = makeElement("span", "row-letter", row);
            letter.style.left = x + "px";
            letter.style.top = (y + 6) + "px";
            letter.setAttribute("aria-hidden", "true");
            grid.appendChild(letter);
        }

        for (let s = 0; s < map.seatsPerRow; s++) {
            const code = row + (s + 1);
            const seat = makeSeat(code, row, s + 1, map.taken.indexOf(code) !== -1);
            seat.style.left = seatX(s, map.seatsPerRow) + "px";
            seat.style.top = y + "px";
            grid.appendChild(seat);
        }
    }

    drawRowLights(map, width, height);
}

// one path per row that goes round every seat in turn; only one row shows its light at a time
function drawRowLights(map, width, height) {
    const svg = document.getElementById("row-lights");
    const svg_space = "http://www.w3.org/2000/svg";
    svg.setAttribute("width", width);
    svg.setAttribute("height", height);
    svg.textContent = "";

    const pad = 4;
    const corner = 9;
    const box_w = SEAT_W + pad * 2;
    const box_h = SEAT_H + pad * 2;

    for (let r = 0; r < map.rows; r++) {
        const y = TOP + r * ROW_STEP - pad;
        let d = "";
        for (let s = 0; s < map.seatsPerRow; s++) {
            const x = seatX(s, map.seatsPerRow) - pad;
            d += (s === 0 ? "M" : " L") + (x + corner) + " " + y;
            d += " H" + (x + box_w - corner) + " Q" + (x + box_w) + " " + y + " " + (x + box_w) + " " + (y + corner)
                + " V" + (y + box_h - corner) + " Q" + (x + box_w) + " " + (y + box_h) + " " + (x + box_w - corner) + " " + (y + box_h)
                + " H" + (x + corner) + " Q" + x + " " + (y + box_h) + " " + x + " " + (y + box_h - corner)
                + " V" + (y + corner) + " Q" + x + " " + y + " " + (x + corner) + " " + y;
        }
        const path = document.createElementNS(svg_space, "path");
        path.setAttribute("d", d);
        path.setAttribute("class", r % 2 === 0 ? "red" : "purple");
        path.style.animationDelay = (r * 6) + "s"; // one row at a time, 6 seconds each
        svg.appendChild(path);
    }
}

function toggleSeat(seat) {
    const code = seat.dataset.code;
    const place = chosen.indexOf(code);
    if (place === -1) {
        chosen.push(code);
        seat.setAttribute("aria-pressed", "true");
    } else {
        chosen.splice(place, 1);
        seat.setAttribute("aria-pressed", "false");
    }
    drawSummary();
}

// the chat can open the map with seats already picked (?seats=C5,C6, card 523). only free seats are picked,
// and the person can still change them like any other pick
function pickAskedSeats() {
    const asked = new URLSearchParams(window.location.search).get("seats") || "";
    for (const code of asked.split(",").slice(0, 6)) {
        const seat = document.querySelector('.seat[data-code="' + code.replace(/[^A-Z0-9]/g, "") + '"]');
        if (seat && !seat.disabled && chosen.indexOf(seat.dataset.code) === -1) {
            chosen.push(seat.dataset.code);
            seat.setAttribute("aria-pressed", "true");
        }
    }
}

// ---------- the summary ----------

// seats in hall order, A1 before A2 before B1
function sortedChoice() {
    return chosen.slice().sort((a, b) => {
        if (a[0] !== b[0]) {
            return a[0] < b[0] ? -1 : 1;
        }
        return Number(a.slice(1)) - Number(b.slice(1));
    });
}

// the total here is only a guide (price times seats). the real amount, with any tier discount, comes from BookingService
function drawSummary() {
    const list = sortedChoice();
    const box = document.getElementById("seat-chosen");
    box.textContent = "";
    if (list.length === 0) {
        box.appendChild(makeElement("span", "chosen-empty", "Tap a seat on the map"));
    }
    for (const code of list) {
        box.appendChild(makeElement("span", "seat-chip", code + " " + money(seat_map.price)));
    }

    document.getElementById("seat-total").textContent = money(seat_map.price * list.length);

    const button = document.getElementById("seat-continue");
    button.disabled = list.length === 0;
    button.textContent = list.length === 0 ? "Pick a seat" : "Continue with " + list.length + (list.length === 1 ? " seat" : " seats");
    document.getElementById("continue-wrap").classList.toggle("ready", list.length > 0);
}

function goToDetails() {
    if (chosen.length === 0) {
        return;
    }
    const draft = { showingId: seat_map.showingId, filmId: seat_map.filmId, filmTitle: seat_map.filmTitle, startsAt: seat_map.startsAt, screenId: seat_map.screenId, price: seat_map.price, seats: sortedChoice() };
    try {
        sessionStorage.setItem(DRAFT_KEY, JSON.stringify(draft));
    } catch (error) {
        // the details step reads the choice from this tab, without it there is nothing to book
        const box = document.getElementById("seat-chosen");
        box.textContent = "";
        box.appendChild(makeElement("span", "chosen-empty", "Your browser blocked saving the seats. Allow site storage and try again."));
        return;
    }
    window.location.href = "/details.html";
}

// ---------- asking the controller ----------

function seatAddress(showing_id) {
    let birth = null;
    try {
        birth = sessionStorage.getItem(GUEST_DOB_KEY);
    } catch (error) {
        birth = null;
    }
    const parts = new URLSearchParams();
    if (birth) {
        parts.set("birth", birth);
    }
    return "/api/showings/" + encodeURIComponent(showing_id) + "/seats?" + parts.toString();
}

function showProblem(text) {
    document.getElementById("hall-title").textContent = text;
    document.getElementById("showing-title").textContent = text;
    document.getElementById("seat-grid").textContent = "";
}

async function loadSeats() {
    const showing_id = new URLSearchParams(window.location.search).get("showing");
    if (!showing_id || !/^\d+$/.test(showing_id)) {
        showProblem("This showing could not be found.");
        return;
    }

    try {
        const response = await fetch(seatAddress(showing_id));
        if (response.status === 404) {
            showProblem("This showing could not be found.");
            return;
        }
        seat_map = await response.json();

        drawHead(seat_map);
        if (!seat_map.canBook) {
            drawLock(seat_map);
            return;
        }
        drawSeats(seat_map);
        pickAskedSeats();
        drawSummary();
    } catch (error) {
        showProblem("The seats could not be loaded. Refresh the page to try again.");
    }
}

async function loadHeader() {
    try {
        const response = await fetch("/api/account/me");
        const me = await response.json();
        drawHeader("films", me.signedIn ? me : null);
    } catch (error) {
        drawHeader("films", null);
    }
}

document.getElementById("seat-continue").addEventListener("click", goToDetails);

loadHeader();
loadSeats();
