using System;
using System.Data.Common;
using drawboard.Models;
using Microsoft.EntityFrameworkCore;

namespace drawboard.Data;

public class AppDbContext : DbContext
{

    // receive configured AppDbContext from the DI // i need refresher comments in here please
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<Board> Boards {get; set;} = null!; // Boards table

}
