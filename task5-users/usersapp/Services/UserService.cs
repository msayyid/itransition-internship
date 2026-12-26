using System;
using Microsoft.AspNetCore.Identity;
using usersapp.Data;
using usersapp.Models;
using usersapp.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace usersapp.Services;

public class UserService
{
    private readonly AppDbContext _context; // the database (one per request, from DI)
    private readonly IPasswordHasher<User> _passwordHasher; // "something that can hash passwords" (interface, from DI)

    public UserService(AppDbContext context, IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<bool> RegisterAsync(string name, string email, string password)
    {
        // same rules on every computer 
        email = email.Trim().ToLowerInvariant();
        name = name.Trim();
        // User newUser = new();
        // newUser.Email = email;
        // newUser.Name = name;
        // newUser.Status = UserStatus.Unverified;
        // newUser.RegisteredAt = DateTime.UtcNow;
        // newUser.PasswordHash = _passwordHasher.HashPassword(newUser, password);

        var newUser = new User
        {
            Name = name,
            Email = email,
            Status = UserStatus.Unverified,
            RegisteredAt = DateTime.UtcNow
        };

        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, password);
        _context.Users.Add(newUser);

        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        // if saving failed; when () -> but only if this condition is true. Otherwise let the error crash, so real bugs stay visible
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException {SqlState: PostgresErrorCodes.UniqueViolation})
        // the inner error is a PostgreSQL error with code...
        {
            return false;
        }
    
    }
}
