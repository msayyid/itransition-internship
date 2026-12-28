
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using usersapp.Models;
using usersapp.Services;
using usersapp.Enums;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
namespace usersapp.Controllers;

// MVC controller: "Controller" (not ControllerBase) because it returns pages
// no [Route]: the default route in Program.cs maps /Account/Register here, sends
// /Account/Register -> Register() and /Account/Login -> Login() in this class
public class AccountController : Controller
{
    private readonly UserService _service;
    private readonly ILogger<AccountController> _logger;

    // constructor 
    public AccountController(UserService service, ILogger<AccountController> logger)
    {
        _service = service;
        _logger = logger;

    }


    // GET /Account/Register: Show the empty sign-up form
    [HttpGet]
    public IActionResult Register()
    {
        return View(); // Views/Account/Register.cshtml, no data
    }

    // post action
    // /Account/Register: the form was submitted
    [HttpPost]

    // refuse the POST unless it carries the hidden token from OUR form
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
        /*
        bool registered = await _service.RegisterAsync(model.Name, model.Email, model.Password);


        // Content() = plain text answer; temporary
        // return Content(registered ? "Saved!" : "E-mail already registered");

        if (!registered) // fasle = the database's unique index refused this e-mail
        {
            // key "Email" -> the message appears under the email box
            ModelState.AddModelError(nameof(model.Email), "This e-mail is already registered.");
            return View(model); // back to the form, red message under the email. STOP here

        }
        // real message
        // TempData survives exactly one redirect: you set it, the browser goes to the new page
        // that page reads it, and it's gone. ViewData wouldn't survive the redirect
        TempData["Message"] = "Registration successful! Please check your e-mail to confirm your account";
        // return RedirectToAction("Index", "Home");  // later -> login page
        return RedirectToAction("Login"); // back to the login page
        */
        string? token = await _service.RegisterAsync(model.Name, model.Email, model.Password);
        if (token is null) // null = the unique index refused the email
        {
            ModelState.AddModelError(nameof(model.Email), "This e-mail is alredy registered");
            return View(model);
        }

        // // the full confirmation link
        // string? link = Url.Action(nameof(Confirm), "Account", new { token }, Request.Scheme);

        // // the "e-mail" is just a line in the terminal for now
        // _logger.LogInformation("Confirmation link for {Email}: {link}", model.Email, link);

        // TempData["Message"] = "Registration successful! Please check your e-mail to confirm your account.";
        // return RedirectToAction(nameof(Login));

        // the confirmation link
        string? link = Url.Action(nameof(Confirm), "Account", new {token});
        // print in the terminal
        _logger.LogInformation("Confirmation link for {Email}: {link}", model.Email, link);

        TempData["Message"] = "Registration successful! You can sign in now";
        TempData["ConfirmLink"] = link;
        return RedirectToAction(nameof(Login));
    }


    // GET login
    public IActionResult Login()
    {
        return View(); // take us to login page
    }

    // POST login
    [HttpPost]
    [ValidateAntiForgeryToken] // same protection as register: the POST must come from our form
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _service.CheckPasswordAsync(model.Email, model.Password);

        if (user is null)
        {
            ModelState.AddModelError("", "Wrong e-mail or password."); // the first argument: where the message goes
            // "" -> about the whole form => it shows in the asp-validation-summy box at the top
            return View(model); // 
        }

        if (user.Status == UserStatus.Blocked)
        {
            ModelState.AddModelError("", "Your account is blocked");
            return View(model);
        }

        // save now as the last login time (the table will show and sort by it)
        await _service.UpdateLastLoginAsync(user);

        // sign in: give the wristband
        // what the wristband says about this user (claims)
        // one line printed on the wristband
        // each Claim = (type, value); values are always text, hence Id.ToString().
        var claims = new List<Claim> // ??
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // the user's id
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email)
        };

        // the wristband itself: those lines + who issued it
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // the person wearing the wristband
        var principal = new ClaimsPrincipal(identity);


        // create the signed cookie and send it to the browser
        // seal it: encrypt + sign in ino the .AspNetCore.Cookies cookie and attach it
        // to this response. from the next request on, the browser sends it back by itself
        // and UseAuthentication turns it back into "User"
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        TempData["Message"] = $"Welcome, {user.Name}!";
        // return RedirectToAction("Index", "Home"); // later the users table
        return RedirectToAction("Index", "Users");

    }


    // logout POST
    // POST /Account/Logout: take the wristband away
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        // deletes the .AspNetCore.Cookies cookie (tells the browser to throw it away)
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login"); // back to sign in page
    }


    // confirm action
    // GET /acoutn/confirm?token=...: the page tehe confirmation link sends
    // GET because clicking a link can ONLY send a GET; it's safe because the token itself is a secret proof
    [HttpGet]
    public async Task<IActionResult> Confirm(string? token)
    {
        bool confirmed = await _service.ConfirmAsync(token);
        TempData["Message"] = confirmed
            ? "Your e-mail is confirmed. Thank you!"
            : "This confirmation link is invalid or has already been used.";

        // logged in -> the table; logged out -> [Authorize] -> login page
        return RedirectToAction("Index", "Users");
    }
}

