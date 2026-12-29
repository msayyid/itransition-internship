# Task 7 — Collaborative Drawing Board

**Itransition .NET internship · Mukhammadsaiid Norbaev**
Posted 26 Dec 2026 · the last task before the course project · **submit before the project starts on 3 Jan** (later = only after the project defense, lower grade)

---

## 0. Where this goes

Save this file as `task7-board/task7-description.md` in the `itransition-internship` repo.

```
itransition-internship/
└── task7-board/
    ├── task7-description.md      ← this file
    ├── task7-notes.md            ← revision notes (written after submission)
    └── drawboard/                ← the ASP.NET Core project
        ├── Program.cs            ← services, API endpoints, the SignalR hub route
        ├── Hubs/
        │   └── BoardHub.cs       ← real-time: join a board, add / change / remove elements
        ├── Services/
        │   └── BoardService.cs   ← ALL database logic (boards, elements, versions, history)
        ├── Data/
        │   └── AppDbContext.cs
        ├── Models/
        │   ├── Board.cs          ← one board (name, created by, thumbnail)
        │   ├── BoardElement.cs   ← one drawn thing (circle, line, text...) + its version
        │   └── BoardEvent.cs     ← one line of the combined history ("Anna added a circle")
        ├── Migrations/
        ├── wwwroot/
        │   ├── index.html        ← the lobby: nickname + board list + "New board"
        │   ├── board.html        ← the drawing page
        │   ├── css/app.css
        │   └── js/
        │       ├── lobby.js      ← board list, create board, nickname
        │       ├── board.js      ← the canvas and the tools
        │       ├── sync.js       ← SignalR: send my changes, apply everyone else's
        │       └── history.js    ← my own Undo/Redo stacks
        ├── Dockerfile
        └── .dockerignore
```

Create it (from the repo root):
```bash
mkdir task7-board && cd task7-board
dotnet new web -n drawboard     # an EMPTY web app (like Task 4), not MVC
```

---

## 1. ⚠️ Read this first

- **"AI-generated UI or code will get the grade 0, I won't ask to fix it."** Same way of working as Tasks 4–5: you type the code, you understand every line, you can change it live at the defense. Design choices (name, colours, layout) are **yours**.
- **What he's really grading:** *"your understanding and smart ideas"* + *does it look like a ready-to-market product or a student exercise?* Imagine you're pitching a startup for investment.
- This task is a **Discord post, not a PDF**, so there's no hidden-text trap this time (checked 29 Dec).

---

## 2. The task

### Required
1. Web app, C# stack.
2. **No registration or login.** The user only types any **nickname** to enter. Nicknames don't have to be unique (two "John"s are fine; this is an "anonymous board").
3. Everyone sees the **list of boards**; anyone can **create** a board or **join** an existing one.
4. **Several users draw on the same board at the same time.** Changes appear for others "immediately" (a small delay is OK, **not** turn-based).
5. **Each user has their own Undo/Redo stack that resolves conflicts.** Undo never undoes another user's actions. His example: *user1 creates a circle, then a rectangle; user2 moves that rectangle; user1 presses Undo → **the circle** is deleted.*
6. **Each Undo/Redo action has a title** (e.g. "Undo: Add circle").
7. Everything is stored **"forever"**: someone who joins later sees everything drawn before.
8. The drawing area **fills the whole window** (except the tool panel) and **scales/scrolls** properly.

### Optional (each one raises the grade)
| Feature | Our plan |
|---|---|
| Several tools (text, rectangle, circle...) with colours | ✅ do (cheap with the canvas library) |
| Erase previously drawn elements | ✅ do (cheap) |
| Export to JPEG | ✅ do (cheap) |
| Preview thumbnails in the board list | ✅ do (makes the lobby look like a product) |
| Combined history of all users' actions | ✅ if time (we store it anyway) |
| Multiple pages with preview/add/remove | ⏸ only if everything else is done |
| User permissions | ❌ skip (needs identities we don't have) |

### Submit (a NEW email to p.lebedev@itransition.com)
Full name · GitHub link · deployed link · a video **without audio**.

---

## 3. The instructor's hints that apply here

- **Deploy FIRST.** Start with a live "Hello World", then **redeploy every 10–20 minutes**. If something breaks, you know which small step did it.
- **Divide and conquer:** test the back end without the front (curl/Postman), the database without the server.
- **Never hard-code `localhost`.**
- **Explain unexpected results** (from his Task 5 feedback): if the app does something the user didn't ask for, or refuses something, show a message saying why.
- **Direct URLs must work:** typing `…/boards/<id>` must open that board, not a 404.
- **CSS:** something that uses screen space efficiently and works on phones (list: https://github.com/troxler/awesome-css-frameworks).

---

## 4. Decisions

| Question | Decision | Why |
|---|---|---|
| Project type | `dotnet new web` (Minimal API) + static pages in `wwwroot` + JavaScript | same shape as Task 4; the drawing happens in the browser anyway |
| Real-time | **ASP.NET Core SignalR** (built in) | WebSockets made easy: "send this to everyone on board X" |
| Canvas library | **Fabric.js** (v7, actively maintained) | shapes are **objects** you can select, move, recolour, delete, save as JSON, export to JPEG; exactly what undo/redo and "user2 moves the rectangle" need |
| Database | **PostgreSQL on Neon**: a **new database `drawboard`** in your Neon project | "forever" storage; you already know EF Core + Neon |
| Hosting | **Render**, Docker, **Frankfurt**, new web service | same as Tasks 4–5; Render supports WebSockets |
| CSS | Bootstrap 5 + Bootstrap Icons, with your own small theme (decide finally at piece 3) | you know it; time is short; "sellable" comes from design, not the framework |
| Nickname | stored in the browser (`localStorage`); asked once; changeable | no accounts needed |
| URLs | `/` = lobby · `/boards/{id}` = a board (works when typed directly) · `/api/boards` = list/create · `/hubs/board` = SignalR | readable and shareable |
| Board ids | `Guid` | hard to guess, unique without the database |
| Element ids | a `Guid` made **in the browser** when the shape is created | everyone refers to the same object |
| Deleting an element | **soft delete** (`IsDeleted = true`) | Undo of an erase must bring it back |
| Undo/Redo stacks | in the browser, per user, per board (survive a refresh via `sessionStorage`) | "each user has their own stack" |
| Conflicts | **a version number on every element** (optimistic concurrency) | see section 5 |

---

## 5. The core idea: per-user Undo/Redo with conflicts

This is the "smart idea" part the instructor will ask about. **Know this.**

### 5.1 Every element has a version
Each drawn element (a circle, a line, a text...) is one row: `Id`, `BoardId`, `Json` (what Fabric.js says it looks like), **`Version`**, `IsDeleted`, `CreatedBy`, `UpdatedAt`.
Every change (move, recolour, erase, restore) does `Version + 1`.

### 5.2 Every action I do goes on MY undo stack
An entry remembers: a **title** ("Add circle", "Move rectangle", "Erase line"), the element's **id**, what it looked like **before** and **after**, and the **version my action produced**.

### 5.3 Undo = "reverse my action, but only if nobody touched it since"
- If the element's current version **still equals** the version my action produced → nobody changed it → reverse it (and the reverse gets a new version).
- If the version is **different** → someone else changed that element after me → this entry is **dropped** (undoing it would wipe their work), and Undo moves on to my **previous** action.
  Following his hint, the app **says so**: *"Skipped 'Add rectangle': Ben changed it after you."*
- The server checks it **atomically** in one statement:
  `UPDATE … SET … , "Version" = "Version" + 1 WHERE "Id" = @id AND "Version" = @expected` → 1 row = done, 0 rows = conflict.
  (The same `ExecuteUpdateAsync` + returned-count idea as Task 5's toolbar. The general name is **optimistic concurrency**.)

### 5.4 His example, step by step
| Step | Who | Action | Element versions | user1's undo stack |
|---|---|---|---|---|
| 1 | user1 | adds circle **C** | C = v1 | [Add circle (C→v1)] |
| 2 | user1 | adds rectangle **R** | R = v1 | [Add circle (C→v1), Add rectangle (R→v1)] |
| 3 | user2 | **moves R** | R = **v2** | (unchanged; it's on user2's stack) |
| 4 | user1 | **Undo** | top entry expects R = v1, but R is v2 → **conflict → dropped**. Next entry expects C = v1 ✔ → **circle erased** (C = v2) | [] (redo stack: [Add circle]) |

Result: **the circle is deleted**, the rectangle stays where user2 moved it. Exactly what he asked for.

### 5.5 Redo
Undoing pushes the entry to my **redo** stack; Redo re-applies it with the same version check. Any **new** action clears my redo stack (normal editor behaviour).

### 5.6 Titles
Undo/Redo buttons show their next action as a tooltip ("Undo: Add circle" / "Redo: Move text"), plus a small "My history" list. Keyboard: **Ctrl/Cmd+Z**, **Ctrl/Cmd+Shift+Z**.

---

## 6. How the parts talk

```mermaid
flowchart LR
    A["Browser A<br/>Fabric.js canvas + SignalR client"] <-->|"WebSocket"| H["BoardHub (SignalR)<br/>one group per board"]
    B["Browser B"] <-->|"WebSocket"| H
    H --> S["BoardService<br/>versions, history"]
    S --> DB[("PostgreSQL (Neon)")]
    L["Lobby page"] -->|"GET/POST /api/boards"| API["Minimal API endpoints"] --> S
```

**Hub "conversation"** (Know the idea; exact code later):
- Browser → server: `JoinBoard(boardId, nickname)` (answer: everything on the board + who's online) · `AddElement` · `UpdateElement(…, expectedVersion)` · `RemoveElement(…, expectedVersion)` · `RestoreElement(…, expectedVersion)`.
- Server → everyone else on that board: `ElementAdded` · `ElementUpdated` · `ElementRemoved` · `UserJoined` / `UserLeft` · `HistoryEvent`.
- A conflict comes back only to the person who tried, with the reason (to show a message).

---

## 7. The pieces (deploy after every one)

| # | Piece | Done when… | Rough time |
|---|---|---|---|
| 1 | **Hello World, live**: `dotnet new web`, a static `index.html`, Dockerfile, Render service | the page opens on `onrender.com` | 30–45 min |
| 2 | **Database + first read**: Neon database `drawboard`, EF Core, `Board` model, migration, `GET /api/boards` → page shows "0 boards" | the live page reads from Neon | 45 min |
| 3 | **Lobby**: nickname (asked once, with a reason), board list, "New board", `/boards/{id}` opens directly | two browsers see the same list; a typed board URL works | 1 h |
| 4 | **The canvas**: Fabric.js fills the window minus the toolbar, resizes with it, zoom + pan, free drawing (local only) | drawing feels smooth; nothing overflows | 1 h |
| 5 | **Real-time**: SignalR hub, one group per board, new drawings broadcast | draw in one browser → appears in the other | 1–1.5 h |
| 6 | **"Forever"**: elements saved with versions; joining loads everything | refresh / join later → everything is still there | 1 h |
| 7 | **Tools**: select/move, pencil, rectangle, circle, line, text, colour, stroke width, eraser; changes and erases sync + save | all tools work in both browsers | 1.5–2 h |
| 8 | **Undo/Redo** (section 5): stacks, version checks, titles, conflict messages, shortcuts | his exact example works; titles visible | 1.5–2 h |
| 9 | **Extras**: JPEG export · thumbnails in the lobby · who's online · combined history panel | each one works live | 1.5–2 h |
| 10 | **"Sellable" polish**: product name + logo, lobby design, empty states, friendly messages, phone/touch check | you'd show it to an investor | 1.5 h |
| 11 | **Video + email** | sent | 1 h |

**Total ≈ 12–15 hours.** A realistic plan: pieces 1–6 on 29–30 Dec · 7–8 on 31 Dec · 9–10 on 1 Jan · 11 on 2 Jan.
**If time runs out:** 1–8 + colours + eraser + JPEG are the must-haves; thumbnails/history next; pages/permissions skipped.

---

## 8. "Sellable" checklist (piece 10)

- [ ] A product **name** and simple logo (yours to choose), used in the tab title, navbar, and the email
- [ ] The lobby looks like a product: board **cards with thumbnails**, "last edited" times, a clear **New board** button
- [ ] An **empty state** ("No boards yet — create the first one") instead of a blank page
- [ ] The nickname shown as a coloured **avatar** (initials); **who's online** on the board page
- [ ] A clean **toolbar**: icons + tooltips, the active tool highlighted, colour picker, undo/redo with titles
- [ ] **Friendly messages** for every surprise: conflicts, lost connection ("Reconnecting…"), board not found
- [ ] Works on a **phone** (touch drawing, toolbar fits)
- [ ] No leftover template text, no console errors, no `localhost`

---

## 9. What the video must show (no audio, ≥1080p, landscape, full screen)

1. The lobby: enter a nickname → board list (with thumbnails) → **create a board**.
2. A **second browser** (incognito, another nickname) joins the same board, from the list **and** by a typed URL.
3. **Both windows side by side**, drawing **at the same time**; changes appear live.
4. Tools and colours, text, moving shapes, **erasing**.
5. **His Undo example exactly**: user1 circle → user1 rectangle → user2 moves the rectangle → user1 Undo → **the circle disappears** (+ the "Skipped…" message). Show the **titled** Undo/Redo.
6. **Refresh** / join later → everything is still there.
7. **Resize** the window, **zoom**, **scroll**.
8. **Export to JPEG**, combined history (if done).

---

## 10. Open questions (decide as we go)

- Live movement while dragging (others see it move) vs only on release. Start with **on release**, add throttled live moves if time allows.
- Deleting whole boards: not required, and anyone could delete anyone's board. **Skip**, unless time allows (with a confirmation that isn't a browser `alert`).
- Final CSS choice (Bootstrap vs another from his list): decide at piece 3.

---

## 11. New terms (glossary)

| Term | Meaning | Label |
|---|---|---|
| **SignalR** | ASP.NET Core library for real-time messages between server and browsers | Know |
| **WebSocket** | a connection that stays open, so the server can push messages any time | Know |
| **Hub** | the SignalR class with methods the browser can call (and vice versa) | Know |
| **Group** | a named set of connections, here one per board: "send to everyone on board X" | Know |
| **Fabric.js object** | a shape on the canvas you can select/move/style; can be saved as JSON | Know |
| **Optimistic concurrency** | don't lock; check a version number when saving; 0 rows changed = someone was faster | Know |
| **Soft delete** | mark as deleted instead of removing the row, so it can be restored | Know |
| `localStorage` / `sessionStorage` | small browser storage: kept forever / only for this tab | Look up |
| Throttling | send at most N updates per second | Look up |
