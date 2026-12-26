
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using usersapp.Models;
using usersapp.Services;
namespace usersapp.Controllers;

// MVC controller: "Controller" (not ControllerBase) because it returns pages
// no [Route]: the default route in Program.cs maps /Account/Register here
public class AccountController : Controller
{
    private readonly UserService _service;

    // constructor 
    public AccountController(UserService service)
    {
        _service = service;
    }
    // GET /Account/Register: Show the empty sign-up form
    public IActionResult Register()
    {
        return View(); // Views/Account/Register.cshtml, no data
    }

    // post action
    // /Account/Register: the form was submitted
    [HttpPost]
    [ValidateAntiForgeryToken] // the hidden token must match: the form came from our page
    // the <form asp-action=...> secretly adds a hidden
    // random token to the form. this attribute checks that the POST carries it.
    // that proves the form was submitted from our own page, not by another website
    // quietly making a logged-in user's browser submit it.
    // every POST form action gets this attribute
    public async Task<IActionResult> Register(RegisterViewModel model) // model binding: form fields -> model
    {

        // the [Required]/[EmailAddress] rules, checked on the server
        if (!ModelState.IsValid)
        {
            // ModelState.AddModelError(nameof(model.Email), "this e-mail is already registered");
            return View(model); // the same form again, refilled, with red messages
        }
        bool registered = await _service.RegisterAsync(model.Name, model.Email, model.Password);


        // Content() = plain text answer; temporary
        // return Content(registered ? "Saved!" : "E-mail already registered");

        if (!registered)
        {
            ModelState.AddModelError(nameof(model.Email), "This e-mail is already registered.");
            return View(model); // back to the form, red message under the email. STOP here

        }
        // real message
        // TempData survives exactly one redirect: you set it, the browser goes to the new page
        // that page reads it, and it's gone. ViewData wouldn't survive the redirect
        TempData["Message"] = "Registration successful! Please check your e-mail to confirm your account";
        return RedirectToAction("Index", "Home");  // later -> login page
    }
}

