using drawboard.Data;
using drawboard.Models;
using drawboard.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// the database: user-secretes on the Mac, an environment variable on Render; retry temporary failures
builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsql => npgsql.EnableRetryOnFailure())); // i need a refresher on this whole block as well please


builder.Services.AddScoped<BoardService>(); // one per request; Register BoardService with DI


var app = builder.Build();

app.UseDefaultFiles(); // "/" -> wwwroot/index.html
app.UseStaticFiles(); // serve files from wwwroot (html, css, js)

app.MapGet("/api/health", () => "ok");


// minimal api: DI hands BoardService straight to the handler's PARAMETER (no controller, no constructor)
app.MapGet("/api/boards/count", async (BoardService boards) => await boards.CountAsync()); // no idea waht happened in here????
// So you're saying that we won't be using controllers in this task, 
// that it will be a minimal API plus DI, meaning we just list the services, 
// list the service as a parameter of the handler, and what's a handler? ASP.NET fills it in. 
// It's the same DI, written more briefly, returning an integer since JSON 0.

// I have no idea what with what we did, honestly. I need more clarification in here. 
// Is this like an example we're putting in here only, and then later we'll use a proper controller, 
// or we won't be using a controller at all? 

app.Run();
