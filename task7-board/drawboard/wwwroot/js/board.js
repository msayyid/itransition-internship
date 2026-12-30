// the board's id is the last part of the address: /boards/{id}
const boardId = location.pathname.split("/").pop();
const nickname = localStorage.getItem("drawboard.nickname");

if (!nickname) {
    // no nickname yet: go to the lobby to pick one, and come straight back here
    location.href = "/?next=" + encodeURIComponent(location.pathname);
} else {
    document.getElementById("nickDisplay").textContent = nickname;
    loadBoard();
}

async function loadBoard() {
    const response = await fetch(`/api/boards/${boardId}`);
    if (!response.ok) {
        // explain the surprise instead of showing an empty page
        const box = document.getElementById("message");
        box.textContent = "This board doesn't exist. The link may be wrong, or the board was removed.";
        box.className = "alert alert-warning";
        document.getElementById("boardName").textContent = "Board not found";
        return;
    }
    const board = await response.json();
    document.getElementById("boardName").textContent = board.name;
    document.title = `${board.name} – Drawboard`;   // the browser tab shows the board's name
}