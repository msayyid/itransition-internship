# Task 6 — Fake Movie Store with Generated Trailers

**Itransition .NET internship · Mukhammadsaiid Norbaev**
Posted Mon 21 Dec 2026 · status: **not started**

Summarised from `Task6.pdf` (4 page images; checked 21 Dec: no hidden text, no AI trap) and the instructor's Discord hints. Re-read the PDF itself for the screenshots.

Save as `task6-movies/task6-description.md`.

---

## Deadline
- Submit **before the course project starts (03.01.27)**.
- After that, it's only accepted **after the project defense**, with a **lower grade**.

## The idea
A **single-page web app** that shows an endless catalogue of **fake movies**, all generated from a **seed**, each with a **generated trailer** that plays in the browser.

- No registration or login.
- **All generation happens on the SERVER** from the seed. The browser may only play animations.
- Generated data is **not stored** in a database (a DB is allowed only for lookup tables).
- **"YOU CAN (AND MUST) USE 3RD-PARTY LIBRARIES."**
- AI services **may** help generate the *data*: "better results if AI generates data, not code that generates data".

## Toolbar (one row)
- **Language/region:** English (USA) + at least one more (e.g. German or Ukrainian).
- **Seed:** user-entered, at least 48-bit, plus a **"random seed"** button.
- **Average likes per movie:** 0–10, fractions allowed.
- **Average reviews per movie:** 0–10, fractions allowed.
- Data updates **live** as values change (no Enter, no extra button), and appears **immediately** on page load.

## Fractions are probabilistic
- Likes **0** = none. **0.5** = each movie has 1 or 0 likes, 50/50. **10** = exactly 10 each.
- Shown likes are always **whole numbers** (clicks). E.g. **1.2** → 1 or 2 likes per movie, with **1 four times as often** as 2.

## Two views
- **Table View** with **pagination** (no infinite scroll).
- **Gallery View** with **infinite scroll**.
- Any parameter change resets to page 1 / the top.
- **No hardcoded end** to the data.

## Each movie (row or card)
- Index (from 1), **title**, **actors** (personal names), **year**, **genre**.
- **Trailer:** hidden in the table, expandable.
- **Reviews and likes:** hidden by default, expandable.
- Table rows **expand/collapse without a page reload**, showing:
  - a **trailer freeze frame with the correct title drawn on it**
  - a **Play** button
  - the review texts

## Localisation
- Title, actor names and genre are **in the chosen language** and realistic for it. Nonsense like "Fast Carrot Plus" is OK; **lorem ipsum is not**.
- Movies for each language are generated **independently** (no translating).
- **No hardcoded region-specific words in the code.** Locale data comes from **external resources** (lookup tables, config files, datasets), so languages can be added **without code changes**.
- Use a **3rd-party fake-data library** (C#: **Bogus**) and extend it through its API if needed.

## Independence (the tricky part)
- Changing **likes** changes **only** like counts.
- Changing **reviews** only **adds/removes** reviews.
- Changing **seed or region** changes titles, actors, genres, review texts **and trailers**.
- Core content depends **only on seed + record index**.
- **Seeds:** the RNG seed = a combination of the user seed and the page number (a simple multiply-add is enough).
- The **same seed must give identical data on any device, any day.**

## Trailers: the most important part
- Playable in the browser, **reproducible from the seed**, **5–10 seconds**, the **movie title inside**, must **look like real video**.
- Suggested approach:
  - typographic **title animations** (random animation + random parameters)
  - extra captions ("THIS FALL", "JOHN SMITH JR.")
  - **2–3 randomly chosen pre-rendered clips from a large pool** (e.g. 500 clips → 500×500 combinations) with random colour correction, zoom and speed
  - random transitions
- **Sound** is optional but valued (music, thunder, blasts). **Fully generated clips** get kudos.
- **Not acceptable:** white noise, random blobs, stripes/circles, "3–8 clips reused", or hardcoding 10–20 videos.
- **Quality and variety of titles and trailers are graded separately.**

## Optional
- An **Export** button → a ZIP of the current table page's videos, each named by its movie title.
- **Series with seasons.**

## Instructor's hints (23–25 Dec)
- Write **tiny methods and reuse them**. E.g. a "do this x times" helper for fractions: do it floor(x) times, then once more with probability (x − floor(x)). 4.7 reviews → 4 always, plus a 5th with p = 0.7.
- Always use a **SEEDED** random, never an unseeded one (`Math.random` in JS; in C#, `new Random(seed)`).
- Use **several generators seeded from one another** (e.g. a movie generator, and for each movie a reviews generator seeded from it). Then changing likes/reviews only adds or removes items and **never changes titles/genres**.
- Libraries he mentioned: seedrandom (JS), underscore.js / FluentRandomPicker (random picking).

## Submit (a NEW email to p.lebedev@itransition.com)
Full name · deployed link · code link · a video (no audio) showing:
1. different regions
2. pagination
3. likes 0 → 0.5 → 5
4. changing the seed (the data changes)
5. the seed set back (the data returns)

## Notes for future me
- The **trailers** are the big, risky part. Plan them first and keep them simple but real-looking.
- The same "deploy first, redeploy every 10–20 minutes" rule applies.
- Never hard-code `localhost`.
