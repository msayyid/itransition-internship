# Task 5 — User Management App: Revision Notes

**Itransition .NET internship · Mukhammadsaiid Norbaev · submitted 29 Dec 2026**

| | |
|---|---|
| Live app | https://user-manager-norbaev1.onrender.com/ |
| Video | https://youtu.be/4PNse7l_L0Y |
| Code | `task5-users/usersapp/` |
| Stack | ASP.NET Core MVC (.NET 10) · EF Core 10 + Npgsql · PostgreSQL on Neon · cookie authentication · Bootstrap 5 + Bootstrap Icons · Humanizer · Docker on Render |

Labels used throughout:
- **Know** = be able to explain it without notes (the defense)
- **Look up** = understand it, look up the exact syntax when needed
- **Skip** = fine to ignore for now

The code below is the **reference version** of what we built. Your files may differ in comments or wording, but the logic is the same.

---

## 1. What the app does (the requirements, and where each one lives)

| Requirement | Where it's done |
|---|---|
| Unique index on e-mail **in the database**, not a check in code | `AppDbContext.OnModelCreating` → migration → `IX_Users_Email` |
| Catch the duplicate error and show a proper message | `UserService.RegisterAsync` (`catch … when 23505`) → `AccountController.Register` (`ViewData["Info"]`) |
| Table looks like a table, toolbar like a toolbar | `Views/Users/Index.cshtml` (Bootstrap table + `d-flex` toolbar) |
| Sorted (by last login) | `UserService.GetAllAsync` |
| Checkboxes, select-all, no labels | `Index.cshtml` + its `@section Scripts` |
| Block (text) / Unblock / Delete / Delete unverified (icons), no buttons in rows | `Index.cshtml` toolbar + `UsersController` actions |
| Before **every** request: user still exists and isn't blocked → otherwise login page | `Program.cs` → `OnValidatePrincipal` + `UserService.ExistsAndNotBlockedAsync` |
| Delete really deletes; deleted users can re-register; blocked can't log in | `ExecuteDeleteAsync`; unique index frees the e-mail; `Login` POST checks `Blocked` |
| Registration immediate + message; confirmation link: Unverified → Active (Blocked stays Blocked) | `RegisterAsync` (token) → `_Layout` link → `AccountController.Confirm` → `UserService.ConfirmAsync` |
| Unverified users can log in and do everything | nothing blocks them (only `Blocked` is checked) |
| CSS framework, works on mobile, status messages, tooltips, no alerts/animations | Bootstrap, `table-responsive`, TempData messages, `title` tooltips |

---

## 2. The big picture

### 2.1 Folders (Know)
```
usersapp/
├── Program.cs              ← services (DI) + the request pipeline
├── Controllers/            ← receive requests, decide what to show
│   ├── AccountController   ← register, login, logout, confirm
│   ├── UsersController     ← the table + toolbar actions   [Authorize]
│   └── HomeController      ← only Error() is kept (used on Render)
├── Services/UserService    ← ALL database logic for users
├── Data/AppDbContext       ← EF Core: the database as C# objects
├── Models/                 ← User (entity), RegisterViewModel, LoginViewModel
├── Enums/UserStatus        ← Unverified / Active / Blocked
├── Views/                  ← Razor pages (.cshtml) → HTML
├── Migrations/             ← EF's generated SQL steps (CREATE TABLE, CREATE UNIQUE INDEX)
└── Dockerfile              ← how Render builds and runs the app
```

### 2.2 MVC in one sentence each (Know)
- **Model**: the data (`User`, view models).
- **View**: the page template (`.cshtml`), turned into HTML **on the server**.
- **Controller**: receives the request, asks the service, and returns either a **View** (show a page) or a **Redirect** (send the browser to another address).

### 2.3 What happens on every request (Know)

```mermaid
flowchart LR
    B["Browser<br/>(sends the cookie automatically)"] --> R["UseRouting<br/>which action?"]
    R --> AN["UseAuthentication<br/>who is this? + OnValidatePrincipal:<br/>still exists and not blocked?"]
    AN --> AZ["UseAuthorization<br/>does the action need [Authorize]?"]
    AZ --> C["Controller action"]
    C --> S["UserService"]
    S --> DB[("PostgreSQL (Neon)")]
    C -->|"View(...) or RedirectToAction(...)"| B
```

The order matters: **routing → authentication → authorization**. Authorization can only decide "are you allowed in?" once routing knows *which* action, and authentication knows *who* you are.

### 2.4 The wristband analogy (Know)
| Code | Festival |
|---|---|
| Login POST checks the password | the gate staff check your ticket |
| `Claim` | one line printed on the wristband ("ID: 9", "Name: Emma") |
| `ClaimsIdentity` | the wristband itself (+ who issued it: "Cookies") |
| `ClaimsPrincipal` | the person wearing it |
| `SignInAsync` | seal it into an **encrypted, signed** cookie |
| `UseAuthentication` | every visit, the bouncer reads the wristband → `User` |
| `OnValidatePrincipal` | ...and checks it against the guest list (the DB) |
| `[Authorize]` | "wristband required" on this door |
| `SignOutAsync` | cut the wristband off |

---

## 3. The code, with comments

### 3.1 `Enums/UserStatus.cs`
```csharp
namespace usersapp.Enums;

// Stored in the database as TEXT ('Unverified', 'Active', 'Blocked'), see AppDbContext.
// The enum exists only in C#: the DB column accepts any text, so when you edit data by hand,
// use these exact words (case-sensitive), or EF can't read the row back.
public enum UserStatus { Unverified, Active, Blocked }
```

### 3.2 `Models/User.cs` (the entity = one row in "Users")
```csharp
using usersapp.Enums;

namespace usersapp.Models;

public class User
{
    public int Id { get; set; }                     // PRIMARY KEY by EF convention ("Id"), IDENTITY 1, 2, 3...
                                                    // deliberately NOT the e-mail: e-mails can change, Ids never do
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";         // UNIQUE INDEX in the database (AppDbContext)
    public string PasswordHash { get; set; } = "";  // never the password itself
    public UserStatus Status { get; set; } = UserStatus.Unverified;
    public DateTime RegisteredAt { get; set; }      // always UTC
    public DateTime? LastLoginAt { get; set; }      // ? = may be null = "never logged in"
    public string? ConfirmationToken { get; set; }  // null = e-mail already confirmed
}
```

### 3.3 `Data/AppDbContext.cs`
```csharp
using Microsoft.EntityFrameworkCore;
using usersapp.Models;

namespace usersapp.Data;

// EF Core's view of the database. Registered as Scoped: one per request.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // the TABLE NAME comes from this property name -> "Users"
    // (our first migration made a table "User" because this line was missing)
    public DbSet<User> Users { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // REQUIREMENT 1: the database itself guarantees unique e-mails, even with many
        // simultaneous writers. The migration turns this into:
        //   CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
        // Bonus: the index also makes "find user by e-mail" (login) fast.
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

        // store the enum as readable text instead of 0/1/2
        modelBuilder.Entity<User>().Property(u => u.Status).HasConversion<string>();
    }
}
```

### 3.4 View models (what a form is allowed to send)
```csharp
using System.ComponentModel.DataAnnotations; // [Required], [EmailAddress], [DataType]

namespace usersapp.Models;

// Only these fields can arrive from the sign-up form (safer than binding straight to User:
// nobody can sneak in Status=Active or an Id — "over-posting").
public class RegisterViewModel
{
    [Required]
    public string Name { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)] // asp-for makes it <input type="password">
    public string Password { get; set; } = ""; // any non-empty password is OK (the task says so)
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
```

### 3.5 `Program.cs`
```csharp
using System.Security.Claims;                       // ClaimTypes
using Microsoft.AspNetCore.Authentication;          // SignOutAsync
using Microsoft.AspNetCore.Authentication.Cookies;  // CookieAuthenticationDefaults, CookieAuthenticationEvents
using Microsoft.AspNetCore.Identity;                // IPasswordHasher, PasswordHasher
using Microsoft.EntityFrameworkCore;                // UseNpgsql
using usersapp.Data;
using usersapp.Models;
using usersapp.Services;

var builder = WebApplication.CreateBuilder(args);

// ===== PART 1: services = the toolbox DI hands out =====

builder.Services.AddControllersWithViews(); // MVC: controllers + Razor views

// The connection string: user-secrets on the Mac, env var ConnectionStrings__DefaultConnection on Render.
// EnableRetryOnFailure: a TEMPORARY failure (dropped connection, Neon waking up) is retried;
// real errors (like our 23505 duplicate) are NOT retried and still reach our catch.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsql => npgsql.EnableRetryOnFailure()));

builder.Services.AddScoped<UserService>(); // Scoped: one per request, like the AppDbContext it uses

// "when someone asks for IPasswordHasher<User>, give them a PasswordHasher<User>"
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// cookie login: after a correct password, the browser keeps a signed, encrypted "wristband"
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login"; // [Authorize] sends visitors without a wristband here

        // REQUIREMENT 5: runs on EVERY request that carries our cookie
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                // the user's id from the wristband (the NameIdentifier claim written at login)
                var idText = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                // this lambda isn't built by DI, so we ask THIS request's container for the Scoped service
                var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();

                // broken id, or the user was deleted/blocked -> take the wristband away
                if (!int.TryParse(idText, out int id) || !await userService.ExistsAndNotBlockedAsync(id))
                {
                    context.RejectPrincipal(); // THIS request now counts as "not logged in" -> [Authorize] redirects
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); // delete the cookie
                }
            }
        };
    });

var app = builder.Build();

// ===== PART 2: the pipeline = checkpoints every request passes, top to bottom =====

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error"); // on Render: a friendly error page, no details leaked
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();          // 1. WHICH action?
app.UseAuthentication();   // 2. WHO is this? (reads the cookie, runs OnValidatePrincipal, fills "User")
app.UseAuthorization();    // 3. ALLOWED into that action? ([Authorize])

app.MapStaticAssets();     // css, js, Bootstrap from wwwroot

// "/" -> Users/Index -> [Authorize] -> login page if you're not signed in
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Users}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
```

### 3.6 `Services/UserService.cs`
```csharp
using System.Security.Cryptography;   // RandomNumberGenerator
using Microsoft.AspNetCore.Identity;  // IPasswordHasher, PasswordVerificationResult
using Microsoft.EntityFrameworkCore;  // DbUpdateException, FirstOrDefaultAsync, ExecuteUpdateAsync...
using Npgsql;                         // PostgresException, PostgresErrorCodes
using usersapp.Data;
using usersapp.Enums;
using usersapp.Models;

namespace usersapp.Services;

// All "talk to the database about users" logic lives here, so controllers stay short.
public class UserService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher; // an INTERFACE: "something that can hash passwords"

    public UserService(AppDbContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    // ---------- registration ----------

    // Returns the confirmation token (= saved) or null (= the e-mail is already taken).
    public async Task<string?> RegisterAsync(string name, string email, string password)
    {
        // clean the input; ToLowerInvariant = the same result on every computer (Turkish "I" problem)
        email = email.Trim().ToLowerInvariant();
        name = name.Trim();

        var newUser = new User
        {
            Name = name,
            Email = email,
            Status = UserStatus.Unverified,
            RegisteredAt = DateTime.UtcNow,
            // 32 random bytes -> 64 hex characters (same tools as the Task 4 HMAC key)
            ConfirmationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
        };

        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, password); // salt is stored INSIDE the hash
        _context.Users.Add(newUser); // "please INSERT this" (nothing sent yet)

        try
        {
            await _context.SaveChangesAsync(); // the INSERT really goes to Postgres
            return newUser.ConfirmationToken;
        }
        // REQUIREMENT 1 (code side): catch ONLY the unique-index violation (SQLSTATE 23505).
        // "when (...)" = an exception filter: any OTHER error still crashes, so real bugs stay visible.
        // We NEVER ask "does this e-mail exist?" first: two requests could both hear "no" and both insert.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return null;
        }
    }

    // ---------- login ----------

    // The user if the e-mail exists AND the password is right; otherwise null.
    // The caller can't tell which part was wrong, on purpose (nobody can probe which e-mails exist).
    public async Task<User?> CheckPasswordAsync(string email, string password)
    {
        email = email.Trim().ToLowerInvariant(); // same cleaning as at registration, or it won't match

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email); // fast thanks to the index
        if (user is null) return null;

        // hashes the typed password the same way and compares; nobody ever "un-hashes"
        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    // Task (not Task<bool>): a job to wait for, with no answer to hand back.
    public async Task UpdateLastLoginAsync(User user)
    {
        user.LastLoginAt = DateTime.UtcNow;
        // CHANGE TRACKING: this same context loaded the user a moment ago (CheckPasswordAsync),
        // so EF notices the change and sends an UPDATE for that column. No .Update() needed.
        await _context.SaveChangesAsync();
    }

    // ---------- the table ----------

    public async Task<List<User>> GetAllAsync()
    {
        return await _context.Users
            .AsNoTracking()                       // only displaying: EF doesn't need to watch these objects
            .OrderBy(u => u.LastLoginAt == null)  // Postgres puts NULLs FIRST in a DESC sort; this pushes them last
            .ThenByDescending(u => u.LastLoginAt) // newest login first
            .ToListAsync();
    }

    // ---------- toolbar actions ----------
    // Each is ONE SQL statement, nothing loaded first; returns how many rows the DB actually changed.
    // If another admin deleted a user a second ago, that row is simply skipped (no crash).

    public async Task<int> BlockAsync(int[] ids)
    {
        return await _context.Users
            .Where(u => ids.Contains(u.Id))       // WHERE "Id" = ANY(@ids)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Blocked));
    }

    // Back to what they were before: confirmed (no token) -> Active; still waiting -> Unverified.
    // Only rows that ARE blocked are touched, so "unblocking" an Active user changes nothing.
    public async Task<int> UnblockAsync(int[] ids)
    {
        int nowActive = await _context.Users
            .Where(u => ids.Contains(u.Id) && u.Status == UserStatus.Blocked && u.ConfirmationToken == null)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Active));

        int nowUnverified = await _context.Users
            .Where(u => ids.Contains(u.Id) && u.Status == UserStatus.Blocked && u.ConfirmationToken != null)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Unverified));

        return nowActive + nowUnverified;
    }

    // Really removes the rows (the task forbids "marking as deleted")
    public async Task<int> DeleteAsync(int[] ids)
    {
        return await _context.Users
            .Where(u => ids.Contains(u.Id))
            .ExecuteDeleteAsync();                // DELETE FROM "Users" WHERE "Id" = ANY(@ids)
    }

    // ALL unverified users, ticked or not
    public async Task<int> DeleteUnverifiedAsync()
    {
        return await _context.Users
            .Where(u => u.Status == UserStatus.Unverified)
            .ExecuteDeleteAsync();
    }

    // ---------- per-request check (Program.cs → OnValidatePrincipal) ----------

    // SELECT EXISTS (... WHERE "Id" = @id AND "Status" <> 'Blocked')
    public async Task<bool> ExistsAndNotBlockedAsync(int id)
    {
        return await _context.Users.AnyAsync(u => u.Id == id && u.Status != UserStatus.Blocked);
    }

    // ---------- e-mail confirmation ----------

    // true = confirmed now; false = missing, wrong or already-used token
    public async Task<bool> ConfirmAsync(string? token)
    {
        // without this line, a null token becomes  WHERE "ConfirmationToken" IS NULL
        // and would "confirm" some already-confirmed user. Never trust input.
        if (string.IsNullOrEmpty(token)) return false;

        var user = await _context.Users.FirstOrDefaultAsync(u => u.ConfirmationToken == token);
        if (user is null) return false;

        user.ConfirmationToken = null;            // the link works only ONCE
        if (user.Status == UserStatus.Unverified) // Blocked stays Blocked (the task says so)
        {
            user.Status = UserStatus.Active;
        }

        await _context.SaveChangesAsync();        // change tracking -> UPDATE
        return true;
    }
}
```

### 3.7 `Controllers/AccountController.cs`
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using usersapp.Enums;
using usersapp.Models;
using usersapp.Services;

namespace usersapp.Controllers;

// "Controller" (not ControllerBase) because it returns pages. No [Route]: the default route
// {controller}/{action} maps /Account/Login -> Login(), /Account/Register -> Register(), ...
// No [Authorize] here: these pages must work for people who are NOT logged in.
public class AccountController : Controller
{
    private readonly UserService _service;
    private readonly ILogger<AccountController> _logger; // prints to the terminal / Render's logs

    public AccountController(UserService service, ILogger<AccountController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // ---------- REGISTER ----------

    [HttpGet]
    public IActionResult Register() => View(); // Views/Account/Register.cshtml

    [HttpPost]
    [ValidateAntiForgeryToken] // the form's hidden token must match its cookie: the POST came from OUR page
    public async Task<IActionResult> Register(RegisterViewModel model) // model binding: form fields -> model (by NAME)
    {
        // [Required]/[EmailAddress] checked again on the SERVER: the browser's JS can be switched off
        if (!ModelState.IsValid) return View(model);

        string? token = await _service.RegisterAsync(model.Name, model.Email, model.Password);

        if (token is null) // the unique index refused the e-mail
        {
            // an EXPECTED situation, not an error (instructor, 25 Dec): a blue info box with a way forward.
            // ViewData = for THIS page only (we return View directly, no redirect).
            ViewData["Info"] = "This e-mail is already registered.";
            return View(model);
        }

        // short link: it's shown on our own site, so the browser adds the address itself
        string? link = Url.Action(nameof(Confirm), "Account", new { token }); // -> /Account/Confirm?token=...

        // message TEMPLATE (not $""): the logger fills {Email} and {Link} and stores them separately
        _logger.LogInformation("Confirmation link for {Email}: {Link}", model.Email, link);

        // TempData survives exactly ONE redirect (Post/Redirect/Get: refresh won't re-send the form)
        TempData["Message"] = "Registration successful! You can sign in now.";
        TempData["ConfirmLink"] = link; // "click to verify" link instead of a real e-mail
        return RedirectToAction(nameof(Login));
    }

    // ---------- LOGIN ----------

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _service.CheckPasswordAsync(model.Email, model.Password);
        if (user is null)
        {
            // key "" = about the whole form -> shown in asp-validation-summary at the top.
            // ONE message for both cases, so nobody can find out which e-mails are registered.
            ModelState.AddModelError("", "Wrong e-mail or password.");
            return View(model); // e-mail refilled, password box empty (on purpose)
        }

        if (user.Status == UserStatus.Blocked)
        {
            ModelState.AddModelError("", "Your account is blocked.");
            return View(model);
        }

        await _service.UpdateLastLoginAsync(user);

        // the lines printed on the wristband (values are always strings)
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // OnValidatePrincipal uses this
            new Claim(ClaimTypes.Name, user.Name),                    // shown as User.Identity.Name in the navbar
            new Claim(ClaimTypes.Email, user.Email)
        };

        // the wristband (+ who issued it; without the scheme name it counts as "not logged in")
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity); // the person wearing it

        // encrypt + sign everything into the .AspNetCore.Cookies cookie and attach it to this response
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        TempData["Message"] = $"Welcome, {user.Name}!";
        return RedirectToAction("Index", "Users");
    }

    // ---------- LOGOUT ----------

    // POST, not a link: logging out CHANGES something, and a GET link could be triggered by any site
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); // delete the cookie
        return RedirectToAction(nameof(Login));
    }

    // ---------- CONFIRM ----------

    // GET because clicking a link can ONLY send a GET. Safe: the 64-char token itself is the secret proof.
    [HttpGet]
    public async Task<IActionResult> Confirm(string? token) // ?token=... fills this parameter by NAME
    {
        bool confirmed = await _service.ConfirmAsync(token);

        TempData["Message"] = confirmed
            ? "Your e-mail is confirmed. Thank you!"
            : "This confirmation link is invalid or has already been used.";
        TempData["MessageType"] = confirmed ? "success" : "danger"; // green or red box

        // logged in -> the table; logged out -> [Authorize] passes you on to the login page (message survives)
        return RedirectToAction("Index", "Users");
    }
}
```

### 3.8 `Controllers/UsersController.cs`
```csharp
using Microsoft.AspNetCore.Authorization; // [Authorize]
using Microsoft.AspNetCore.Mvc;
using usersapp.Services;

namespace usersapp.Controllers;

[Authorize] // every action here needs a (valid) wristband; none -> /Account/Login
public class UsersController : Controller
{
    private readonly UserService _service;

    public UsersController(UserService service)
    {
        _service = service;
    }

    // GET /Users (and "/" thanks to the default route)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await _service.GetAllAsync();
        return View(users); // Views/Users/Index.cshtml with List<User> as its Model
    }

    // ---------- toolbar actions: all POSTs from the ONE form ----------
    // int[] ids: model binding collects every TICKED checkbox named "ids" (ids=3&ids=6 -> {3, 6}).
    // Nothing ticked -> an empty array. HTML forms can only send GET or POST, so these are [HttpPost]
    // ([HttpDelete] is for Web APIs called from JavaScript; on a form it gives 405 Method Not Allowed).

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(int[] ids)
    {
        if (ids.Length == 0) return NothingSelected(); // never trust the browser's greyed-out buttons
        int count = await _service.BlockAsync(ids);    // rows really changed (may be fewer than ticked)
        TempData["Message"] = $"{UserCount(count)} blocked.";
        return RedirectToAction(nameof(Index));        // blocked yourself? the NEXT request fails the check -> login
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(int[] ids)
    {
        if (ids.Length == 0) return NothingSelected();
        int count = await _service.UnblockAsync(ids);
        TempData["Message"] = $"{UserCount(count)} unblocked.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int[] ids)
    {
        if (ids.Length == 0) return NothingSelected();
        int count = await _service.DeleteAsync(ids);
        TempData["Message"] = $"{UserCount(count)} deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnverified() // needs no ticks
    {
        int count = await _service.DeleteUnverifiedAsync();
        TempData["Message"] = count == 0
            ? "There are no unverified users to delete."
            : $"{UserCount(count)} deleted (all unverified).";
        TempData["MessageType"] = count == 0 ? "info" : "success";
        return RedirectToAction(nameof(Index));
    }

    // ---------- helpers: PRIVATE = not reachable by any URL ----------

    private IActionResult NothingSelected()
    {
        TempData["Message"] = "Select at least one user first.";
        TempData["MessageType"] = "warning"; // yellow
        return RedirectToAction(nameof(Index));
    }

    // 1 -> "1 user", 3 -> "3 users"   (=> = a method whose whole body is one expression)
    private static string UserCount(int n) => n == 1 ? "1 user" : $"{n} users";
}
```

### 3.9 `Views/_ViewImports.cshtml`
```cshtml
@using usersapp
@using usersapp.Models
@using usersapp.Enums     @* so views know UserStatus (the badge switch) *@
@using Humanizer          @* .Humanize() -> "5 minutes ago" *@
@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers
```

### 3.10 `Views/Shared/_Layout.cshtml` (the important parts)
```cshtml
<title>@ViewData["Title"] - User Manager</title>
<link rel="stylesheet" href="~/lib/bootstrap/dist/css/bootstrap.min.css" />
<link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css" />
...
<a class="navbar-brand" asp-controller="Users" asp-action="Index">User Manager</a>
...
@* right side of the navbar: depends on whether there is a (valid) wristband *@
<ul class="navbar-nav ms-auto align-items-center">   @* ms-auto = push to the far side *@
    @if (User.Identity?.IsAuthenticated == true)    @* User = the person rebuilt from the cookie *@
    {
        <li class="nav-item"><span class="navbar-text me-3">Hi, @User.Identity.Name</span></li>
        <li class="nav-item">
            @* a tiny form, because logout must be a POST (+ it gets the anti-forgery token) *@
            <form asp-controller="Account" asp-action="Logout" method="post">
                <button type="submit" class="btn btn-outline-secondary btn-sm">Log out</button>
            </form>
        </li>
    }
    else
    {
        @* asp-controller needed: the layout is shared by EVERY page *@
        <li class="nav-item"><a class="nav-link text-dark" asp-controller="Account" asp-action="Login">Sign in</a></li>
        <li class="nav-item"><a class="nav-link text-dark" asp-controller="Account" asp-action="Register">Sign up</a></li>
    }
</ul>
...
<main role="main" class="pb-3">
    @if (TempData["Message"] is string message)
    {
        // green unless the action asked for another colour: "danger", "warning", "info"
        var type = TempData["MessageType"] as string ?? "success";
        <div class="alert alert-@type">   @* a Bootstrap box in the page, NOT a browser alert() *@
            @message
            @if (TempData["ConfirmLink"] is string confirmLink)   @* only right after registration *@
            {
                <a href="@confirmLink" class="alert-link ms-1">Click here to verify your e-mail.</a>
            }
        </div>
    }
    @RenderBody()   @* each page's own content goes here *@
</main>
...
<script src="~/lib/jquery/dist/jquery.min.js"></script>
<script src="~/lib/bootstrap/dist/js/bootstrap.bundle.min.js"></script>
@await RenderSectionAsync("Scripts", required: false)   @* pages' @section Scripts lands HERE, at the bottom *@
```

### 3.11 `Views/Account/Register.cshtml` (Login.cshtml is the same shape, without Name and the info box, plus `asp-validation-summary`)
```cshtml
@model RegisterViewModel
@{ ViewData["Title"] = "Sign up"; }

<div class="row justify-content-center">
    <div class="col-md-6 col-lg-4">
        <h1 class="h3 mb-4">Create an account</h1>

        @* duplicate e-mail: blue INFORMATION box (ViewData = this page only, no redirect) *@
        @if (ViewData["Info"] is string info)
        {
            <div class="alert alert-info">
                @info <a asp-action="Login" class="alert-link">Sign in instead?</a>
            </div>
        }

        @* POST to /Account/Register; asp-action also adds the hidden anti-forgery token *@
        <form asp-action="Register" method="post">
            <div class="mb-3">
                @* asp-for fills for/id/name/type/value from the view model's property *@
                <label asp-for="Name" class="form-label"></label>
                <input asp-for="Name" class="form-control" />
                <span asp-validation-for="Name" class="text-danger small"></span>
            </div>
            <div class="mb-3">
                <label asp-for="Email" class="form-label"></label>
                <input asp-for="Email" class="form-control" />
                <span asp-validation-for="Email" class="text-danger small"></span>
            </div>
            <div class="mb-3">
                <label asp-for="Password" class="form-label"></label>
                <input asp-for="Password" class="form-control" />
                <span asp-validation-for="Password" class="text-danger small"></span>
            </div>
            <button type="submit" class="btn btn-primary w-100">Sign up</button>
            <p class="text-center small mt-3">
                Already have an account? <a asp-action="Login">Sign in</a>   @* becomes href="/Account/Login" *@
            </p>
        </form>
    </div>
</div>

@* jQuery validation: red messages appear before the form is even sent (the server checks again) *@
@section Scripts {
    <partial name="_ValidationScriptsPartial" />
}
```

### 3.12 `Views/Users/Index.cshtml`
```cshtml
@model List<User>
@{ ViewData["Title"] = "Users"; }

<h1 class="h4 mb-3">User management</h1>

@* ONE form around the toolbar AND the table: the ticked boxes travel with whichever button is pressed *@
<form asp-controller="Users" asp-action="Block" method="post">

    @* the toolbar never disappears; buttons are only enabled/disabled *@
    <div class="d-flex gap-2 mb-2" role="toolbar" aria-label="User actions">
        @* asp-action on a BUTTON = "send the form to THIS action" (becomes formaction="/Users/Block") *@
        <button type="submit" asp-action="Block" class="btn btn-outline-danger needs-selection" title="Block selected users">
            <i class="bi bi-lock-fill"></i> Block
        </button>
        <button type="submit" asp-action="Unblock" class="btn btn-outline-secondary needs-selection" title="Unblock selected users" aria-label="Unblock">
            <i class="bi bi-unlock-fill"></i>
        </button>
        <button type="submit" asp-action="Delete" class="btn btn-outline-danger needs-selection" title="Delete selected users" aria-label="Delete">
            <i class="bi bi-trash-fill"></i>
        </button>
        @* no "needs-selection": works on ALL unverified users, so always enabled *@
        <button type="submit" asp-action="DeleteUnverified" class="btn btn-outline-danger" title="Delete all unverified users" aria-label="Delete unverified">
            <i class="bi bi-person-x-fill"></i>
        </button>
    </div>

    @* table-responsive: on a phone the table scrolls sideways instead of breaking the page *@
    <div class="table-responsive">
        <table class="table table-hover align-middle">
            <thead class="table-light">
                <tr>
                    @* header checkbox: NO name -> never sent; JS uses it to tick the others *@
                    <th style="width: 3rem"><input type="checkbox" class="form-check-input" id="selectAll" aria-label="Select all" /></th>
                    <th>Name</th>
                    <th>E-mail</th>
                    <th>Last login</th>
                    <th>Status</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var user in Model)
                {
                    <tr>
                        @* name="ids" + value=this user's Id: Razor writes the Id in; the browser sends ids=... for TICKED boxes *@
                        <td><input type="checkbox" class="form-check-input row-check" name="ids" value="@user.Id" aria-label="Select @user.Name" /></td>
                        <td>@user.Name</td>
                        <td>@user.Email</td>
                        @* "5 minutes ago"; exact time as a tooltip. A null title -> Razor drops the attribute *@
                        <td title="@(user.LastLoginAt?.ToString("dd MMM yyyy, HH:mm 'UTC'"))">
                            @(user.LastLoginAt?.Humanize() ?? "Never")
                        </td>
                        @{
                            // switch EXPRESSION: match the value, give back the matching result; _ = anything else
                            var badge = user.Status switch
                            {
                                UserStatus.Active  => "text-bg-success",
                                UserStatus.Blocked => "text-bg-danger",
                                _                  => "text-bg-secondary"
                            };
                        }
                        <td><span class="badge @badge">@user.Status</span></td>
                    </tr>
                }
            </tbody>
        </table>
    </div>
</form>

@* runs in the BROWSER, after the page arrives; placed at the bottom by the layout's Scripts slot *@
@section Scripts {
<script>
    const selectAll = document.getElementById("selectAll");               // # = id
    const rowChecks = document.querySelectorAll(".row-check");            // . = class (a label just for JS)
    const needSelection = document.querySelectorAll(".needs-selection");  // Block, Unblock, Delete

    // make the screen match the ticks
    function updateToolbar() {
        const checkedCount = document.querySelectorAll(".row-check:checked").length;
        needSelection.forEach(btn => btn.disabled = checkedCount === 0);                    // nothing ticked -> grey
        selectAll.checked = checkedCount > 0 && checkedCount === rowChecks.length;          // all -> tick
        selectAll.indeterminate = checkedCount > 0 && checkedCount < rowChecks.length;      // some -> dash
    }

    // header clicked -> copy its state to every row. Setting .checked from CODE fires no "change"
    // event, so we call updateToolbar() ourselves.
    selectAll.addEventListener("change", () => {
        rowChecks.forEach(cb => cb.checked = selectAll.checked);
        updateToolbar();
    });

    // updateToolbar WITHOUT () = "here is the function, call it later"; WITH () = "call it now"
    rowChecks.forEach(cb => cb.addEventListener("change", updateToolbar));

    updateToolbar(); // once on page load: buttons start disabled
</script>
}
```

### 3.13 `Dockerfile` + `.dockerignore`
```dockerfile
# ---------- stage 1: BUILD (big image with the .NET SDK = compiler) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY usersapp.csproj .
RUN dotnet restore                      # download NuGet packages (cached while the .csproj doesn't change)
COPY . .
RUN dotnet publish -c Release -o /app   # compile a release version into /app

# ---------- stage 2: RUN (small image, runtime only, no compiler) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=10000         # Render sends traffic to port 10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "usersapp.dll"]
```
```
bin/
obj/
```

---

## 4. Concepts, with labels

### MVC and Razor
| Concept | One-liner | Label |
|---|---|---|
| Convention routing `{controller=Users}/{action=Index}/{id?}` | `/Account/Login` → `AccountController.Login()` | Know |
| `View()` | finds `Views/<Controller>/<Action>.cshtml`, then `Views/Shared` | Know |
| `View(model)` vs `RedirectToAction(...)` | show a page now vs tell the browser to go elsewhere | Know |
| Post/Redirect/Get | after a successful POST, redirect, so a refresh doesn't re-send the form | Know |
| `@model` vs `Model` | the type vs the data | Know |
| `@(...)` | "everything inside is one C# expression" (needed with spaces, `??`, `?.`) | Know |
| `@* *@` vs `<!-- -->` | Razor comments stay on the server; HTML comments reach the browser | Know |
| Tag helpers `asp-for`, `asp-action`, `asp-controller` | server turns them into real HTML attributes (`href`, `name`, `formaction`...) | Know |
| Model binding | matches **names**: form field `Email` → `model.Email`; `name="ids"` → `int[] ids`; `?token=` → `token` | Know |
| `ModelState.IsValid`, `AddModelError("", ...)` vs `AddModelError("Email", ...)` | top summary box vs under one field | Know |
| `ViewData` vs `TempData` | this page only vs survives exactly one redirect | Know |
| `[HttpGet]` / `[HttpPost]` | no attribute = answers any method; forms only do GET/POST | Know |
| `[ValidateAntiForgeryToken]` | hidden field + cookie must match → the POST came from our page (CSRF) | Know |
| `@section Scripts` / `RenderSectionAsync` | a named slot at the bottom of the layout | Know |
| `_ViewImports.cshtml` | `@using` lines shared by every view | Look up |

### C#
| Concept | One-liner | Label |
|---|---|---|
| `string?`, `User?`, `Task<string?>` | "may be null", so the caller must check | Know |
| `?.` and `??` | "if null, don't crash" / "if null, use this instead" | Know |
| `cond ? a : b` | if/else that produces a value | Know |
| `switch` expression with `_` | compact match → value | Know |
| `catch (...) when (...)` | exception filter: catch only this specific error | Know |
| `Task` vs `Task<T>` | async job with no result vs with a result; never `async void` | Know |
| `nameof(Index)` | `"Index"`, but checked by the compiler | Know |
| `private` methods in a controller | helpers, not reachable by URL | Know |
| `=> expr` method body | one-expression method | Look up |
| `ToLowerInvariant` vs `ToLower` | same result in every culture (Turkish dotless i) | Know |
| object initializer `new User { Name = ... }` | set properties at creation | Know |

### Dependency injection
| Concept | One-liner | Label |
|---|---|---|
| Constructor injection | DI passes `UserService`, `ILogger<T>`... into the constructor | Know |
| Scoped lifetime | one instance per request (one "shopping basket") | Know |
| `AddScoped<IPasswordHasher<User>, PasswordHasher<User>>()` | ask for the interface, get this class (wall-socket analogy) | Know |
| `RequestServices.GetRequiredService<T>()` | get a service where there's no constructor (e.g. inside a hook) | Look up |

### EF Core + PostgreSQL
| Concept | One-liner | Label |
|---|---|---|
| `DbSet<User> Users` | the table; its property name = table name | Know |
| Migrations (`dotnet ef migrations add`, `database update`) | C# model changes → SQL steps | Know |
| `HasIndex(...).IsUnique()` | the unique index (requirement 1) | Know |
| `HasConversion<string>()` | enum stored as text | Know |
| `FirstOrDefaultAsync`, `AnyAsync`, `ToListAsync` | one-or-null / yes-no / all | Know |
| Change tracking + `SaveChangesAsync` | load → change → save sends an UPDATE | Know |
| `ExecuteUpdateAsync` / `ExecuteDeleteAsync` | one statement, nothing loaded, returns rows changed, no crash if rows vanished | Know |
| `AsNoTracking()` | read-only, a bit faster | Look up |
| NULLs first in a Postgres `DESC` sort | fix with `OrderBy(x => x == null)` first | Know |
| `ids.Contains(u.Id)` → `= ANY(@ids)` | Postgres' version of `IN (...)` | Know |
| `== null` → `IS NULL` | why the null-token guard matters | Know |
| `EnableRetryOnFailure` | retry temporary failures only | Look up |
| Atomic statement, "last write wins" | one statement is all-or-nothing; two admins → the later one wins | Know |
| Optimistic locking (version column) | for "don't overwrite a change you never saw"; likely in the course project | Look up |
| SQL quoting | `'text values'`, `"TableAndColumnNames"` (case-sensitive) | Know |
| `pg_indexes` | list a table's indexes | Look up |

### Security
| Concept | One-liner | Label |
|---|---|---|
| Password hashing (`PasswordHasher`, PBKDF2 with a salt inside the hash) | store a slow one-way hash; verify by hashing again | Know (algorithm details: Look up) |
| Same message for wrong e-mail/password | don't reveal which e-mails exist | Know |
| Cookie: encrypted + signed, `HttpOnly` | user can't read/edit it; JS can't steal it | Know |
| Session cookie vs persistent (`IsPersistent`) | gone when the browser quits vs "remember me" | Look up |
| Per-request check (`OnValidatePrincipal`) | the wristband was printed at login; the DB is the truth | Know |
| CSRF / anti-forgery | another site can make your browser POST, but can't read the hidden token | Know |
| GET for the confirm link | links can only GET; the token is the secret | Know |
| Never trust the browser | server re-validates (`ModelState`, `ids.Length == 0`, null token) | Know |
| Secrets in user-secrets / env vars, never in the public repo | `ConnectionStrings__DefaultConnection` (`__` = `:`) | Know |

### Front-end
| Concept | One-liner | Label |
|---|---|---|
| DOM, `getElementById`, `querySelectorAll` | the page as objects; `#id`, `.class` | Know |
| `addEventListener("change", fn)` | run `fn` when it changes | Know |
| `fn` vs `fn()` | pass the function vs call it now | Know |
| `:checked`, `indeterminate` | ticked only / the dash state | Know / Look up |
| Bootstrap grid, `table-responsive`, `badge`, `alert-*`, `ms-auto`, `d-flex gap-2` | layout and look | Look up |
| Bootstrap Icons `bi bi-...`, Humanizer `.Humanize()` | "use libraries for everything" | Look up |

### Deployment
| Concept | One-liner | Label |
|---|---|---|
| Two-stage Dockerfile | build with the SDK, run with the small runtime | Know |
| Render settings: root directory, Docker, Frankfurt, env var | region next to the DB because every page queries it | Know |
| Free plan sleeps (~15 min), ~50 s cold start | wake it before recording or sending | Know |
| Login keys are lost on restart → everyone logged out; a stale form → 400 | keys live inside the container; fix = persist them (`AddDataProtection().PersistKeysToDbContext`) | Skip (for now) |
| `Failed to determine the https port` warning | Render handles HTTPS in front of the app | Skip |

---

## 5. Mistakes we hit, and the lesson from each

| # | What happened | Cause | Fix / lesson |
|---|---|---|---|
| 1 | Neon string had `-pooler` in the host | pooled connection | use the **direct** host for migrations |
| 2 | `user-secrets list` printed the password | it shows everything | never paste secrets anywhere |
| 3 | First migration created table **"User"** | no `DbSet<User> Users` yet | add the DbSet + a second migration (rename) |
| 4 | SQL INSERT failed | `'Users'` in single quotes | names in **double** quotes, values in **single** |
| 5 | DELETE "worked" but the row stayed | e-mail typo → matched 0 rows | "executed successfully" ≠ "changed something" |
| 6 | `_passwordHasher(newUser, password)` | called the object like a method | `.HashPassword(...)` |
| 7 | Fields null at runtime | no constructor | DI needs a constructor to pass services in |
| 8 | "Saved!" but no row | forgot `_context.Users.Add(...)` | Add, then SaveChanges |
| 9 | Duplicate showed "success" | ignored the `false` result | check the result, `return View(model)` |
| 10 | Login form posted to Register | copied page still had `@model RegisterViewModel` + `asp-action="Register"` | after copying, check model + action |
| 11 | Auth middleware at the top, `UseAuthorization` twice | pasted in the wrong place | Routing → Authentication → Authorization |
| 12 | `Task<bool>` that always returned true | nothing to report | plain `Task` |
| 13 | Green box looked squashed | `<dvi>` | typos in tags are silent |
| 14 | 405 on Delete / Delete unverified | `[HttpDelete]` on form actions | forms only GET/POST → `[HttpPost]` |
| 15 | Unblock made users Unverified | copy-paste kept `Unverified` in the first statement | read copied lines twice |
| 16 | Crash: `Cannot convert 'Verified'` | typed a non-enum value by hand in Neon | enum words exactly: Unverified/Active/Blocked |
| 17 | Unused `using ...Internal` lines | editor auto-imports | delete greyed-out usings; never use `.Internal` |
| 18 | Comments visible in View Source | `<!-- -->` in .cshtml | `@* *@` |
| 19 | Server validation commented out | leftover from experiments | never trust the browser; keep `ModelState.IsValid` |
| 20 | Null token could "confirm" a random user | `== null` → `IS NULL` | guard: `IsNullOrEmpty(token)` |
| 21 | Changes "didn't work" | `dotnet run` compiles once | restart (or `dotnet watch`) |
| 22 | Box always green | layout hard-coded `alert-success` | `alert-@type` |
| 23 | Tooltip " UTC" for "Never" users | `null + " UTC"` = `" UTC"` | format inside `ToString`; null attribute is dropped |
| 24 | Brand still "usersapp" | changed `<title>` only | the brand is a separate `<a>` |
| 25 | Big commented-out blocks in files | kept "just in case" | delete before submitting; git keeps history |
| 26 | Error page during rehearsal | temporary DB connection failure (most likely Neon sleeping) | `EnableRetryOnFailure()` |
| 27 | User-visible typos ("confrim", "alredy", "unblcoked", "1 User") | — | read every message on screen once |

---

## 6. Defense prep

### Likely questions, short answers
1. **Why a unique index instead of checking "does the e-mail exist?" in code?**
   Two requests can both check "no", then both insert (a race condition). Only the database can guarantee uniqueness, because it handles one write at a time per index entry. The index also makes login's lookup by e-mail fast.
2. **Show where the duplicate is handled.**
   `RegisterAsync`'s `catch (DbUpdateException) when SqlState == 23505` → returns null → the controller shows the blue info box.
3. **Why isn't the e-mail the primary key?**
   E-mails can change; the Id never does, and other data would point at it.
4. **How does blocking someone throw them out?**
   `OnValidatePrincipal` checks the DB on every request. If they're gone or blocked: `RejectPrincipal` + `SignOutAsync` → `[Authorize]` redirects to login.
5. **What's in the cookie? Can a user edit it?**
   The claims (Id, name, e-mail), encrypted and signed. Any change breaks the signature, and the cookie is rejected.
6. **How are passwords stored?**
   As a salted, slow hash (PBKDF2) from `PasswordHasher`. Login re-hashes the typed password and compares.
7. **Why `ExecuteUpdateAsync` for the toolbar?**
   One SQL statement, nothing loaded. If another admin deleted the rows a second ago, it just changes 0 rows instead of throwing a concurrency exception.
8. **Why are the toolbar actions POST but Confirm is GET?**
   Changes go through POST forms with anti-forgery tokens. An e-mail link can only send a GET; the secret token protects it.
9. **What happens if JavaScript is off?**
   Server-side validation (`ModelState`) and the `ids.Length == 0` check still protect the app.
10. **ViewData vs TempData?**
    This page only vs survives one redirect.
11. **Walk me through a request** (section 2.3).
12. **How is it deployed?**
    Two-stage Dockerfile → Render web service (Frankfurt, next to the Neon DB), connection string as an env var.

### Live-change practice (the instructor will ask for changes at the defense)
Try each one on a branch, then throw it away (`git checkout .`).

| Change request | Where | Hint |
|---|---|---|
| Add a "Registered" column | `Index.cshtml` | one `<th>` + `<td>@user.RegisteredAt.Humanize()</td>` |
| Sort by name instead | `GetAllAsync` | `OrderBy(u => u.Name)` |
| Highlight my own row | `Index.cshtml` | compare `user.Id.ToString()` with `User.FindFirst(ClaimTypes.NameIdentifier)?.Value` → `class="table-primary"` |
| Unverified users can't log in | `AccountController.Login` POST | another `if` like the Blocked one |
| Filter box (search by name/e-mail) | `Index` + `GetAllAsync` | GET form with `name="q"` → `Index(string? q)` → `.Where(u => u.Name.Contains(q) \|\| u.Email.Contains(q))`; or JS that hides rows |
| Show "3 selected" next to the toolbar | the script | write `checkedCount` into a `<span>` inside `updateToolbar()` |
| Kick out unverified users on every request too | `ExistsAndNotBlockedAsync` | `u.Status == UserStatus.Active` |
| Real e-mail instead of the link | new `IEmailSender` + a provider's HTTP API, sent in the background | Look up when needed (Render blocks SMTP ports) |

---

## 7. One-page summary: Know / Look up / Skip

**Know (explain without notes)**
- MVC roles, routing, View vs Redirect, Post/Redirect/Get, model binding by name, ViewData vs TempData
- the pipeline order and the wristband story: claims → identity → principal → SignIn; per-request check; `[Authorize]`
- the unique index + catching 23505 (+ why not check in code, + PK ≠ e-mail)
- change tracking vs `ExecuteUpdate/Delete`; what the returned count means; atomic / last write wins
- anti-forgery, never trust the browser, why GET for the confirm link, hashing basics
- the select-all script line by line (DOM, events, `fn` vs `fn()`)
- the two-stage Dockerfile, env var `__`, why Frankfurt

**Look up when needed**
- `SetProperty` syntax, `AsNoTracking`, `EnableRetryOnFailure`, `RequestServices.GetRequiredService`
- Bootstrap class names, icon names, Humanizer, `Url.Action` overloads, logging templates
- `indeterminate`, `IsPersistent`, `pg_indexes`, optimistic locking, PBKDF2 details

**Skip for now**
- HSTS, the https-port warning, persisting Data Protection keys, `_ViewImports` internals
