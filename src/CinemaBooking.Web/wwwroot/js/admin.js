// the admin page: films, showings, members, tiers and staff accounts (card 453) (owner: divyesh)
// the page holds no rules. every add, edit and remove goes to /api/admin and the C# services decide
// who may do it, so the page only shows their answers. text from the api always goes in with textContent

let signed_in_user = null;
let all_films = [];
let all_members = [];
let editing_film_id = null;

// ---------- messages ----------

function showMessage(text, good) {
    const box = document.getElementById("admin-message");
    box.className = good ? "message good" : "message refused";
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

// sends a request and gives back { ok, body }. a network failure becomes a plain message
async function callApi(address, options) {
    let response;
    try {
        response = await fetch(address, options || {});
    } catch (error) {
        return { ok: false, body: { message: "the cinema could not be reached, please try again" } };
    }

    if (response.status === 401) {
        window.location.href = "/";
        return { ok: false, body: { message: "sign in as staff or admin" } };
    }

    let body = null;
    try {
        body = await response.json();
    } catch (error) {
        body = null;
    }
    return { ok: response.ok, body: body || {} };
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

// ---------- tabs ----------

const TAB_NAMES = ["films", "showings", "members", "tiers", "staff"];
const loaded_tabs = {};

function openTab(name, move_focus) {
    for (const other of TAB_NAMES) {
        const tab = document.getElementById("tab-" + other);
        const panel = document.getElementById("panel-" + other);
        const chosen = other === name;
        tab.setAttribute("aria-selected", chosen ? "true" : "false");
        tab.tabIndex = chosen ? 0 : -1;
        panel.hidden = !chosen;
    }
    if (move_focus) {
        document.getElementById("tab-" + name).focus();
    }
    hideMessage();
    history.replaceState(null, "", "#" + name);

    // each part is read from the api the first time it is opened
    if (!loaded_tabs[name]) {
        loaded_tabs[name] = true;
        if (name === "films") { loadFilms(); }
        if (name === "showings") { loadShowings(); }
        if (name === "members") { loadMembers(); }
        if (name === "tiers") { loadTiers(); }
    }
}

function setUpTabs() {
    TAB_NAMES.forEach((name, index) => {
        const tab = document.getElementById("tab-" + name);
        tab.addEventListener("click", () => openTab(name, false));
        // left and right arrows move along the tabs, home and end jump to the ends
        tab.addEventListener("keydown", (event) => {
            let next = -1;
            if (event.key === "ArrowRight") { next = (index + 1) % TAB_NAMES.length; }
            else if (event.key === "ArrowLeft") { next = (index - 1 + TAB_NAMES.length) % TAB_NAMES.length; }
            else if (event.key === "Home") { next = 0; }
            else if (event.key === "End") { next = TAB_NAMES.length - 1; }
            if (next >= 0) {
                event.preventDefault();
                openTab(TAB_NAMES[next], true);
            }
        });
    });
}

// ---------- a row that asks before it removes ----------

// the remove button turns into a small question inside the row, like cancelling a booking
function addRemoveQuestion(row, side, question, remove) {
    const remove_button = makeElement("button", "button quiet small-button", "Remove");
    remove_button.type = "button";
    side.appendChild(remove_button);

    remove_button.addEventListener("click", () => {
        remove_button.hidden = true;
        const ask = makeElement("div", "row-ask");
        ask.appendChild(makeElement("span", "row-ask-text", question));
        const yes = makeElement("button", "button small-button", "Yes, remove");
        const keep = makeElement("button", "button quiet small-button", "Keep");
        yes.type = "button";
        keep.type = "button";
        ask.appendChild(yes);
        ask.appendChild(keep);
        side.appendChild(ask);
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

// ---------- films ----------

async function loadFilms() {
    const list = document.getElementById("film-list");
    list.textContent = "";
    list.appendChild(makeElement("li", "admin-empty", "Loading films…"));

    const answer = await callApi("/api/films");
    all_films = Array.isArray(answer.body) ? answer.body : [];
    drawFilms();
    fillFilmChoice();
}

function drawFilms() {
    const list = document.getElementById("film-list");
    list.textContent = "";
    document.getElementById("film-count").textContent = all_films.length + (all_films.length === 1 ? " film" : " films");

    if (all_films.length === 0) {
        list.appendChild(makeElement("li", "admin-empty", "No films yet. Add one, or load a film file."));
        return;
    }

    for (const film of all_films) {
        const row = makeElement("li", "admin-row");
        const main = makeElement("div", "admin-row-main");
        main.appendChild(makeElement("p", "admin-row-title", film.title));
        const facts = film.genre + ", " + film.year + ", " + film.durationMinutes + " min, "
            + (film.ageRating > 0 ? film.ageRating + "+" : "all ages");
        main.appendChild(makeElement("p", "admin-row-facts", facts));
        row.appendChild(main);

        const side = makeElement("div", "admin-row-side");
        if (isAdmin()) {
            const edit = makeElement("button", "button quiet small-button", "Edit");
            edit.type = "button";
            edit.addEventListener("click", () => startEditingFilm(film));
            side.appendChild(edit);

            addRemoveQuestion(row, side, "Remove " + film.title + "?", async () => {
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
        row.appendChild(side);
        list.appendChild(row);
    }
}

function filmFormValues() {
    return {
        id: editing_film_id === null ? nextFilmId() : editing_film_id,
        title: document.getElementById("film-title").value,
        genre: document.getElementById("film-genre").value,
        year: Number(document.getElementById("film-year").value) || 0,
        durationMinutes: Number(document.getElementById("film-minutes").value) || 0,
        ageRating: Number(document.getElementById("film-age").value) || 0,
        description: document.getElementById("film-description").value,
        posterFile: document.getElementById("film-poster").value,
        trailerUrl: document.getElementById("film-trailer").value
    };
}

// a new film takes the next id after the highest one in the list
function nextFilmId() {
    let highest = 0;
    for (const film of all_films) {
        if (film.id > highest) {
            highest = film.id;
        }
    }
    return highest + 1;
}

function startEditingFilm(film) {
    editing_film_id = film.id;
    document.getElementById("film-form-title").textContent = "Edit " + film.title;
    document.getElementById("film-save").textContent = "Save changes";
    document.getElementById("film-cancel-edit").hidden = false;
    document.getElementById("film-title").value = film.title || "";
    document.getElementById("film-genre").value = film.genre || "";
    document.getElementById("film-year").value = film.year || "";
    document.getElementById("film-minutes").value = film.durationMinutes || "";
    document.getElementById("film-age").value = film.ageRating || 0;
    document.getElementById("film-description").value = film.description || "";
    document.getElementById("film-poster").value = film.posterFile || "";
    document.getElementById("film-trailer").value = film.trailerUrl || "";
    document.getElementById("film-form").classList.add("editing");
    document.getElementById("film-title").focus();
}

function stopEditingFilm() {
    editing_film_id = null;
    document.getElementById("film-form").reset();
    document.getElementById("film-form").classList.remove("editing");
    document.getElementById("film-form-title").textContent = "Add a film";
    document.getElementById("film-save").textContent = "Add film";
    document.getElementById("film-cancel-edit").hidden = true;
}

async function saveFilm(event) {
    event.preventDefault();
    const values = filmFormValues();
    const editing = editing_film_id !== null;
    const address = editing ? "/api/admin/films/" + editing_film_id : "/api/admin/films";

    const answer = await whileBusy(document.getElementById("film-save"), editing ? "Saving…" : "Adding…",
        () => sendJson(address, editing ? "PUT" : "POST", values));

    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the film could not be saved"), false);
        return;
    }
    showMessage(values.title.trim() + (editing ? " is saved." : " is added."), true);
    stopEditingFilm();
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

    showMessage(asSentence(answer.body.message || (answer.ok ? "the film file is loaded" : "the film file could not be loaded")), answer.ok);
    if (answer.ok) {
        input.value = "";
        await loadFilms();
    }
}

// ---------- showings ----------

const WHEN_OPTIONS = { weekday: "short", day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" };

function whenText(starts_at) {
    return new Date(starts_at).toLocaleString("en-GB", WHEN_OPTIONS);
}

async function loadShowings() {
    const list = document.getElementById("showing-list");
    list.textContent = "";
    list.appendChild(makeElement("li", "admin-empty", "Loading showings…"));

    if (all_films.length === 0) {
        await loadFilms();
    }
    const answer = await callApi("/api/admin/showings");
    const showings = Array.isArray(answer.body) ? answer.body : [];
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the showings could not be read"), false);
    }
    drawShowings(showings);
}

function drawShowings(showings) {
    const list = document.getElementById("showing-list");
    list.textContent = "";
    document.getElementById("showing-count").textContent = showings.length + (showings.length === 1 ? " showing" : " showings");

    if (showings.length === 0) {
        list.appendChild(makeElement("li", "admin-empty", "No showings yet. Add one with the form."));
        return;
    }

    for (const showing of showings) {
        const row = makeElement("li", "admin-row");
        const main = makeElement("div", "admin-row-main");
        main.appendChild(makeElement("p", "admin-row-title", showing.filmTitle || "Film " + showing.filmId));
        main.appendChild(makeElement("p", "admin-row-facts",
            whenText(showing.startsAt) + ", screen " + showing.screenId + ", Rs " + showing.price));
        row.appendChild(main);

        const side = makeElement("div", "admin-row-side");
        const taken = makeElement("span", showing.seatsTaken > 0 ? "seat-chip booked" : "seat-chip",
            showing.seatsTaken + (showing.seatsTaken === 1 ? " seat booked" : " seats booked"));
        side.appendChild(taken);

        addRemoveQuestion(row, side, "Remove this showing?", async () => {
            const answer = await callApi("/api/admin/showings/" + showing.id, { method: "DELETE" });
            if (answer.ok) {
                showMessage("The showing is removed.", true);
            } else {
                showMessage(asSentence(answer.body.message || "the showing could not be removed"), false);
            }
            await loadShowings();
        });
        row.appendChild(side);
        list.appendChild(row);
    }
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
    showMessage("The showing is added.", true);
    await loadShowings();
}

// ---------- members ----------

const TIER_ORDER = ["Standard", "Silver", "Gold"];

async function loadMembers() {
    document.getElementById("member-rows").textContent = "";
    const answer = await callApi("/api/admin/members");
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the members could not be read"), false);
        all_members = [];
    } else {
        all_members = Array.isArray(answer.body) ? answer.body : [];
    }

    // most points first, so the members to look after are at the top
    all_members.sort((a, b) => b.points - a.points);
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
        total.appendChild(makeElement("span", "tier-total-number", String(count)));
        total.appendChild(makeElement("span", "tier-total-label", tier + (count === 1 ? " member" : " members")));
        box.appendChild(total);
    }
}

function drawMembers() {
    const rows = document.getElementById("member-rows");
    rows.textContent = "";
    const wanted = document.getElementById("member-search").value.trim().toLowerCase();
    let shown = 0;

    for (const member of all_members) {
        const text = (member.name + " " + member.email).toLowerCase();
        if (wanted !== "" && !text.includes(wanted)) {
            continue;
        }
        shown++;
        const row = document.createElement("tr");
        row.appendChild(makeElement("td", "", member.name));
        row.appendChild(makeElement("td", "muted-cell", member.email));
        const tier_cell = document.createElement("td");
        const chip = makeElement("span", "tier-chip", member.tier);
        chip.dataset.tier = member.tier;
        tier_cell.appendChild(chip);
        row.appendChild(tier_cell);
        row.appendChild(makeElement("td", "number", member.points.toLocaleString("en-GB")));
        row.appendChild(makeElement("td", "number muted-cell", member.lifetimePoints.toLocaleString("en-GB")));
        rows.appendChild(row);
    }

    const empty = document.getElementById("member-empty");
    empty.textContent = all_members.length === 0 ? "No members yet." : "No member matches that search.";
    empty.hidden = shown > 0;
}

// ---------- tiers ----------

async function loadTiers() {
    const answer = await callApi("/api/admin/tiers");
    const cards = document.getElementById("tier-cards");
    cards.textContent = "";
    if (!answer.ok) {
        showMessage(asSentence(answer.body.message || "the tiers could not be read"), false);
        return;
    }

    for (const row of answer.body.rows || []) {
        const card = makeElement("li", "tier-card");
        card.dataset.tier = row.tier;
        card.appendChild(makeElement("h2", "tier-card-name", row.tier));
        card.appendChild(makeElement("p", "tier-card-from",
            row.fromPoints === 0 ? "From the first booking" : "From " + row.fromPoints.toLocaleString("en-GB") + " points earned"));
        const facts = makeElement("ul", "tier-card-facts");
        facts.appendChild(makeElement("li", "", row.discountPercent > 0 ? row.discountPercent + "% off every booking" : "No discount"));
        facts.appendChild(makeElement("li", "", "Points earned × " + row.pointsMultiplier));
        card.appendChild(facts);
        cards.appendChild(card);
    }
    document.getElementById("points-rate").textContent = asSentence(answer.body.pointsRate || "");
}

// ---------- staff accounts ----------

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
    showMessage((role === "Admin" ? "Admin" : "Staff") + " account " + email + " is created.", true);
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
    showMessage(email + " is now " + (role === "Admin" ? "an admin" : "staff") + ".", true);
}

// ---------- start ----------

// staff see the admin-only forms locked with a note, the api would refuse them anyway
function showWhatThisRoleCanDo() {
    const admin = isAdmin();
    document.getElementById("film-admin-note").hidden = admin;
    document.getElementById("staff-admin-note").hidden = admin;
    for (const id of ["film-form", "staff-form", "role-form"]) {
        const form = document.getElementById(id);
        form.classList.toggle("locked", !admin);
        for (const control of form.querySelectorAll("input, select, button")) {
            control.disabled = !admin;
        }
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

    // only staff and admin have an admin page, everyone else goes home
    if (!user || (user.role !== "Staff" && user.role !== "Admin")) {
        window.location.href = "/";
        return;
    }
    signed_in_user = user;

    drawHeader("admin", user);
    document.getElementById("admin-who").textContent = "Signed in as " + user.name + " (" + user.role.toLowerCase() + ")";
    showWhatThisRoleCanDo();
    enhanceAllSelects();
    setUpTabs();

    document.getElementById("film-form").addEventListener("submit", saveFilm);
    document.getElementById("film-cancel-edit").addEventListener("click", stopEditingFilm);
    document.getElementById("upload-form").addEventListener("submit", uploadFilmFile);
    document.getElementById("showing-form").addEventListener("submit", saveShowing);
    document.getElementById("member-search").addEventListener("input", drawMembers);
    document.getElementById("staff-form").addEventListener("submit", createStaff);
    document.getElementById("role-form").addEventListener("submit", changeRole);

    const asked = window.location.hash.replace("#", "");
    openTab(TAB_NAMES.includes(asked) ? asked : "films", false);
}

start();
