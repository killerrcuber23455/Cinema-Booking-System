// shared script for every page: draws the top bar with the avatar and its neon ring (owner: divyesh)
// it holds no rules, the pages only show what the api sends back

// makes an element with a class and some text, so user text never goes into the page as raw HTML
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

// the background of a poster box: the real poster picture from /posters when the film has one, with the gradient under it
// so a missing or slow picture still looks right. only a plain file name is used, never a path (card 456)
function posterBackground(poster_file, art) {
    if (typeof poster_file !== "string" || !/^[A-Za-z0-9][A-Za-z0-9._-]*$/.test(poster_file) || poster_file.indexOf("..") !== -1) {
        return art;
    }
    return 'url("/posters/' + encodeURIComponent(poster_file) + '") center / cover no-repeat, ' + art;
}

// the logo with the two neon lights that run round the letters, the same as on the admin desk (card 456)
function makeLogo() {
    const svg_space = "http://www.w3.org/2000/svg";
    const link = makeElement("a", "logo logo-snake");
    link.href = "/";
    link.setAttribute("aria-label", "Île Cinema, home");

    const svg = document.createElementNS(svg_space, "svg");
    svg.setAttribute("viewBox", "0 0 300 100");
    svg.setAttribute("aria-hidden", "true");
    for (const class_name of ["logo-fill", "logo-run red", "logo-run purple"]) {
        const text = document.createElementNS(svg_space, "text");
        text.setAttribute("x", "0");
        text.setAttribute("y", "80");
        text.setAttribute("class", class_name);
        text.textContent = "Île Cinema";
        svg.appendChild(text);
    }
    link.appendChild(svg);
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

    header.appendChild(makeLogo());

    const nav = makeElement("nav", "top-nav");
    nav.setAttribute("aria-label", "Main");

    // a member has a list of bookings, a guest can still find one with its reference (card 452)
    // staff and admin check bookings on the admin desk, so they get neither (BUG-16, card 367)
    const links = [["films", "/films.html", "What's on"]];
    if (!user) {
        links.push(["bookings", "/bookings.html", "Find a booking"]);
    } else if (user.role === "Customer") {
        links.push(["bookings", "/bookings.html", "My bookings"]);
    }
    // staff and admin get the admin page, the api still checks the role on every call (card 453)
    if (user && (user.role === "Staff" || user.role === "Admin")) {
        links.push(["admin", "/admin.html", "Admin"]);
    }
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

    // on a phone the links fold behind a menu button (card 453)
    const toggle = makeMenuToggle();
    toggle.setAttribute("aria-controls", "top-nav");
    nav.id = "top-nav";
    toggle.addEventListener("click", () => {
        const open = !header.classList.contains("open");
        header.classList.toggle("open", open);
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
    });
    header.appendChild(toggle);
    header.appendChild(nav);
}

// ---------- small moving parts shared by the pages (card 453) ----------

const SVG_SPACE = "http://www.w3.org/2000/svg";

function svgElement(tag, attributes) {
    const element = document.createElementNS(SVG_SPACE, tag);
    for (const name of Object.keys(attributes)) {
        element.setAttribute(name, attributes[name]);
    }
    return element;
}

// three lines that turn into a cross when the menu is open
function makeMenuToggle() {
    const button = makeElement("button", "menu-toggle");
    button.type = "button";
    button.setAttribute("aria-label", "Menu");
    button.setAttribute("aria-expanded", "false");
    const svg = svgElement("svg", { viewBox: "0 0 32 32", "aria-hidden": "true" });
    svg.appendChild(svgElement("path", { class: "line line-top-bottom", d: "M27 10 13 10C10.8 10 9 8.2 9 6 9 3.5 10.8 2 13 2 15.2 2 17 3.8 17 6L17 26C17 28.2 18.8 30 21 30 23.2 30 25 28.2 25 26 25 23.8 23.2 22 21 22L7 22" }));
    svg.appendChild(svgElement("path", { class: "line", d: "M7 16 27 16" }));
    button.appendChild(svg);
    return button;
}

// two orbits while something loads
function makeLoader(text) {
    const box = makeElement("div", "orbit-loader");
    box.setAttribute("role", "status");
    const orbit = makeElement("div", "orbit");
    orbit.setAttribute("aria-hidden", "true");
    for (let i = 0; i < 2; i++) {
        const face = makeElement("div", "orbit-face");
        face.appendChild(makeElement("div", "orbit-arm"));
        orbit.appendChild(face);
    }
    box.appendChild(orbit);
    box.appendChild(makeElement("span", "", text || "Loading…"));
    return box;
}

// a slow moon and a few stars when there is nothing to show
function makeEmptyMoon(text) {
    const box = makeElement("div", "empty-moon");
    const sky = makeElement("div", "moon-sky");
    sky.setAttribute("aria-hidden", "true");
    sky.appendChild(makeElement("div", "moon"));
    for (let i = 0; i < 5; i++) {
        sky.appendChild(makeElement("span", "moon-star"));
    }
    box.appendChild(sky);
    box.appendChild(makeElement("p", "", text));
    return box;
}

// the main action keeps its words and only takes the hero look
function makeHero(button) {
    button.classList.add("hero");
}

// every button marked data-hero becomes the lit main action
function lightHeroButtons() {
    for (const button of document.querySelectorAll("[data-hero]")) {
        makeHero(button);
    }
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", lightHeroButtons);
} else {
    lightHeroButtons();
}

// ---------- drop down lists ----------

// windows draws the open list of a <select> in its own colours, which do not fit the page.
// this puts a button and a list in our own style next to the select. the select stays in the page
// and keeps the value, so the label, the tests and the change event all still work.
// arrow keys move, enter or space picks, escape closes, home and end jump to the ends
function enhanceSelect(select) {
    const wrapper = makeElement("div", "pick");
    const button = makeElement("button", "pick-button");
    button.type = "button";
    button.id = select.id + "-pick";
    button.setAttribute("aria-haspopup", "listbox");
    button.setAttribute("aria-expanded", "false");

    const label = document.querySelector('label[for="' + select.id + '"]');
    if (label) {
        if (!label.id) {
            label.id = select.id + "-label";
        }
        button.setAttribute("aria-labelledby", label.id + " " + button.id);
        label.addEventListener("click", (event) => {
            event.preventDefault();
            button.focus();
        });
    }

    const shown = makeElement("span", "pick-text");
    const chevron = makeElement("span", "pick-chevron");
    chevron.setAttribute("aria-hidden", "true");
    button.appendChild(shown);
    button.appendChild(chevron);

    const list = makeElement("ul", "pick-list");
    list.id = select.id + "-list";
    list.setAttribute("role", "listbox");
    list.tabIndex = -1;
    list.hidden = true;
    if (label) {
        list.setAttribute("aria-labelledby", label.id);
    }

    let active = 0;

    function items() {
        return list.querySelectorAll("li");
    }

    function showActive() {
        const all = items();
        for (let i = 0; i < all.length; i++) {
            all[i].classList.toggle("active", i === active);
        }
        if (all[active]) {
            list.setAttribute("aria-activedescendant", all[active].id);
            all[active].scrollIntoView({ block: "nearest" });
        }
    }

    function build() {
        list.textContent = "";
        for (let i = 0; i < select.options.length; i++) {
            const option = select.options[i];
            const item = makeElement("li", "pick-option", option.textContent);
            item.id = select.id + "-option-" + i;
            item.setAttribute("role", "option");
            item.setAttribute("aria-selected", i === select.selectedIndex ? "true" : "false");
            item.addEventListener("click", () => choose(i));
            item.addEventListener("mousemove", () => {
                if (active !== i) {
                    active = i;
                    showActive();
                }
            });
            list.appendChild(item);
        }
        const picked = select.options[select.selectedIndex];
        shown.textContent = picked ? picked.textContent : "";
    }

    function open() {
        build();
        active = Math.max(select.selectedIndex, 0);
        list.hidden = false;
        wrapper.classList.add("open");
        button.setAttribute("aria-expanded", "true");
        showActive();
    }

    function close() {
        list.hidden = true;
        wrapper.classList.remove("open");
        button.setAttribute("aria-expanded", "false");
    }

    function choose(index) {
        const changed = index !== select.selectedIndex;
        select.selectedIndex = index;
        build();
        close();
        button.focus();
        if (changed) {
            select.dispatchEvent(new Event("change", { bubbles: true }));
        }
    }

    button.addEventListener("click", () => {
        if (list.hidden) {
            open();
        } else {
            close();
        }
    });

    button.addEventListener("keydown", (event) => {
        const last = select.options.length - 1;
        if (list.hidden) {
            if (event.key === "ArrowDown" || event.key === "ArrowUp") {
                event.preventDefault();
                open();
            }
            return;
        }
        if (event.key === "ArrowDown") { event.preventDefault(); active = Math.min(active + 1, last); showActive(); }
        else if (event.key === "ArrowUp") { event.preventDefault(); active = Math.max(active - 1, 0); showActive(); }
        else if (event.key === "Home") { event.preventDefault(); active = 0; showActive(); }
        else if (event.key === "End") { event.preventDefault(); active = last; showActive(); }
        else if (event.key === "Enter" || event.key === " ") { event.preventDefault(); choose(active); }
        else if (event.key === "Escape" || event.key === "Tab") { close(); }
    });

    // a click anywhere else closes the list
    document.addEventListener("click", (event) => {
        if (!wrapper.contains(event.target)) {
            close();
        }
    });

    // the page may add options later (the genres come from the api), or change the value itself
    new MutationObserver(build).observe(select, { childList: true });
    select.addEventListener("change", build);

    // the real select stays for the value, hidden from the eye and from the tab key
    select.classList.add("pick-source");
    select.tabIndex = -1;
    select.setAttribute("aria-hidden", "true");
    select.parentNode.insertBefore(wrapper, select.nextSibling);
    wrapper.appendChild(button);
    wrapper.appendChild(list);
    build();
}

// every <select> on the page gets the drop down in our style
function enhanceAllSelects() {
    for (const select of document.querySelectorAll("select")) {
        enhanceSelect(select);
    }
}

// ---------- the starfield behind the page ----------

// a slow field of stars that drifts upwards, in our colours: mostly soft white, a few purple and wine red.
// a page asks for it with <body class="starry">. three layers move at different speeds so it looks deep.
// each layer is one small element whose box-shadow draws all its stars, so it costs almost nothing.
// it never flashes, it sits behind everything, and the reduced motion rule in site.css stops it
const STAR_FIELD_SIZE = 2000;
const STAR_LAYERS = [
    { count: 220, size: 1, seconds: 120 },
    { count: 70, size: 2, seconds: 200 },
    { count: 28, size: 3, seconds: 300 }
];
const STAR_COLOURS = ["#ffffff", "#ffffff", "#ffffff", "#ffffff", "#CFC3F5", "#8E72D8", "#C9364E", "#E0566E"];

function starShadows(count) {
    const stars = [];
    for (let i = 0; i < count; i++) {
        const x = Math.floor(Math.random() * STAR_FIELD_SIZE);
        const y = Math.floor(Math.random() * STAR_FIELD_SIZE);
        const colour = STAR_COLOURS[Math.floor(Math.random() * STAR_COLOURS.length)];
        stars.push(x + "px " + y + "px " + colour);
    }
    return stars.join(",");
}

function addStarfield() {
    if (!document.body.classList.contains("starry") || document.querySelector(".starfield")) {
        return;
    }
    const field = makeElement("div", "starfield");
    field.setAttribute("aria-hidden", "true");
    for (const layer of STAR_LAYERS) {
        const stars = makeElement("div", "star-layer");
        stars.style.width = layer.size + "px";
        stars.style.height = layer.size + "px";
        stars.style.setProperty("--stars", starShadows(layer.count));
        stars.style.animationDuration = layer.seconds + "s";
        field.appendChild(stars);
    }
    document.body.prepend(field);
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", addStarfield);
} else {
    addStarfield();
}

// the chat, the booking draft and the last ticket are kept in the tab, so a new person on this browser must start with none of them
// (card 523 kept the chat per tab, but sign in and sign out never cleared it, so member b saw member a's chat and ticket)
function forgetChat() {
    for (const key of ["chat_log", "chat_open", "booking_draft", "guest_date_of_birth", "last_ticket"]) {
        try {
            sessionStorage.removeItem(key);
        } catch (error) {
            // a browser that blocks storage has nothing kept to forget
        }
    }
}
