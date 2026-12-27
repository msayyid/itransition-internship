using System;
using System.ComponentModel.DataAnnotations;

namespace usersapp.Models;

// what the Login form sends. Only these two fields can arrive (model binding fills them in).
public class LoginViewModel
{   
    [Required, EmailAddress] // must be filled and look like an email
    public string Email {get; set;} = ""; 

    [Required, DataType(DataType.Password)] // must be filled in; asp-for makes it <input type="password"> (dots)
    public string Password {get; set;} = "";
}
