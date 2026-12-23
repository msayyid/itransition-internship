# Task 4 notes: generalised Rock / Paper / Scissors with HMAC (revision notes)

These are my revision notes for Task 4 of the Itransition .NET internship (group #146).
Submitted by email on 23 Dec 2026.

- Live app: https://rpc-hmac-game.onrender.com/
- Code: `task4-rps/rpsgame/` (`Program.cs` = server, `wwwroot/index.html` = page, `test.http` = API tests)

How to use this file: read section 2 (the big picture) and section 4 (HMAC) first. Then read the mistakes table (section 10), which is the most useful part for the defense. Finish with the self-test (section 13).

Labels used everywhere:
- **Know this** = I must be able to explain it without looking.
- **Look up** = I only need to remember that it exists and where to find it.
- **Skip** = not needed for this task.

---

## 1. The task in plain words

A one-player web game like Rock / Paper / Scissors, but with any **odd** number of moves (3 or more).

- Opens with Rock, Paper, Scissors.
- Before I choose, the computer has already chosen and shows an **HMAC** (a "locked box" with its move inside).
- I click a move. The computer reveals its move, the result (win / lose / draw) and the **key**.
- With the key I can check, in any HMAC calculator, that the computer did not change its move after seeing mine.
- A **settings** dialog: add, delete and rename moves; **drag-and-drop** to reorder. The order decides who beats whom. New moves get random **nice names**.
- No login, no statistics, no saved state. Uses a CSS framework (Bootstrap).
- Submitted by email: full name, public repo link, deployed link, video (no voice, at least 1080p, full screen).

---

## 2. The big picture (Know this)

```
BROWSER (wwwroot/index.html)                       SERVER (Program.cs)
-----------------------------                      ------------------------------------------
page opens
startRound()  --POST /api/round {moves}-------->   check the moves (ValidateMoves)
                                                   pick computer move (secure random)
                                                   make a new 32-byte key
                                                   hmac = HMAC-SHA256(key, computer move name)
                                                   remember {moves, computer move, key} under a new Guid
              <-------{roundId, hmac}-----------   (NO move, NO key in the answer!)
show the HMAC

player clicks a move
play(index)   --POST /api/round/{roundId}/play {move}-->  take the round off the "hook" (TryRemove)
                                                           check the move is in range
                                                           Rules(...) -> win / lose / draw
              <-------{computerMove, result, key}------   reveal the move and the key
show result + key, grey out the buttons

player checks fairness (outside the app):
HMAC-SHA256(key, computerMove) == the HMAC shown before choosing?
```

The cloakroom picture:
- the **coat** = the round's secrets (moves, computer move, key)
- the **hook** = the `rounds` dictionary in server memory
- the **ticket** = `roundId` (a Guid)
- the **locked box** = the `hmac` the browser gets

---

## 3. The game rules (Know this)

Put the moves in a circle, in settings order. From **my** move:
- the **next half** of the moves (going forward, wrapping round) **beat me**,
- the **previous half** **lose to me**,
- the same move is a **draw**.

"Half" = (n − 1) / 2. With 5 moves, 2 each way.

**In code:**
```
steps = (computerMove - playerMove + n) % n     // how far FORWARD from my move to the computer's move
half  = n / 2                                   // int division: 3/2 = 1, 5/2 = 2
steps == 0     -> draw
steps <= half  -> lose   (the computer is ahead of me, in the "next half")
otherwise      -> win    (it is really behind me)
```

- **Why `+ n`?** In C#, `-1 % 3` is `-1` (Python gives 2). Adding one full lap doesn't change the position on the circle, but it keeps the number positive.
- **Steps is a distance, not a position.** Steps = 1 means "the computer is 1 step ahead of me", not "the computer chose move 1".
- **Why must the count be odd?** The other n − 1 moves must split into two equal halves (beat me / I beat). With an even n, one move would sit exactly opposite me, and nobody could say who wins.
- **Why non-transitive?** Every move beats exactly half of the others and loses to the other half, so there is no single best move.
- **The order decides, not the names.** With 5 moves (Rock, Paper, Scissors, Osiris, Fire), Scissors beats Rock. Drag Paper above Rock and Rock beats Paper.

### Rules test table (checked with Python)

Order **Rock, Paper, Scissors**:

| Move | beats | loses to |
|---|---|---|
| Rock | Scissors | Paper |
| Paper | Rock | Scissors |
| Scissors | Paper | Rock |

Order **Rock, Paper, Scissors, Osiris, Fire**:

| Move | beats | loses to |
|---|---|---|
| Rock | Osiris, Fire | Paper, Scissors |
| Paper | Rock, Fire | Scissors, Osiris |
| Scissors | Rock, Paper | Osiris, Fire |
| Osiris | Paper, Scissors | Rock, Fire |
| Fire | Scissors, Osiris | Rock, Paper |

Function tests `Rules(n, player, computer)`:

| n | player | computer | expected |
|---|---|---|---|
| 3 | 0 | 1 | lose |
| 3 | 0 | 2 | win |
| 3 | 1 | 0 | win |
| 3 | 2 | 1 | win |
| 3 | 2 | 0 | lose |
| 3 | 1 | 1 | draw |
| 5 | 0 | 2 | lose |
| 5 | 0 | 3 | win |
| 5 | 4 | 1 | lose |
| 7 | 6 | 0 | lose (wrap-around) |
| 7 | 0 | 6 | win |

The rows where the player's number is bigger than the computer's ((3,1,0), (3,2,1), (5,4,1), (7,6,0)) catch the negative `%` trap.

---

## 4. HMAC: the important idea (Know this)

### The locked box
1. The computer secretly picks its move, e.g. "Scissors".
2. It puts the name in a **locked box** (the HMAC) and shows the box. I can't open it: I don't have the key.
3. I choose my move.
4. The computer gives me the **key**. I open the box myself (calculate the HMAC) and check it is the same box.

### What exactly gets hashed
The **computer's move name** as UTF-8 bytes (e.g. `"Scissors"` = 8 bytes), mixed with the **key** (32 random bytes) using HMAC-SHA256. The result is 32 bytes, shown as 64 hex characters.

### Why a key at all (why not just SHA-256 of the move)?
There are only a few moves. Without a key, I could hash all of them myself and see which one matches: `SHA256("Rock")` is always `f302f0ea…`. With a secret random key, I can't try the moves, because I don't have the key. The secret key stops "try them all" until the reveal.

### Why a NEW key every round?
With the same move and a different key, the HMAC is completely different. So the player can't learn "this box means Scissors".

### Why is the key shown only AFTER I choose?
If I had it before, I could compute HMAC(key, each move) and find the computer's move. Then I'd always win.

### Why can't the computer cheat?
After it has shown the HMAC, it would need a different key that gives the same HMAC for a different move. That is practically impossible.

### HMAC behaviour (my own numbers, same key `5d99…`)

| Message | HMAC (start) |
|---|---|
| `Scissors` | `e7c21640…` |
| `Paper` | `7b138282…` |
| `Rock` | `00503a2d…` |
| `scissors` (small s) | `4b2317cf…` |

1. Same key + same message → always the same HMAC (so the player can recheck it).
2. Change anything, even one capital letter → a completely different HMAC.
3. Without the key, you can't compute it.
4. You can't run it backwards.

### Secure random (Know this)
- `RandomNumberGenerator.GetBytes(32)` for the key and `RandomNumberGenerator.GetInt32(n)` for the computer's move. Secure: unpredictable.
- `Random` / `Math.random()` are predictable. That's fine for move **names** (nothing secret), never for keys.
- 32 bytes = 256 bits. Guessing is impossible.

### Hex vs text (the instructor's hint)
The key is bytes, shown as **hex**. "ab" as hex is **one** byte (171); "ab" as text is **two** bytes (a and b). When verifying, choose **key type: HEX** in the calculator. With the key read as text, the HMAC comes out completely different.

### HMAC test vectors (checked with Python)

| Key | Key type | Message | HMAC-SHA256 |
|---|---|---|---|
| `0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b` | hex | `Hi There` | `b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7` (RFC 4231 case 1) |
| `000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f` | hex | `Rock` | `acf30395d29454ad106c6291ea9760ab8be3ff5089d87ba300d72d002821c246` |
| same | hex | `Paper` | `daa52d50361f9a481a15843f3c08e69bb3d4c62a0a1ddba253a015e4c9d3fe4b` |
| same | hex | `Scissors` | `f5afabefb9c986b1f6cda6753ac1c8b36d5da211e14b867353a328968056afca` |
| same 64 chars read as **text** | text ❌ | `Rock` | `bf00002670d1a66c1c877e04555753f889fcdc94a5b785283af92e6d5174cf57` |

### Checking a real round from outside the app
```bash
python3 -c "import hmac,hashlib; print(hmac.new(bytes.fromhex('KEY'), 'MOVE'.encode(), hashlib.sha256).hexdigest())"
```
Replace `KEY` with the revealed key and `MOVE` with the computer's move, exactly as shown (capitals matter). The output must equal the HMAC shown before choosing. Online: any HMAC-SHA256 calculator with **key format: Hex** (I used ciphersonline.com in the video).

---

## 5. Server concepts (Program.cs)

| Concept | Plain words | Label |
|---|---|---|
| POST vs GET | GET asks for something (Task 3). POST sends data / makes the server do something (start a round, play). | Know this |
| JSON | Text format for structured data: `{"moves": ["Rock","Paper","Scissors"]}` | Know this |
| `record StartRequest(string[] Moves);` | Describes the **shape of the letter we receive**. ASP.NET fills it from the JSON. Python would just do `request.json["moves"]`; C# wants the type declared. | Know this |
| `record Round(...)` | Shape of what we keep for one game: moves, computer move, key | Know this |
| Records at the **bottom** of Program.cs | In a file with top-level code, type declarations must come after it | Know this |
| `Guid.NewGuid()` | Random unique id: the round's ticket. Shape: 8-4-4-4-12 hex chars. | Know this |
| `ConcurrentDictionary<Guid, Round>` | Ticket → secrets, safe when many requests arrive at once | Look up |
| `rounds.TryRemove(id, out Round? round)` | Like `TryParse`: returns true/false and gives what it found in `out`. Also removes it, so a round can't be played twice. | Know this |
| Route parameter `{roundId}` | Whatever is in that part of the URL goes into the parameter with the same name | Know this |
| Returning an object | ASP.NET sends it as JSON. `new { roundId, hmac }` = quick anonymous object. A calculated value needs a name: `key = Convert.ToHexStringLower(...)`. | Know this |
| `Results.Ok / NotFound / BadRequest` | All returns must be the same kind; also set the status code (200 / 404 / 400) | Know this |
| Validation on the server | `ValidateMoves` (≥ 3, odd, no empty names, no duplicates ignoring capitals) + move in range. **Never trust the browser.** | Know this |
| `Distinct(StringComparer.OrdinalIgnoreCase).Count()` | How many different names, ignoring capitals | Look up |
| Rounds live in memory | Restarting the server wipes them. Unplayed rounds stay until restart (a real app would expire them after a few minutes). | Know this |
| `UseDefaultFiles()` before `UseStaticFiles()` | "/" → "/index.html", then StaticFiles sends it from wwwroot | Know this |
| `wwwroot` | The "public" folder: anything in it can be downloaded. Never put secrets there. | Know this |

---

## 6. Browser concepts (index.html)

| Concept | Plain words | Label |
|---|---|---|
| HTML outside `<script>`, JavaScript inside | HTML **describes** the page; JS **runs**. HTML inside a script = SyntaxError = the whole script doesn't run. | Know this |
| Making elements in JS | `document.createElement("div")`, set `className`, `textContent`/`value`, then `appendChild`. You can't write `<div>` inside JS. | Know this |
| `id` vs `class` | `id` = unique name tag to **find** one element. `class` = labels for **styling**. ids are case-sensitive. | Know this |
| `document.getElementById("x")` | Find the element; null if no such id ("Cannot set properties of null"). | Know this |
| `.textContent` vs `.value` | Normal elements show text with `.textContent`; text boxes use `.value`. `= ""` empties it. | Know this |
| `fetch(url, {method, headers, body})` | The browser sends a request, like `test.http`. Headers describe what **we send**. | Know this |
| `JSON.stringify(obj)` / `response.json()` | Object → JSON text / JSON answer → object | Know this |
| `async` / `await` | The network takes time; `await` waits for the answer. Only functions that use `await` need `async`. | Know this |
| Template literals `` `/api/round/${roundId}/play` `` | JS version of C#'s `$"...{x}..."`. Needs backticks. | Know this |
| `button.onclick = () => play(index)` vs `play(index)` | The arrow saves a function to run **later** (on click). Without it, it runs **now**. | Know this |
| Defining vs calling | `function f() {...}` only defines it; `f();` runs it. Lines at the bottom of the script run **once** at page load; lines inside a function run every time it's called. | Know this |
| `moves.forEach((name, index) => ...)` | Like C#'s `foreach`, plus the position | Know this |
| `.map`, `.filter`, `.includes`, `new Set(...)` | Transform each / keep some / contains? / Set = JS version of `Distinct` | Look up |
| `===` | Strict comparison. Always use it (`0 == ""` is true!) | Know this |
| `undefined` | Asking for a field that doesn't exist gives `undefined`, not an error: check spelling | Know this |
| Block vs inline elements | `div`, `p` start on a new line; `code`, `button`, `span` sit in a line like words. Wrap a button in a `div` to give it its own line. | Know this |
| Bootstrap CSS + Bootstrap JS | CSS = looks; JS bundle = behaviour (dialogs). | Know this |
| Modal: `data-bs-toggle="modal"`, `data-bs-target="#id"`, `data-bs-dismiss="modal"` | Open / close a dialog with no code of our own | Know this |
| `show.bs.modal` / `hide.bs.modal` events | "Dialog is opening/closing". I redraw the list on open, and blur focus on close (fixes the aria-hidden warning). | Look up |
| SortableJS: `new Sortable(box, { handle: ".drag-handle" })` | Drag-and-drop library; drag only by the ☰ handle so typing still works | Look up |
| Dialog = draft | Edits only become real on **Apply**; Cancel throws them away (redraw from `moves` on open) | Know this |
| Validation in the browser too | Same rules as the server, but for **friendliness** (clear red message). Server = safety. | Know this |
| Browser Console (⌥⌘I) | Red JS errors and 404s show here. First place to look when "nothing happens". | Know this |
| `d-none`, `text-success/danger/warning`, `text-break`, `d-flex flex-wrap gap-2`, `card` | Bootstrap classes: hide, colours, wrap long text, button row, box | Look up |

---

## 7. The final server code (Program.cs, commented)

Note: rebuilt from my versions during the task, with the clean-up applied. If it differs from my real file, trust the real file.

```csharp
using System.Collections.Concurrent;   // ConcurrentDictionary (the rounds)
using System.Security.Cryptography;    // HMACSHA256, RandomNumberGenerator
using System.Text;                     // Encoding.UTF8

// create the web app
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles(); // "/" -> "/index.html" (must come BEFORE UseStaticFiles)
app.UseStaticFiles();  // serve files from wwwroot as they are

// rules: returns "win", "lose" or "draw" for the PLAYER
string Rules(int numberOfMoves, int playerMove, int computerMove)
{
    // steps = how far FORWARD I walk round the circle from MY move to the COMPUTER's move
    // (a distance, not a position). "+ numberOfMoves" keeps it from going negative
    // (C#'s % keeps the minus sign).
    int steps = (computerMove - playerMove + numberOfMoves) % numberOfMoves;

    // how many moves beat me (and how many I beat): (n - 1) / 2, same as n / 2 for odd n
    int half = numberOfMoves / 2;

    if (steps == 0) return "draw";
    if (steps <= half) return "lose"; // the computer is in the next half -> it beats me
    return "win";                     // otherwise it is in the previous half -> I beat it
}

// HMAC-SHA256 of the move name with the secret key, as 64 hex characters
string HmacHex(byte[] key, string message)
{
    byte[] messageBytes = Encoding.UTF8.GetBytes(message);     // text -> bytes
    byte[] hmacBytes = HMACSHA256.HashData(key, messageBytes); // key + message -> 32 bytes
    return Convert.ToHexStringLower(hmacBytes);                // 32 bytes -> 64 hex chars
}

// returns null if the list is fine, or a message saying what is wrong
string? ValidateMoves(string[]? moves)
{
    if (moves is null || moves.Length < 3) return "Needs at least 3 moves";
    if (moves.Length % 2 == 0) return "Number of moves must be odd";

    foreach (var move in moves)
    {
        if (string.IsNullOrWhiteSpace(move)) return "Move names can't be empty";
    }

    // compare names ignoring capital letters ("Rock" and "rock" count as the same)
    int uniqueCount = moves.Distinct(StringComparer.OrdinalIgnoreCase).Count();
    if (uniqueCount != moves.Length) return "Move names must be different";

    return null;
}

// open rounds: round id (ticket) -> that round's secrets, kept in server memory only
var rounds = new ConcurrentDictionary<Guid, Round>();

// START A ROUND: the browser sends the moves; the server secretly picks its move,
// makes a fresh key, and sends back ONLY the round id and the HMAC
app.MapPost("/api/round", (StartRequest request) =>
{
    string[] moves = request.Moves;
    var error = ValidateMoves(moves);
    if (error != null)
    {
        return Results.BadRequest(error);
    }

    int computerMove = RandomNumberGenerator.GetInt32(moves.Length); // secure random: 0 .. n-1
    byte[] key = RandomNumberGenerator.GetBytes(32);                 // new secret key, this round only
    string hmac = HmacHex(key, moves[computerMove]);                 // lock the computer's move name

    Guid roundId = Guid.NewGuid();                                   // the round's ticket
    rounds[roundId] = new Round(moves, computerMove, key);           // remember the secrets

    return Results.Ok(new { roundId, hmac });                        // no move, no key!
});

// PLAY: the browser sends the ticket (in the URL) and the player's move (in the body);
// the server reveals the computer's move, the result and the key
app.MapPost("/api/round/{roundId}/play", (Guid roundId, PlayRequest request) =>
{
    // take the round off the hook; if it isn't there (already played or made up), stop
    if (!rounds.TryRemove(roundId, out Round? round))
    {
        return Results.NotFound("Round not found or already played");
    }

    // positions run from 0 to Length - 1
    if (request.Move < 0 || request.Move >= round.Moves.Length)
    {
        return Results.BadRequest("Invalid move");
    }

    string result = Rules(round.Moves.Length, request.Move, round.ComputerMove);
    var computerMove = round.Moves[round.ComputerMove];

    return Results.Ok(new { computerMove, result, key = Convert.ToHexStringLower(round.Key) });
});

app.Run();

// types: in Program.cs these MUST come after all the top-level code
record StartRequest(string[] Moves);                        // the letter we receive to start
record Round(string[] Moves, int ComputerMove, byte[] Key); // what we keep for one round
record PlayRequest(int Move);                               // the letter we receive to play
```

---

## 8. The final page (wwwroot/index.html, commented)

Note: rebuilt from my versions with the clean-up applied (typo "locked", `outcome` variable, button spacing, old comments removed). If it differs from my real file, trust the real file.

```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">  <!-- fit phone screens -->
  <title>Rock Paper Scissors</title>
  <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet">
</head>
<body class="bg-dark text-light">
  <div class="container py-5 text-center">
    <h1 class="display-4">Rock · Paper · Scissors</h1>
    <!-- opens the settings dialog (Bootstrap reads the data-bs-* attributes) -->
    <button class="btn btn-outline-light mb-4" data-bs-toggle="modal" data-bs-target="#settingsModal">Settings</button>

    <div class="card bg-secondary bg-opacity-25 border-light text-light p-4">
      <p class="mb-1">The computer has chosen. Its move is locked in this HMAC:</p>
      <code id="hmac" class="text-break">loading...</code>

      <h5 class="mt-4 mb-0">Choose your move:</h5>
      <!-- one button per move: drawMoveButtons() fills this box from the moves list -->
      <div id="moveButtons" class="d-flex flex-wrap justify-content-center gap-2 my-4"></div>

      <!-- filled by play(): what the computer chose and who won -->
      <p id="outcome" class="fs-3"></p>

      <!-- hidden until a move is played: the revealed key and how to check it -->
      <div id="fairness" class="d-none">
        <p class="mb-1">Key (hex):</p>
        <code id="key" class="text-break"></code>
        <p class="small text-secondary mt-2">To check the computer played fair: paste the key (as HEX) and the computer's move into any
          HMAC-SHA256 calculator. The result must equal the HMAC shown before you chose.</p>
      </div>

      <!-- block (div) so the button gets its own line -->
      <div class="mt-3">
        <button id="playAgain" class="btn btn-outline-light" onclick="startRound()">Play again</button>
      </div>
    </div>
  </div>

  <!-- the settings dialog: hidden until the Settings button opens it -->
  <div class="modal fade" id="settingsModal" tabindex="-1">
    <div class="modal-dialog">
      <div class="modal-content bg-dark text-light">
        <div class="modal-header">
          <h5 class="modal-title">Settings: moves</h5>
          <button type="button" class="btn-close btn-close-white" data-bs-dismiss="modal"></button>
        </div>
        <div class="modal-body">
          <!-- red message when the list isn't valid; empty otherwise -->
          <div id="settingsError" class="text-danger small mb-2"></div>
          <p class="text-secondary small">
            The order of moves matters. Each move beats the previous half
            of the other moves and loses to the next half. The list works
            like a circle, so the last move connects back to the first.
          </p>
          <!-- one row per move: filled by drawSettingsList() each time the dialog opens -->
          <div id="movesList"></div>
          <button type="button" class="btn btn-outline-light btn-sm" id="addMove">+ Add move</button>
        </div>
        <div class="modal-footer">
          <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Cancel</button>
          <button type="button" class="btn btn-primary" id="applySettings">Apply</button>
        </div>
      </div>
    </div>
  </div>

  <!-- Bootstrap's JavaScript: makes dialogs open and close -->
  <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/js/bootstrap.bundle.min.js"></script>
  <!-- SortableJS: drag-and-drop lists -->
  <script src="https://cdn.jsdelivr.net/npm/sortablejs@1.15.2/Sortable.min.js"></script>
  <script>
    // the moves for this game (Apply in the settings dialog replaces them)
    let moves = ["Rock", "Paper", "Scissors"];

    // the current round's ticket; needed when the player clicks a move
    let roundId = null;

    // names for newly added moves (task: random "nice" names, never "Untitled move 1")
    const NICE_NAMES = [
      "Osiris", "Fire", "Borg", "Thunder", "Shadow", "Phoenix", "Dragon", "Lightning", "Ice", "Storm",
      "Titan", "Viper", "Comet", "Anubis", "Kraken", "Raven", "Wolf", "Tiger", "Falcon", "Meteor",
      "Volcano", "Tornado", "Ghost", "Wizard", "Knight", "Samurai", "Ninja", "Pirate", "Robot", "Zeus",
      "Thor", "Odin", "Hydra", "Medusa", "Sphinx", "Golem", "Cyclone", "Eclipse", "Nova", "Blizzard",
      "Lava", "Quartz", "Ember", "Frost", "Glacier", "Mammoth", "Griffin", "Minotaur", "Yeti", "Vortex"
    ];

    // ask the server to start a round, then show the HMAC (runs in the browser,
    // sends a request to the server's start endpoint)
    async function startRound() {
      // clear the last round's answer first
      document.getElementById("outcome").textContent = "";
      document.getElementById("key").textContent = "";
      document.getElementById("fairness").classList.add("d-none");
      document.getElementById("hmac").textContent = "loading...";

      // the letter: POST /api/round, body = our moves as JSON text
      const response = await fetch("/api/round", {
        method: "POST",
        headers: { "Content-Type": "application/json" },  // describes what WE send
        body: JSON.stringify({ moves: moves })
      });
      const data = await response.json();                 // the answer: { roundId, hmac }

      roundId = data.roundId;                             // keep the ticket for play()
      document.getElementById("hmac").textContent = data.hmac;
      setMovesDisabled(false);                            // new round ready -> buttons on
    }

    // one button per move inside <div id="moveButtons">
    function drawMoveButtons() {
      const box = document.getElementById("moveButtons");
      box.innerHTML = "";                                 // remove old buttons

      moves.forEach((name, index) => {                    // name AND position
        const button = document.createElement("button");
        button.className = "btn btn-primary btn-lg";
        button.textContent = name;
        button.onclick = () => play(index);               // run LATER, on click
        box.appendChild(button);
      });
    }

    // play the round: send my move + ticket, then show the result and the key
    async function play(index) {
      const response = await fetch(`/api/round/${roundId}/play`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ move: index })             // field name : value
      });
      const data = await response.json();                 // { computerMove, result, key }

      document.getElementById("key").textContent = data.key;
      document.getElementById("fairness").classList.remove("d-none");

      const outcome = document.getElementById("outcome");
      outcome.textContent = `You chose ${moves[index]}, computer chose ${data.computerMove}: ${data.result}`;

      // className replaces ALL classes, so keep fs-3 in each
      if (data.result === "win") {
        outcome.className = "fs-3 text-success";
      } else if (data.result === "lose") {
        outcome.className = "fs-3 text-danger";
      } else {
        outcome.className = "fs-3 text-warning";
      }

      setMovesDisabled(true);                             // ticket used up -> buttons off
    }

    // turn all move buttons off (true) or on (false)
    function setMovesDisabled(disabled) {
      document.querySelectorAll("#moveButtons button").forEach(button => button.disabled = disabled);
    }

    // redraw the dialog's list from the current moves (so Cancel throws edits away)
    function drawSettingsList() {
      document.getElementById("settingsError").textContent = "";
      document.getElementById("movesList").innerHTML = "";
      moves.forEach(name => addRow(name));
    }

    // one row in the dialog: ☰ handle | text box | ✕ delete
    function addRow(name) {
      const movesList = document.getElementById("movesList");

      const row = document.createElement("div");
      row.className = "input-group mb-2";

      const handle = document.createElement("span");
      handle.className = "input-group-text drag-handle";  // drag-handle = what Sortable looks for
      handle.textContent = "☰";
      handle.style.cursor = "grab";

      const input = document.createElement("input");
      input.type = "text";
      input.className = "form-control";
      input.value = name;                                 // text boxes use .value

      const deleteButton = document.createElement("button");
      deleteButton.type = "button";
      deleteButton.className = "btn btn-outline-danger";
      deleteButton.textContent = "✕";
      deleteButton.onclick = () => row.remove();          // only from the draft

      row.appendChild(handle);
      row.appendChild(input);
      row.appendChild(deleteButton);
      movesList.appendChild(row);
    }

    // the names in the dialog, in their current (dragged) order, spaces trimmed
    function getDraftNames() {
      return [...document.querySelectorAll("#movesList input")].map(input => input.value.trim());
    }

    // same rules as the server's ValidateMoves: a message, or null if fine
    function validateNames(names) {
      if (names.length < 3) return "Need at least 3 moves";
      if (names.length % 2 === 0) return "Number of moves must be odd";
      for (const name of names) if (name === "") return "Move names can't be empty";
      if (new Set(names.map(n => n.toLowerCase())).size < names.length) return "Move names must be different";
      return null;
    }

    // a random nice name that isn't already in the dialog (null if none left)
    function randomNiceName() {
      const taken = getDraftNames().map(n => n.toLowerCase());
      const available = NICE_NAMES.filter(name => !taken.includes(name.toLowerCase()));
      if (available.length === 0) return null;
      return available[Math.floor(Math.random() * available.length)];  // not secret -> Math.random is fine
    }

    // Apply: check the draft, then make it the real game
    document.getElementById("applySettings").onclick = () => {
      const names = getDraftNames();
      const error = validateNames(names);
      document.getElementById("settingsError").textContent = error ?? "";
      if (error) return;                                  // invalid: stay in the dialog

      moves = names;
      drawMoveButtons();
      startRound();                                       // old round was locked with the old list
      bootstrap.Modal.getInstance(document.getElementById("settingsModal")).hide();
    };

    document.getElementById("addMove").onclick = () => {
      const name = randomNiceName();
      if (name !== null) addRow(name);
    };

    // dialog opening -> redraw from moves; dialog closing -> drop keyboard focus (aria-hidden warning)
    document.getElementById("settingsModal").addEventListener("show.bs.modal", drawSettingsList);
    document.getElementById("settingsModal").addEventListener("hide.bs.modal", () => document.activeElement.blur());

    // drag rows only by their ☰ handle
    new Sortable(document.getElementById("movesList"), { handle: ".drag-handle", animation: 150 });

    // when the page opens
    drawMoveButtons();
    startRound();
  </script>
</body>
</html>
```

---

## 9. Testing

### API tests (`test.http`, VS Code REST Client)
Run one request at a time: put the cursor in it and click **Send Request** (or ⌥⌘R). Each request starts with `###`. Restarting the server wipes all tickets.

| Request | Expected |
|---|---|
| start with Rock, Paper, Scissors | 200, `roundId` + 64-char `hmac`; different every time; no move, no key |
| play a fresh round, `{ "move": 0 }` | 200, `computerMove`, `result`, `key` |
| play the same round again | 404 "Round not found or already played" |
| play a made-up ticket | 404 |
| play with `{ "move": 3 }` (3 moves) | 400 "Invalid move" (the off-by-one case) |
| play with `{ "move": -1 }` | 400 "Invalid move" |
| start with 4 moves | 400 "Number of moves must be odd" |
| start with `Rock, rock, Paper` | 400 "Move names must be different" |
| start with `{ }` | 400 "Needs at least 3 moves" |
| a broken ticket (wrong length) | 400 `Failed to bind parameter "Guid roundId"` (ASP.NET, before my code runs) |

Shortcut so the ticket fills itself in:
```
### start a round
# @name start
POST http://localhost:5033/api/round
Content-Type: application/json

{ "moves": ["Rock", "Paper", "Scissors"] }

### play it
POST http://localhost:5033/api/round/{{start.response.body.$.roundId}}/play
Content-Type: application/json

{ "move": 0 }
```

### Page checks
- HMAC appears on load and changes after Play again.
- After a result: buttons grey, key and fairness note visible; no 404 in the Console.
- Settings: add (nice names, never repeated), rename, delete, drag; even count and duplicates refused with a red message; Cancel discards; Apply → new buttons + new HMAC.
- One fairness check with Python or an online calculator (key as HEX).
- Phone width (dev tools ⌘⇧M): buttons and long hex wrap.

---

## 10. Mistakes I made (and fixes): the most useful table for the defense

| # | What went wrong | Why | Fix |
|---|---|---|---|
| 1 | Thought "steps = 1" meant "move 1" | steps is a **distance** ahead of my move, not a position | read it as "the computer is 1 step ahead → it beats me" |
| 2 | Thought `3 % 5` is 2 in Python | `3 % 5` is 3 everywhere; they only differ for **negative** numbers | `+ n` before `%` |
| 3 | Said "2 − 3 or 3 − 2 doesn't matter" | the order decides who's ahead | always computer − player |
| 4 | Called the HMAC "a key" / thought `shownBefore` was the key | the HMAC is the locked box; the key is the 32 random bytes | keep the names straight: key, HMAC, ticket |
| 5 | Python check didn't match | used the key from a Scissors round with the message `Rock` | the key and the revealed move must come from the **same** round |
| 6 | Stray `using` lines (`Mvc.Routing`, `Intrinsics.X86`, ...) | autocomplete | delete greyed-out usings |
| 7 | `Results.NotFound(...)` with no `return` → 500 NullReferenceException | made the answer but didn't send it; code continued with null `round` | `return Results.NotFound(...)` |
| 8 | `new { cMove, result, Convert.ToHexString(round.Key) }` didn't compile | a calculated value in an anonymous object needs a name | `key = Convert.ToHexStringLower(round.Key)` |
| 9 | `ToHexString` gave CAPITAL hex | different method | `ToHexStringLower` |
| 10 | Looped over `round.Moves` to check the player's move | those are the names (text); the number to check is `request.Move` | one `if` on `request.Move` |
| 11 | `> Length` | positions run 0 .. Length − 1; position 3 doesn't exist with 3 moves | `>=` |
| 12 | `validMoves` held an error message | misleading name | `error` |
| 13 | Yellow "possibly null" warning on `round.Moves` | the null check went through a separate `found` variable | `if (!rounds.TryRemove(...))` |
| 14 | Sent `PASTE_ROUND_ID` / a Guid with a missing character | not a valid Guid → ASP.NET refused it (400 binding error) | paste the whole ticket (8-4-4-4-12) or use the REST Client shortcut |
| 15 | REST Client "ran everything" | it runs the request the cursor is in | click "Send Request" above each `###` request |
| 16 | `<div id="moveButtons">` inside `<script>` → nothing worked | HTML inside JS = SyntaxError; the whole script stops | HTML outside the script |
| 17 | Wrote `<div ...>` inside a JS function | tags don't exist in JS | `document.createElement("div")` |
| 18 | `{ move: move }` | no variable called `move`; the position is `index` | `{ move: index }` (field name : value) |
| 19 | `response.jon()` | typo | `json()` |
| 20 | Page showed `undefined` | `data.resutl` typo: JS gives `undefined` instead of an error | check field spelling |
| 21 | Key disappeared | the line got lost while editing | put back `...("key").textContent = data.key` |
| 22 | 404 on a second click | ticket already used | grey out the buttons after a result |
| 23 | Buttons still clickable | `setMovesDisabled` was called at the bottom (runs once at load) | call it inside `play` (true) and `startRound` (false) |
| 24 | Old result stayed after Play again | `startRound` didn't clear it | empty `outcome` and `key` at the start of `startRound` |
| 25 | Play again button sat next to the key text | `code` and `button` are inline | wrap the button in a `div` |
| 26 | `drawMoveButton()` → ReferenceError | missing s | exact function names |
| 27 | "Cannot set properties of null" | the `settingsError` element wasn't in the HTML (or id spelt differently) | add it; ids are case-sensitive |
| 28 | `name == ""` | `==` converts types in odd ways | `===` |
| 29 | `async` on a function with no `await` | not needed | remove `async` |
| 30 | aria-hidden warning in the Console | dialog closed while focus was inside | `blur()` on `hide.bs.modal` |
| 31 | Comments that were no longer true ("0, 1 or 2", "show which position was clicked") | code changed, comment didn't | update comments with the code |
| 32 | Red "+ Add move" button | red means delete | neutral outline button |

---

## 11. Deployment, video and email

### Deploy (same as Task 3)
`task4-rps/rpsgame/Dockerfile` (two stages: build with the .NET SDK, run on the ASP.NET runtime):
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_HTTP_PORTS=10000
ENTRYPOINT ["dotnet", "rpsgame.dll"]
```
`.dockerignore`: `bin/` and `obj/`.

Render: New → Web Service → repo → Docker → Root Directory `task4-rps/rpsgame` → Frankfurt → Free.
- The `onrender.com` name is fixed when the service is created; renaming the service doesn't change the URL.
- Free instances sleep after ~15 minutes; the first visit takes up to a minute. Wake it before recording or sending.
- The repo was private; Render could still build it through the GitHub connection. Made it public for the instructor. Never commit secrets (Task 5: email passwords go in environment variables).

### Video
Mac built-in recorder (⇧⌘5 → Record Entire Screen → Microphone: None). Browser in full screen (⌃⌘F), zoomed in. Do Not Disturb on.
Showed: default game and the HMAC before choosing → a few rounds → fairness check (online calculator + Python compare) → settings: add (nice names), rename (Kiwi), drag twice, even count refused, apply 5 moves → play → fairness check again.
Uploaded to YouTube as **Unlisted** (no Schedule). Checked in a private window; quality up to 4K (at least 1080p required).

### Email
A new message to p.lebedev@itransition.com with a subject ("Task 4 – Mukhammadsaiid Norbaev"): full name, repo folder link, deployed link, video link. From my registration email.
- "The solution is accepted" = done. "Accepted, but …" = remarks for later tasks. No such phrase = fix and **reply** to his email.
- No answer at all within 24 hours → Discord message. Check Spam.

---

## 12. Know / Look up / Skip (summary)

| Topic | Label |
|---|---|
| Circle rules, steps, `+ n`, half, why odd | Know this |
| HMAC locked box; what is hashed; why a key; why a new key; why reveal after | Know this |
| Secure random vs `Math.random` | Know this |
| Hex vs text key | Know this |
| Round flow: start → ticket + HMAC; play → move + result + key | Know this |
| POST/JSON/records/Guid/TryRemove/Results.* | Know this |
| Validate on the server (safety) and in the browser (friendliness) | Know this |
| HTML vs JS, createElement, id vs class, textContent vs value | Know this |
| fetch, async/await, JSON.stringify, template literals, "run later" arrows | Know this |
| Console errors: null, undefined, ReferenceError, SyntaxError | Know this |
| Block vs inline | Know this |
| Bootstrap modal attributes and events, SortableJS options | Look up |
| `.map`, `.filter`, `.includes`, `Set`, `querySelectorAll` | Look up |
| ConcurrentDictionary, `Distinct` with a comparer | Look up |
| Bootstrap class names | Look up |
| How HMAC works inside, Docker internals | Skip |
| AI help bot (optional part 2) | Skip (not done) |

---

## 13. Self-test (answer without looking, then check)

1. With moves A, B, C, D, E: what does C beat, and what beats C?
   *C beats B and A; D and E beat C.*
2. Why must the number of moves be odd?
   *The other moves must split into two equal halves; with an even count one move is exactly opposite.*
3. Why `+ numberOfMoves` before `%` in C#?
   *C#'s `%` keeps the minus sign; adding a full lap keeps it positive without changing the position.*
4. What does steps = 1 mean?
   *The computer's move is one step ahead of mine, so it beats me.*
5. What exactly is hashed into the HMAC?
   *The computer's move name (UTF-8 bytes), with the round's secret key.*
6. Why not just show SHA-256 of the move?
   *With few moves, the player could hash them all and find the computer's move.*
7. Why is the key revealed only after the player chooses?
   *With the key, the player could try every move and find which one matches.*
8. Why a new key every round?
   *So the same move gives a different HMAC each round; no patterns to learn.*
9. Why `RandomNumberGenerator`, not `Random`, for the key?
   *`Random` is predictable; the key must be unguessable.*
10. What does the server send when a round starts, and what does it keep?
    *Sends the round id and the HMAC; keeps the moves, the computer's move and the key.*
11. What stops a round being played twice?
    *`TryRemove` takes it off the dictionary; a second play gets 404.*
12. Why validate the moves on the server if the page already checks them?
    *Never trust the browser: anyone can send a request directly.*
13. What happens to rounds that are never played?
    *They stay in memory until the server restarts (a real app would expire them).*
14. What's the difference between `play(index)` and `() => play(index)` as an `onclick`?
    *The first runs immediately while drawing; the second runs later, on click.*
15. The page shows `undefined`. What do you check first?
    *The spelling of the field name (`data.result`).*
16. "Cannot set properties of null" after `getElementById`. What does it mean?
    *No element with that id exists in the HTML.*
17. Why does the settings dialog redraw from `moves` every time it opens?
    *The dialog is a draft; Cancel must throw the edits away.*
18. How does a player verify fairness?
    *HMAC-SHA256(revealed key as HEX, computer's move) must equal the HMAC shown before choosing.*
19. Why is the move-name randomness fine with `Math.random`?
    *Names aren't secret; nobody gains by predicting them.*
20. Why did the "Play again" button end up next to the key text?
    *`code` and `button` are inline; a `div` (block) gives it its own line.*

---

## 14. Defense script (about 1 minute)

"It's an ASP.NET Core Minimal API with one static HTML page using Bootstrap and SortableJS.
The page sends the current list of moves to `POST /api/round`. The server validates the list (odd, at least 3, no empty or duplicate names), picks its move with a secure random number, makes a new 32-byte key, and computes HMAC-SHA256 of its move name with that key. It stores the round in memory under a Guid and returns only the Guid and the HMAC.
When the player clicks a move, the page calls `POST /api/round/{id}/play`. The server removes the round, so it can't be replayed, checks the move is in range, works out the result, and reveals its move and the key. The player can recompute the HMAC with any calculator and see it matches, so the computer couldn't change its move. The key is random and new each round, so the HMAC gives nothing away before the reveal.
The rules come from the order: from my move, the next half of the moves beat me and the previous half lose to me, wrapping round. In code: steps = (computer − player + n) mod n; 0 is a draw, up to n/2 is a loss, otherwise a win.
Settings is a Bootstrap modal: rename, add with random nice names, delete, drag to reorder. It's validated in the browser for a friendly message and again on the server for safety."

### Live changes the instructor might ask for (and where to edit)
- **"Make the rules go the other way."** In `Rules`, swap the `lose` and `win` returns. Update the Settings sentence.
- **"Reject names longer than 20 characters."** Add a check to **both** `ValidateMoves` (C#) and `validateNames` (JS).
- **"Also show the player's move in the answer."** Add a field to the `Results.Ok(new { ... })`, and show it in `play`.
- **"Expire rounds after 5 minutes."** Add a created time to `Round`; in play, refuse if it's too old; clean up old ones when starting a round.
- **"Use SHA3 instead of SHA-256."** On macOS .NET's SHA3 isn't supported (Task 2), so use BouncyCastle's `HMac` with `Sha3Digest(256)`, or deploy on Linux where `HMACSHA3_256` works. The online check must then use HMAC-SHA3-256.
- **"Show who beats whom in Settings."** Loop over the pairs and use the same rule (you'd need it in JS too, or a server endpoint).
- **"Allow up to N moves only."** One more check in both validation functions.
