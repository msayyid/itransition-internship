# Task #3: LCM web method (C#)

**Deadline:** Sunday 20 Dec 2026 (UTC; you can submit several times)
**Language:** C# (the language of my specialisation)
**Submit to:** the `submit-1-2-3` channel on Discord (or as a private message to `@ilearning.bot`)

---

## 1. What the task is, in plain words

Build a **tiny web service** with one address. Someone opens that address in a browser and adds two numbers, `x` and `y`. The service answers with the **lowest common multiple (LCM)** of the two numbers, as plain text. Then **put the service on the internet** so the bot can call it.

Example, if the service lived at `http://myhost.com/app/my_email_here`:
```
http://myhost.com/app/my_email_here?x=4&y=6      ->   12
```
The browser shows just `12`, with no page around it.

## 2. The exact requirements (from the instructor)

1. A web method reachable by **HTTP GET**, taking two **natural numbers** `x` and `y` as **query parameters**.
2. It returns their **lowest common multiple**, a natural number.
3. The result is a **plain text string with only digits**, not HTML, not JSON, nothing else around it.
4. If **either** `x` or `y` is **not a natural number**, return the string `NaN`.
5. It must be **deployed on the internet**, at a URL that **ends with my email address**, where **every character except English letters and digits is replaced by an underscore** `_`.
   - `p.lebedev@itransition.com` becomes `p_lebedev_itransition_com`
   - `md.smith2@m-srv.com` becomes `md_smith2_m_srv_com`
   - so the full URL looks like `http://something.something.com:port/something/p_lebedev_itransition_com`
6. When submitting, add `?x={}&y={}` to the end of the URL (the braces are written literally; the bot fills them in).
7. It's recommended to **wake the server up** before each submission (free hosts go to sleep when nobody uses them).

## 3. How to submit

In `submit-1-2-3`, send one message:
```
!task3 your.registration.email@here.com http://your.host.com/path/your_email_with_underscores?x={}&y={}
```
- The first email is the **normal** registered one (with `@` and dots).
- The URL ends with the **underscore version** of the same email, then `?x={}&y={}`.
- Don't add anything else to the message. A script reads it.
- If something odd happens (an empty reply from the bot, say), it's probably a Discord problem, so try again in an hour or two. "Not accepted" or "failed test" means the solution is wrong.

---

## 4. Ideas to understand

### HTTP GET and query parameters
Opening an address in a browser sends an HTTP **GET** request. Everything after `?` is the **query string**: pairs written `name=value`, joined with `&`.
```
/app/my_email?x=4&y=6
               ^   ^
               |   second parameter: y = "6"
               first parameter: x = "4"
```
**Know:** the values always arrive as **text** (`"4"`, not the number 4), so I have to check and convert them myself. That's why "is this a natural number?" is the heart of this task.

### Natural number
The usual meaning for this task: **a whole number from 1 upward** (1, 2, 3, ...). That means these are **not** natural, so the answer is `NaN`:
- `0` (the LCM with 0 would be 0, which isn't a natural number either)
- negative numbers: `-3`
- decimals: `1.5`, `2.0`
- text: `abc`, `five`
- an empty value: `?x=&y=6`
- a missing parameter: `?y=6`
- things like `1e3`, `0x10`, `1,000`, `+5`

**Open question to settle:** are leading zeros (`007`) or spaces around the number allowed? The task doesn't say. I'll decide on one rule, and I can ask in the chat (the instructor says asking is the right thing to do).

### LCM and GCD
- The **greatest common divisor (GCD)** of two numbers is the biggest number that divides both. GCD(12, 18) = 6.
- The **lowest common multiple (LCM)** is the smallest number both divide into. LCM(12, 18) = 36.
- They're linked: `LCM(a, b) = a / GCD(a, b) * b`. Divide **first**, then multiply (a smaller number in the middle, so less risk of overflow).
- **Euclid's algorithm** finds the GCD: repeat `(a, b) = (b, a % b)` until `b` is 0, and the answer is `a`.

### Big numbers
The test might use huge numbers, and an LCM can be much bigger than either input (LCM of two 20-digit numbers can have 40 digits). A `long` would overflow without warning. **`System.Numerics.BigInteger`** has no size limit, and has `BigInteger.TryParse`, `BigInteger.GreatestCommonDivisor`, and handles the multiplication. (**Know:** why `BigInteger`; it's the same reason as in Task 2.)

### Plain text, not JSON
In a Minimal API, returning a plain `string` from the endpoint sends it as `text/plain`. Check that the browser shows only the digits (no quotes, no `{ }`). If it shows `"12"` with quotes, it's being sent as JSON.

### Deployment
"Deploy" means running my program on someone else's always-on computer, so it has a public address. The instructor lists these host options: **Azure, Amazon, Render, Somee, Vercel, Netlify**. Which one I pick comes **after** it works locally. I have the GitHub Student Developer Pack, so it's worth checking what hosting it includes. Free hosts usually **sleep** after a while with no traffic, and the first request wakes them up slowly. That's why the instructor says to open the URL before submitting.

---

## 5. What to know, look up, or skip

| | Examples |
|---|---|
| **Know this** | query parameters arrive as text; validate before using; what a natural number is here; LCM = a / GCD * b; why `BigInteger`; plain text vs JSON; what deploying means and why free hosts sleep |
| **Look up when needed** | Minimal API syntax (`app.MapGet`), reading query values (`context.Request.Query`), `BigInteger.TryParse`, `BigInteger.GreatestCommonDivisor`, `Results.Text`, host-specific deployment steps |
| **Skip** | web server internals, HTTP details beyond GET, anything about HTTPS certificates (the host handles it) |

---

## 6. Plan: small pieces, a check after each

| # | Piece | How I check it |
|---|---|---|
| 1 | Create the project and run it locally | the browser shows the template's "Hello World!" |
| 2 | An endpoint at my own path (the email with underscores) that returns a fixed text | opening the path in the browser shows that text |
| 3 | Read `x` and `y` from the query string and show them back | `?x=4&y=6` shows `4 6`; a missing one is handled |
| 4 | A function `IsNatural(text)` that says whether text is a natural number | a table of good and bad inputs gives the right answers |
| 5 | A function `Lcm(a, b)` | `Lcm(4, 6) = 12`, `Lcm(21, 6) = 42`, and a big-number case |
| 6 | Put it together: valid gives the LCM, invalid gives `NaN` | all the test cases in section 7 |
| 7 | Deploy | opening the public URL from my phone (not on my home network) works |
| 8 | Submit, then check the bot's reply | "accepted" |

### Commands for piece 1
```bash
cd itransition-internship
mkdir task3-lcm && cd task3-lcm
dotnet new web -n lcmapi          # a distinct lowercase name (macOS ignores capitals in names)
cd lcmapi
dotnet run                        # prints a local address like http://localhost:5xxx
```

---

## 7. Test cases (check them locally with the browser or `curl`)

```bash
curl "http://localhost:5000/your_email_with_underscores?x=4&y=6"      # use your real port
```

| x | y | expected |
|---|---|---|
| 4 | 6 | `12` |
| 21 | 6 | `42` |
| 12 | 18 | `36` |
| 100 | 75 | `300` |
| 7 | 13 | `91` |
| 1 | 1 | `1` |
| 12345678901234567890 | 98765432109876543210 | `1354807012498094801236261410` |
| 18446744073709551616 | 18446744073709551617 | `340282366920938463481821351505477763072` |
| 0 | 5 | `NaN` |
| -3 | 6 | `NaN` |
| 1.5 | 2 | `NaN` |
| abc | 2 | `NaN` |
| (empty) | 6 | `NaN` |
| (missing) | 6 | `NaN` |
| 4 | (missing) | `NaN` |

Also check: the answer has **only digits** (or `NaN`), nothing else, and no quotes.

---

## 8. Checklist before submitting

- [ ] Works locally for every row of the test table
- [ ] The response is plain text, with no HTML, no JSON, no quotes
- [ ] The path ends with my email, **every non-letter, non-digit character turned into `_`**
- [ ] Deployed, and the **public** URL works from another network (my phone on mobile data)
- [ ] I opened the URL just before submitting, to wake the server
- [ ] The message is `!task3 <normal email> <URL>?x={}&y={}`, with the literal `{}`
- [ ] Code committed and pushed to the repo (no secrets in it)

## 9. My notes and questions
-
