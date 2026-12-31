// the board page

const NICK_KEY = "drawboard.nickname"; // the same label lobby.js used to save the nickname
// the address is "/boards/234324...."
const boardId = location.pathname.split("/").pop(); // the id is the last part of the address
const nickname = localStorage.getItem(NICK_KEY); // this basically emans get the NICK_key's value from browsers' storage

// show a messge in the box
function showMessage(text, type = "danger") {
    const box = document.getElementById("message");
    box.textContent = text;
    box.className = `alert alert-${type}`; // "alert d-none" (hidden) -> "alert alert-warning" (visible + coloured)
}


// ask the server for this board and show its name
async function loadBoard() {

    const response = await fetch(`/api/boards/${boardId}`);
    if (!response.ok) {
        showMessage("This board doesn't exist. The link may be wrong, or the board was removed", "warning");
        document.getElementById("boardName").textContent = "Board not found";
        return;
    }

    const board = await response.json();
    document.getElementById("boardName").textContent = board.name;
    document.title = `${board.name} - Drawboard`; // the browser tab - the board name
}

// start

if (!nickname) {
    // no name in this browser yet: go to the lobby with a note "come back to this board afterwards"
    // endcodeURIComponent makes the path safe to put inside an address
    location.href = "/?next=" + encodeURIComponent(location.pathname);
} else {
    document.getElementById("nickDisplay").textContent = nickname;
    loadBoard();
}