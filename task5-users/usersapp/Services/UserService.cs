using System;
using Microsoft.AspNetCore.Identity;
using usersapp.Data;
using usersapp.Models;
using usersapp.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Runtime.CompilerServices;

namespace usersapp.Services;

// all the talk to the database about users logic lives here, so the controlelr stays short
// registered as Scoped: one UserService (and one AppDbContext) per request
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
        // clean the input
        email = email.Trim().ToLowerInvariant();
        name = name.Trim();

        var newUser = new User
        {
            Name = name,
            Email = email,
            Status = UserStatus.Unverified,
            RegisteredAt = DateTime.UtcNow
        };

        // store only the hash, never the password itself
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


    // check password
    // returns the user if the email exists and the password is right; otherwise null
    // the caller can't tell which part was wrong, on purpose
    public async Task<User?> CheckPasswordAsync(string email, string password)
    {
        email = email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null) return null;

        // check the password
        // this hashes the typed password the same way and compares the result with the saved hash
        // nobody every "un-hashes" anything
        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed) return null;
        return user;

    }

    // update last login
    // saves "now" as the user's last login time
    // returns Task (not Task<bool>): a job to wait for, with no answer to hand back
    public async Task UpdateLastLoginAsync(User user) // i didn't know what to return in here
    {
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return;
    }
}
