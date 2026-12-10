// my bookings and finding a booking (card 452) (owner: divyesh)
// the list, the find and the cancel all come from the controller, the page only shows the answers

function money(amount) {
    return "Rs " + Number(amount).toLocaleString("en-GB", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

function whenText(starts_at) {
    const date = new Date(starts_at);
    return date.toLocaleDateString("en-GB", { weekday: "short", day: "numeric", month: "short" })
        + ", " + date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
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
        // the controller's messages start with a small letter, the page shows them as sentences
        const text = body && body.message ? body.message : fallback;
        return text.charAt(0).toUpperCase() + text.slice(1) + (text.endsWith(".") ? "" : ".");
    } catch (error) {
        return fallback;
    }
}

// one booking as a row: film, when, seats, total, status, and a cancel button when the controller allows it
// email is only sent by a guest who found the booking, a member's own booking needs none
function makeBookingRow(booking, email) {
    const row = makeElement("li", "booking-row");
    if (booking.status !== "Confirmed") {
        row.classList.add("cancelled");
    }

    const main = makeElement("div", "booking-row-main");
    main.appendChild(makeElement("h3", "booking-row-film", booking.filmTitle || "Film"));
    main.appendChild(makeElement("p", "booking-row-when", whenText(booking.startsAt) + ", Screen " + booking.screenId));

    const facts = makeElement("p", "booking-row-facts");
    facts.appendChild(makeElement("span", "", "Seats " + booking.seats.join(", ")));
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
        cancel.addEventListener("click", function () {
            cancelBooking(booking, email, cancel);
        });
        side.appendChild(cancel);
    }
    row.appendChild(side);
    return row;
}

async function cancelBooking(booking, email, button) {
    if (!window.confirm("Cancel booking " + booking.reference + "? The seats go back on sale.")) {
        return;
    }
    button.disabled = true;
    hideMessage();

    let response;
    try {
        response = await fetch("/api/bookings/" + encodeURIComponent(booking.reference) + "/cancel", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ email: email })
        });
    } catch (error) {
        showMessage("The cinema could not be reached, please try again.", false);
        button.disabled = false;
        return;
    }

    if (!response.ok) {
        showMessage(await messageFrom(response, "The booking could not be cancelled."), false);
        button.disabled = false;
        return;
    }

    const cancelled = await response.json();
    showMessage("Booking " + cancelled.reference + " is cancelled.", true);
    // the row is drawn again from the controller's answer, so it shows the new status
    const row = button.closest("li");
    row.replaceWith(makeBookingRow(cancelled, email));
}

async function loadMyBookings() {
    let response;
    try {
        response = await fetch("/api/bookings/mine");
    } catch (error) {
        showMessage("Your bookings could not be loaded, please try again.", false);
        return;
    }
    if (!response.ok) {
        showMessage(await messageFrom(response, "Your bookings could not be loaded."), false);
        return;
    }

    const bookings = await response.json();
    const list = document.getElementById("my-bookings");
    list.textContent = "";
    for (const booking of bookings) {
        list.appendChild(makeBookingRow(booking, ""));
    }
    list.hidden = bookings.length === 0;
    document.getElementById("no-bookings").hidden = bookings.length !== 0;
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
        showMessage(await messageFrom(response, "No booking found with this reference."), false);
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
    document.getElementById("find-form").addEventListener("submit", findBooking);

    // the ticket page links here with the reference filled in
    const reference = new URLSearchParams(window.location.search).get("reference");
    if (reference) {
        document.getElementById("find-reference").value = reference;
    }

    if (user) {
        loadMyBookings();
    } else {
        document.getElementById("bookings-title").textContent = "Find your booking";
        document.getElementById("bookings-lead").textContent = "Sign in to see all your bookings, or find one below.";
    }
}

start();
