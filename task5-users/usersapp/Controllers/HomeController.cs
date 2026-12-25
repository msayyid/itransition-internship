using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using usersapp.Models;

namespace usersapp.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        List<string> names = ["Alice", "Bob", "Charlie"];
        return View(names);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
