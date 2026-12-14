// films page: asks the controller which films this visitor may book and draws the grid (owner: divyesh)
// the age rule is decided in the controller, this script only shows what it sends back

const GUEST_DOB_KEY = "guest_date_of_birth";

// art under the posters, shown while a poster loads or when a film has none: the same gradients as the landing page
const POSTER_ART = [
    "radial-gradient(circle at 72% 30%,#ffd9a0 0 4%,rgba(255,170,90,.35) 10%,transparent 30%),linear-gradient(175deg,#3b2468,#120d29 70%)",
    "radial-gradient(ellipse at 30% 100%,rgba(255,80,60,.45),transparent 55%),linear-gradient(175deg,#2a0a10,#0c0306)",
    "radial-gradient(circle at 50% 35%,#e8f0ff 0 2%,rgba(180,200,255,.3) 7%,transparent 24%),linear-gradient(180deg,#0a1530,#02040a)",
    "linear-gradient(180deg,transparent 58%,#06110c 59%),linear-gradient(180deg,#3d6b5a,#132a22)",
    "radial-gradient(circle at 60% 70%,rgba(255,160,60,.55),transparent 38%),linear-gradient(170deg,#4a2410,#120602)",
    "linear-gradient(180deg,transparent 62%,#05050f 63%),radial-gradient(circle at 25% 25%,#c9b8ff 0 3%,transparent 12%),linear-gradient(180deg,#2b2b6a,#0a0a1c)"
];

const SEARCH_WAIT_MS = 250;

let search_timer = null;
let genres_filled = false;

// ---------- the small lock icon ----------

function makeLockIcon() {
    const svg_space = "http://www.w3.org/2000/svg";
    const svg = document.createElementNS(svg_space, "svg");
    svg.setAttribute("width", "14");
    svg.setAttribute("height", "14");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("aria-hidden", "true");
    const path = document.createElementNS(svg_space, "path");
    path.setAttribute("d", "M7 10V7a5 5 0 0 1 10 0v3h1a1 1 0 0 1 1 1v9a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1v-9a1 1 0 0 1 1-1h1zm2 0h6V7a3 3 0 0 0-6 0v3z");
    path.setAttribute("fill", "currentColor");
    svg.appendChild(path);
    return svg;
}

// ---------- one film card ----------

function ratingText(age_rating) {
    return age_rating === 0 ? "U" : String(age_rating);
}

function makeFilmCard(film) {
    // an open film is a link to its page, a locked one is plain and says why
    const card = film.canBook ? makeElement("a", "film-card") : makeElement("div", "film-card locked");
    if (film.canBook) {
        card.href = "/film.html?id=" + encodeURIComponent(film.id);
    }

    const poster = makeElement("div", "film-poster");
    poster.style.background = posterBackground(film.posterFile, POSTER_ART[film.id % POSTER_ART.length]);
    const badge = makeElement("span", "rating-badge", ratingText(film.ageRating));
    badge.setAttribute("aria-label", film.ageRating === 0 ? "for all ages" : "rated " + film.ageRating);
    poster.appendChild(badge);
    if (!film.canBook) {
        const lock = makeElement("span", "poster-lock");
        lock.appendChild(makeLockIcon());
        poster.appendChild(lock);
    }

    card.appendChild(poster);
    card.appendChild(makeElement("span", "film-name", film.title));
    card.appendChild(makeElement("span", "film-facts", film.genre + ", " + film.durationMinutes + " min, " + film.year));

    if (!film.canBook) {
        const lock = makeElement("span", "lock-message");
        lock.appendChild(makeLockIcon());
        lock.appendChild(makeElement("span", "", film.lockMessage));
        card.appendChild(lock);
    }
    return card;
}

// ---------- the note above the grid ----------

function showAgeNote(answer) {
    const note = document.getElementById("age-note");
    note.textContent = "";

    if (!answer.needsBirthDate) {
        // a guest sees which age the list is for, and can change it
        if (answer.viewer === "guest" && answer.age !== null) {
            note.appendChild(document.createTextNode("Showing what a guest aged " + answer.age + " can book. "));
            const change = makeElement("a", "", "Change date of birth");
            change.href = "/";
            note.appendChild(change);
            note.classList.add("calm");
            note.hidden = false;
            return;
        }
        note.hidden = true;
        return;
    }
    note.classList.remove("calm");

    const link = makeElement("a", "");
    if (answer.viewer === "member") {
        note.appendChild(document.createTextNode("Only films for all ages can be booked until your account has a date of birth. "));
        link.href = "/account.html";
        link.textContent = "Add it in your account";
    } else {
        note.appendChild(document.createTextNode("Only films for all ages can be booked without a date of birth. "));
        link.href = "/";
        link.textContent = "Give your date of birth";
    }
    note.appendChild(link);
    note.hidden = false;
}

// ---------- genres, filled once from the full list ----------

function fillGenres(films) {
    if (genres_filled) {
        return;
    }
    const select = document.getElementById("film-genre");
    const seen = [];
    for (const film of films) {
        if (seen.indexOf(film.genre) === -1) {
            seen.push(film.genre);
        }
    }
    seen.sort();
    for (const genre of seen) {
        const option = makeElement("option", "", genre);
        option.value = genre;
        select.appendChild(option);
    }
    genres_filled = true;
}

// ---------- asking the controller ----------

function viewerAddress() {
    const parts = new URLSearchParams();
    const title = document.getElementById("film-search").value.trim();
    const genre = document.getElementById("film-genre").value;
    const sort = document.getElementById("film-sort").value;

    if (title) { parts.set("title", title); }
    if (genre) { parts.set("genre", genre); }
    parts.set("sort", sort);

    // only a guest's date is sent, the controller ignores it for a member
    let birth = null;
    try {
        birth = sessionStorage.getItem(GUEST_DOB_KEY);
    } catch (error) {
        birth = null;
    }
    if (birth) { parts.set("birth", birth); }

    return "/api/films/viewer?" + parts.toString();
}

async function loadFilms() {
    const grid = document.getElementById("film-grid");
    const count = document.getElementById("film-count");
    if (!grid.children.length) {
        grid.appendChild(makeLoader("Loading what's on…"));
    }

    try {
        const response = await fetch(viewerAddress());
        const answer = await response.json();

        fillGenres(answer.films);
        showAgeNote(answer);

        grid.textContent = "";
        if (answer.films.length === 0) {
            const empty = makeEmptyMoon("No film matches. Try another title or genre.");
            empty.classList.add("film-empty");
            grid.appendChild(empty);
        }
        for (const film of answer.films) {
            grid.appendChild(makeFilmCard(film));
        }
        count.textContent = answer.films.length === 1 ? "1 film" : answer.films.length + " films";
    } catch (error) {
        grid.textContent = "";
        grid.appendChild(makeElement("p", "film-empty", "The films could not be loaded. Refresh the page to try again."));
        count.textContent = "";
    }
}

// ---------- start ----------

async function loadHeader() {
    try {
        const response = await fetch("/api/account/me");
        const me = await response.json();
        drawHeader("films", me.signedIn ? me : null);
    } catch (error) {
        drawHeader("films", null);
    }
}

document.getElementById("film-search").addEventListener("input", () => {
    clearTimeout(search_timer);
    search_timer = setTimeout(loadFilms, SEARCH_WAIT_MS);
});
document.getElementById("film-genre").addEventListener("change", loadFilms);
document.getElementById("film-sort").addEventListener("change", loadFilms);
document.getElementById("film-filters").addEventListener("submit", (event) => {
    event.preventDefault();
    loadFilms();
});

// the chat can open this page with a search already typed, ?title= fills the box (card 523)
const asked_title = new URLSearchParams(window.location.search).get("title");
if (asked_title) {
    document.getElementById("film-search").value = asked_title.slice(0, 100);
}

enhanceAllSelects();
loadHeader();
loadFilms();
