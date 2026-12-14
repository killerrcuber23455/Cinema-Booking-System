// the ticket after a booking (card 451) (owner: divyesh)
// it links to the find page with the reference filled in (card 452)
// it shows exactly what the controller answered to the booking, kept in this tab by the details page

const TICKET_KEY = "last_ticket";

const POSTER_ART = [
    "radial-gradient(circle at 72% 30%,#ffd9a0 0 4%,rgba(255,170,90,.35) 10%,transparent 30%),linear-gradient(175deg,#3b2468,#120d29 70%)",
    "radial-gradient(ellipse at 30% 100%,rgba(255,80,60,.45),transparent 55%),linear-gradient(175deg,#2a0a10,#0c0306)",
    "radial-gradient(circle at 50% 35%,#e8f0ff 0 2%,rgba(180,200,255,.3) 7%,transparent 24%),linear-gradient(180deg,#0a1530,#02040a)",
    "linear-gradient(180deg,transparent 58%,#06110c 59%),linear-gradient(180deg,#3d6b5a,#132a22)",
    "radial-gradient(circle at 60% 70%,rgba(255,160,60,.55),transparent 38%),linear-gradient(170deg,#4a2410,#120602)",
    "linear-gradient(180deg,transparent 62%,#05050f 63%),radial-gradient(circle at 25% 25%,#c9b8ff 0 3%,transparent 12%),linear-gradient(180deg,#2b2b6a,#0a0a1c)"
];

function money(amount) {
    return "Rs " + Number(amount).toLocaleString("en-GB", { minimumFractionDigits: 0, maximumFractionDigits: 2 });
}

function readTicket() {
    try {
        const text = sessionStorage.getItem(TICKET_KEY);
        return text ? JSON.parse(text) : null;
    } catch (error) {
        return null;
    }
}

function drawTicket(ticket) {
    const date = new Date(ticket.startsAt);
    document.title = "Booked: " + ticket.filmTitle + " · Île Cinema";
    document.getElementById("ticket-film").textContent = ticket.filmTitle;
    document.getElementById("ticket-where").textContent = "Île Cinema, Screen " + ticket.screenId + ", for " + ticket.name;
    document.getElementById("ticket-when").textContent = date.toLocaleDateString("en-GB", { weekday: "short", day: "numeric", month: "short" })
        + ", " + date.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" });
    document.getElementById("ticket-seats").textContent = ticket.seats.join(", ");
    document.getElementById("ticket-total").textContent = money(ticket.total);
    document.getElementById("ticket-reference").textContent = ticket.reference;
    // the find page opens with this reference already typed in (card 452)
    document.getElementById("ticket-manage").href = "/bookings.html?reference=" + encodeURIComponent(ticket.reference);
    document.getElementById("ticket-art").style.background = posterBackground(ticket.posterFile, POSTER_ART[ticket.filmId % POSTER_ART.length]);

    // a guest earns no points, so the box is only shown when there are some
    if (ticket.pointsEarned > 0) {
        document.getElementById("ticket-points").textContent = "+" + ticket.pointsEarned;
    } else {
        document.getElementById("ticket-points-box").hidden = true;
    }
}

function drawNoTicket() {
    document.getElementById("ticket-title").textContent = "No booking in this tab";
    document.getElementById("ticket-lead").textContent = "The ticket shows here straight after a booking. Pick a film to make one.";
    document.getElementById("ticket").hidden = true;
    document.getElementById("printer").hidden = true;
}

async function start() {
    let user = null;
    try {
        const me = await (await fetch("/api/account/me")).json();
        user = me.signedIn ? me : null;
    } catch (error) {
        user = null;
    }
    // the header is drawn after the booking, so a member sees their new points straight away
    drawHeader("films", user);

    const ticket = readTicket();
    if (ticket === null || !ticket.reference) {
        drawNoTicket();
        return;
    }
    drawTicket(ticket);
}

start();
