// the account page: points and tier, details, change password and sign out (card 452) (owner: divyesh)
// AuthService checks the password rules and MemberService holds the points, the page only shows the answers

function showMessage(text, good) {
    const box = document.getElementById("account-message");
    box.className = good ? "message good" : "message refused";
    document.getElementById("account-message-badge").textContent = good ? "✓" : "!";
    document.getElementById("account-message-text").textContent = text;
    box.hidden = false;
}

// counts the points up from 0 once, so the number lands with a little life. someone who asks for
// less motion gets the number straight away
function countUp(element, target) {
    const reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    if (reduce || target <= 0) {
        element.textContent = target.toLocaleString("en-GB");
        return;
    }
    const duration = 900;
    const started = performance.now();
    function step(now) {
        const done = Math.min(1, (now - started) / duration);
        // eases out, fast first and slow at the end
        const eased = 1 - Math.pow(1 - done, 3);
        element.textContent = Math.round(target * eased).toLocaleString("en-GB");
        if (done < 1) {
            requestAnimationFrame(step);
        }
    }
    requestAnimationFrame(step);
}

// the points card is only for a member: staff and admin have no points or tier
function drawPoints(user) {
    const card = document.getElementById("points-card");
    if (user.role !== "Customer" || !user.tier) {
        card.hidden = true;
        return;
    }
    card.hidden = false;
    card.dataset.tier = user.tier;
    document.getElementById("account-tier").textContent = user.tier;
    for (const step of document.querySelectorAll(".tier-ladder li")) {
        if (step.dataset.tier === user.tier) {
            step.setAttribute("aria-current", "step");
        }
    }
    countUp(document.getElementById("account-points"), user.points || 0);
}

function drawDetails(user) {
    document.getElementById("account-name").textContent = user.name;
    document.getElementById("account-email").textContent = user.email || "";
    document.getElementById("account-role").textContent = user.role === "Customer" ? "Member" : user.role;
}

async function changePassword(event) {
    event.preventDefault();
    const current = document.getElementById("current-password");
    const next = document.getElementById("new-password");
    const button = document.getElementById("password-button");
    button.disabled = true;
    button.textContent = "Changing…";

    let response;
    try {
        response = await fetch("/api/account/password", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ currentPassword: current.value, newPassword: next.value })
        });
    } catch (error) {
        response = null;
    }
    button.disabled = false;
    button.textContent = "Change password";

    if (response === null) {
        showMessage("The cinema could not be reached, please try again.", false);
        return;
    }
    if (response.ok) {
        current.value = "";
        next.value = "";
        showMessage("Your password is changed.", true);
        return;
    }

    let text = "the password could not be changed";
    try {
        const body = await response.json();
        if (body && body.message) {
            text = body.message;
        }
    } catch (error) {
        // keep the plain message
    }
    showMessage(text.charAt(0).toUpperCase() + text.slice(1) + ".", false);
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

    // nobody signed in has no account page, the home page has the sign in box
    if (!user) {
        window.location.href = "/";
        return;
    }

    drawHeader("account", user);
    drawPoints(user);
    drawDetails(user);
    document.getElementById("password-form").addEventListener("submit", changePassword);
    document.getElementById("sign-out").addEventListener("click", signOut);
}

start();
