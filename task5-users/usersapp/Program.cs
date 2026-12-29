using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using usersapp.Data;
using usersapp.Models;
using usersapp.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// ======= 1: services = the toolbox DI hands out =======

// Add services to the container.
builder.Services.AddControllersWithViews(); // mvc: controllers + Razor views


// Register AppDbContext with DI (as Scoped: one per request).
// UseNpgsql = "this database is PstgreSQL";
// GetConnectionString("DefaultConnection") reads the address + login
// (from user-secrets on my Mac, from an environment on Render)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsql => npgsql.EnableRetryOnFailure())); // a dropped connection (e.g. Neon waking up) -> try again instead of crashing

// register UserService with DI
builder.Services.AddScoped<UserService>();

// register password hasher with DI container
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>(); // when asked for IPasswordHashwer, give PasswordHasher


// cookie login: after a correct password, the browser keeps a signed "wristband" cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login"; // [Authorize] pages send visitors without a wristband here

        // runs every time a reqeust arrives with our cookie: " is this wristband still valid?"
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                // the user's id, from wristband
                var idText = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                // context.Principal = the person rebuilt from the cookie

                // user service is scoped (one per request), so we ask TTHIS request toolbox for it
                var userService = context.HttpContext.RequestServices.GetRequiredService<UserService>();

                // no valid id, or the user was deleted/blocked -> take the wristband away
                if (!int.TryParse(idText, out int id) || !await userService.ExistsAndNotBlockedAsync(id))
                {
                    context.RejectPrincipal(); // this request now counts as "not logged in"
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); // delete the cookie
                }
            }
        };
    });
var app = builder.Build();

// ===== 2: the pipeline = checkpoints every request passes, top to bottom ======

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting(); // 1. which action does this URL go to?

app.UseAuthentication(); // 2. who are you? (opens the cookie, fills "User")
app.UseAuthorization(); // 3. are you allowed in? (check [Authorize])

app.MapStaticAssets(); // files from wwwroot: css, js, Bootstrap


// the default route: /Account/Login -> AccountController.Login(); nothing typed -> Home/Index
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Users}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();