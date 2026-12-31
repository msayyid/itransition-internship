// lobby, the board list

// find the pieces of index.html we need by their ids
const grid = document.getElementById("boardGrid"); // the empty container
const emptyState = document.getElementById("emptyState"); // no boards state
const cardTemplate = document.getElementById("boardCardTemplate"); // blueprint for the card
const messageBox = document.getElementById("message"); // the hidden message

// the nickname
const NICK_KEY = "drawboard.nickname"; 

const nickDisplay = document.getElementById("nickDisplay"); // navbar: where the name is shown
const nickInput = document.getElementById("nickInput"); // the text box inside the dialog
const nickError = document.getElementById("nickError");

// the note the board page may leave in the address
// location.search = the part of the url after "?"
// location.search is the ?... part of the current address. URLSearchParams reads it like a dict
// and .get("next") returns the note's value, or null if there's no note
// -- read the note from teh address: "/?next=/boards/abc" -> next = "/boards/abc" (or null if no note) 
const next = new URLSearchParams(location.search).get("next"); 

// bootstrap's dialog
// backdrop "static" + keyboard close = clicking outside or pressing Esc wont' close it, we need the name first
// Modal is a class that knows how to show and hide a dialog
const nickModal = new bootstrap.Modal(document.getElementById("nickModal"), {backdrop: "static", keyboard: false}); 

// read the name (put it next to showMessage)
// read the nickname from teh notebook; null if this browser never chose one
function getNickname() {
    return localStorage.getItem(NICK_KEY); // look up nickname in the browser's notebook
    // this looks in this website's notebook for the line labelled "drawboard.nickname" and returns what is written there or null
}

// is there a note pointing to one of OUR board pages?
// 
function hasBoardNote() {
    // is there a note telling us to go back to one of OUR board pages? (ignore notes pointing elsewhere)
    return next !== null && next.startsWith("/boards/");
}

// open the dialog
function askNickname() {
    nickInput.value = getNickname() ?? ""; // if null -> ""
    nickError.textContent = ""; // remove old message

    if (hasBoardNote()) {
        // explanation
        document.getElementById("nickReason").textContent = 
            "Pick a nickname to join the board. Others will see it; no account needed.";
    }
    nickModal.show(); // now the dialog opens
}


// when the dialog is submitted:
document.getElementById("nickForm").addEventListener("submit", event => {
    event.preventDefault(); // stop the browser's own submit, which would reload the page

    const nick = nickInput.value.trim();
    if (nick.length === 0 || nick.length > 30) {
        nickError.textContent = "Enter 1-30 characters."; // show the explanation and keep the dialog open
        return;
    }

    localStorage.setItem(NICK_KEY, nick);  // write it in the notebook (survives closing the browser)
    nickDisplay.textContent = nick; // show it in the navbar
    nickModal.hide(); // close the dialog

    if (hasBoardNote()) {
        // follow the note: go back to the board they originally opened
        location.href = next; // browser go to this address
    }
});


// the change button
// the navbar's change button opens the same dialog
document.getElementById("nickChange").addEventListener("click", askNickname);


// new board
document.getElementById("newBoardForm").addEventListener("submit", async event => {
    event.preventDefault(); // no page reload, the code handles it

    // what the user typed in the "new board name" box, without spaces around it
    const name = document.getElementById("newBoardName").value.trim(); 
    if (name.length === 0) {
        showMessage("Give the board a name first.", "warning");
        return;
    }

    // send the new board to the server (= curl test): POST /api/boards with JSON { name, createdBy }
    const response = await fetch("/api/boards", { // send a POST request
        method: "POST",
        headers: {"Content-Type": "application/json"}, // body is json
        body: JSON.stringify({name: name, createdBy: getNickname()}) // and made from name and createdBy, turned into JSON text
        // mapPost in program.cs receives it adn saved the board
    }); 

    if (!response.ok) {
        // the server refused, show message;
        // when our server refuses (400), it sends {"error":"..."}, and json turns that into an object
        // problem.error is the text, if error is empty use our own text
        const problem = await response.json().catch(() => ({}));
        // read the server's reason ({error: "..."}); if the answer isn't JSON, use an empty object instead of crashing
        showMessage(problem.error ?? "Counldn't create the board");

        return; // stop: nothing was created, so don't try to open a board
    }

    // this time the server said 201 created, and its answer is the new board as JSON.
    // this turns into an object, so now board.id is the new board's id
    const board = await response.json(); // success: the server answered with the new board -> now we know its id

    // go to the new board: setting location.href = typing this address in the address bar
    // -> the browser requests /boards/{id} -> the server answers with board.html -> board.js runs
    location.href = `/boards/${board.id}`; // open the new board's page
})

// a helper - show a message in the box (red by default, warning - yellow, info - blue)
function showMessage(text, type = "danger") {
    messageBox.textContent = text; // plain text
    messageBox.className = `alert alert-${type}`; // replaces "alert d-none" -> the box becomes visible
}

// load the boards and make the cards
// ask the server for the boards and turn each one into a card
async function loadBoards() {
    // ask
    const response = await fetch("/api/boards"); // this basically connects to the GET in the program.cs
    if (!response.ok) {
        showMessage("Couldn't load the boards. Please refresh the page.");
        return;
    }

    // read the response: a JSON array -> a JS array of objects {id, name, createdBy....}
    const boards = await response.json();

    // start clean: remove any cards already in the grid
    grid.replaceChildren(); // empty the grid first, so the cards are never doubled

    // no boards yet - visible only when the list is empty
    // toggle(d-none, true) adds the class (hides it)
    emptyState.classList.toggle("d-none", boards.length > 0);

    // one card per board
    for (const board of boards) {
        const card = cardTemplate.content.cloneNode(true); // cloneNode(true) makes a deep copy of the template,
        // meaning the element with everything nested inside it

        card.querySelector(".board-link").href = `/boards/${board.id}`;
        card.querySelector(".board-name").textContent = board.name;
        card.querySelector(".board-author").textContent = board.createdBy;
        card.querySelector(".board-updated").textContent = 
            new Date(board.updatedAt).toLocaleString();
        grid.append(card);
        // inside this copy, fidn each slot by its class and fill it with this board's data
    }
}

// start
loadBoards();


// first visit in this browser (no name in the notebook)? -> ask. otherwise show the saved name
const nick = getNickname();
if (!nick) {
    askNickname(); // case 1 : no name in this browser yet -> open the dialog
} else if (hasBoardNote()) {
    location.href = next; // case 2 : we have a name and a note -> no need to ask, go straigh back to that board
} else {
    nickDisplay.textContent = nick; // case 3 : we have a name no note -> the normal lobby: show the name in the navbar
}