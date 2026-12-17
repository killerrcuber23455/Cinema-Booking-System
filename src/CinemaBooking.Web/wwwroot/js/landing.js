// the landing page: opens the side panel, sends sign in and create account to the account controller,
// keeps a guest's date of birth for this visit, and fills the two film strips (owner: divyesh)
// it holds no rules: the boxes are checked by SignUpInput and LoginInput on the server, this file only shows the answers

const SIGN_IN_BOXES = { email: "signin-email", password: "signin-password" };
const SIGN_UP_BOXES = {
    name: "signup-name",
    email: "signup-email",
    phone: "signup-phone",
    password: "signup-password",
    confirmPassword: "signup-confirm",
    dateOfBirth: "signup-dob"
};

// where people go after the landing page
const AFTER_SIGN_IN = "/films.html";

// pages that may ask to be sent back to after signing in (?next=). only these, so a link from
// another site cannot send someone to a page of its choosing after they sign in
const RETURN_PAGES = ["/details.html"];

// the page to open after signing in: the booking they were making, or what's on
function afterSignIn() {
    const next = new URLSearchParams(window.location.search).get("next");
    return RETURN_PAGES.indexOf(next) !== -1 ? next : AFTER_SIGN_IN;
}

// staff and admin start their day on the admin overview, members go on to the films (card 453)
async function pageForSignedIn() {
    try {
        const me = await (await fetch("/api/account/me")).json();
        if (me.signedIn && (me.role === "Staff" || me.role === "Admin")) {
            return "/admin.html";
        }
    } catch (error) {
        // the films page works for everyone, so it is the safe place to go
    }
    return afterSignIn();
}

// the guest's date of birth is kept only in this browser tab, until it is closed
const GUEST_DOB_KEY = "guest_date_of_birth";

// art under the film strips, shown while a poster loads or when a film has none: plain gradients from the design
const STRIP_ART = [
    "radial-gradient(circle at 72% 30%,#ffd9a0 0 4%,rgba(255,170,90,.35) 10%,transparent 30%),linear-gradient(175deg,#3b2468,#120d29 70%)",
    "radial-gradient(ellipse at 30% 100%,rgba(255,80,60,.45),transparent 55%),linear-gradient(175deg,#2a0a10,#0c0306)",
    "radial-gradient(circle at 50% 35%,#e8f0ff 0 2%,rgba(180,200,255,.3) 7%,transparent 24%),linear-gradient(180deg,#0a1530,#02040a)",
    "linear-gradient(180deg,transparent 58%,#06110c 59%),linear-gradient(180deg,#3d6b5a,#132a22)",
    "radial-gradient(circle at 60% 70%,rgba(255,160,60,.55),transparent 38%),linear-gradient(170deg,#4a2410,#120602)",
    "linear-gradient(180deg,transparent 62%,#05050f 63%),radial-gradient(circle at 25% 25%,#c9b8ff 0 3%,transparent 12%),linear-gradient(180deg,#2b2b6a,#0a0a1c)"
];

// ---------- side panel ----------

let last_opener = null;

function openPanel(name, opener) {
    const sheet = document.getElementById("sheet");
    last_opener = opener || null;
    sheet.hidden = false;

    for (const panel of document.querySelectorAll("[data-panel]")) {
        panel.hidden = panel.dataset.panel !== name;
    }

    // the cursor starts in the first box of the open panel
    const first_box = document.querySelector('[data-panel="' + name + '"] input');
    if (first_box) {
        first_box.focus();
    }
}

function closePanel() {
    document.getElementById("sheet").hidden = true;
    if (last_opener) {
        last_opener.focus();
    }
}

// ---------- messages ----------

// writes each message from the server under its box, and marks the box red. an empty message clears it
function showBoxMessages(box_ids, messages) {
    for (const key of Object.keys(box_ids)) {
        const id = box_ids[key];
        const message = (messages && messages[key]) || "";
        const place = document.getElementById(id + "-message");
        const field = document.getElementById(id).closest(".field");

        place.textContent = message;
        field.classList.toggle("has-error", message !== "");
    }
}

function showFormMessage(id, message) {
    const place = document.getElementById(id);
    place.textContent = message || "";
    place.classList.toggle("shown", Boolean(message));
}

// ---------- sending the forms ----------

// sends a form as json and gives back the status and the answer
async function sendForm(url, values) {
    const response = await fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(values)
    });

    let answer = {};
    try {
        answer = await response.json();
    } catch (error) {
        answer = {};
    }
    return { ok: response.ok, answer: answer };
}

function readBoxes(box_ids) {
    const values = {};
    for (const key of Object.keys(box_ids)) {
        values[key] = document.getElementById(box_ids[key]).value;
    }
    return values;
}

async function submitSignIn(event) {
    event.preventDefault();
    showFormMessage("signin-message", "");

    const result = await sendForm("/api/account/signin", readBoxes(SIGN_IN_BOXES));
    showBoxMessages(SIGN_IN_BOXES, result.answer.boxes);

    if (result.ok) {
        forgetChat();
        window.location.href = await pageForSignedIn();
    } else if (result.answer.message) {
        showFormMessage("signin-message", result.answer.message);
    }
}

async function submitSignUp(event) {
    event.preventDefault();
    showFormMessage("signup-message", "");

    const result = await sendForm("/api/account/signup", readBoxes(SIGN_UP_BOXES));
    showBoxMessages(SIGN_UP_BOXES, result.answer.boxes);

    if (result.ok) {
        forgetChat();
        window.location.href = afterSignIn();
    } else if (result.answer.message) {
        showFormMessage("signup-message", result.answer.message);
    }
}

// the guest's age is checked again by the booking service when they book (card 507), this is only to grey out films
// a guest is nobody signed in, so any account still signed in on this browser is signed out first
async function submitGuest(event) {
    event.preventDefault();

    const date_of_birth = document.getElementById("guest-dob").value;
    if (date_of_birth === "") {
        showBoxMessages({ dateOfBirth: "guest-dob" }, { dateOfBirth: "date of birth cannot be empty" });
        return;
    }

    forgetChat();
    try {
        sessionStorage.setItem(GUEST_DOB_KEY, date_of_birth);
    } catch (error) {
        // a browser that blocks storage still lets the guest in, the server checks the age at booking
    }
    try {
        await fetch("/api/account/signout", { method: "POST" });
    } catch (error) {
        // the server could not be reached, the films page will show the same
    }
    window.location.href = AFTER_SIGN_IN;
}

// ---------- film strips ----------

function makeFrame(film, index) {
    const frame = makeElement("div", "frame-box");
    const picture = makeElement("div", "frame");
    picture.style.background = posterBackground(film.posterFile, STRIP_ART[index % STRIP_ART.length]);

    const caption = makeElement("div", "frame-caption");
    caption.appendChild(makeElement("span", "frame-title", film.title));
    caption.appendChild(makeElement("span", "", film.genre));

    frame.appendChild(picture);
    frame.appendChild(caption);
    return frame;
}

// each strip is two equal halves, so the loop has no gap when it starts again.
// one half needs enough frames to be wider than a big screen, so short film lists repeat
const FRAMES_PER_HALF = 10;

function fillStrip(id, films, first_index) {
    const strip = document.getElementById(id);
    strip.textContent = "";
    if (films.length === 0) {
        return;
    }
    let per_half = films.length;
    while (per_half < FRAMES_PER_HALF) {
        per_half += films.length;
    }
    for (let copy = 0; copy < 2; copy++) {
        for (let i = 0; i < per_half; i++) {
            const film = films[i % films.length];
            strip.appendChild(makeFrame(film, first_index + (i % films.length)));
        }
    }
}

async function loadStrips() {
    try {
        const response = await fetch("/api/films?sort=title");
        const films = await response.json();
        if (!Array.isArray(films) || films.length === 0) {
            return;
        }

        const half = Math.ceil(films.length / 2);
        fillStrip("strip-one", films.slice(0, half), 0);
        fillStrip("strip-two", films.length > 1 ? films.slice(half) : films, half);
    } catch (error) {
        // no films (database down): the strips stay empty, the page still works
    }
}

// ---------- start ----------

function startLanding() {
    for (const button of document.querySelectorAll("[data-open]")) {
        button.addEventListener("click", () => openPanel(button.dataset.open, button));
    }
    for (const button of document.querySelectorAll("[data-close]")) {
        button.addEventListener("click", closePanel);
    }
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && !document.getElementById("sheet").hidden) {
            closePanel();
        }
    });

    document.getElementById("panel-signin").addEventListener("submit", submitSignIn);
    document.getElementById("panel-signup").addEventListener("submit", submitSignUp);
    document.getElementById("panel-guest").addEventListener("submit", submitGuest);

    loadStrips();

    // the chat can send someone here to sign in or sign up, ?open= opens that panel (card 523)
    const asked = new URLSearchParams(window.location.search).get("open");
    if (asked === "signin" || asked === "signup") {
        openPanel(asked, null);
    }
}

startLanding();
