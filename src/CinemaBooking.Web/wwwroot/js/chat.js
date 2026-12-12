// the chat helper on every page except the welcome page (cards 508, 510, 522 and 523) (owner: divyesh)
// it only shows what /api/agent sends back, the agent never books and the person confirms on the details page
// in admin mode a new showing or a new price comes as a card, and only the admin's Confirm saves it (card 510)

const CHAT_MAX_LETTERS = 500;
const CHAT_DRAFT_KEY = "booking_draft";
const CHAT_BIRTH_KEY = "guest_date_of_birth";
const CHAT_OPEN_KEY = "chat_open";

// the conversation is kept in this tab, so the chat carries on after the agent opens a page (card 523)
const CHAT_LOG_KEY = "chat_log";
const CHAT_LOG_MAX = 30;
const CHAT_MOVE_WAIT_MS = 700;

// the only pages the chat may move to, the same list the agent's open_page arm builds from
const CHAT_OPEN_PAGES = [
    /^\/\?open=(signin|signup)$/,
    /^\/films\.html(\?title=[^&#]*)?$/,
    /^\/film\.html\?id=\d+$/,
    /^\/seats\.html\?showing=\d+(&seats=[A-Z]\d{1,2}(,[A-Z]\d{1,2}){0,5})?$/,
    /^\/bookings\.html$/,
    /^\/admin\.html#(desk|overview|films|showings|members|tiers|staff|assistant)$/
];

const chat = {
    page: "",
    mode: "guest",
    enabled: true,
    busy: false,
    started: false,
    parts: {}
};

// the page name the api understands, like films or bookings
function chatPageName() {
    const file = window.location.pathname.split("/").pop() || "";
    return file.replace(/\.html$/, "").toLowerCase();
}

// on a film page the film's id is sent too, so the chat knows which film "this one" is (card 515)
function chatFilmId() {
    if (chat.page !== "film") {
        return null;
    }
    const id = Number(new URLSearchParams(window.location.search).get("id"));
    return Number.isInteger(id) && id > 0 ? id : null;
}

function chatWelcome(mode) {
    if (mode === "admin") { return "Hi boss. Ask me about today, quiet showings or any film."; }
    if (mode === "staff") { return "Hi. I can find a showing, free seats or a booking for the customer in front of you."; }
    if (mode === "member") { return "Hi. Ask me about films, seats, your bookings or your points."; }
    return "Hi. Ask me what is on, which seats are best, or plan a night out.";
}

function chatIcon() {
    const icon = svgElement("svg", { viewBox: "0 0 24 24", width: "26", height: "26", "aria-hidden": "true" });
    icon.appendChild(svgElement("path", {
        d: "M4 5.5A2.5 2.5 0 0 1 6.5 3h11A2.5 2.5 0 0 1 20 5.5v8a2.5 2.5 0 0 1-2.5 2.5H10l-4.2 3.6c-.5.4-1.3.1-1.3-.6V16A2.5 2.5 0 0 1 4 13.5z",
        fill: "none", stroke: "currentColor", "stroke-width": "1.8", "stroke-linejoin": "round"
    }));
    icon.appendChild(svgElement("path", {
        d: "M12 6.6l.9 2.1 2.1.9-2.1.9-.9 2.1-.9-2.1-2.1-.9 2.1-.9z", fill: "currentColor"
    }));
    return icon;
}

// ---------- building the panel ----------

function buildChat() {
    const launcher = makeElement("button", "chat-launcher");
    launcher.type = "button";
    launcher.id = "chat-launcher";
    launcher.setAttribute("aria-label", "Ask the cinema");
    launcher.setAttribute("aria-expanded", "false");
    launcher.setAttribute("aria-controls", "chat-panel");
    launcher.appendChild(chatIcon());

    const panel = makeElement("aside", "chat-panel");
    panel.id = "chat-panel";
    panel.setAttribute("role", "dialog");
    panel.setAttribute("aria-labelledby", "chat-title");
    panel.hidden = true;

    const head = makeElement("div", "chat-head");
    const title_box = makeElement("div", "chat-title-box");
    const title = makeElement("h2", "chat-title", "Ask the cinema");
    title.id = "chat-title";
    const mode_line = makeElement("p", "chat-mode", "");
    title_box.appendChild(title);
    title_box.appendChild(mode_line);
    const close = makeElement("button", "chat-close");
    close.type = "button";
    close.setAttribute("aria-label", "Close the chat");
    close.textContent = "×";
    head.appendChild(title_box);
    head.appendChild(close);

    const log = makeElement("div", "chat-log");
    log.setAttribute("role", "log");
    log.setAttribute("aria-live", "polite");

    const replies = makeElement("div", "chat-replies");

    const form = makeElement("form", "chat-form");
    form.noValidate = true;
    const label = makeElement("label", "chat-hidden-label", "Your question");
    label.setAttribute("for", "chat-input");
    const input = makeElement("textarea", "chat-input");
    input.id = "chat-input";
    input.rows = 1;
    input.maxLength = CHAT_MAX_LETTERS;
    input.placeholder = "Ask about films, seats or times";
    const send = makeElement("button", "chat-send");
    send.type = "submit";
    send.setAttribute("aria-label", "Send");
    const arrow = svgElement("svg", { viewBox: "0 0 24 24", width: "20", height: "20", "aria-hidden": "true" });
    arrow.appendChild(svgElement("path", { d: "M4 12l15-7-6 15-2.2-6z", fill: "currentColor" }));
    send.appendChild(arrow);
    form.appendChild(label);
    form.appendChild(input);
    form.appendChild(send);

    const note = makeElement("p", "chat-note", "Please do not type card numbers or passwords here.");

    panel.appendChild(head);
    panel.appendChild(log);
    panel.appendChild(replies);
    panel.appendChild(form);
    panel.appendChild(note);

    document.body.appendChild(launcher);
    document.body.appendChild(panel);

    chat.parts = { launcher, panel, close, log, replies, form, input, send, mode_line };

    launcher.addEventListener("click", () => (panel.hidden ? openChat() : closeChat()));
    close.addEventListener("click", closeChat);
    panel.addEventListener("keydown", (event) => {
        if (event.key === "Escape") {
            closeChat();
        }
    });
    form.addEventListener("submit", (event) => {
        event.preventDefault();
        askChat(input.value);
    });
    input.addEventListener("keydown", (event) => {
        if (event.key === "Enter" && !event.shiftKey) {
            event.preventDefault();
            askChat(input.value);
        }
    });
    input.addEventListener("input", growInput);
}

// the box grows with the question up to four lines
function growInput() {
    const input = chat.parts.input;
    input.style.height = "auto";
    input.style.height = Math.min(input.scrollHeight, 110) + "px";
}

function openChat() {
    const { panel, launcher, input } = chat.parts;
    panel.hidden = false;
    requestAnimationFrame(() => panel.classList.add("open"));
    launcher.setAttribute("aria-expanded", "true");
    launcher.classList.add("is-open");
    trySession(() => sessionStorage.setItem(CHAT_OPEN_KEY, "1"));
    if (!chat.started) {
        chat.started = true;
        startChat();
    }
    input.focus();
}

function closeChat() {
    const { panel, launcher } = chat.parts;
    panel.classList.remove("open");
    launcher.setAttribute("aria-expanded", "false");
    launcher.classList.remove("is-open");
    trySession(() => sessionStorage.removeItem(CHAT_OPEN_KEY));
    setTimeout(() => {
        if (!panel.classList.contains("open")) {
            panel.hidden = true;
        }
    }, 260);
    launcher.focus();
}

// some browsers throw on storage in private windows, the chat still works without it
function trySession(work) {
    try {
        return work();
    } catch (error) {
        return null;
    }
}

// ---------- messages ----------

function scrollChat() {
    const log = chat.parts.log;
    log.scrollTop = log.scrollHeight;
}

// the model is asked for plain text, any bold stars that still come back are taken out (card 522)
function plainText(text) {
    return (text || "").replace(/\*\*/g, "").replace(/^#+\s*/gm, "");
}

function addBubble(who, text, keep = true) {
    const bubble = makeElement("div", "chat-bubble " + who, who === "me" ? text : plainText(text));
    chat.parts.log.appendChild(bubble);
    scrollChat();
    if (keep && (who === "me" || who === "bot")) {
        keepInLog(who, text);
    }
    return bubble;
}

// ---------- the conversation kept in this tab (card 523) ----------

function readLog() {
    const saved = trySession(() => JSON.parse(sessionStorage.getItem(CHAT_LOG_KEY) || "null"));
    return saved && Array.isArray(saved.lines) ? saved : null;
}

function keepInLog(who, text) {
    const saved = readLog() || { mode: chat.mode, lines: [] };
    saved.lines.push({ who: who, text: text });
    saved.lines = saved.lines.slice(-CHAT_LOG_MAX);
    trySession(() => sessionStorage.setItem(CHAT_LOG_KEY, JSON.stringify(saved)));
}

// the lines from before the page changed. a log from another mode (signed in or out since) is dropped
function restoreLog() {
    const saved = readLog();
    if (!saved || saved.mode !== chat.mode || saved.lines.length === 0) {
        trySession(() => sessionStorage.removeItem(CHAT_LOG_KEY));
        return false;
    }
    for (const line of saved.lines) {
        addBubble(line.who === "me" ? "me" : "bot", line.text, false);
    }
    return true;
}

// the agent chose a page: the chat stays open and the browser moves there, only to a page on the list
function moveToPage(page) {
    const url = page && typeof page.url === "string" ? page.url : "";
    if (!CHAT_OPEN_PAGES.some((rule) => rule.test(url))) {
        return;
    }
    trySession(() => sessionStorage.setItem(CHAT_OPEN_KEY, "1"));
    setTimeout(() => {
        const target = new URL(url, window.location.origin);
        // only the part after # changes on the admin page, so the page is loaded again to show that tab
        if (target.pathname === window.location.pathname && target.search === window.location.search) {
            window.location.hash = target.hash;
            window.location.reload();
            return;
        }
        window.location.href = url;
    }, CHAT_MOVE_WAIT_MS);
}

function addTyping() {
    const dots = makeElement("div", "chat-bubble bot chat-typing");
    dots.setAttribute("aria-label", "The assistant is thinking");
    for (let index = 0; index < 3; index++) {
        dots.appendChild(makeElement("span", "chat-dot"));
    }
    chat.parts.log.appendChild(dots);
    scrollChat();
    return dots;
}

function showReplies(list) {
    const box = chat.parts.replies;
    box.textContent = "";
    (list || []).forEach((text, index) => {
        const reply = makeElement("button", "chat-reply", text);
        reply.type = "button";
        reply.style.setProperty("--n", index);
        reply.addEventListener("click", () => askChat(text));
        box.appendChild(reply);
    });
}

function setBusy(busy) {
    chat.busy = busy;
    chat.parts.send.disabled = busy;
    chat.parts.input.setAttribute("aria-busy", busy ? "true" : "false");
    chat.parts.replies.querySelectorAll("button").forEach((button) => { button.disabled = busy; });
}

function showOffline(text) {
    chat.enabled = false;
    chat.parts.panel.classList.add("offline");
    chat.parts.mode_line.textContent = "Resting";
    addBubble("bot note", text || "The assistant is resting right now. Everything else on the site works as normal.");
    showReplies([]);
    chat.parts.input.disabled = true;
    chat.parts.send.disabled = true;
}

// ---------- the booking card ----------

function moneyText(amount) {
    return "Rs " + Number(amount || 0).toLocaleString("en-GB", { maximumFractionDigits: 2 });
}

function addProposal(proposal) {
    const card = makeElement("div", "chat-proposal");
    const starts = new Date(proposal.startsAt);

    card.appendChild(makeElement("p", "chat-proposal-kicker", "Ready when you are"));
    card.appendChild(makeElement("h3", "chat-proposal-film", proposal.filmTitle));
    card.appendChild(makeElement("p", "chat-proposal-when",
        starts.toLocaleString("en-GB", { weekday: "short", day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" }) +
        "  Screen " + proposal.screenId));

    const seats = makeElement("div", "chat-proposal-seats");
    (proposal.seats || []).forEach((code) => seats.appendChild(makeElement("span", "chat-seat", code)));
    card.appendChild(seats);

    const total = makeElement("div", "chat-proposal-total");
    total.appendChild(makeElement("span", "", "Total"));
    total.appendChild(makeElement("strong", "", moneyText(proposal.total)));
    card.appendChild(total);
    if (proposal.discount > 0) {
        card.appendChild(makeElement("p", "chat-proposal-extra", "Includes " + moneyText(proposal.discount) + " member discount"));
    }
    if (proposal.pointsEarned > 0) {
        card.appendChild(makeElement("p", "chat-proposal-extra points", "Earns " + proposal.pointsEarned + " points"));
    }

    const actions = makeElement("div", "chat-proposal-actions");
    const book = makeElement("button", "button chat-book", "Book these seats");
    book.type = "button";
    const cancel = makeElement("button", "button quiet", "Not now");
    cancel.type = "button";
    actions.appendChild(book);
    actions.appendChild(cancel);
    card.appendChild(actions);
    card.appendChild(makeElement("p", "chat-proposal-small", "Nothing is booked until you confirm on the next page."));

    book.addEventListener("click", () => {
        const draft = {
            showingId: proposal.showingId,
            filmId: proposal.filmId,
            filmTitle: proposal.filmTitle,
            startsAt: proposal.startsAt,
            screenId: proposal.screenId,
            price: proposal.price,
            seats: proposal.seats
        };
        trySession(() => sessionStorage.setItem(CHAT_DRAFT_KEY, JSON.stringify(draft)));
        window.location.href = "/details.html";
    });
    cancel.addEventListener("click", () => {
        card.classList.add("dismissed");
        book.disabled = true;
        cancel.disabled = true;
    });

    chat.parts.log.appendChild(card);
    scrollChat();
}

// ---------- the admin cards (card 510) ----------

function whenText(starts_at, screen_id) {
    const starts = new Date(starts_at);
    return starts.toLocaleString("en-GB", { weekday: "short", day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" }) +
        "  Screen " + screen_id;
}

// one card for both kinds: what changes, then Confirm or Not now. nothing is saved before Confirm
function addAdminCard(kicker, title, when, lines, url, body) {
    const card = makeElement("div", "chat-proposal admin");
    card.appendChild(makeElement("p", "chat-proposal-kicker", kicker));
    card.appendChild(makeElement("h3", "chat-proposal-film", title));
    card.appendChild(makeElement("p", "chat-proposal-when", when));
    lines.forEach((line) => {
        const row = makeElement("div", "chat-proposal-total");
        row.appendChild(makeElement("span", "", line[0]));
        row.appendChild(makeElement("strong", "", line[1]));
        card.appendChild(row);
    });

    const actions = makeElement("div", "chat-proposal-actions");
    const confirm = makeElement("button", "button chat-book", "Confirm");
    confirm.type = "button";
    const cancel = makeElement("button", "button quiet", "Not now");
    cancel.type = "button";
    actions.appendChild(confirm);
    actions.appendChild(cancel);
    card.appendChild(actions);
    const note = makeElement("p", "chat-proposal-small", "Nothing changes until you press Confirm.");
    card.appendChild(note);

    confirm.addEventListener("click", async () => {
        confirm.disabled = true;
        cancel.disabled = true;
        let status = 0;
        let answer = {};
        try {
            const response = await fetch(url, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(body)
            });
            status = response.status;
            answer = await response.json();
        } catch (error) {
            status = 0;
        }
        if (status === 200) {
            card.classList.add("done");
            note.textContent = answer.message || "Saved.";
            return;
        }
        note.textContent = answer.message || "That could not be saved. Try again from the admin page.";
        confirm.disabled = false;
        cancel.disabled = false;
    });
    cancel.addEventListener("click", () => {
        card.classList.add("dismissed");
        confirm.disabled = true;
        cancel.disabled = true;
    });

    chat.parts.log.appendChild(card);
    scrollChat();
}

function addShowingCard(proposal) {
    addAdminCard("New showing", proposal.filmTitle, whenText(proposal.startsAt, proposal.screenId),
        [["Price", moneyText(proposal.price)]], "/api/agent/confirm-showing",
        { filmId: proposal.filmId, screenId: proposal.screenId, startsAt: proposal.startsAt, price: proposal.price });
}

function addPriceCard(proposal) {
    addAdminCard("New price", proposal.filmTitle, whenText(proposal.startsAt, proposal.screenId),
        [["Now", moneyText(proposal.oldPrice)], ["New", moneyText(proposal.newPrice)]], "/api/agent/confirm-price",
        { showingId: proposal.showingId, price: proposal.newPrice });
}

// ---------- talking to the api ----------

async function startChat() {
    let answer = null;
    try {
        const response = await fetch("/api/agent/starters?page=" + encodeURIComponent(chat.page));
        answer = response.ok ? await response.json() : null;
    } catch (error) {
        answer = null;
    }
    if (!answer) {
        addBubble("bot note", "The assistant could not be reached. Try again in a moment.");
        return;
    }

    chat.mode = answer.mode || "guest";
    chat.parts.panel.dataset.mode = chat.mode;
    if (!answer.enabled) {
        showOffline();
        return;
    }
    chat.parts.mode_line.textContent =
        chat.mode === "admin" ? "Admin mode" : chat.mode === "staff" ? "Front desk mode" : chat.mode === "member" ? "Member" : "Guest";
    if (!restoreLog()) {
        addBubble("bot", chatWelcome(chat.mode), false);
    }
    showReplies(answer.starters);
}

async function askChat(raw_text) {
    const text = (raw_text || "").trim();
    if (chat.busy || !chat.enabled || !text) {
        return;
    }
    if (text.length > CHAT_MAX_LETTERS) {
        addBubble("bot note", "Please keep your question under 500 characters.");
        return;
    }

    chat.parts.input.value = "";
    growInput();
    addBubble("me", text);
    showReplies([]);
    setBusy(true);
    const typing = addTyping();

    const birth = trySession(() => sessionStorage.getItem(CHAT_BIRTH_KEY)) || "";
    let answer = null;
    let status = 0;
    try {
        const response = await fetch("/api/agent/chat", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ message: text, page: chat.page, birth: birth, filmId: chatFilmId() })
        });
        status = response.status;
        answer = await response.json();
    } catch (error) {
        answer = null;
    }

    typing.remove();
    setBusy(false);

    if (!answer) {
        addBubble("bot note", "The cinema could not be reached. Check your connection and try again.");
        showReplies([text]);
        return;
    }
    if (status === 400) {
        addBubble("bot note", answer.message ? answer.message.charAt(0).toUpperCase() + answer.message.slice(1) + "." : "That question could not be read.");
        return;
    }
    if (answer.offline) {
        showOffline(answer.text);
        return;
    }

    addBubble("bot", answer.text);
    if (answer.proposal) {
        addProposal(answer.proposal);
    }
    if (answer.showingProposal) {
        addShowingCard(answer.showingProposal);
    }
    if (answer.priceProposal) {
        addPriceCard(answer.priceProposal);
    }
    if (answer.page) {
        moveToPage(answer.page);
        return;
    }
    showReplies(answer.replies);
    chat.parts.input.focus();
}

document.addEventListener("DOMContentLoaded", () => {
    chat.page = chatPageName();
    if (chat.page === "" || chat.page === "index") {
        return;
    }
    buildChat();
    if (trySession(() => sessionStorage.getItem(CHAT_OPEN_KEY)) === "1") {
        openChat();
    }
});
