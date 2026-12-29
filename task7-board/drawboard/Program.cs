var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles(); // "/" -> wwwroot/index.html
app.UseStaticFiles(); // serve files from wwwroot (html, css, js)

app.MapGet("/api/health", () => "ok");

app.Run();
