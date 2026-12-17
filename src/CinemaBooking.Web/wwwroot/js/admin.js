// the admin desk: overview, check a booking, films, showings, members, tier rules and staff accounts (card 453) (owner: divyesh)
// the page holds no rules. every number and every change goes through /api/admin and the C# services decide
// who may do what, so the page only shows their answers. text from the api always goes in with textContent

let signed_in_user = null;
let all_films = [];
let all_members = [];
let editing_film_id = null;

const reduce_motion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;

// ---------- small helpers ----------

function showMessage(text, good) {
    const box = document.getElementById("admin-message");
    box.className = good ? "message good desk-message" : "message refused desk-message";
    document.getElementById("admin-message-badge").textContent = good ? "✓" : "!";
    document.getElementById("admin-message-text").textContent = text;
    box.hidden = false;
}

function hideMessage() {
    document.getElementById("admin-message").hidden = true;
}

// the services' messages start with a small letter, the page shows them as sentences
function asSentence(text) {
    const trimmed = (text || "").trim();
    if (trimmed === "") {
        return "";
    }
    const first = trimmed.charAt(0).toUpperCase() + trimmed.slice(1);
    return /[.!?]$/.test(first) ? first : first + ".";
}

// sends a request and gives back { ok, status, body }. a network failure becomes a plain message
async function callApi(address, options) {
    let response;
    try {
        response = await fetch(address, options || {});
    } catch (error) {
        return { ok: false, status: 0, body: { message: "the cinema could not be reached, please try again" } };
    }

    if (response.status === 401) {
        window.location.href = "/";
        return { ok: false, status: 401, body: { message: "sign in as staff or admin" } };
    }

    let body = null;
    try {
        body = await response.json();
    } catch (error) {
        body = null;
    }
    return { ok: response.ok, status: response.status, body: body || {} };
}

function sendJson(address, method, data) {
    return callApi(address, {
        method: method,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(data)
    });
}

// a button says what it is doing while the call runs, then goes back
async function whileBusy(button, busy_text, work) {
    const normal_text = button.textContent;
    button.disabled = true;
    button.textContent = busy_text;
    try {
        return await work();
    } finally {
        button.disabled = false;
        button.textContent = normal_text;
    }
}

function isAdmin() {
    return signed_in_user && signed_in_user.role === "Admin";
}

function plural(count, one, many) {
    return count.toLocaleString("en-GB") + " " + (count === 1 ? one : many);
}

const DAY_OPTIONS = { weekday: "short", day: "numeric", month: "short" };
const TIME_OPTIONS = { hour: "2-digit", minute: "2-digit" };

function dayText(value) {
    return new Date(value).toLocaleDateString("en-GB", DAY_OPTIONS);
}

function timeText(value) {
    return new Date(value).toLocaleTimeString("en-GB", TIME_OPTIONS);
}

// "2 min ago", "3 h ago", for the latest bookings
function agoText(value) {
    const minutes = Math.max(0, Math.round((Date.now() - new Date(value).getTime()) / 60000));
    if (minutes < 1) { return "just now"; }
    if (minutes < 60) { return minutes + " min ago"; }
    return Math.round(minutes / 60) + " h ago";
}

// counts a number up from 0 once, easing out. less motion gets the number straight away
function countUp(element, target) {
    if (reduce_motion || target <= 0) {
        element.textContent = target.toLocaleString("en-GB");
        return;
    }
    const duration = 1000;
    const started = performance.now();
    function step(now) {
        const done = Math.min(1, (now - started) / duration);
        const eased = 1 - Math.pow(1 - done, 3);
        element.textContent = Math.round(target * eased).toLocaleString("en-GB");
        if (done < 1) {
            requestAnimationFrame(step);
        }
    }
    requestAnimationFrame(step);
}

// a fill bar grows to its width on the next frame, so the transition in the css plays
function makeFillBar(fraction) {
    const bar = makeElement("div", "fill-bar");
    const fill = document.createElement("i");
    bar.appendChild(fill);
    requestAnimationFrame(() => requestAnimationFrame(() => {
        fill.style.width = Math.round(Math.min(1, Math.max(0, fraction)) * 100) + "%";
    }));
    return bar;
}

// a loader or an empty moon that fills one whole table row
function wideRow(columns, content) {
    const row = document.createElement("tr");
    row.className = "wide-row";
    const td = document.createElement("td");
    td.colSpan = columns;
    td.appendChild(content);
    row.appendChild(td);
    return row;
}

function listItem(content, class_name) {
    const item = makeElement("li", class_name || "wide-item");
    item.appendChild(content);
    return item;
}

function cell(text, class_name) {
    return makeElement("td", class_name || "", text === undefined || text === null ? "" : String(text));
}

// ---------- the panels ----------

const PANELS = ["overview", "desk", "films", "showings", "members", "tiers", "staff", "assistant"];
const loaded_panels = {};

// the parts this role may open: staff at the desk do not get the overview, films or staff accounts (card 453)
function panelsForRole() {
    return isAdmin() ? PANELS : ["desk", "showings", "members", "tiers"];
}

function openPanel(name, move_focus) {
    if (!panelsForRole().includes(name)) {
        name = isAdmin() ? "overview" : "desk";
    }
    for (const other of PANELS) {
        const tab = document.getElementById("tab-" + other);
        const panel = document.getElementById("panel-" + other);
        const chosen = other === name;
        tab.setAttribute("aria-selected", chosen ? "true" : "false");
        tab.tabIndex = chosen ? 0 : -1;
        panel.hidden = !chosen;
        panel.classList.remove("opening");
    }

    // the opening sequence: the panel's parts rise in one after another
    const panel = document.getElementById("panel-" + name);
    void panel.offsetWidth;
    panel.classList.add("opening");

    if (move_focus) {
        document.getElementById("tab-" + name).focus();
    }
    hideMessage();
    history.replaceState(null, "", "#" + name);

    // the overview is read fresh each time, the other parts the first time they open
    if (name === "overview") { loadOverview(); }
    if (name === "desk") { loadDeskToday(); }
    if (name === "assistant") { loadAssistant(); }
    if (!loaded_panels[name]) {
        loaded_panels[name] = true;
        if (name === "films") { loadFilms(); }
        if (name === "showings") { loadShowings(); }
        if (name === "members") { loadMembers(); }
        if (name === "tiers") { loadTiers(); }
        if (name === "staff") { loadStaff(); }
    }
}

function setUpNav() {
    PANELS.forEach((name, index) => {
        const tab = document.getElementById("tab-" + name);
        tab.addEventListener("click", () => openPanel(name, false));
        // up and down arrows move along the sidebar, home and end jump to the ends
        tab.addEventListener("keydown", (event) => {
            const shown = panelsForRole();
            const at = shown.indexOf(name);
            let next = -1;
            if (event.key === "ArrowDown" || event.key === "ArrowRight") { next = (at + 1) % shown.length; }
            else if (event.key === "ArrowUp" || event.key === "ArrowLeft") { next = (at - 1 + shown.length) % shown.length; }
            else if (event.key === "Home") { next = 0; }
            else if (event.key === "End") { next = shown.length - 1; }
            if (next >= 0) {
                event.preventDefault();
                openPanel(shown[next], true);
            }
        });
    });
}

// ---------- the side panel ----------

const FORMS = ["film-form", "upload-form", "showing-form", "staff-form", "role-form"];
let drawer_opener = null;

function openDrawer(form_id, title, opener) {
    drawer_opener = opener || null;
    hideMessage();
    document.getElementById("drawer-title").textContent = title;
    for (const id of FORMS) {
        document.getElementById(id).hidden = id !== form_id;
    }
    const shade = document.getElementById("drawer-shade");
    const drawer = document.getElementById("drawer");
    shade.classList.remove("closing");
    drawer.classList.remove("closing");
    shade.hidden = false;
    drawer.hidden = false;
    const first = document.querySelector("#" + form_id + " input, #" + form_id + " button.pick-button");
    if (first) {
        first.focus();
    }
}

function closeDrawer() {
    const shade = document.getElementById("drawer-shade");
    const drawer = document.getElementById("drawer");
    if (drawer.hidden) {
        return;
    }
    const finish = () => {
        shade.hidden = true;
        drawer.hidden = true;
        shade.classList.remove("closing");
        drawer.classList.remove("closing");
        if (drawer_opener) {
            drawer_opener.focus();
        }
    };
    if (reduce_motion) {
        finish();
        return;
    }
    shade.classList.add("closing");
    drawer.classList.add("closing");
    setTimeout(finish, 220);
}

function setUpDrawer() {
    document.getElementById("drawer-close").addEventListener("click", closeDrawer);
    document.getElementById("drawer-shade").addEventListener("click", closeDrawer);
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape") {
            closeDrawer();
        }
    });
}

// after a save the message shows on the page behind, so the drawer closes first
function savedAndClose(text) {
    closeDrawer();
    showMessage(text, true);
}

// ---------- a row that asks before it removes ----------

// the remove button turns into a small question inside the row, like cancelling a booking
function addRemoveQuestion(row, actions, question, remove) {
    const remove_button = makeElement("button", "small-button", "Remove");
    remove_button.type = "button";
    actions.appendChild(remove_button);

    remove_button.addEventListener("click", () => {
        remove_button.hidden = true;
        const ask = makeElement("span", "row-ask");
        ask.appendChild(makeElement("span", "ask-text", question));
        const yes = makeElement("button", "small-button danger", "Yes, remove");
        const keep = makeElement("button", "small-button", "Keep");
        yes.type = "button";
        keep.type = "button";
        ask.appendChild(yes);
        ask.appendChild(keep);
        actions.appendChild(ask);
        row.classList.add("asking");
        keep.focus();

        keep.addEventListener("click", () => {
            ask.remove();
            row.classList.remove("asking");
            remove_button.hidden = false;
            remove_button.focus();
        });
        yes.addEventListener("click", async () => {
            keep.disabled = true;
            await whileBusy(yes, "Removing…", remove);
        });
    });
}

// ---------- overview ----------

function greetingFor(hour) {
    if (hour < 12) { return "Good morning"; }
    if (hour < 18) { return "Good afternoon"; }
    return "Good evening";
}

async function loadOverview() {
    const now = new Date();
    document.getElementById("today-date").textContent =
        now.toLocaleDateString("en-GB", { weekday: "long", day: "numeric", month: "long" });
    const first_name = (signed_in_user.name || "").split(" ")[0];
    document.getElementById("greeting").textContent = greetingFor(now.getHours()) + (first_name ? ", " + first_name : "");

    const latest_list = document.getElementById("latest-list");
    const today_list = document.getElementById("tonight-list");
    if (!latest_list.children.length) {
        latest_list.appendChild(listItem(makeLoader("Reading today's bookings…")));
        today_list.appendChild(listItem(makeLoader("Reading today's showings…")));
    }

    const answer = await callApi("/api/admin/overview");
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the overview could not be read"), false);
        return;
    }
    const report = answer.body;

    document.getElementById("live-text").textContent = "Live, " + plural(report.showingsToday || 0, "showing", "showings") + " today";
    countUp(document.getElementById("kpi-bookings"), report.bookingsToday || 0);
    countUp(document.getElementById("kpi-seats"), report.seatsSoldToday || 0);
    countUp(document.getElementById("kpi-members"), report.members || 0);
    countUp(document.getElementById("kpi-points"), report.pointsUsedToday || 0);
    document.getElementById("kpi-bookings-note").textContent = "since midnight";
    document.getElementById("kpi-seats-note").textContent = "of " + (report.seatsToday || 0).toLocaleString("en-GB") + " across today's showings";
    // 100 points are worth Rs 50, the same rate LoyaltyService uses
    document.getElementById("kpi-points-note").textContent = "about Rs " + Math.round((report.pointsUsedToday || 0) / 2).toLocaleString("en-GB") + " in discounts";

    drawHourChart(report.bookingsByHour || []);
    drawLatest(report.latest || []);
    drawToday(document.getElementById("tonight-list"), report.today || [], false);
    document.getElementById("tonight-count").textContent = plural((report.today || []).length, "showing", "showings");
}

function drawHourChart(hours) {
    const chart = document.getElementById("hour-chart");
    chart.textContent = "";
    let highest = 0;
    for (const count of hours) {
        highest = Math.max(highest, count);
    }
    const now_hour = new Date().getHours();

    hours.forEach((count, index) => {
        const hour = 10 + index;
        const bar = makeElement("div", count === 0 ? "hour-bar empty" : "hour-bar");
        if (hour === now_hour) {
            bar.classList.add("now");
        }
        bar.style.height = highest === 0 ? "4px" : Math.max(4, Math.round(count / highest * 100)) + "%";
        bar.style.animationDelay = (index * 0.05) + "s";
        bar.dataset.tip = hour + ":00, " + plural(count, "booking", "bookings");
        chart.appendChild(bar);
    });
}

function drawLatest(latest) {
    const list = document.getElementById("latest-list");
    list.textContent = "";
    if (latest.length === 0) {
        list.appendChild(listItem(makeEmptyMoon("No bookings yet today. They show here as soon as someone books.")));
        return;
    }
    latest.forEach((booking, index) => {
        const item = makeElement("li", index === 0 ? "fresh" : "");
        const text = makeElement("div", "");
        text.appendChild(makeElement("div", "latest-film", booking.filmTitle || "Booking"));
        const seats = booking.seats && booking.seats.length ? ", seats " + booking.seats.join(", ") : "";
        text.appendChild(makeElement("div", "latest-meta", booking.reference + seats));
        item.appendChild(text);
        item.appendChild(makeElement("span", "latest-ago", agoText(booking.createdAt)));
        list.appendChild(item);
    });
}

function drawToday(list, showings, compact) {
    list.textContent = "";
    if (showings.length === 0) {
        list.appendChild(listItem(makeEmptyMoon(compact ? "No showings today." : "No showings today. Add one from Showings."), "empty-line"));
        return;
    }
    const now = Date.now();
    for (const showing of showings) {
        const item = makeElement("li", "tonight-item");
        if (new Date(showing.startsAt).getTime() < now) {
            item.classList.add("started");
        }
        const top = makeElement("div", "tonight-top");
        top.appendChild(makeElement("span", "tonight-film", showing.filmTitle || "Showing " + showing.showingId));
        top.appendChild(makeElement("span", "tonight-time", timeText(showing.startsAt)));
        item.appendChild(top);
        item.appendChild(makeElement("div", "tonight-meta",
            "Screen " + showing.screenId + ", " + showing.seatsSold + " of " + showing.seatsTotal + " seats sold"));
        item.appendChild(makeFillBar(showing.seatsTotal ? showing.seatsSold / showing.seatsTotal : 0));
        list.appendChild(item);
    }
}

// ---------- check a booking (the staff desk) ----------

const recent_references = [];

// today's showings for the desk, from the showings list staff may read
async function loadDeskToday() {
    const answer = await callApi("/api/admin/showings");
    if (answer.ok) {
        const today = new Date().toDateString();
        const showings = (Array.isArray(answer.body) ? answer.body : [])
            .filter((showing) => new Date(showing.startsAt).toDateString() === today)
            .map((showing) => ({
                showingId: showing.id,
                filmTitle: showing.filmTitle,
                startsAt: showing.startsAt,
                screenId: showing.screenId,
                seatsSold: showing.seatsTaken,
                seatsTotal: SEATS_PER_SHOWING
            }));
        drawToday(document.getElementById("desk-today"), showings, true);
    }
    setTimeout(() => document.getElementById("ref-input").focus(), 50);
}

async function checkBooking(event) {
    if (event) {
        event.preventDefault();
    }
    const input = document.getElementById("ref-input");
    const reference = input.value.trim().toUpperCase();
    const result = document.getElementById("desk-result");
    if (reference === "") {
        input.focus();
        return;
    }

    result.textContent = "";
    result.appendChild(makeLoader("Looking for " + reference + "…"));
    const answer = await whileBusy(document.getElementById("ref-button"), "Finding…",
        () => callApi("/api/admin/bookings/" + encodeURIComponent(reference)));
    result.textContent = "";

    if (!answer.ok) {
        const missing = makeEmptyMoon("No booking with reference " + reference + ". Check the letters and numbers with the customer.");
        missing.classList.add("desk-missing-moon");
        result.appendChild(missing);
        return;
    }

    rememberReference(reference);
    result.appendChild(makeDeskTicket(answer.body));
}

function makeDeskTicket(booking) {
    const cancelled = booking.status === "Cancelled";
    const ticket = makeElement("article", cancelled ? "desk-ticket cancelled" : "desk-ticket");
    ticket.appendChild(makeElement("div", "desk-ticket-art"));
    const body = makeElement("div", "desk-ticket-body");

    const top = makeElement("div", "desk-ticket-top");
    top.appendChild(makeElement("span", "desk-ticket-ref", booking.reference));
    top.appendChild(makeElement("span", cancelled ? "status-chip cancelled" : "status-chip confirmed", cancelled ? "Cancelled" : "Booked"));
    body.appendChild(top);

    body.appendChild(makeElement("h2", "", booking.filmTitle || "Film"));
    if (booking.screenId) {
        body.appendChild(makeElement("div", "desk-ticket-when",
            dayText(booking.startsAt) + ", " + timeText(booking.startsAt) + ", Screen " + booking.screenId));
    }

    const facts = makeElement("div", "desk-ticket-facts");
    const fact = (label, value, plain) => {
        const box = makeElement("div", "");
        box.appendChild(makeElement("small", "", label));
        box.appendChild(makeElement("b", plain ? "plain" : "", value));
        facts.appendChild(box);
    };
    fact("Seats", (booking.seats || []).join(", ") || "None");
    fact("Name", booking.name || "Guest", true);
    fact("Paid", "Rs " + Number(booking.total || 0).toLocaleString("en-GB"));
    body.appendChild(facts);

    ticket.appendChild(body);
    return ticket;
}

function rememberReference(reference) {
    const at = recent_references.indexOf(reference);
    if (at !== -1) {
        recent_references.splice(at, 1);
    }
    recent_references.unshift(reference);
    recent_references.length = Math.min(recent_references.length, 4);

    const box = document.getElementById("ref-recent");
    box.textContent = "Recent:";
    for (const ref of recent_references) {
        const button = makeElement("button", "", ref);
        button.type = "button";
        button.addEventListener("click", () => {
            document.getElementById("ref-input").value = ref;
            checkBooking();
        });
        box.appendChild(button);
    }
    box.hidden = false;
}

// ---------- films ----------

async function loadFilms() {
    const rows = document.getElementById("film-rows");
    if (!all_films.length) {
        rows.textContent = "";
        rows.appendChild(wideRow(7, makeLoader("Loading films…")));
    }
    const answer = await callApi("/api/films");
    all_films = Array.isArray(answer.body) ? answer.body : [];
    drawFilms();
    fillFilmChoice();
}

function drawFilms() {
    const rows = document.getElementById("film-rows");
    rows.textContent = "";
    document.getElementById("film-count").textContent = plural(all_films.length, "film", "films") + " on the catalogue";
    if (all_films.length === 0) {
        rows.appendChild(wideRow(7, makeEmptyMoon("No films yet. Add one, or load a film file.")));
    }

    all_films.forEach((film, index) => {
        const row = document.createElement("tr");
        row.style.animationDelay = Math.min(index * 0.03, 0.4) + "s";
        row.appendChild(cell(film.title, "title-cell"));
        row.appendChild(cell(film.genre, "muted-cell"));
        row.appendChild(cell(film.year, "muted-cell"));
        row.appendChild(cell(film.durationMinutes + " min", "muted-cell"));
        row.appendChild(cell(film.ageRating > 0 ? film.ageRating + "+" : "All ages"));
        const has_trailer = film.trailerUrl && film.trailerUrl.trim() !== "";
        row.appendChild(cell(has_trailer ? "Added" : "None yet", has_trailer ? "trailer-yes" : "trailer-no"));

        const actions = makeElement("td", "actions-cell");
        if (isAdmin()) {
            const edit = makeElement("button", "small-button", "Edit");
            edit.type = "button";
            edit.addEventListener("click", () => startEditingFilm(film, edit));
            actions.appendChild(edit);

            addRemoveQuestion(row, actions, "Remove " + film.title + "?", async () => {
                const answer = await callApi("/api/admin/films/" + film.id, { method: "DELETE" });
                if (answer.ok) {
                    showMessage(film.title + " is removed.", true);
                    await loadFilms();
                } else {
                    showMessage(asSentence(answer.body.message || "the film could not be removed"), false);
                    drawFilms();
                }
            });
        }
        row.appendChild(actions);
        rows.appendChild(row);
    });
}

// a new film takes the next id after the highest one in the list
function nextFilmId() {
    let highest = 0;
    for (const film of all_films) {
        highest = Math.max(highest, film.id);
    }
    return highest + 1;
}

function fillFilmForm(film) {
    document.getElementById("film-title").value = film ? film.title || "" : "";
    document.getElementById("film-genre").value = film ? film.genre || "" : "";
    document.getElementById("film-year").value = film ? film.year || "" : "";
    document.getElementById("film-minutes").value = film ? film.durationMinutes || "" : "";
    document.getElementById("film-age").value = film ? film.ageRating || 0 : "";
    document.getElementById("film-description").value = film ? film.description || "" : "";
    document.getElementById("film-poster").value = film ? film.posterFile || "" : "";
    document.getElementById("film-trailer").value = film ? film.trailerUrl || "" : "";
}

function startAddingFilm(opener) {
    editing_film_id = null;
    fillFilmForm(null);
    document.getElementById("film-save").textContent = "Add film";
    openDrawer("film-form", "Add a film", opener);
}

function startEditingFilm(film, opener) {
    editing_film_id = film.id;
    fillFilmForm(film);
    document.getElementById("film-save").textContent = "Save changes";
    openDrawer("film-form", "Edit " + film.title, opener);
}

async function saveFilm(event) {
    event.preventDefault();
    const editing = editing_film_id !== null;
    const values = {
        id: editing ? editing_film_id : nextFilmId(),
        title: document.getElementById("film-title").value,
        genre: document.getElementById("film-genre").value,
        year: Number(document.getElementById("film-year").value) || 0,
        durationMinutes: Number(document.getElementById("film-minutes").value) || 0,
        ageRating: Number(document.getElementById("film-age").value) || 0,
        description: document.getElementById("film-description").value,
        posterFile: document.getElementById("film-poster").value,
        trailerUrl: document.getElementById("film-trailer").value
    };
    const address = editing ? "/api/admin/films/" + editing_film_id : "/api/admin/films";

    const answer = await whileBusy(document.getElementById("film-save"), editing ? "Saving…" : "Adding…",
        () => sendJson(address, editing ? "PUT" : "POST", values));

    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the film could not be saved"), false);
        return;
    }
    savedAndClose(values.title.trim() + (editing ? " is saved." : " is added."));
    editing_film_id = null;
    await loadFilms();
}

async function uploadFilmFile(event) {
    event.preventDefault();
    const input = document.getElementById("upload-file");
    if (!input.files || input.files.length === 0) {
        showMessage("Choose a film file to upload.", false);
        return;
    }

    const form = new FormData();
    form.append("file", input.files[0]);
    const answer = await whileBusy(document.getElementById("upload-button"), "Loading…",
        () => callApi("/api/admin/films/upload", { method: "POST", body: form }));

    const text = asSentence(answer.body.message || (answer.ok ? "the film file is loaded" : "the film file could not be loaded"));
    if (!answer.ok) {
        showMessage(text, false);
        return;
    }
    input.value = "";
    document.getElementById("drop-text").textContent = "Choose a .csv file";
    savedAndClose(text);
    await loadFilms();
}

// adds the films now playing from TMDB, the server keeps the films already there (card 485)
async function refreshFromTmdb(event) {
    const answer = await whileBusy(event.currentTarget, "Refreshing…",
        () => callApi("/api/admin/films/tmdb", { method: "POST" }));
    const text = asSentence(answer.body.message || (answer.ok ? "the films are refreshed" : "the films could not be refreshed"));
    showMessage(text, answer.ok);
    if (answer.ok) {
        await loadFilms();
    }
}

function setUpDropZone() {
    const zone = document.getElementById("drop-zone");
    const input = document.getElementById("upload-file");
    input.addEventListener("change", () => {
        document.getElementById("drop-text").textContent =
            input.files && input.files.length ? input.files[0].name : "Choose a .csv file";
    });
    for (const name of ["dragenter", "dragover"]) {
        zone.addEventListener(name, () => zone.classList.add("over"));
    }
    for (const name of ["dragleave", "drop"]) {
        zone.addEventListener(name, () => zone.classList.remove("over"));
    }
}

// ---------- showings ----------

async function loadShowings() {
    const rows = document.getElementById("showing-rows");
    if (!rows.children.length) {
        rows.appendChild(wideRow(7, makeLoader("Loading showings…")));
    }
    if (all_films.length === 0) {
        await loadFilms();
    }
    const answer = await callApi("/api/admin/showings");
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the showings could not be read"), false);
    }
    drawShowings(Array.isArray(answer.body) ? answer.body : []);
}

// every showing has 8 rows of 12 seats, the same grid ShowingAdminService makes
const SEATS_PER_SHOWING = 96;

function drawShowings(showings) {
    const rows = document.getElementById("showing-rows");
    rows.textContent = "";
    document.getElementById("showing-count").textContent = plural(showings.length, "showing", "showings") + " on sale"
        + (isAdmin() ? "" : ". Ask an admin to add or remove one.");
    if (showings.length === 0) {
        rows.appendChild(wideRow(7, makeEmptyMoon("No showings yet. Add one so customers can book.")));
    }

    showings.forEach((showing, index) => {
        const row = document.createElement("tr");
        row.style.animationDelay = Math.min(index * 0.03, 0.4) + "s";
        row.appendChild(cell(showing.filmTitle || "Film " + showing.filmId, "title-cell"));
        row.appendChild(cell(dayText(showing.startsAt), "muted-cell"));
        row.appendChild(cell(timeText(showing.startsAt)));
        row.appendChild(cell("Screen " + showing.screenId, "muted-cell"));
        row.appendChild(cell("Rs " + showing.price, "muted-cell"));

        const sold = makeElement("td", "");
        const sold_box = makeElement("div", "sold-cell");
        sold_box.appendChild(makeFillBar(showing.seatsTaken / SEATS_PER_SHOWING));
        sold_box.appendChild(makeElement("span", "", showing.seatsTaken + " of " + SEATS_PER_SHOWING));
        sold.appendChild(sold_box);
        row.appendChild(sold);

        const actions = makeElement("td", "actions-cell");
        // only an admin may remove a showing, staff only read the list
        if (isAdmin()) {
            addRemoveQuestion(row, actions, "Remove this showing?", async () => {
                const answer = await callApi("/api/admin/showings/" + showing.id, { method: "DELETE" });
                if (answer.ok) {
                    showMessage("The showing is removed.", true);
                } else {
                    showMessage(asSentence(answer.body.message || "the showing could not be removed"), false);
                }
                await loadShowings();
            });
        }
        row.appendChild(actions);
        rows.appendChild(row);
    });
}

function fillFilmChoice() {
    const select = document.getElementById("showing-film");
    select.textContent = "";
    for (const film of all_films) {
        const option = makeElement("option", "", film.title);
        option.value = film.id;
        select.appendChild(option);
    }
}

async function saveShowing(event) {
    event.preventDefault();
    const start = document.getElementById("showing-start").value;
    if (!start) {
        showMessage("Choose when the showing starts.", false);
        return;
    }

    const values = {
        filmId: Number(document.getElementById("showing-film").value) || 0,
        screenId: Number(document.getElementById("showing-screen").value) || 0,
        startsAt: start,
        price: Number(document.getElementById("showing-price").value) || 0
    };
    const answer = await whileBusy(document.getElementById("showing-save"), "Adding…",
        () => sendJson("/api/admin/showings", "POST", values));

    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the showing could not be added"), false);
        return;
    }
    savedAndClose("The showing is added.");
    await loadShowings();
}

// ---------- members ----------

const TIER_ORDER = ["Standard", "Silver", "Gold"];

async function loadMembers() {
    if (!isAdmin()) {
        setTimeout(() => document.getElementById("member-find-email").focus(), 50);
        return;
    }
    const rows = document.getElementById("member-rows");
    rows.textContent = "";
    rows.appendChild(wideRow(5, makeLoader("Loading members…")));
    const answer = await callApi("/api/admin/members");
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the members could not be read"), false);
        all_members = [];
    } else {
        all_members = Array.isArray(answer.body) ? answer.body : [];
    }

    // most points first, so the members to look after are at the top
    all_members.sort((a, b) => b.points - a.points);
    document.getElementById("member-count").textContent = plural(all_members.length, "member", "members");
    drawTierTotals();
    drawMembers();
}

function drawTierTotals() {
    const box = document.getElementById("tier-totals");
    box.textContent = "";
    for (const tier of TIER_ORDER) {
        let count = 0;
        for (const member of all_members) {
            if (member.tier === tier) {
                count++;
            }
        }
        const total = makeElement("div", "tier-total");
        total.dataset.tier = tier;
        const number = makeElement("strong", "", "0");
        total.appendChild(number);
        total.appendChild(makeElement("span", "", tier + (count === 1 ? " member" : " members")));
        box.appendChild(total);
        countUp(number, count);
    }
}

function drawMembers() {
    const rows = document.getElementById("member-rows");
    rows.textContent = "";
    const wanted = document.getElementById("member-search").value.trim().toLowerCase();
    let most_points = 0;
    for (const member of all_members) {
        most_points = Math.max(most_points, member.points);
    }
    let shown = 0;

    for (const member of all_members) {
        const text = (member.name + " " + member.email).toLowerCase();
        if (wanted !== "" && !text.includes(wanted)) {
            continue;
        }
        const row = document.createElement("tr");
        row.style.animationDelay = Math.min(shown * 0.03, 0.4) + "s";
        shown++;
        row.appendChild(cell(member.name, "title-cell"));
        row.appendChild(cell(member.email, "muted-cell"));

        const tier_cell = document.createElement("td");
        const chip = makeElement("span", "tier-chip", member.tier);
        chip.dataset.tier = member.tier;
        tier_cell.appendChild(chip);
        row.appendChild(tier_cell);

        const points = document.createElement("td");
        const points_box = makeElement("div", "points-cell");
        points_box.appendChild(makeFillBar(most_points ? member.points / most_points : 0));
        points_box.appendChild(makeElement("span", "", member.points.toLocaleString("en-GB")));
        points.appendChild(points_box);
        row.appendChild(points);

        row.appendChild(cell(member.lifetimePoints.toLocaleString("en-GB"), "number muted-cell"));
        rows.appendChild(row);
    }

    document.getElementById("member-empty").hidden = true;
    if (shown === 0) {
        rows.appendChild(wideRow(5, makeEmptyMoon(all_members.length === 0
            ? "No members yet. They appear here when they sign up."
            : "No member matches that search.")));
    }
}

// ---------- tier rules ----------

async function loadTiers() {
    const cards = document.getElementById("tier-cards");
    cards.appendChild(listItem(makeLoader("Loading tier rules…"), "wide-item"));
    const answer = await callApi("/api/admin/tiers");
    cards.textContent = "";
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the tiers could not be read"), false);
        return;
    }

    document.getElementById("points-rate").textContent =
        asSentence(answer.body.pointsRate || "") + " Every 100 points is worth Rs 50 off a booking.";

    (answer.body.rows || []).forEach((row, index) => {
        const discount = row.discountPercent > 0 ? row.discountPercent + "% off" : "No discount";
        const front = makeElement("div", "flip-front-content");
        front.appendChild(makeElement("span", "flip-badge", index === 0 ? "Everyone starts here" : "Tier " + (index + 1)));
        front.appendChild(makeElement("h2", "tier-name", row.tier));
        front.appendChild(makeElement("p", "tier-card-from",
            row.fromPoints === 0 ? "From the first booking" : "From " + row.fromPoints.toLocaleString("en-GB") + " points earned"));

        const back = makeElement("div", "flip-back-content");
        const fact = (label, value) => {
            const box = makeElement("div", "flip-fact");
            box.appendChild(makeElement("b", "", value));
            box.appendChild(makeElement("span", "", label));
            back.appendChild(box);
        };
        fact("on every booking", discount);
        fact("points earned", "× " + row.pointsMultiplier);

        const card = makeFlipCard(front, back, "tier-flip", row.tier);
        card.style.animationDelay = (index * 0.08) + "s";
        cards.appendChild(card);
    });
}

// a card that turns over on hover or focus, the back has a turning neon border
// (adapted from Uiverse.io by ElSombrero2, MIT licence)
function makeFlipCard(front_content, back_content, class_name, tag) {
    const card = makeElement("li", "flip-card " + class_name);
    card.tabIndex = 0;
    if (tag) {
        card.dataset.tag = tag;
    }
    const inner = makeElement("div", "flip-inner");

    const front = makeElement("div", "flip-side flip-front");
    const glow = makeElement("div", "flip-glows");
    glow.setAttribute("aria-hidden", "true");
    for (let i = 0; i < 3; i++) {
        glow.appendChild(makeElement("span", "flip-glow"));
    }
    front.appendChild(glow);
    front.appendChild(front_content);

    const back = makeElement("div", "flip-side flip-back");
    back.appendChild(makeElement("span", "flip-ring"));
    const back_panel = makeElement("div", "flip-back-panel");
    back_panel.appendChild(back_content);
    back.appendChild(back_panel);

    inner.appendChild(front);
    inner.appendChild(back);
    card.appendChild(inner);
    return card;
}

// ---------- staff accounts ----------

// ---------- the chat assistant (card 510) ----------

// turns an audit action like agent_done into words the admin reads
function activityWords(action) {
    if (action === "agent_done") { return "Answered"; }
    if (action === "agent_denied") { return "Refused"; }
    if (action === "agent_bad_input") { return "Bad request"; }
    if (action === "agent_api_failed" || action === "agent_timeout") { return "Could not answer"; }
    if (action === "agent_cancelled") { return "Stopped"; }
    if (action === "agent_retry") { return "Tried again"; }
    if (action === "agent_confirmed") { return "Confirmed in chat"; }
    if (action === "agent_max_steps") { return "Gave up"; }
    return action.replace(/^agent_/, "").replace(/_/g, " ");
}

// the switch, the orb and the line under the title all follow the same on or off
function drawAssistantState(is_on, has_key) {
    const live = is_on && has_key;
    const card = document.getElementById("assistant-card");
    card.dataset.state = live ? "live" : is_on ? "nokey" : "off";
    document.getElementById("assistant-state").textContent = live ? "Answering customers" : is_on ? "Waiting for a key" : "Turned off";
    document.getElementById("assistant-line").textContent = live
        ? "The chat button shows on every page except the welcome page."
        : is_on
            ? "Add the key to the server settings and the chat starts answering."
            : "Customers see a short note that the assistant is resting.";
    const toggle = document.getElementById("assistant-switch");
    toggle.setAttribute("aria-checked", is_on ? "true" : "false");
    document.getElementById("assistant-key").textContent = has_key ? "Key set on the server" : "No key set";
}

async function loadAssistant() {
    const list = document.getElementById("assistant-activity");
    if (!list.children.length) {
        list.appendChild(listItem(makeLoader("Reading what the assistant did…"), "wide-item"));
    }
    const answer = await callApi("/api/admin/assistant");
    list.textContent = "";
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the assistant could not be read"), false);
        return;
    }

    const status = answer.body;
    drawAssistantState(status.isOn, status.hasKey);
    document.getElementById("assistant-model").textContent = status.model || "Not set";

    const recent = Array.isArray(status.recent) ? status.recent : [];
    if (recent.length === 0) {
        list.appendChild(listItem(makeEmptyMoon("Nothing yet. Questions customers ask show up here."), "wide-item"));
        return;
    }
    recent.forEach((row, index) => {
        const item = makeElement("li", "activity-row");
        item.style.setProperty("--row", index);
        item.dataset.kind = row.action;
        item.appendChild(makeElement("span", "activity-dot"));
        item.appendChild(makeElement("span", "activity-what", activityWords(row.action)));
        item.appendChild(makeElement("span", "activity-details", row.details || ""));
        const when = new Date(row.when);
        item.appendChild(makeElement("time", "activity-when",
            when.toLocaleString("en-GB", { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" })));
        list.appendChild(item);
    });
}

function setUpAssistant() {
    const toggle = document.getElementById("assistant-switch");
    toggle.addEventListener("click", async () => {
        const turn_on = toggle.getAttribute("aria-checked") !== "true";
        toggle.disabled = true;
        const answer = await sendJson("/api/admin/assistant", "POST", { isOn: turn_on });
        toggle.disabled = false;
        if (!answer.ok) {
            showMessage(asSentence(answer.body.message || "the assistant could not be changed"), false);
            return;
        }
        showMessage(turn_on ? "The assistant is on." : "The assistant is off. Customers see that it is resting.", true);
        loadAssistant();
    });
}

async function loadStaff() {
    const cards = document.getElementById("staff-cards");
    if (!cards.children.length) {
        cards.appendChild(listItem(makeLoader("Loading staff accounts…"), "wide-item"));
    }
    const answer = await callApi("/api/admin/staff");
    cards.textContent = "";
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the staff accounts could not be read"), false);
        return;
    }

    const accounts = Array.isArray(answer.body) ? answer.body : [];
    document.getElementById("staff-count").textContent = plural(accounts.length, "account", "accounts");
    if (accounts.length === 0) {
        cards.appendChild(listItem(makeEmptyMoon("No staff accounts yet. Add the first one."), "wide-item"));
        return;
    }
    accounts.forEach((account, index) => {
        const name = account.email.split("@")[0];
        const is_me = signed_in_user.email && account.email.toLowerCase() === signed_in_user.email.toLowerCase();

        const front = makeElement("div", "flip-front-content");
        front.appendChild(makeElement("span", account.role === "Admin" ? "flip-badge admin" : "flip-badge", account.role));
        front.appendChild(makeElement("span", "staff-orb", initialsOf(name.replace(/[._-]+/g, " ")) || "?"));
        const caption = makeElement("div", "flip-caption");
        caption.appendChild(makeElement("div", "staff-name", is_me ? name + " (you)" : name));
        caption.appendChild(makeElement("div", "staff-hint", "Hover to see the account"));
        front.appendChild(caption);

        const back = makeElement("div", "flip-back-content");
        back.appendChild(makeElement("span", "staff-orb small", initialsOf(name.replace(/[._-]+/g, " ")) || "?"));
        back.appendChild(makeElement("div", "staff-email", account.email));
        back.appendChild(makeElement("div", "staff-role-line",
            account.role === "Admin" ? "Admin: films, staff and everything else" : "Staff: bookings, showings and members"));
        if (is_me) {
            back.appendChild(makeElement("div", "staff-you", "This is you"));
        }

        const card = makeFlipCard(front, back, account.role === "Admin" ? "staff-flip admin" : "staff-flip", account.role);
        card.style.animationDelay = Math.min(index * 0.06, 0.4) + "s";
        card.setAttribute("aria-label", account.email + ", " + account.role);
        cards.appendChild(card);
    });
}

async function createStaff(event) {
    event.preventDefault();
    const email = document.getElementById("staff-email").value.trim();
    const role = document.getElementById("staff-role").value;
    const password = document.getElementById("staff-password");

    const answer = await whileBusy(document.getElementById("staff-save"), "Creating…",
        () => sendJson("/api/admin/staff", "POST", { email: email, role: role, password: password.value }));

    // the password never stays in the box, whatever the answer
    password.value = "";
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the account could not be created"), false);
        return;
    }
    document.getElementById("staff-email").value = "";
    savedAndClose((role === "Admin" ? "Admin" : "Staff") + " account " + email + " is created.");
    await loadStaff();
}

async function changeRole(event) {
    event.preventDefault();
    const email = document.getElementById("role-email").value.trim();
    const role = document.getElementById("role-role").value;

    const answer = await whileBusy(document.getElementById("role-save"), "Changing…",
        () => sendJson("/api/admin/role", "POST", { email: email, role: role }));

    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the role could not be changed"), false);
        return;
    }
    document.getElementById("role-email").value = "";
    savedAndClose(email + " is now " + (role === "Admin" ? "an admin" : "staff") + ".");
    await loadStaff();
}

// ---------- start ----------

// staff see what only an admin may do, locked with a note. the api would refuse it anyway
// staff work the front desk: they get only what they need there, the rest is hidden (card 453).
// the services still refuse staff for everything else, hiding only keeps the page tidy
function showWhatThisRoleCanDo() {
    const admin = isAdmin();
    document.getElementById("film-lock-note").hidden = true;
    document.getElementById("staff-lock-note").hidden = true;
    for (const name of PANELS) {
        document.getElementById("tab-" + name).hidden = !panelsForRole().includes(name);
    }
    document.getElementById("open-add-showing").hidden = !admin;
    if (!admin) {
        document.getElementById("showing-count").dataset.desk = "yes";
        document.getElementById("member-find-box").hidden = false;
        document.getElementById("member-table").hidden = true;
        document.getElementById("tier-totals").hidden = true;
        document.querySelector("#panel-members .search-box").hidden = true;
        document.getElementById("member-count").textContent = "Type the email the customer gives you.";
        document.getElementById("member-find").addEventListener("submit", findMember);
        setUpMemberMatches();
    }
}

// ---------- the list of matching members while staff type ----------

let match_timer = null;
let match_active = -1;

function matchesBox() {
    return document.getElementById("member-matches");
}

function closeMatches() {
    matchesBox().hidden = true;
    matchesBox().textContent = "";
    matchesBox()._matches = [];
    match_active = -1;
    document.getElementById("member-find-email").setAttribute("aria-expanded", "false");
}

function pickMatch(member) {
    document.getElementById("member-find-email").value = member.email;
    closeMatches();
    findMember();
}

function showActiveMatch() {
    const items = matchesBox().querySelectorAll("li");
    items.forEach((item, index) => item.setAttribute("aria-selected", index === match_active ? "true" : "false"));
    const input = document.getElementById("member-find-email");
    if (match_active >= 0 && items[match_active]) {
        input.setAttribute("aria-activedescendant", items[match_active].id);
        items[match_active].scrollIntoView({ block: "nearest" });
    } else {
        input.removeAttribute("aria-activedescendant");
    }
}

// asks the server for up to 5 members, a short pause after the last key so it is not called on every letter
async function loadMatches() {
    const text = document.getElementById("member-find-email").value.trim();
    if (text.length < 2) {
        closeMatches();
        return;
    }
    const answer = await callApi("/api/admin/members/search?text=" + encodeURIComponent(text));
    // the box may have changed while the answer was on its way
    if (document.getElementById("member-find-email").value.trim() !== text) {
        return;
    }
    const matches = answer.ok && Array.isArray(answer.body) ? answer.body : [];
    const box = matchesBox();
    box.textContent = "";
    match_active = -1;
    if (matches.length === 0) {
        box.appendChild(makeElement("li", "match-none", "No member matches " + text));
    }
    matches.forEach((member, index) => {
        const item = makeElement("li", "match");
        item.id = "member-match-" + index;
        item.setAttribute("role", "option");
        item.setAttribute("aria-selected", "false");
        const text_part = makeElement("span", "match-text");
        text_part.appendChild(makeElement("span", "match-name", member.name));
        text_part.appendChild(makeElement("span", "match-email", member.email));
        item.appendChild(text_part);
        const chip = makeElement("span", "tier-chip", member.tier);
        chip.dataset.tier = member.tier;
        item.appendChild(chip);
        // mousedown so the pick happens before the box loses focus
        item.addEventListener("mousedown", (event) => {
            event.preventDefault();
            pickMatch(member);
        });
        item.dataset.email = member.email;
        box.appendChild(item);
    });
    box._matches = matches;
    box.hidden = false;
    document.getElementById("member-find-email").setAttribute("aria-expanded", "true");
}

function setUpMemberMatches() {
    const input = document.getElementById("member-find-email");
    const box = matchesBox();
    box.setAttribute("role", "listbox");
    box.setAttribute("aria-label", "Matching members");

    input.addEventListener("input", () => {
        clearTimeout(match_timer);
        match_timer = setTimeout(loadMatches, 220);
    });
    input.addEventListener("keydown", (event) => {
        const matches = box._matches || [];
        if (box.hidden || matches.length === 0) {
            return;
        }
        if (event.key === "ArrowDown") { event.preventDefault(); match_active = Math.min(match_active + 1, matches.length - 1); showActiveMatch(); }
        else if (event.key === "ArrowUp") { event.preventDefault(); match_active = Math.max(match_active - 1, 0); showActiveMatch(); }
        else if (event.key === "Escape") { closeMatches(); }
        else if (event.key === "Enter" && match_active >= 0) { event.preventDefault(); pickMatch(matches[match_active]); }
    });
    input.addEventListener("blur", () => setTimeout(closeMatches, 120));
}

// BUG-19: an email is used as it is. a name asks the server now, even when Enter comes before the list has loaded,
// and gives the email of the first match, or "" when no member matches
async function memberEmailForTyped(typed) {
    if (typed.indexOf("@") !== -1) {
        return typed;
    }
    const answer = await callApi("/api/admin/members/search?text=" + encodeURIComponent(typed));
    const matches = answer.ok && Array.isArray(answer.body) ? answer.body : [];
    return matches.length > 0 ? matches[0].email : "";
}

// staff at the desk: one member by email, shown as a small card
async function findMember(event) {
    if (event) {
        event.preventDefault();
    }
    const typed = document.getElementById("member-find-email").value.trim();
    const box = document.getElementById("member-found");
    if (typed === "") {
        document.getElementById("member-find-email").focus();
        return;
    }
    // BUG-19: a name is never sent as an email, so the page cannot show a list and a not-found line together
    const email = await memberEmailForTyped(typed);
    closeMatches();
    if (email === "") {
        box.textContent = "";
        box.appendChild(makeEmptyMoon("No member matches " + typed + ". Check the spelling with the customer."));
        return;
    }
    document.getElementById("member-find-email").value = email;
    box.textContent = "";
    box.appendChild(makeLoader("Looking for " + email + "…"));
    const answer = await whileBusy(document.getElementById("member-find-button"), "Finding…",
        () => callApi("/api/admin/members/find?email=" + encodeURIComponent(email)));
    box.textContent = "";

    if (!answer.ok) {
        box.appendChild(makeEmptyMoon("No member with " + email + ". Check the spelling with the customer."));
        return;
    }
    const member = answer.body;
    const card = makeElement("article", "member-card-found");
    const chip = makeElement("span", "tier-chip", member.tier);
    chip.dataset.tier = member.tier;
    card.appendChild(chip);
    card.appendChild(makeElement("h2", "", member.name));
    card.appendChild(makeElement("p", "member-found-email", member.email));
    const facts = makeElement("div", "desk-ticket-facts");
    const fact = (label, value) => {
        const part = makeElement("div", "");
        part.appendChild(makeElement("small", "", label));
        part.appendChild(makeElement("b", "", value));
        facts.appendChild(part);
    };
    fact("Points", member.points.toLocaleString("en-GB"));
    fact("Worth", "Rs " + Math.floor(member.points / 100) * 50);
    fact("Member since", new Date(member.joinedAt).toLocaleDateString("en-GB", { month: "short", year: "numeric" }));
    card.appendChild(facts);
    box.appendChild(card);
}

// on a phone the sidebar folds behind the menu button, and closes after a pick
function setUpPhoneMenu() {
    const side = document.querySelector(".desk-side");
    const toggle = makeMenuToggle();
    toggle.classList.add("desk-menu");
    document.getElementById("desk-menu-slot").replaceWith(toggle);
    toggle.addEventListener("click", () => {
        const open = !side.classList.contains("open");
        side.classList.toggle("open", open);
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
    });
    for (const tab of document.querySelectorAll(".desk-nav [role=tab]")) {
        tab.addEventListener("click", () => {
            side.classList.remove("open");
            toggle.setAttribute("aria-expanded", "false");
        });
    }
}

function drawMe(user) {
    document.getElementById("desk-role").textContent = user.role === "Admin" ? "Admin" : "Staff desk";
    document.getElementById("desk-me-email").textContent = user.email || user.name;
    const holder = document.getElementById("desk-avatar");
    holder.textContent = "";
    holder.appendChild(makeAvatar(user.name || user.email || "?", true));
}

async function signOut() {
    forgetChat();
    try {
        await fetch("/api/account/signout", { method: "POST" });
    } finally {
        window.location.href = "/";
    }
}

async function start() {
    let user = null;
    try {
        const me = await (await fetch("/api/account/me")).json();
        user = me.signedIn ? me : null;
    } catch (error) {
        user = null;
    }

    // only staff and admin have the admin desk, everyone else goes home
    if (!user || (user.role !== "Staff" && user.role !== "Admin")) {
        window.location.href = "/";
        return;
    }
    signed_in_user = user;

    drawMe(user);
    setUpPhoneMenu();
    showWhatThisRoleCanDo();
    enhanceAllSelects();
    setUpNav();
    setUpDrawer();
    setUpDropZone();
    setUpAssistant();

    document.getElementById("desk-sign-out").addEventListener("click", signOut);
    document.getElementById("ref-form").addEventListener("submit", checkBooking);
    document.getElementById("open-add-film").addEventListener("click", (event) => startAddingFilm(event.currentTarget));
    document.getElementById("tmdb-refresh").addEventListener("click", refreshFromTmdb);
    document.getElementById("open-upload").addEventListener("click", (event) => openDrawer("upload-form", "Load a film file", event.currentTarget));
    document.getElementById("open-add-showing").addEventListener("click", (event) => openDrawer("showing-form", "Add a showing", event.currentTarget));
    document.getElementById("open-add-staff").addEventListener("click", (event) => openDrawer("staff-form", "Add staff account", event.currentTarget));
    document.getElementById("open-role").addEventListener("click", (event) => openDrawer("role-form", "Change a role", event.currentTarget));
    document.getElementById("film-form").addEventListener("submit", saveFilm);
    document.getElementById("upload-form").addEventListener("submit", uploadFilmFile);
    document.getElementById("showing-form").addEventListener("submit", saveShowing);
    document.getElementById("member-search").addEventListener("input", drawMembers);
    document.getElementById("staff-form").addEventListener("submit", createStaff);
    document.getElementById("role-form").addEventListener("submit", changeRole);

    // an admin starts on the overview, staff on the booking check
    const asked = window.location.hash.replace("#", "");
    const home = user.role === "Admin" ? "overview" : "desk";
    openPanel(PANELS.includes(asked) ? asked : home, false);
}

start();
