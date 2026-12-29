using System;
using System.Data.Common;
using drawboard.Models;
using Microsoft.EntityFrameworkCore;

namespace drawboard.Data;

// EF Core's view of the database. DbContext (the parent class) knows how to run queries,
// track changes, and save. We only describe the tables
public class AppDbContext : DbContext
{

    // DI creates teh AppDbContext and passes in "optoins": the settings built from the
    // AddDbContext(...) block in Program.cs (PostgreSQL + connection string + retry).
    // ": base(options)" = call the PARENT's constructor (DbContext) with those settings,
    // so DbContext knows which database to talk to. Our own body {} is empty: nothing else to do
    public AppDbContext(DbContextOptions<AppDbContext> options) 
        : base(options) // "before you run my constructor, run my parent's constructor and give it these options"
        {}

    public DbSet<Board> Boards {get; set;} = null!; // Boards table; null! means trust me, it wont' be null

}
