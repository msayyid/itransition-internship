using System;
using drawboard.Data;
using drawboard.Models;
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
}
