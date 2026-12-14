// the details step of a booking (card 451): who is booking, the price, then confirm (owner: divyesh)
// the seats come from the seat page in this tab. every number on this page comes from the controller:
// the total, the tier discount and the points are worked out in C#, never here

const DRAFT_KEY = "booking_draft";
const TICKET_KEY = "last_ticket";
const GUEST_DOB_KEY = "guest_date_of_birth";

let draft = null;
let signed_in = null;
let is_sending = false;
// card 330: the points the member chose to use, the controller works out what they take off
let points_to_use = 0;

// ---------- words ----------

function whenText(starts_at) {
    const date = new Date(starts_at);
    return date.toLocaleDateString("en-GB", { weekday: "short", day: "numeric", month: "short" })
        + ", " + date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
}

function money(amount) {
    return "Rs " + Number(amount).toLocaleString("en-GB", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

// ---------- the stored values in this tab ----------

function readStored(key) {
    try {
        return sessionStorage.getItem(key);
    } catch (error) {
        return null;
    }
}

function readDraft() {
    const text = readStored(DRAFT_KEY);
    if (!text) {
        return null;
    }
    try {
        const value = JSON.parse(text);
        return value && Array.isArray(value.seats) && value.seats.length > 0 ? value : null;
    } catch (error) {
        return null;
    }
}

function storedBirth() {
    return readStored(GUEST_DOB_KEY) || "";
}

// ---------- the error box ----------

function showError(text, is_age_lock) {
    document.getElementById("details-error-text").textContent = text;
    document.getElementById("details-error-link").hidden = !is_age_lock;
    const box = document.getElementById("details-error");
    // hiding then showing again replays the shake, so a second refusal is noticed too
    box.hidden = true;
    void box.offsetWidth;
    box.hidden = false;
}

function hideError() {
    document.getElementById("details-error").hidden = true;
}

function isAgeLock(text) {
    return typeof text === "string" && text.indexOf("you must be") !== -1;
}

// ---------- member or guest ----------

function setBookingAs(as_member) {
    document.getElementById("as-member").setAttribute("aria-checked", as_member ? "true" : "false");
    document.getElementById("as-guest").setAttribute("aria-checked", as_member ? "false" : "true");

    const member_ready = as_member && signed_in !== null;
    document.getElementById("member-card").hidden = !member_ready;
    document.getElementById("member-sign-in").hidden = !(as_member && signed_in === null);
    document.getElementById("guest-boxes").hidden = as_member;
    document.getElementById("confirm-booking").disabled = as_member && !member_ready;
    hideError();
}

// ---------- the summary, from the controller ----------

function drawSummaryHead() {
    document.title = draft.filmTitle + ", your details · Île Cinema";
    document.getElementById("summary-film").textContent = draft.filmTitle;
    document.getElementById("summary-when").textContent = whenText(draft.startsAt) + ", Screen " + draft.screenId;
    document.getElementById("details-back").href = "/seats.html?showing=" + encodeURIComponent(draft.showingId);
}

function drawQuote(quote) {
    document.getElementById("summary-seats").textContent = (quote.seatCount === 1 ? "Seat " : "Seats ") + quote.seats.join(", ");
    document.getElementById("summary-ticket-total").textContent = money(quote.ticketTotal);

    const discount_row = document.getElementById("summary-discount-row");
    if (quote.discountPercent > 0) {
        document.getElementById("summary-discount-label").textContent = quote.tier + " member, " + quote.discountPercent + "% off";
        document.getElementById("summary-discount").textContent = "−" + money(quote.ticketTotal - quote.afterTier);
        discount_row.hidden = false;
    } else {
        discount_row.hidden = true;
    }

    document.getElementById("birth-hint").textContent = quote.ageRating > 0
        ? "This film is rated " + quote.ageRating + ". You must be " + quote.ageRating + " or older to book it."
        : "This film is for all ages.";

    drawPoints(quote);
    document.getElementById("summary-total").textContent = money(quote.total);
    document.getElementById("summary-points").textContent = quote.viewer === "member"
        ? "You earn " + quote.pointsEarned + " points with this booking."
        : "Members earn points on every booking.";
}

// card 330: a member with 100 points or more picks how many to use, 100 points take Rs 50 off
function drawPoints(quote) {
    const use_row = document.getElementById("summary-use-row");
    const picker = document.getElementById("points-to-use");
    const can_use = quote.viewer === "member" && quote.maxPointsToUse > 0;
    use_row.hidden = !can_use;
    if (can_use) {
        picker.textContent = "";
        const none = makeOption(0, "None (" + quote.pointsBalance.toLocaleString("en-GB") + " points)");
        picker.appendChild(none);
        for (let points = 100; points <= quote.maxPointsToUse; points += 100) {
            picker.appendChild(makeOption(points, points + " points, " + money(points / 2) + " off"));
        }
        picker.value = String(quote.pointsToUse);
    }

    const points_row = document.getElementById("summary-points-row");
    if (quote.pointsDiscount > 0) {
        document.getElementById("summary-points-label").textContent = quote.pointsToUse + " points used";
        document.getElementById("summary-points-discount").textContent = "−" + money(quote.pointsDiscount);
        points_row.hidden = false;
    } else {
        points_row.hidden = true;
    }
}

function makeOption(value, text) {
    const option = document.createElement("option");
    option.value = String(value);
    option.textContent = text;
    return option;
}

function quoteAddress() {
    let address = "/api/bookings/quote?showing=" + encodeURIComponent(draft.showingId)
        + "&seats=" + encodeURIComponent(draft.seats.join(","));
    const birth = signed_in === null ? (document.getElementById("guest-birth").value || storedBirth()) : "";
    if (birth) {
        address += "&birth=" + encodeURIComponent(birth);
    }
    if (signed_in !== null && points_to_use > 0) {
        address += "&points=" + encodeURIComponent(points_to_use);
    }
    return address;
}

async function loadQuote() {
    try {
        const response = await fetch(quoteAddress());
        const answer = await response.json().catch(() => ({}));
        if (!response.ok) {
            showError(answer.message || "This showing is not available any more.", isAgeLock(answer.message));
            document.getElementById("confirm-booking").disabled = true;
            return;
        }
        hideError();
        drawQuote(answer);
        const as_member = document.getElementById("as-member").getAttribute("aria-checked") === "true";
        document.getElementById("confirm-booking").disabled = as_member && signed_in === null;
    } catch (error) {
        showError("The cinema could not be reached. Check the connection and try again.", false);
    }
}

// ---------- the booking ----------

function bookingForm() {
    if (signed_in !== null) {
        return { showingId: draft.showingId, seats: draft.seats, pointsToUse: points_to_use };
    }
    return {
        showingId: draft.showingId,
        seats: draft.seats,
        guestName: document.getElementById("guest-name").value.trim(),
        guestEmail: document.getElementById("guest-email").value.trim(),
        guestPhone: document.getElementById("guest-phone").value.trim(),
        birth: document.getElementById("guest-birth").value || storedBirth()
    };
}

// only checks that the boxes are filled, the real rules are in C#
function emptyBoxName() {
    if (signed_in !== null) {
        return "";
    }
    const boxes = [["guest-name", "your name"], ["guest-email", "your email"], ["guest-phone", "your phone number"]];
    for (const [id, words] of boxes) {
        if (document.getElementById(id).value.trim() === "") {
            document.getElementById(id).focus();
            return words;
        }
    }
    return "";
}

async function confirmBooking(event) {
    event.preventDefault();
    if (is_sending) {
        return;
    }
    const missing = emptyBoxName();
    if (missing) {
        showError("Please fill in " + missing + ".", false);
        return;
    }

    const button = document.getElementById("confirm-booking");
    is_sending = true;
    button.disabled = true;
    button.textContent = "Booking…";
    try {
        const response = await fetch("/api/bookings", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(bookingForm())
        });
        const answer = await response.json().catch(() => ({}));
        if (!response.ok) {
            showError(answer.message || "The booking could not be made. Please try again.", isAgeLock(answer.message));
            return;
        }
        try {
            sessionStorage.setItem(TICKET_KEY, JSON.stringify(answer));
            sessionStorage.removeItem(DRAFT_KEY);
        } catch (error) {
            // the booking is made even if the browser will not keep it, so show the reference here
            showError("Booked. Your reference is " + answer.reference + ". Write it down.", false);
            return;
        }
        window.location.href = "/ticket.html";
    } catch (error) {
        showError("The cinema could not be reached. Check the connection and try again.", false);
    } finally {
        is_sending = false;
        button.disabled = false;
        button.textContent = "Confirm booking";
    }
}

// ---------- start ----------

async function loadUser() {
    try {
        const response = await fetch("/api/account/me");
        const me = await response.json();
        signed_in = me.signedIn ? me : null;
    } catch (error) {
        signed_in = null;
    }
    drawHeader("films", signed_in);
}

function drawMember() {
    if (signed_in === null) {
        return;
    }
    document.getElementById("member-name").textContent = signed_in.name;
    document.getElementById("member-email").textContent = signed_in.role === "Customer" ? "Booking with your member account" : "Booking at the counter";
    document.getElementById("member-tier").textContent = typeof signed_in.points === "number" && signed_in.role === "Customer"
        ? signed_in.points.toLocaleString("en-GB") + " points" : "";
}

async function start() {
    await loadUser();

    draft = readDraft();
    if (draft === null) {
        document.getElementById("summary-film").textContent = "No seats chosen";
        showError("There are no seats to book in this tab. Pick a film and its seats first.", false);
        document.getElementById("details-error-link").textContent = "See what's on";
        document.getElementById("details-error-link").hidden = false;
        return;
    }

    drawSummaryHead();
    drawMember();

    // a signed in customer books as a member, staff book for a guest at the counter
    const is_customer = signed_in !== null && signed_in.role === "Customer";
    if (signed_in !== null && !is_customer) {
        // staff and admin have no member account: no member or guest switch, they type the guest's details
        const note = document.getElementById("counter-note");
        note.textContent = "Booking for a guest at the counter, signed in as " + signed_in.name + " (" + signed_in.role + ").";
        note.hidden = false;
        document.getElementById("booking-as").hidden = true;
        // the server lets staff book any film (they check age at the counter), so the date of birth is not asked
        document.querySelector(".birth-field").hidden = true;
        signed_in = null;
    }
    setBookingAs(is_customer);
    // a signed in member always books on their own account, so the member or guest switch is not shown (card 452)
    if (is_customer) {
        document.getElementById("booking-as").hidden = true;
    }

    const birth_box = document.getElementById("guest-birth");
    birth_box.value = storedBirth();
    birth_box.max = new Date().toISOString().slice(0, 10);
    birth_box.addEventListener("change", () => {
        try {
            sessionStorage.setItem(GUEST_DOB_KEY, birth_box.value);
        } catch (error) {
            // without storage the date is still sent with this booking
        }
        loadQuote();
    });

    document.getElementById("as-member").addEventListener("click", () => setBookingAs(true));
    document.getElementById("as-guest").addEventListener("click", () => setBookingAs(false));
    document.getElementById("member-sign-in-link").href = "/?next=" + encodeURIComponent("/details.html");
    document.getElementById("details-form").addEventListener("submit", confirmBooking);
    document.getElementById("points-to-use").addEventListener("change", (event) => {
        points_to_use = Number(event.target.value) || 0;
        loadQuote();
    });

    enhanceAllSelects();
    await loadQuote();
}

start();
