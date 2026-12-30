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

// GET /api/boards -> the lobby's list as JSON array
app.MapGet("/api/boards", async (BoardService boards) => await boards.GetAllAsync());

// GET /api/boards/{id} -> one board Ok() or NotFound()
app.MapGet("/api/boards/{id}", async (Guid id, BoardService boards) =>
{
    var board = await boards.GetAsync(id);
    return board is null ? Results.NotFound() : Results.Ok(board);
});

// POST api/boards body {name: ..., createdBy: ...} -> 201 created + the new board
app.MapPost("/api/boards", async (CreateBoardRequest request, BoardService boards) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 60)
        return Results.BadRequest(new {error = "Board name must be 1-60 characater"});

    if (string.IsNullOrWhiteSpace(request.CreatedBy) || request.CreatedBy.Trim().Length > 30)
        return Results.BadRequest(new {error = "Nickname must be 1-30 characters."});

    var board = await boards.CreateAsync(request.Name, request.CreatedBy);
    return Results.Created($"/boards/{board.Id}", board); // 201 + "the new board lives at /boards/{id}"
});


// GET /boards/{id} -> the board page; a typed or shared link opens directly 
// WebRootPath = teh full path of the wwwroot folder
app.MapGet("/boards/{id:guid}", () =>
    Results.File(Path.Combine(app.Environment.WebRootPath, "board.html"), "text/html")); // no idea what we did in here???





app.Run();
