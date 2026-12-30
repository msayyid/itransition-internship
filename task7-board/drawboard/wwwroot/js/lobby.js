// the lobby: nickname, board list, new board

const NICK_KEY = "drawboard.nickname";   // the name of our slot in the browser's localStorage

// elements we use
const nickDisplay = document.getElementById("nickDisplay");
const nickInput = document.getElementById("nickInput");
const nickError = document.getElementById("nickError");
const messageBox = document.getElementById("message");
const grid = document.getElementById("boardGrid");
const emptyState = document.getElementById("emptyState");
const cardTemplate = document.getElementById("boardCardTemplate");

// Bootstrap's dialog; "static" = it can't be closed by clicking outside (we need a name first)
const nickModal = new bootstrap.Modal(document.getElementById("nickModal"), { backdrop: "static", keyboard: false });

// set by the board page when it sent us here: "/?next=/boards/3f2a..."
const next = new URLSearchParams(location.search).get("next");




function getNickname() {
    return localStorage.getItem(NICK_KEY);    // null if never chosen in this browser
}

function showMessage(text, type = "danger") {
    messageBox.textContent = text;            // textContent = plain text, never treated as HTML
    messageBox.className = `alert alert-${type}`;
}

// nickname

function askNickname() {
    nickInput.value = getNickname() ?? "";
    nickError.textContent = "";
    if (next) {
        // explain why they're here instead of on the board they opened
        document.getElementById("nickReason").textContent =
            "Pick a nickname to join the board. Others will see it; no account needed.";
    }
    nickModal.show();
}

document.getElementById("nickForm").addEventListener("submit", event => {
    event.preventDefault();                   // stop the browser's own submit (it would reload the page)
    const nick = nickInput.value.trim();
    if (nick.length === 0 || nick.length > 30) {
        nickError.textContent = "Enter 1–30 characters.";
        return;
    }
    localStorage.setItem(NICK_KEY, nick);     // remembered in THIS browser, even after closing it
    nickModal.hide();
    nickDisplay.textContent = nick;

    // only ever go back to one of OUR board pages, never to an outside address
    if (next && next.startsWith("/boards/")) {
        location.href = next;
    }
});

document.getElementById("nickChange").addEventListener("click", askNickname);

// the board list 

async function loadBoards() {
    const response = await fetch("/api/boards");
    if (!response.ok) {
        showMessage("Couldn't load the boards. Please refresh the page.");
        return;
    }
    const boards = await response.json();     // an array: [{ id, name, createdBy, createdAt, updatedAt }, ...]

    grid.replaceChildren();                   // remove any old cards
    emptyState.classList.toggle("d-none", boards.length > 0);   // hide the "no boards" text if there are some

    for (const board of boards) {
        const card = cardTemplate.content.cloneNode(true);       // a fresh copy of the blueprint
        card.querySelector(".board-link").href = `/boards/${board.id}`;
        card.querySelector(".board-name").textContent = board.name;
        card.querySelector(".board-author").textContent = board.createdBy;
        card.querySelector(".board-updated").textContent = new Date(board.updatedAt).toLocaleString();
        grid.append(card);
    }
}

// new board

document.getElementById("newBoardForm").addEventListener("submit", async event => {
    event.preventDefault();
    const name = document.getElementById("newBoardName").value.trim();
    if (name.length === 0) {
        showMessage("Give the board a name first.", "warning");
        return;
    }

    // exactly what your curl test sent: POST + JSON header + JSON body
    const response = await fetch("/api/boards", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ name: name, createdBy: getNickname() })
    });

    if (!response.ok) {
        const problem = await response.json().catch(() => ({}));  // our { error: "..." }, or {} if none
        showMessage(problem.error ?? "Couldn't create the board.");
        return;
    }

    const board = await response.json();
    location.href = `/boards/${board.id}`;    // open the new board straight away
});

// start

loadBoards();                                 // the list loads even while the dialog is open
const nick = getNickname();
if (!nick) {
    askNickname();                            // first visit: ask
} else if (next && next.startsWith("/boards/")) {
    location.href = next;                     // already have a name: go straight back to the board
} else {
    nickDisplay.textContent = nick;
}