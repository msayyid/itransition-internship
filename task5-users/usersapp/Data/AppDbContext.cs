using System;
using Microsoft.EntityFrameworkCore;
using usersapp.Models;

namespace usersapp.Data;

public class AppDbContext : DbContext // inherit everyting ef core can do
{

    // DI gives us the options built in Program.cs (which database + connection string);
    // we pass tehm up to EF's DbContext, which uses them to connnect. nothign else to do here
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
        {} // need help in here, i mean not fully understand

    public DbSet<User> Users { get; set;} = null!; // the Users table

    // extra database-shape rules on top of EF's defaults (Fluent API)
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // the requirement: the db itself refuses two users with the same email
        modelBuilder.Entity<User>() // "about the User table
            .HasIndex(u => u.Email) // .. make an INDEX on the emial column
            .IsUnique(); // and the index must not allow duplicates

        // store the status as text ("Active") instead of a number (1): easier to read in the db
        modelBuilder.Entity<User>()
            .Property(u => u.Status) // the status column
            .HasConversion<string>(); // save the enum as text, and turn back to enum when reading
        
        // i remmber model buidler, i just need some more infor on the hasindex, isuniuq, and property i guess
    }
}
