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
        return await _context.Boards.CountAsync(); // no idea what happened in here?? like why are we callign the method inside the method itself
    }
}
