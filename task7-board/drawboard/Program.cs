using drawboard.Data;
using drawboard.Models;
using drawboard.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ===== services: what DI can hand out =====

// "Whenever someone needs an AppDbContext, crete one like this:
// UseNpgsql(...)               -> the database is PosgreSQL (the Npgsql provider)
// GetConnectionStrings(...)    -> reads "ConnectionStrings:DefaultConnection":
//                                  from user-secrets on the Mac, from the env var
//                                  ConnectionStrings__DefaultConnection on Render
// Enable RetryOnFailure        -> a temporary failure (dropped connection, Neon waking up)
//                                  is retried a few times instead of crashing; real error aren't retried
// AddDbContext registers it as Scoped: one AppDbContext per request.

// the database: user-secretes on the Mac, an environment variable on Render; retry temporary failures
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsql => npgsql.EnableRetryOnFailure())); // i need a refresher on this whole block as well please


// whenever someone needs a BoardService, create one per request
builder.Services.AddScoped<BoardService>(); // one per request; Register BoardService with DI


var app = builder.Build();

// ===== the pipeline: what happens to each request ===

app.UseDefaultFiles(); // "/" -> wwwroot/index.html
app.UseStaticFiles(); // serve files from wwwroot (html, css, js)

app.MapGet("/api/health", () => "ok");


// minimal api: DI hands BoardService straight to the handler's PARAMETER (no controller, no constructor)

// GET /api/boards/count:
//  the HANDLER is the little function after the address: async (BoardService boards) => ...
//  ASP.NET sees it and needs a BoardService -> asks DI for one -> passes it in as "boards"
//  it waits the count and returns the int; ASP.NET sends it to the browser as JSON: 0
app.MapGet("/api/boards/count", async (BoardService boards) => await boards.CountAsync());

app.Run();
