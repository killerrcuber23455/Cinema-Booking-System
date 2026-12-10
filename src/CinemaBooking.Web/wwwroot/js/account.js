// the account page: change password and sign out (card 452) (owner: divyesh)
// AuthService checks the password rules, the page only shows its answer

function showMessage(text, good) {
    const box = document.getElementById("account-message");
    box.className = good ? "message good" : "message refused";
    document.getElementById("account-message-badge").textContent = good ? "✓" : "!";
    document.getElementById("account-message-text").textContent = text;
    box.hidden = false;
}

async function changePassword(event) {
    event.preventDefault();
    const current = document.getElementById("current-password");
    const next = document.getElementById("new-password");
    const button = document.getElementById("password-button");
    button.disabled = true;

    let response;
    try {
        response = await fetch("/api/account/password", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ currentPassword: current.value, newPassword: next.value })
        });
    } catch (error) {
        showMessage("The cinema could not be reached, please try again.", false);
        button.disabled = false;
        return;
    }
    button.disabled = false;

    if (response.ok) {
        current.value = "";
        next.value = "";
        showMessage("Your password is changed.", true);
        return;
    }

    let text = "The password could not be changed.";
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
    document.getElementById("account-who").textContent = "Signed in as " + user.name + " (" + user.role + ")";
    document.getElementById("password-form").addEventListener("submit", changePassword);
    document.getElementById("sign-out").addEventListener("click", signOut);
}

start();
