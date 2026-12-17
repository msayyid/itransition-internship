# Task 3 notes: LCM web method in C# (revision notes)

These are my revision notes for Task 3 of the Itransition .NET internship (group #146).
The task was accepted by the bot on 17 Dec 2026, and this was my first deployment.

How to use this file: read "The big picture" and "The final program" first. Then read the mistakes table (it is the most useful part for the defense), and finish with the self-test questions.

Labels used everywhere:
- **Know this** = I must be able to explain it without looking.
- **Look up** = I only need to remember that it exists and where to find it.
- **Skip** = not needed for this task.

---

## 1. The task in plain words

Build a small web service in C# that:

1. Answers a **GET** request.
2. Takes two **natural numbers**, `x` and `y`, from the query string (`?x=4&y=6`).
3. Returns their **lowest common multiple (LCM)** as **plain text** (digits only, no HTML, no JSON).
4. If `x` or `y` is not a natural number, returns the text `NaN`.
5. Is **deployed publicly**, and its URL **ends with my registration email**, where every character that is not an English letter or digit is replaced by `_`.
   Example: `p.lebedev@itransition.com` becomes `p_lebedev_itransition_com`.

Submission (Discord, `#submit-1-2-3` or a private message to `@ilearning.bot`):

```
!task3 <registration email> <url>?x={}&y={}
```

The `{}` are typed literally. The bot fills them in. Wake the server up before submitting (free hosts go to sleep).

---

## 2. The big picture (flow)

```
Browser / bot
   |  GET https://<host>/<my_email_slug>?x=4&y=6
   v
Render (always-on computer that runs my Docker container)
   |
   v
ASP.NET Core Minimal API (Program.cs)
   |  route matches "/<my_email_slug>"
   |  x = "4", y = "6"          <- both arrive as TEXT
   v
TryGetNatural(x), TryGetNatural(y)
   |  not natural (or missing)? --------> return "NaN"
   v
Lcm(num1, num2)  (BigInteger maths)
   v
result.ToString()  --------> plain text answer, e.g. "12"
```

Three ideas carry the whole task:

1. **Query values are text.** `?x=4` gives the *string* `"4"`, never the number 4.
2. **"Natural number" means a whole number of 1 or more.** `0`, negatives, decimals, letters, empty and missing values must all give `NaN`.
3. **Numbers can be huge, so `int`/`long`/`double` are not safe.** Use `BigInteger`.

---

## 3. Concepts (with the "why")

### 3.1 HTTP GET and the query string (Know this)
- A GET request asks the server for something. A browser address bar always sends GET.
- The query string is the part after `?`: `?x=4&y=6`. It carries named values, separated by `&`.
- Everything in it is text.
- In a URL, `+` means a space. To send a real plus sign you write `%2B`. A space is `%20`.

### 3.2 Minimal API (Know this)
- `dotnet new web` creates a tiny ASP.NET Core app: one `Program.cs`, no controllers.
- `app.MapGet(route, handler)` means: "when a GET request arrives at this route, run this handler and send back what it returns".
- Handler parameters named `x` and `y` are filled in automatically from the query string with the same names.
- `string x` is **required**: if it is missing, ASP.NET refuses the request with an error page.
- `string? x` (with `?`) means **optional**: if it is missing, `x` is `null`, and my code can answer `NaN` itself.
- If a handler returns a `string`, the response is plain text. That is exactly what the task wants.

### 3.3 Why `Map` is not enough, use `MapGet` (Know this)
`Map` answers every kind of request (GET, POST, ...). `MapGet` answers only GET. The task says GET.

### 3.4 Parsing text into a number safely (Know this)
- `BigInteger.TryParse(text, ..., out number)` tries to read text as a number.
  - It returns `true` or `false` (did it work?).
  - It puts the number in `out number`.
  - **If it returns false, `number` is just 0. Ignore it.**
- The default `TryParse` is too lenient: it accepts spaces (`" 5"`) and signs (`"+5"`, `"-5"`).
- `NumberStyles.None` means "digits only", nothing else. That is my rule for "natural".
- `CultureInfo.InvariantCulture` means "don't depend on the computer's regional settings".
- Parsing alone is not enough: `"0"` parses fine but is not natural, so I also check `number <= 0`.
- Side effect of digits-only: `"007"` is accepted and read as 7. The task doesn't say anything about leading zeros, so I kept this.

### 3.5 Nullable types: `string?` and `BigInteger?` (Know this)
- `string?` = a string that may be `null` (missing).
- `BigInteger?` = a BigInteger that may be missing. It is a *wrapper* around the number.
- After checking that it isn't `null`, I still have to unwrap it to use it as a plain `BigInteger`: write `num1.Value`.
- My helper returns `null` to mean "not natural", so the handler can check `is null`.

### 3.6 BigInteger (Know this)
- Lives in `System.Numerics` (needs `using System.Numerics;`).
- Can hold numbers of any size. `int` tops out around 2.1 billion, `long` around 9.2 x 10^18.
- Instructor's trap: LCM(4294967297, 5000000001) = 21474836489294967297. That is larger than `long` can hold, so `int`, `long` and `double` solutions give a wrong answer. (If `long` overflowed, the product would wrap around to the wrong number 3028092415585415681.)

### 3.7 LCM and GCD (Know this)
- GCD = greatest common divisor (the biggest number that divides both).
- **LCM(a, b) = (a / GCD(a, b)) x b**
- Divide first, then multiply. It gives the same answer as `a x b / gcd`, but the number stays smaller on the way.
- Example: a=4, b=6. GCD=2. LCM = (4/2) x 6 = 12.
- `BigInteger.GreatestCommonDivisor(x, y)` does the GCD for me (Look up, don't memorize).
- GCD can't be 0 here, because both numbers are at least 1, so there is no divide-by-zero.

### 3.8 `&&`, `||` and short-circuiting (Know this)
In `A && B`, if A is false, B isn't evaluated at all. In `a is null || b is null`, if the first is true, the second isn't checked. Both are fine here.

### 3.9 Local functions in top-level statements (Know this)
`Program.cs` has no `Main` or class. Statements run top to bottom. I can declare small functions (`TryGetNatural`, `Lcm`) right in the file and call them from the handler.

### 3.10 The email slug (Know this)
Replace every character that is not an English letter or digit with `_`.
`norbaevmukhammadsaiid@gmail.com` becomes `norbaevmukhammadsaiid_gmail_com` (the `@` and the `.` each became `_`).
Both the route and the submission must use the same registration email.

---

## 4. Setup (what I did)

```bash
cd itransition-internship
mkdir task3-lcm && cd task3-lcm
dotnet new web -n lcmapi
cd lcmapi
dotnet run           # prints: Now listening on: http://localhost:5069
```

Open `http://localhost:5069` and you see "Hello World!". Stop it with Ctrl+C.

The project folder is `task3-lcm/lcmapi/`. Files that matter:
- `Program.cs` is the whole program.
- `lcmapi.csproj` is the project file (tells .NET what this is).
- `Dockerfile` and `.dockerignore` are for deployment (section 7).

---

## 5. The final program (commented)

Note: this is my working version from the build-up, with the final fixes applied (`return "NaN"`, `.Value`, `ToString()`). If it differs from my real `Program.cs`, trust the real file and fix this copy.

```csharp
using System.Globalization;   // NumberStyles, CultureInfo (for parsing)
using System.Numerics;        // BigInteger

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Turns text into a natural number (1, 2, 3, ...).
// Returns null if the text is missing or not a natural number.
BigInteger? TryGetNatural(string? x)
{
    // NumberStyles.None - allows only decimal digits (no spaces, no + or -)
    // CultureInfo.InvariantCulture - makes parsing independent of regional settings
    bool result = BigInteger.TryParse(x, NumberStyles.None,
        CultureInfo.InvariantCulture,
        out BigInteger number);

    // parse failed, or it parsed to 0 -> not natural
    if (!result || number <= 0)
    {
        return null;
    }

    return number;
}

// home page, just to check the server is alive
app.MapGet("/", () =>
{
    return "Hello World!";
});

// lowest common multiple: (x / gcd) * y
BigInteger Lcm(BigInteger x, BigInteger y)
{
    BigInteger gcd = BigInteger.GreatestCommonDivisor(x, y);

    return (x / gcd) * y;
}

// my email with every non-letter/digit replaced by _ (the task says the URL must end with it)
var myEmail = "norbaevmukhammadsaiid_gmail_com";

// MapGet: this route answers only GET requests
// string? = the value may be missing (null)
app.MapGet($"/{myEmail}", (string? x, string? y) =>
{
    BigInteger? num1 = TryGetNatural(x);
    BigInteger? num2 = TryGetNatural(y);

    // either one missing or not natural -> the task wants the text NaN
    if (num1 is null || num2 is null)
    {
        return "NaN";
    }

    // .Value unwraps the BigInteger? into a plain BigInteger
    var result = Lcm(num1.Value, num2.Value);

    // both returns are strings -> plain text response
    return result.ToString();
});

app.Run();
```

Line-by-line summary of the two important pieces:
- `TryGetNatural`: parse digits only, reject failure and zero, return the number or `null`.
- Handler: get both numbers, answer `NaN` if either is missing, otherwise `Lcm(...)` as text.

---

## 6. Tests (try to DISPROVE the code, not confirm it)

The instructor's lesson: don't test only `2` and `3` (`x*y` also gives 6). Pick inputs that would break a wrong solution.

Open in the browser: `http://localhost:5069/<my_slug>?x=...&y=...`

| x | y | expected | why it matters |
|---|---|---|---|
| 4 | 6 | `12` | GCD is not 1 (`x*y` would give 24) |
| 21 | 6 | `42` | |
| 12 | 18 | `36` | |
| 100 | 75 | `300` | |
| 7 | 13 | `91` | coprime numbers |
| 1 | 1 | `1` | smallest natural numbers |
| 007 | 1 | `7` | leading zeros accepted by my digits-only rule |
| 12345678901234567890 | 98765432109876543210 | `1354807012498094801236261410` | bigger than `long` |
| 4294967297 | 5000000001 | `21474836489294967297` | instructor's trap |
| 0 | 6 | `NaN` | zero is not natural |
| -5 | 6 | `NaN` | negative |
| 1.5 | 6 | `NaN` | decimal |
| abc | 6 | `NaN` | text |
| (empty) `?x=&y=6` | 6 | `NaN` | empty |
| 4 | (missing) | `NaN` | missing parameter |
| `%205` (" 5") | `%2B5` ("+5") | `NaN` | spaces and signs rejected |

(Expected LCM values were checked with Python.)

---

## 7. Deployment (first time ever)

### 7.1 What hosting is (Know this)
Hosting means someone else's always-on computer runs my program, so it has a public address. I used **Render** (free plan). Render takes my code from GitHub, builds it using my Dockerfile, runs it, and gives it a URL like `https://<name>.onrender.com`.

The instructor said that free hosting for trivial student tasks exists, including for .NET (Somee, Render with Docker, free tiers of big providers; ngrok to your own machine is a last resort). He also said I must learn to read the host's logs.

### 7.2 What Docker is (Know this)
- Docker packs my app and the .NET runtime into one "box" (a container) that runs the same on any computer.
- A `Dockerfile` is the recipe for the box.

### 7.3 The Dockerfile, line by line

```dockerfile
# Stage 1: a big image with the .NET tools, used only to build the app
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish -c Release -o /out

# Stage 2: a small image with only what's needed to run the app
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# Render sends traffic to port 10000, so make the app listen there
ENV ASPNETCORE_HTTP_PORTS=10000
ENTRYPOINT ["dotnet", "lcmapi.dll"]
```

- `FROM ... sdk:10.0 AS build` starts a temporary "workshop" image with all the .NET tools.
- `WORKDIR /src` is the folder inside the box where the next commands run.
- `COPY . .` copies my project files into the box.
- `RUN dotnet publish -c Release -o /out` turns the source code into a finished app in `/out`.
- `FROM ... aspnet:10.0` starts a second, smaller image: it can run an app but can't build one.
- `COPY --from=build /out .` copies only the finished app from the first stage.
- `ENV ASPNETCORE_HTTP_PORTS=10000` tells the app which port to listen on. Render forwards visitors to port 10000.
- `ENTRYPOINT ["dotnet", "lcmapi.dll"]` is the command that starts the app.

Why two stages? The final image stays small and doesn't contain the build tools or my source code.

`.dockerignore`:
```
bin/
obj/
```
It stops my local build folders from being copied into the box and causing clashes.

### 7.4 Render settings I used
- New > Web Service > connect the GitHub repo `itransition-internship`
- Language: Docker
- Root Directory: `task3-lcm/lcmapi` (so Render finds the Dockerfile)
- Region: Frankfurt (closest to London)
- Instance type: Free
- Deploy, then watch the Logs until it says Live

### 7.5 Things to remember (Know this)
- Free instances sleep after about 15 minutes with no requests. The first request afterwards takes about 30 seconds. **Open the URL and wait for the answer before any submission.**
- If a build fails, the log says why. Reading the last lines of the log is the skill to practise.
- A Render service needs the app to listen on the right port. In this setup that is 10000 (default port on Render), set in the Dockerfile.
- Since .NET 8, the container default port is 8080, not 80. That is why the port has to be set explicitly.

### 7.6 Submit
```
!task3 <registration email> https://itransition-internship-d5py.onrender.com/norbaevmukhammadsaiid_gmail_com?x={}&y={}
```
Bot reply: "The solution for the Task 3 is accepted." (17 Dec, 22:36).

---

## 8. Mistakes I made (and fixes), the most useful table for the defense

| # | What went wrong | Why | Fix |
|---|---|---|---|
| 1 | Stray `using` lines (`Mvc.Routing`, `Runtime.Serialization`, `Reflection.Metadata.Ecma335`) | autocomplete added them by accident | delete any `using` that is greyed out |
| 2 | Declared `Lca`, called `lca` | C# is case-sensitive | make the names identical |
| 3 | Named it LCA | LCA is something else (lowest common ancestor); I wanted the lowest common **multiple** | rename to `Lcm` |
| 4 | Missing `;` after `app.Map(...)` | every statement ends with `;` | add it |
| 5 | `app.Map` | answers every HTTP method | use `MapGet` |
| 6 | `(x, y) =>` with no types | C# cannot guess the types | give them types |
| 7 | `string y` crashed when `y` was missing | non-nullable means "required" | use `string? y` |
| 8 | `int` parameters for the numbers | ASP.NET would reject `abc` itself, and big numbers don't fit | take `string?` and parse myself |
| 9 | Default `TryParse` accepted `" 5"` and `"+5"` | default is lenient | `NumberStyles.None` plus `InvariantCulture` |
| 10 | Printed `0` for failed parses and looked confusing | `number` is 0 after a failed `TryParse` | check the bool, ignore the number |
| 11 | `Lcm(num1, num2)` didn't compile | `BigInteger?` can't be passed where `BigInteger` is wanted | `.Value` |
| 12 | `return null;` plus `return result;` | a handler's returns must be the same kind, and the task wants text | return `"NaN"` and `result.ToString()` |
| 13 | Handler crashed on invalid values | the `null` return was still there after I fixed the other return | change **every** return, not just one |
| 14 | `Lcm(int, int)` as a placeholder | would overflow on big numbers | `Lcm(BigInteger, BigInteger)` |

---

## 9. Debug checklist (if something breaks again)

1. Read the red error. Hover over the red underline in Rider; it tells you what's wrong.
2. Is it a typo? Check case (`Lcm` vs `lcm`), missing `;`, unbalanced `{}` or `()`.
3. Try the simplest case first: `?x=4&y=6` should show `12`.
4. Make the handler print the raw inputs to see what really arrives.
5. Test the awkward cases: missing, empty, `0`, negative, decimal, text, huge.
6. Deployed version misbehaves but local is fine? Read the Render logs. Check the port setting.
7. Deployed version times out? It is probably asleep. Wait 30-60 seconds and try again.

---

## 10. Instructor's lessons from this task

- "Don't try to confirm that your code works. Try to disprove it. Honestly try. Really hard. Only if you fail may you hope it works." (his example: an LCM of 4294967297 and 5000000001.)
- "It works perfectly when I test it locally. What values did you try? 2 and 3." (the example of bad testing)
- Free hosting exists for student tasks, including for .NET. Learn to read logs.
- No code is accepted from screenshots, Word or archives. Source code is submitted as a link to a public git repo (important for Task 4).

---

## 11. What to know / look up / skip (summary)

| Topic | Label |
|---|---|
| Query string values are text | Know this |
| Natural number = whole number of 1 or more | Know this |
| `string` is required, `string?` is optional | Know this |
| `Map` vs `MapGet` | Know this |
| `TryParse` returns bool, `number` is 0 on failure | Know this |
| `NumberStyles.None` = digits only | Know this |
| `BigInteger` and why `int`/`long`/`double` fail | Know this |
| LCM = (a / gcd) x b | Know this |
| `BigInteger?` needs `.Value` | Know this |
| Handler returns must all be strings | Know this |
| Free host sleeps; wake it before submitting | Know this |
| What Render and a Dockerfile do, in one sentence each | Know this |
| `BigInteger.GreatestCommonDivisor` | Look up |
| `CultureInfo.InvariantCulture` details | Look up |
| `ASPNETCORE_HTTP_PORTS` / port binding on hosts | Look up |
| Render dashboard clicks | Look up |
| Docker layers, images, registries | Skip |
| Optimising LCM speed | Skip (Euclid's GCD is already fast) |
| Other hosts (MonsterASP, Somee, Azure) | Skip for now |

---

## 12. Self-test (answer without looking, then check)

1. Why do `x` and `y` arrive as strings, even when the URL shows `?x=4`?
   *Query string values are text; I have to parse them myself.*
2. What does `string?` mean, and why did I need it?
   *The value may be `null`. A missing `y` would otherwise crash the request instead of letting me answer `NaN`.*
3. What is a natural number in this task, and which inputs give `NaN`?
   *Whole numbers of 1 or more. `0`, negatives, decimals, letters, empty and missing give `NaN`.*
4. Why `BigInteger` and not `long`?
   *Results can be larger than `long` (for example the instructor's 21474836489294967297).*
5. What does `NumberStyles.None` do?
   *Allows digits only, so spaces and signs are rejected.*
6. After `TryParse` returns false, what is `number`? Should I use it?
   *It is 0. No, ignore it.*
7. Write the LCM formula and say why you divide first.
   *(a / gcd) x b. The intermediate numbers stay smaller.*
8. What does `.Value` do on a `BigInteger?`?
   *Unwraps it into a plain `BigInteger` after I know it isn't null.*
9. Why must both `return` lines in the handler return strings?
   *A handler needs one result type, and the task wants plain text.*
10. Why did `return null;` crash?
    *Because the handler is supposed to return text, and I had changed only one return.*
11. What does Render do for me?
    *Rents an always-on computer: it builds my code with the Dockerfile, runs it, and gives it a public URL.*
12. Why two stages in the Dockerfile?
    *The first builds the app (big image with tools); the second only runs it (small image).*
13. Why can the first request after a while be slow?
    *The free instance sleeps after about 15 minutes idle and has to wake up.*
14. What is the port setting for, and what value did I use?
    *It tells the app which port to listen on; 10000, the one Render forwards traffic to.*
15. Why does the test with only `2` and `3` prove nothing?
    *`x*y` also gives 6 for them. Good tests use numbers with a common factor, and huge numbers.*

---

## 13. Defense script (what I can say in 1 minute)

"The service is an ASP.NET Core Minimal API with one GET route, which is my email with every non-alphanumeric character replaced by an underscore.
It reads `x` and `y` from the query string as strings, because query values are text. I parse them with `BigInteger.TryParse` and `NumberStyles.None`, so only digits are accepted, and I reject zero. If either one is missing or not natural, I return the text `NaN`.
Otherwise I compute the LCM as the first number divided by the GCD, times the second. I use `BigInteger` because results can exceed `long`. I return it as plain text.
I tested numbers that would break wrong solutions, like 4 and 6, huge numbers, and 4294967297 with 5000000001.
For deployment I wrote a two-stage Dockerfile: the first stage builds with the .NET SDK, the second runs the published app on the ASP.NET runtime and listens on port 10000. Render builds it from my GitHub repo and hosts it on the free plan, which sleeps when idle, so I wake it up before submitting."

Possible live changes the instructor might ask for, and where I'd edit:
- "Make it work with three numbers": change the handler to take `z` and compute LCM of LCM (`Lcm(Lcm(a, b), c)`).
- "Also accept 0 as valid": change `number <= 0` to `number < 0` (and handle gcd = 0).
- "Return JSON": return an object instead of a string.
- "Reject leading zeros": check that the text doesn't start with `0` before parsing.
- "Different route": change `myEmail` (or the route string).