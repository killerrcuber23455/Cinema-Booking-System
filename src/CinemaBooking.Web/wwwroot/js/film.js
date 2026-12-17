// film page: asks the controller for one film, its trailer and its showings, then draws them (owner: divyesh)
// the age lock is decided in the controller. a locked film comes back with its message and no showings

const GUEST_DOB_KEY = "guest_date_of_birth";

// the only trailer addresses this page will put in a frame
const EMBED_START = "https://www.youtube-nocookie.com/embed/";

// fewer seats than this and the count turns amber
const FEW_SEATS = 10;

// the same art as the films list, under the poster
const POSTER_ART = [
    "radial-gradient(circle at 72% 30%,#ffd9a0 0 4%,rgba(255,170,90,.35) 10%,transparent 30%),linear-gradient(175deg,#3b2468,#120d29 70%)",
    "radial-gradient(ellipse at 30% 100%,rgba(255,80,60,.45),transparent 55%),linear-gradient(175deg,#2a0a10,#0c0306)",
    "radial-gradient(circle at 50% 35%,#e8f0ff 0 2%,rgba(180,200,255,.3) 7%,transparent 24%),linear-gradient(180deg,#0a1530,#02040a)",
    "linear-gradient(180deg,transparent 58%,#06110c 59%),linear-gradient(180deg,#3d6b5a,#132a22)",
    "radial-gradient(circle at 60% 70%,rgba(255,160,60,.55),transparent 38%),linear-gradient(170deg,#4a2410,#120602)",
    "linear-gradient(180deg,transparent 62%,#05050f 63%),radial-gradient(circle at 25% 25%,#c9b8ff 0 3%,transparent 12%),linear-gradient(180deg,#2b2b6a,#0a0a1c)"
];

// ---------- the film ----------

function drawFilm(film) {
    document.title = film.title + " · Île Cinema";
    document.getElementById("film-title").textContent = film.title;
    document.getElementById("film-description").textContent = film.description;
    document.getElementById("film-art").style.background = posterBackground(film.posterFile, POSTER_ART[film.id % POSTER_ART.length]);

    const facts = document.getElementById("film-facts");
    facts.textContent = "";
    const badge = makeElement("span", "rating-badge", film.ageRating === 0 ? "U" : String(film.ageRating));
    badge.setAttribute("aria-label", film.ageRating === 0 ? "for all ages" : "rated " + film.ageRating);
    facts.appendChild(badge);
    facts.appendChild(makeElement("span", "", film.genre));
    facts.appendChild(makeElement("span", "", film.durationMinutes + " min"));
    facts.appendChild(makeElement("span", "", String(film.year)));
}

// ---------- the trailer ----------

// nothing loads from youtube until the visitor presses play. then the frame starts with sound,
// because the press itself lets the browser play sound
function drawTrailer(film) {
    const box = document.getElementById("film-trailer");
    box.textContent = "";

    if (!film.trailerEmbed || !film.trailerEmbed.startsWith(EMBED_START)) {
        box.appendChild(makeElement("p", "no-trailer", "No trailer for this film yet."));
        return;
    }

    const cover = makeElement("button", "trailer-cover");
    cover.type = "button";
    cover.style.background = posterBackground(film.posterFile, POSTER_ART[film.id % POSTER_ART.length]);
    cover.setAttribute("aria-label", "Play the trailer of " + film.title + " with sound");
    const ring = makeElement("span", "play-ring");
    const dot = makeElement("span", "dot");
    dot.setAttribute("aria-hidden", "true");
    ring.appendChild(dot);
    ring.appendChild(makeElement("span", "", "Play trailer"));
    cover.appendChild(ring);

    cover.addEventListener("click", () => {
        const frame = document.createElement("iframe");
        frame.src = film.trailerEmbed + "?autoplay=1&rel=0";
        frame.title = "Trailer of " + film.title;
        frame.setAttribute("allow", "autoplay; encrypted-media; picture-in-picture; fullscreen");
        frame.setAttribute("allowfullscreen", "");
        // youtube needs to know the site, but not the full page address
        frame.setAttribute("referrerpolicy", "strict-origin-when-cross-origin");
        box.textContent = "";
        box.appendChild(frame);
        frame.focus();
    });

    box.appendChild(cover);
}

// the snake of light round the trailer frame: a dim line, and a short bright part that runs round it
function addTrailerSnake() {
    const box = document.querySelector(".film-trailer-box");
    if (!box || box.querySelector(".trailer-snake")) {
        return;
    }
    const svg_space = "http://www.w3.org/2000/svg";
    const svg = document.createElementNS(svg_space, "svg");
    svg.setAttribute("class", "trailer-snake");
    svg.setAttribute("aria-hidden", "true");
    for (const name of ["base", "light"]) {
        const rect = document.createElementNS(svg_space, "rect");
        rect.setAttribute("class", name);
        rect.setAttribute("pathLength", "1000");
        svg.appendChild(rect);
    }
    box.appendChild(svg);
}

// ---------- the lock ----------

function drawLock(answer) {
    const lock = document.getElementById("film-lock");
    lock.textContent = "";

    if (answer.film.canBook) {
        lock.hidden = true;
        return;
    }

    lock.appendChild(document.createTextNode(answer.film.lockMessage + ". "));
    if (answer.needsBirthDate) {
        const link = makeElement("a", "", answer.viewer === "member" ? "Add your date of birth in your account" : "Give your date of birth");
        link.href = answer.viewer === "member" ? "/account.html" : "/";
        lock.appendChild(link);
    }
    lock.hidden = false;
}

// ---------- the showings ----------

function dayName(date) {
    return date.toLocaleDateString("en-GB", { weekday: "long", day: "numeric", month: "long" });
}

function timeText(date) {
    return date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
}

function makeShowingCard(showing) {
    const starts = new Date(showing.startsAt);
    const full = showing.seatsLeft <= 0;

    const card = makeElement("a", full ? "showing-card full" : "showing-card");
    card.href = "/seats.html?showing=" + encodeURIComponent(showing.id);
    if (full) {
        card.setAttribute("aria-disabled", "true");
        card.tabIndex = -1;
    }

    card.appendChild(makeElement("span", "showing-time", timeText(starts)));
    const details = makeElement("span", "showing-details");
    details.appendChild(makeElement("span", "showing-meta", "Screen " + showing.screenId + ", Rs " + showing.price));

    let seats_text = showing.seatsLeft + " seats left";
    if (full) {
        seats_text = "Full";
    } else if (showing.seatsLeft === 1) {
        seats_text = "1 seat left";
    }
    const seats = makeElement("span", showing.seatsLeft < FEW_SEATS ? "showing-seats few" : "showing-seats", seats_text);
    details.appendChild(seats);
    card.appendChild(details);
    card.appendChild(makeElement("span", "showing-go", full ? "Full" : "Pick seats"));

    card.setAttribute("aria-label", dayName(starts) + " at " + timeText(starts) + ", screen " + showing.screenId + ", " + seats_text + ". Pick seats");
    return card;
}

// one heading per day, the cards of that day under it
function drawShowings(answer) {
    const box = document.getElementById("film-showings");
    box.textContent = "";

    if (!answer.film.canBook) {
        box.appendChild(makeElement("p", "film-empty", "Showings are hidden because this film is locked for you."));
        return;
    }
    if (answer.showings.length === 0) {
        box.appendChild(makeElement("p", "film-empty", "No showings coming up for this film. Check again soon."));
        return;
    }

    let current_day = "";
    let row = null;
    for (const showing of answer.showings) {
        const day = dayName(new Date(showing.startsAt));
        if (day !== current_day) {
            const group = makeElement("div", "showing-day");
            group.appendChild(makeElement("h3", "", day));
            row = makeElement("div", "showing-row");
            group.appendChild(row);
            box.appendChild(group);
            current_day = day;
        }
        row.appendChild(makeShowingCard(showing));
    }
}

// ---------- asking the controller ----------

function filmAddress(film_id) {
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
    return "/api/films/" + encodeURIComponent(film_id) + "/viewer?" + parts.toString();
}

function showProblem(text) {
    document.getElementById("film-title").textContent = text;
    document.getElementById("film-trailer").textContent = "";
    document.getElementById("film-showings").textContent = "";
}

async function loadFilm() {
    const film_id = new URLSearchParams(window.location.search).get("id");
    if (!film_id || !/^\d+$/.test(film_id)) {
        showProblem("This film could not be found.");
        return;
    }

    try {
        const response = await fetch(filmAddress(film_id));
        if (response.status === 404) {
            showProblem("This film could not be found.");
            return;
        }
        const answer = await response.json();

        drawFilm(answer.film);
        drawTrailer(answer.film);
        drawLock(answer);
        drawShowings(answer);
    } catch (error) {
        showProblem("The film could not be loaded. Refresh the page to try again.");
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

addTrailerSnake();
loadHeader();
loadFilm();
