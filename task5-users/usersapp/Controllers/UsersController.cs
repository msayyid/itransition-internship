using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using usersapp.Services;

namespace usersapp.Controllers;

[Authorize] // every action in this class needs a wristband; none -> sent to /Account/Login
public class UsersController : Controller
{
    private readonly UserService _service;
    public UsersController(UserService service)
    {
        _service = service;
    }

    // GET /Users: the user management table
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await _service.GetAllAsync();
        return View(users); // Views/Users/Index.cshtml, with the list as its model
    }


    // toolbar actions: all POSTs from the one form
    // int[] ids = model binding collects every ticked checkbox named ids into this array
    // nothing ticked => an empty array (not null)

    // POST /Users/Block
    [HttpPost]
    [ValidateAntiForgeryToken] // the form's hiddne token workds for every button in it
    public async Task<IActionResult> Block(int[] ids)
    {
        if (ids.Length == 0) return NothingSelected(); // never trust the browser's greyed buttons
        int count = await _service.BlockAsync(ids);
        TempData["Message"] = $"{UserCount(count)} blocked.";
        return RedirectToAction(nameof(Index)); // Post/Redirect/Get: back to the table
    }


    // POST /users/unblock
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock(int[] ids)
    {
        if (ids.Length == 0) return NothingSelected();
        int count = await _service.UnblockAsync(ids);
        TempData["Message"] = $"{UserCount(count)} unblocked.";
        return RedirectToAction(nameof(Index));
    }


    // PST /users/delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int[] ids)
    {
        if (ids.Length == 0) return NothingSelected();
        int count = await _service.DeleteAsync(ids);
        TempData["Message"] = $"{UserCount(count)} deleted.";
        return RedirectToAction(nameof(Index));
    }

    // POST users/deleteunverified: needs no ticks
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUnverified()
    {
        int count = await _service.DeleteUnverifiedAsync();
        TempData["Message"] = count == 0
            ? "There are no unverified users to delete."
            : $"{UserCount(count)} deleted (all unverified)";

        TempData["MessageType"] = count == 0 ? "info" : "success"; // blue if nothing to delete
        return RedirectToAction(nameof(Index));
    }

    // private helpers
    private IActionResult NothingSelected()
    {
        TempData["Message"] = "Select at least one user first";
        TempData["MessageType"] = "warning";
        return RedirectToAction(nameof(Index));
    }

    // 1 -> "1 user", 3 -> "3 users"
    private static string UserCount(int n) => n == 1 ? "1 user" : $"{n} users";
    
}

