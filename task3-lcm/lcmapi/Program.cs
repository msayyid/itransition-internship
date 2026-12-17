using System.Numerics;
using Microsoft.AspNetCore.Mvc.Routing;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "Hello World!");

BigInteger Lca(int x, int y)
{
    BigInteger result = x + y; // for now
    return result;
}
var url = "my_url_goes_in_here";

app.Map(url, (x, y) =>
{
    return lca(x, y);
})

app.Run();
