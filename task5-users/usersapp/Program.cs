using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using usersapp.Data;
using usersapp.Models;
using usersapp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();


// Register AppDbContext with DI (as Scoped: one per request).
// UseNpgsql = "this database is PstgreSQL";
// GetConnectionString("DefaultConnection") reads the address + login
// (from user-secrets on my Mac, from an environment on Render)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// register UserService with DI
builder.Services.AddScoped<UserService>();

// register password hasher with DI container
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>(); // when asked for IPasswordHashwer, give PasswordHasher

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
