using System;
using drawboard.Data;
using drawboard.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace drawboard.Services;

public class BoardService
{
    private readonly AppDbContext _context;
    public BoardService(AppDbContext context)
    {
        _context = context;
        // receive app db context via DI
    }

    // how many boards exist
    public async Task<int> CountAsync()
    {
        // EF's method ( a different one that happends to have the same name):
        // _context.Boards.CountAsync() -> select COUNT(*) from boards;
        return await _context.Boards.CountAsync();
    }

    // all boards for the lobby, most recently edited first
    public async Task<List<Board>> GetAllAsync()
    {
        return await _context.Boards
            .AsNoTracking() // only reading
            .OrderByDescending(b => b.UpdatedAt) // newest activity on top
            .ToListAsync();
    }


    // one board by id, or null
    public async Task<Board?> GetAsync(Guid id)
    {
        return await _context.Boards.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    // create and save a new board
    public async Task<Board> CreateAsync(string name, string createdBy)
    {
        var now = DateTime.UtcNow;
        var board = new Board
        {
            Id = Guid.NewGuid(), // a new random id
            Name = name.Trim(),
            CreatedBy = createdBy.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        _context.Boards.Add(board);
        await _context.SaveChangesAsync();
        return board;
    }
}
