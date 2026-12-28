using System;
using Microsoft.AspNetCore.Identity;
using usersapp.Data;
using usersapp.Models;
using usersapp.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore.Internal;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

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
    
    // returns confirmation token or null (email already taken)
    public async Task<string?> RegisterAsync(string name, string email, string password)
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
            RegisteredAt = DateTime.UtcNow,

            // random secret for the confirmation link: 32 random bytes -> 64 hex chracters
            ConfirmationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
        };

        // store only the hash, never the password itself
        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, password);
        _context.Users.Add(newUser);

        try
        {
            await _context.SaveChangesAsync();
            // return true;
            return newUser.ConfirmationToken;
        }
        // if saving failed; when () -> but only if this condition is true. Otherwise let the error crash, so real bugs stay visible
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException {SqlState: PostgresErrorCodes.UniqueViolation})
        // the inner error is a PostgreSQL error with code...
        {
            return null; // the unique index refused the email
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


    // all users for the table: sorted
    public async Task<List<User>> GetAllAsync()
    {
        return await _context.Users
            .AsNoTracking() // only reading 
            .OrderBy(u => u.LastLoginAt == null) // false (has logged in) comes before true
            .ThenByDescending(u => u.LastLoginAt) // then newest login first 
            .ToListAsync();
    }


    // toolbar actions
    // each one is a single SQL statement (nothign loaded first) and returns hwo many rows changed

    // update users set status = blocked where id in ()
    public async Task<int> BlockAsync(int[] ids)
    {
        return await _context.Users
            .Where(u => ids.Contains(u.Id)) // only the tickedusers ("Id" IN ())
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Status, UserStatus.Blocked)); // set status = blocked

    }

    // unblock = back to waht they were before being blocked
    // ConfirmationToken == null -> they already clicked the e-mail link -> Active
    // ConfirmationToken != null -> still waiting for that click -> Unverified
    // (Piece 8 fills the token at registration and clears it on confirmation.
    // Right now every token is null, so today unblcoked users become Active)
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


    // delete from "Users" where Id in (): really removes the rows
    public async Task<int> DeleteAsync(int[] ids)
    {
        return await _context.Users
            .Where(u => ids.Contains(u.Id))
            .ExecuteDeleteAsync();
    }


    // Delete from users where id status = unverified: all unverified users, ticked or not
    public async Task<int> DeleteUnverifiedAsync()
    {
        return await _context.Users
            .Where(u => u.Status == UserStatus.Unverified)
            .ExecuteDeleteAsync();
    }


    // true = this user still exists and is not blocked. asked on every requrest
    public async Task<bool> ExistsAndNotBlockedAsync(int id)
    {
        return await _context.Users.AnyAsync(u => u.Id == id && u.Status != UserStatus.Blocked);
    }


    // runs when someone opens the confirmation link
    // true = confrimed now; false = wrong, missing or alredy used token
    public async Task<bool> ConfirmAsync(string? token)
    {
        // no token in the link at all -> stop here
        if (string.IsNullOrEmpty(token)) return false;

        // find the owner of this token
        var user = await _context.Users.FirstOrDefaultAsync(u => u.ConfirmationToken == token);
        if (user is null) return false; // nobody has this token

        user.ConfirmationToken = null; // the link works only once

        // unverified -> active. blcoked stays blocked
        if (user.Status == UserStatus.Unverified)
        {
            user.Status = UserStatus.Active;
        }
        await _context.SaveChangesAsync();
        return true;
    }
}
