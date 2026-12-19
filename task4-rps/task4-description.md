# Task 4: generalised Rock / Paper / Scissors web game (with HMAC fairness)

Itransition .NET internship, group #146.
**Deadline: Wed 23 Dec 2026.** Submitted by **email**, not the Discord bot.
Aim to send it on **Tue 22 Dec**, so there is a day to fix problems (the instructor's advice: don't plan to submit on the deadline day).

Labels used in this file:
- **Know this** = I must be able to explain it without looking.
- **Look up** = I only need to know it exists and where to find it.
- **Skip** = not needed for this task.

---

## 1. The task in plain words

A one-player web game, like Rock / Paper / Scissors, but with any **odd** number of moves.

1. The page opens with the 3 classic moves: **Rock, Paper, Scissors**.
2. Before I choose, the computer has already picked its move in secret and shows me a **HMAC** (a fingerprint of its move).
3. I click a move. The computer reveals its move, the result (**win / lose / draw**), and the **secret key**.
4. With the key, I can check (in any online HMAC calculator) that the computer's move matches the HMAC it showed **before** I chose. So the computer can't cheat by changing its move after seeing mine.
5. A separate **settings** view (a page or a dialog) lets me:
   - add and remove moves (any odd number, 3 or more),
   - rename moves,
   - **reorder moves by drag-and-drop**. The order decides who beats whom.
6. New moves get random **"nice" names** ("Osiris", "Fire", "Borg"), never "undefined" or "Untitled move 1".

---

## 2. Exact requirements (from the task text)

- Web application, usable **without registration or login**.
- Uses a **CSS framework** (any; Bootstrap is the easy choice) and **looks like a game**.
- Opens with the default 3 moves: Rock / Paper / Scissors.
- Settings view (separate page or dialog): change the number and titles of moves.
- Any **odd** number of moves **≥ 3** must work.
- New moves get randomly generated nice names.
- "What beats what" is defined by the **order** in settings; reorder by **drag-and-drop**. The win relation is **non-transitive** (no single best move).
- **No** statistics, **no** saved state.
- Player picks a move → computer shows its move and the result (win / lose / draw).
- Player can **verify** the computer played fair, **using HMAC**.
- Optional part 2: a help bot that answers natural-language questions ("What move wins against Osiris?"). If I do it, I send **one** combined solution.

**Don't add extras.** The instructor wrote that he got a submission full of features from an older version of this task that weren't asked for, and he called it "a waste" and suspicious. Build what is asked, well.

---

## 3. How to submit

A **new email** to **p.lebedev@itransition.com** containing:
1. Full name.
2. Link to the source code in a **public** git repository (no Word, no archives, no screenshots, no "invite to collaborate").
3. Link to the **deployed** app.
4. Link to a **video** of the app working, **no voiceover**.

Video rules: publicly accessible (opens without signing in to Google etc.), landscape, at least **1080p**, legible, app in **full screen**. OBS Studio is free and works on Mac.
If he replies "issues need to be addressed": fix them and **Reply** to his email (don't start a new thread).

---

## 4. The game rules (Know this)

Put the moves in a circle, in settings order. For any move:
- the **next half** of the moves (going forward, wrapping round) **beat** it,
- the **previous half** of the moves **lose** to it,
- the same move = **draw**.

"Half" = (n − 1) / 2. With n = 5, that's 2 moves each way. Every move beats exactly half of the others and loses to the other half, which is why there is no single best move (non-transitive).

Check with the default order **Rock, Paper, Scissors**:
- the move after Rock is Paper, so **Paper beats Rock** ✓
- the move after Paper is Scissors, so **Scissors beats Paper** ✓
- the move after Scissors (wrapping round) is Rock, so **Rock beats Scissors** ✓

Hint for code (no code given): work out how far forward you have to go round the circle from **my** move to the **computer's** move. `%` (modulo) handles the wrap-around. Distance 0 = draw. Distance 1 to n/2 = the computer wins. Anything bigger = I win.

### Rules test table (checked with Python)

Order **Rock, Paper, Scissors** (classic):

| Move | beats | loses to |
|---|---|---|
| Rock | Scissors | Paper |
| Paper | Rock | Scissors |
| Scissors | Paper | Rock |

Order **Rock, Paper, Scissors, Osiris, Fire** (5 moves):

| Move | beats | loses to |
|---|---|---|
| Rock | Osiris, Fire | Paper, Scissors |
| Paper | Rock, Fire | Scissors, Osiris |
| Scissors | Rock, Paper | Osiris, Fire |
| Osiris | Paper, Scissors | Rock, Fire |
| Fire | Scissors, Osiris | Rock, Paper |

(Notice: with 5 moves, Scissors now beats Rock. The order decides, not the names.)

Order **Paper, Rock, Scissors** (after dragging Paper to the top):

| Move | beats | loses to |
|---|---|---|
| Paper | Scissors | Rock |
| Rock | Paper | Scissors |
| Scissors | Rock | Paper |

(Dragging one move flipped every rule. That's what "rules are defined by the order" means.)

---

## 5. HMAC: the important idea (Know this)

### What a HMAC is
A hash (like SHA3 in Task 2) **mixed with a secret key**:
`HMAC = hash(key + message)` (the real recipe is a bit more careful, but that's the idea).
Same key + same message → always the same HMAC. Without the key, nobody can produce or predict it.
I'll use **HMAC-SHA256**. It's built into .NET and works on macOS (unlike SHA3).

### Why a plain hash is NOT enough
If the computer showed just `SHA256("Rock")`, I could hash all 3 moves myself and see which one matches. Then I'd know its move before choosing.
`SHA256("Rock")` is always `f302f0ea…`, so it gives the secret away.
With a **random secret key** that changes every round, the HMAC tells me nothing until the key is revealed.

### Why the computer can't cheat
After I choose, the computer reveals its move and the key. I recompute HMAC(key, move) myself. If it matches the HMAC shown before I chose, the move wasn't changed.
To cheat, the computer would need a different key that gives the same HMAC for a different move. That's practically impossible.

### The flow

```
1. New round (page load, after settings change, or "Play again")
   browser --(list of moves)--> server
   server:  key          = 32 random bytes (new every round)
            computerMove = random move
            hmac         = HMAC-SHA256(key, computerMove's name)
            remember {key, computerMove, moves} under a round id
   server --(round id + HMAC only)--> browser      <- the page shows the HMAC

2. Player clicks a move
   browser --(round id + my move)--> server
   server:  look up the round, work out win/lose/draw, then forget the round
   server --(computer move, result, key)--> browser

3. Player verifies (any online HMAC-SHA256 calculator)
   HMAC-SHA256(key, computer move name) == the HMAC shown in step 1 ?
```

**Know this:** the secret move and key must stay on the **server** until the player has chosen. If they were in the browser, the player could peek at them.

### The "hex vs text" trap (the instructor's hint)
The key is 32 random **bytes**. To show it, I write it as **hex** (64 characters, like Task 2). But the text "ab" can mean one byte (hex `ab` = 171) or two bytes (letters a and b). Online calculators ask which one you mean.
- My page must say clearly: **"key is hex"**.
- When verifying in a calculator, choose **key type: HEX**, message type: text (UTF-8).
- If you pick "text" for the key, you get a completely different HMAC (see the test table below).

### HMAC test table (checked with Python)

| Key | Key type | Message | HMAC-SHA256 |
|---|---|---|---|
| `0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b0b` (20 bytes) | hex | `Hi There` | `b0344c61d8db38535ca8afceaf0bf12b881dc200c9833da726e9376c2e32cff7` (official test vector, RFC 4231 case 1) |
| `000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f` | hex | `Rock` | `acf30395d29454ad106c6291ea9760ab8be3ff5089d87ba300d72d002821c246` |
| same as above | hex | `Paper` | `daa52d50361f9a481a15843f3c08e69bb3d4c62a0a1ddba253a015e4c9d3fe4b` |
| same as above | hex | `Scissors` | `f5afabefb9c986b1f6cda6753ac1c8b36d5da211e14b867353a328968056afca` |
| same 64 characters, but read as **text** | text ❌ | `Rock` | `bf00002670d1a66c1c877e04555753f889fcdc94a5b785283af92e6d5174cf57` (the trap: different!) |

Plain SHA-256 of `Rock` with no key: `f302f0ea1db5df02bef4e6520435b493640eff8cf840ac709d6b5e5f746b3f76` (always the same; that's why it isn't safe).

**Read the instructor's HMAC post** (linked in Task 4 on Discord) and the HMAC thread in 🧮practice. If it says anything different from this file (for example, exactly what to put in the message), his post wins. Tell me what it says.

---

## 6. Ideas and tools (Know / Look up / Skip)

| Topic | Label | Notes |
|---|---|---|
| Rules by order + modulo | Know this | Section 4 |
| HMAC idea and the round flow | Know this | Section 5 |
| Why the key is random and new every round | Know this | Otherwise the HMAC gives the move away |
| Why the secret stays on the server | Know this | |
| Never trust the browser: the server checks the moves list too (odd, ≥ 3, no empty or duplicate names) | Know this | |
| `RandomNumberGenerator.GetBytes(32)` (secure random key) | Look up | `System.Security.Cryptography` |
| `RandomNumberGenerator.GetInt32(n)` (secure random move) | Look up | |
| `HMACSHA256.HashData(key, message)` | Look up | message = `Encoding.UTF8.GetBytes(name)` like Task 2 |
| `Convert.ToHexStringLower` | Know this (from Task 2) | |
| Minimal API `MapPost` + JSON body bound to a `record` | Look up | new this time |
| Keeping rounds in memory: `ConcurrentDictionary<Guid, Round>` | Look up | not "saved state"; just the open rounds |
| Serving a static page: `wwwroot/index.html`, `UseDefaultFiles` + `UseStaticFiles` | Look up | |
| Bootstrap 5 from a CDN (cards, buttons, modal for settings) | Look up | |
| SortableJS (drag-and-drop library) from a CDN | Look up | "use libraries" |
| JavaScript `fetch` to call my endpoints | Look up | small amount of JS |
| Testing POST endpoints with Rider's HTTP client (`.http` file) or `curl` | Look up | |
| Nice names: a list of ~50 names in C# (or the Bogus library), picking one not already used | Look up | |
| Docker / Render deploy | Know this (from Task 3) | same as before, new service |
| OBS Studio recording | Look up | |
| AI help bot (part 2) | Skip for now | only if everything else is done early |
| Statistics, scores, saving settings | Skip | explicitly not wanted |

---

## 7. Decision: how to build the page

**Recommended: Minimal API (like Task 3) + one HTML page.**
- C# on the server: the rules, the random move, the key, the HMAC, the rounds. This is the important part, and it's in my language.
- One `wwwroot/index.html` with Bootstrap, SortableJS and a small amount of JavaScript (`fetch` to call the server, plus showing results).
- Pros: builds on Task 3 directly; deploys exactly like Task 3.
- Cons: some JavaScript (I'm rusty, but it's small).

Alternative: **Blazor Server** (everything in C#, no JavaScript). Cons: a whole new framework to learn in 4 days, and drag-and-drop still needs a library.

Unless I decide otherwise, I go with the recommended option.

---

## 8. Plan in small pieces (each with a check)

Suggested days: Sat 19 = pieces 1–3, Sun 20 = 4–5, Mon 21 = 6–7, Tue 22 = 8–10 and send.

**Piece 1. Project and an empty game page**
```bash
cd itransition-internship
mkdir task4-rps && cd task4-rps
dotnet new web -n rpsgame
cd rpsgame
mkdir wwwroot
```
Make `wwwroot/index.html` with Bootstrap from a CDN and a heading. Tell `Program.cs` to serve static files.
✅ Check: `http://localhost:PORT/` shows my Bootstrap-styled page, not "Hello World!".

**Piece 2. The rules in C#**
A function that takes the number of moves, my move's position and the computer's move's position, and returns win / lose / draw.
Test it with a temporary endpoint or console prints.
✅ Check: every row of the three tables in section 4.

**Piece 3. HMAC in C#**
Make the key (32 random bytes), compute HMAC-SHA256 of a move name, and print both as hex.
✅ Check 1: with the fixed key `000102…1f` and `Rock`, I get `acf30395…`.
✅ Check 2: the RFC test vector gives `b0344c61…`.
✅ Check 3: paste my random key (as HEX) and the move into an online HMAC calculator; same result.

**Piece 4. Round endpoints**
- `POST /api/round` with the list of moves → returns round id + HMAC.
- `POST /api/round/{id}/play` with my move → returns computer move, result, key. Forgets the round.
- Reject a bad moves list (even count, < 3, empty or duplicate names) with an error.
✅ Check (Rider `.http` file or curl): start a round, play it, verify the HMAC by hand. Playing the same round twice must fail. An even moves list must be rejected.

**Piece 5. The game screen**
Show the HMAC, show the moves as big buttons, and on click show the computer's move, the result, the key (marked "hex") and a short "how to verify" note. Add a "Play again" button that starts a new round.
✅ Check: play 5 rounds; each shows a new HMAC before I choose; verify one of them in an online calculator.

**Piece 6. Settings view**
A Bootstrap modal (or a second page): list of moves with editable names, Add, Delete, drag-and-drop to reorder (SortableJS), Apply.
Apply is disabled, with a clear message, while the count is even, < 3, or a name is empty or repeated.
After Apply, start a new round with the new moves.
✅ Check: add 2 moves → 5; drag Paper to the top of the classic 3 → Rock now beats Paper; try 4 moves → can't apply.

**Piece 7. Nice random names**
New moves get a random nice name that isn't already in the list.
✅ Check: add 10 moves; no repeats, no "undefined", no "Move 4".

**Piece 8. Make it look like a game + mobile**
Big buttons, cards, clear win/lose/draw colours. Check at phone width (browser dev tools, then the real phone).
✅ Check: usable on my iPhone.

**Piece 9. Deploy**
Same as Task 3: Dockerfile + `.dockerignore` in `task4-rps/rpsgame`, a **new** Render web service (Root Directory `task4-rps/rpsgame`, Free plan).
Make sure the repo is **public**.
✅ Check: works from the phone on mobile data.

**Piece 10. Video + email**
Record full screen, 1080p, no voice:
1. The default Rock / Paper / Scissors.
2. Play a few rounds (win, lose, draw if possible).
3. Verify one HMAC in an online calculator (key as HEX).
4. Open settings: add moves (show the nice names), rename one, drag to reorder, try an even count (blocked), apply 5 or 7 moves.
5. Play with the new moves.
Upload to a public link, then send the email from section 3.

---

## 9. Checklist before sending

- [ ] Opens with Rock / Paper / Scissors.
- [ ] HMAC is shown **before** I choose, and it's new every round.
- [ ] After choosing: computer move, result, key (marked hex) are shown.
- [ ] HMAC verified with an online calculator, on camera.
- [ ] Rules follow section 4 for 3, 5 and 7 moves, and change after drag-and-drop.
- [ ] Only odd ≥ 3 accepted (browser **and** server).
- [ ] New moves get nice, unique names.
- [ ] Settings is a separate page or dialog.
- [ ] Bootstrap (or other CSS framework); looks like a game; works on mobile.
- [ ] No registration, no login, no statistics, no saved settings, no extras.
- [ ] Deployed; works from the phone; woken up before sending.
- [ ] Repo is public; link opens without logging in.
- [ ] Video: public, landscape, ≥ 1080p, full screen, no voice.
- [ ] Email: new message, full name + 3 links.

---

## 10. Notes and open questions

- Which online HMAC calculator to show in the video: pick one that lets me choose "key: HEX".
- What exactly goes into the HMAC message: I use the move's **name** (UTF-8). Check the instructor's HMAC post in case he expects something else.
- Settings live only in the browser page (reload = back to Rock / Paper / Scissors). That's fine: "no need to save any state".
- Part 2 (AI bot): skipped unless there's spare time before Tue 22 Dec.