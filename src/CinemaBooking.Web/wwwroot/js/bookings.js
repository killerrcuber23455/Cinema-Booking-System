// my bookings and finding a booking (card 452) (owner: divyesh)
// the list, the find and the cancel all come from the controller, the page only shows the answers.
// a signed in member sees their own list, a visitor sees the find box. cancelling asks inside the row first

function money(amount) {
    return "Rs " + Number(amount).toLocaleString("en-GB", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

function whenText(starts_at) {
    const date = new Date(starts_at);
    return date.toLocaleDateString("en-GB", { weekday: "short", day: "numeric", month: "short" })
        + ", " + date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
}

// "B3", "B3 and B10", "B3, B4 and B10"
function seatsText(seats) {
    if (seats.length <= 1) {
        return seats.join("");
    }
    return seats.slice(0, -1).join(", ") + " and " + seats[seats.length - 1];
}

// the controller's messages start with a small letter, the page shows them as sentences
function asSentence(text) {
    const sentence = text.charAt(0).toUpperCase() + text.slice(1);
    return sentence.endsWith(".") ? sentence : sentence + ".";
}

// shows a message above the list, good is true for a green one
function showMessage(text, good) {
    const box = document.getElementById("bookings-message");
    box.className = good ? "message good" : "message refused";
    document.getElementById("bookings-message-badge").textContent = good ? "✓" : "!";
    document.getElementById("bookings-message-text").textContent = text;
    box.hidden = false;
}

function hideMessage() {
    document.getElementById("bookings-message").hidden = true;
}

// reads the message the controller sent with a refusal, or a plain one if there is none
async function messageFrom(response, fallback) {
    try {
        const body = await response.json();
        return asSentence(body && body.message ? body.message : fallback);
    } catch (error) {
        return asSentence(fallback);
    }
}

// ---------- one booking as a row ----------

// film, when, seats, total, status, and a cancel button when the controller allows it.
// email is only sent by a guest who found the booking, a member's own booking needs none
function makeBookingRow(booking, email) {
    const row = makeElement("li", "booking-row");
    row.dataset.reference = booking.reference;
    if (booking.status !== "Confirmed") {
        row.classList.add("cancelled");
    }

    const main = makeElement("div", "booking-row-main");
    main.appendChild(makeElement("h3", "booking-row-film", booking.filmTitle || "Film"));
    main.appendChild(makeElement("p", "booking-row-when", whenText(booking.startsAt) + ", Screen " + booking.screenId));

    // a cancelled booking gives its seats back, so the controller sends none
    const facts = makeElement("p", "booking-row-facts");
    facts.appendChild(makeElement("span", "",
        booking.seats.length > 0 ? "Seats " + booking.seats.join(", ") : "Seats released"));
    facts.appendChild(makeElement("span", "", money(booking.total)));
    facts.appendChild(makeElement("span", "booking-row-reference", booking.reference));
    main.appendChild(facts);
    row.appendChild(main);

    const side = makeElement("div", "booking-row-side");
    side.appendChild(makeElement("span", "status-chip " + booking.status.toLowerCase(), booking.status));
    if (booking.canCancel) {
        const cancel = makeElement("button", "button quiet", "Cancel booking");
        cancel.type = "button";
        cancel.setAttribute("aria-label", "Cancel booking " + booking.reference);
        cancel.setAttribute("aria-expanded", "false");
        cancel.addEventListener("click", function () {
            askBeforeCancelling(row, booking, email, cancel);
        });
        side.appendChild(cancel);
    }
    row.appendChild(side);
    return row;
}

// ---------- cancelling: the row asks first ----------

// opens a question under the row instead of the browser's own box, which cannot be styled
function askBeforeCancelling(row, booking, email, cancel_button) {
    if (row.querySelector(".cancel-ask")) {
        return;
    }
    hideMessage();
    row.classList.add("asking");
    cancel_button.setAttribute("aria-expanded", "true");
    cancel_button.disabled = true;

    const ask = makeElement("div", "cancel-ask");
    ask.setAttribute("role", "group");
    ask.setAttribute("aria-label", "Cancel booking " + booking.reference);

    const inner = makeElement("div", "cancel-ask-inner");
    const question = makeElement("p", "cancel-ask-text",
        "Cancel " + (booking.filmTitle || "this booking") + ", seats " + seatsText(booking.seats) + "? They go back on sale.");
    inner.appendChild(question);

    const buttons = makeElement("div", "cancel-ask-buttons");
    const keep = makeElement("button", "button quiet", "Keep booking");
    keep.type = "button";
    const yes = makeElement("button", "button", "Yes, cancel");
    yes.type = "button";
    buttons.appendChild(keep);
    buttons.appendChild(yes);
    inner.appendChild(buttons);
    ask.appendChild(inner);
    row.appendChild(ask);

    // the next frame lets the opening slide in instead of jumping
    requestAnimationFrame(function () {
        ask.classList.add("open");
    });
    keep.focus();

    keep.addEventListener("click", function () {
        closeQuestion(row, ask, cancel_button);
    });
    yes.addEventListener("click", function () {
        cancelBooking(row, booking, email, yes, keep);
    });
    ask.addEventListener("keydown", function (event) {
        if (event.key === "Escape") {
            closeQuestion(row, ask, cancel_button);
        }
    });
}

function closeQuestion(row, ask, cancel_button) {
    ask.classList.remove("open");
    row.classList.remove("asking");
    cancel_button.disabled = false;
    cancel_button.setAttribute("aria-expanded", "false");
    cancel_button.focus();
    // the box is taken out once it has slid shut
    setTimeout(function () {
        ask.remove();
    }, 260);
}

async function cancelBooking(row, booking, email, yes_button, keep_button) {
    yes_button.disabled = true;
    keep_button.disabled = true;
    yes_button.textContent = "Cancelling…";

    let response;
    try {
        response = await fetch("/api/bookings/" + encodeURIComponent(booking.reference) + "/cancel", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ email: email })
        });
    } catch (error) {
        response = null;
    }

    if (response === null || !response.ok) {
        const text = response === null
            ? "The cinema could not be reached, please try again."
            : await messageFrom(response, "the booking could not be cancelled");
        showMessage(text, false);
        yes_button.textContent = "Yes, cancel";
        yes_button.disabled = false;
        keep_button.disabled = false;
        return;
    }

    const cancelled = await response.json();
    // one seat "is" back on sale, two or more "are" (card 453)
    const seat_words = booking.seats.length === 1
        ? "Seat " + seatsText(booking.seats) + " is back on sale."
        : "Seats " + seatsText(booking.seats) + " are back on sale.";
    showMessage("Booking " + cancelled.reference + " is cancelled. " + seat_words, true);

    // the row is drawn again from the controller's answer, and settles into its cancelled look
    const new_row = makeBookingRow(cancelled, email);
    new_row.classList.add("just-cancelled");
    row.replaceWith(new_row);

    // the points in the menu change with the cancel, so the header is drawn again (BUG-15, card 367)
    await refreshHeader();
}

async function refreshHeader() {
    try {
        const me = await (await fetch("/api/account/me")).json();
        drawHeader("bookings", me.signedIn ? me : null);
    } catch (error) {
        // the old header stays, the next page shows the new points
    }
}

// ---------- loading ----------

async function loadMyBookings() {
    let response;
    try {
        response = await fetch("/api/bookings/mine");
    } catch (error) {
        showMessage("Your bookings could not be loaded, please try again.", false);
        return;
    }
    if (!response.ok) {
        showMessage(await messageFrom(response, "your bookings could not be loaded"), false);
        return;
    }

    const bookings = await response.json();
    const list = document.getElementById("my-bookings");
    list.textContent = "";
    for (const booking of bookings) {
        list.appendChild(makeBookingRow(booking, ""));
    }
    list.hidden = bookings.length === 0;
    const none = document.getElementById("no-bookings");
    none.hidden = bookings.length !== 0;
    if (bookings.length === 0 && !none.previousElementSibling?.classList.contains("empty-moon")) {
        none.before(makeEmptyMoon("Nothing booked yet."));
    }
}

async function findBooking(event) {
    event.preventDefault();
    hideMessage();
    const reference = document.getElementById("find-reference").value.trim();
    const email = document.getElementById("find-email").value.trim();
    const found = document.getElementById("found-booking");
    found.hidden = true;
    found.textContent = "";

    if (!reference) {
        showMessage("Type the booking reference from your ticket.", false);
        return;
    }

    let response;
    try {
        response = await fetch("/api/bookings/find?reference=" + encodeURIComponent(reference)
            + "&email=" + encodeURIComponent(email));
    } catch (error) {
        showMessage("The cinema could not be reached, please try again.", false);
        return;
    }
    if (!response.ok) {
        showMessage(await messageFrom(response, "no booking found with this reference"), false);
        return;
    }

    found.appendChild(makeBookingRow(await response.json(), email));
    found.hidden = false;
}

async function start() {
    let user = null;
    try {
        const me = await (await fetch("/api/account/me")).json();
        user = me.signedIn ? me : null;
    } catch (error) {
        user = null;
    }
    drawHeader("bookings", user);

    // a member's bookings are all in their list, so the find box is for everyone else (BUG-16, card 367)
    if (user && user.role === "Customer") {
        document.getElementById("find-box").hidden = true;
        loadMyBookings();
        return;
    }

    document.getElementById("bookings-title").textContent = "Find your booking";
    document.getElementById("bookings-lead").textContent = "Booked as a guest? Find it with the reference and email. Members can sign in to see all their bookings.";
    document.getElementById("find-form").addEventListener("submit", findBooking);

    // the ticket page links here with the reference filled in
    const reference = new URLSearchParams(window.location.search).get("reference");
    if (reference) {
        document.getElementById("find-reference").value = reference;
        document.getElementById("find-email").focus();
    }
}

start();
