// shared script for every page: draws the top bar with the avatar and its neon ring (owner: divyesh)
// it holds no rules, the pages only show what the api sends back

// makes an element with a class and some text, so we never put user text into innerHTML
function makeElement(tag, class_name, text) {
    const element = document.createElement(tag);
    if (class_name) {
        element.className = class_name;
    }
    if (text) {
        element.textContent = text;
    }
    return element;
}

// first letters of the first two words of a name, for the avatar
function initialsOf(name) {
    const words = name.trim().split(" ");
    let initials = "";
    for (let i = 0; i < words.length && initials.length < 2; i++) {
        if (words[i].length > 0) {
            initials += words[i][0].toUpperCase();
        }
    }
    return initials;
}

// the round avatar with the slow neon ring, it opens the account page
function makeAvatar(name, is_staff) {
    const link = makeElement("a", is_staff ? "avatar staff" : "avatar");
    link.href = "/account.html";
    link.setAttribute("aria-label", "Account menu");

    const svg_space = "http://www.w3.org/2000/svg";
    const ring = document.createElementNS(svg_space, "svg");
    ring.setAttribute("class", "avatar-ring");
    ring.setAttribute("viewBox", "0 0 52 52");
    ring.setAttribute("aria-hidden", "true");

    const base = document.createElementNS(svg_space, "circle");
    const light = document.createElementNS(svg_space, "circle");
    for (const circle of [base, light]) {
        circle.setAttribute("cx", "26");
        circle.setAttribute("cy", "26");
        circle.setAttribute("r", "24");
    }
    base.setAttribute("class", "base");
    light.setAttribute("class", "light");
    light.setAttribute("pathLength", "1000");

    ring.appendChild(base);
    ring.appendChild(light);
    link.appendChild(ring);
    link.appendChild(makeElement("span", "avatar-text", initialsOf(name)));
    return link;
}

// draws the top bar into <header id="top-bar">
// current is the page name ("films", "bookings"), user is null for a visitor who has not signed in
function drawHeader(current, user) {
    const header = document.getElementById("top-bar");
    if (!header) {
        return;
    }
    header.className = "top-bar";
    header.textContent = "";

    const logo = makeElement("a", "logo", "Île Cinema");
    logo.href = "/";
    header.appendChild(logo);

    const nav = makeElement("nav", "top-nav");
    nav.setAttribute("aria-label", "Main");

    const links = [["films", "/films.html", "What's on"], ["bookings", "/bookings.html", "My bookings"]];
    for (const [key, href, label] of links) {
        const link = makeElement("a", "", label);
        link.href = href;
        if (key === current) {
            link.setAttribute("aria-current", "page");
        }
        nav.appendChild(link);
    }

    if (user) {
        if (user.role === "Customer" && typeof user.points === "number") {
            nav.appendChild(makeElement("span", "points-chip", user.points.toLocaleString("en-GB") + " points"));
        }
        nav.appendChild(makeAvatar(user.name, user.role === "Staff" || user.role === "Admin"));
    } else {
        const sign_in = makeElement("a", "button", "Sign in");
        sign_in.href = "/";
        nav.appendChild(sign_in);
    }

    header.appendChild(nav);
}
