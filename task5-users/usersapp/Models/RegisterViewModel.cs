using System;
using System.ComponentModel.DataAnnotations;

namespace usersapp.Models;

// what the sign-up form sends (NOT the database entity)
public class RegisterViewModel
{
    [Required]  // can't be empty
    public string Name { get; set; } = "";

    [Required, EmailAddress] // can't be empty + must look like an email
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)] // can't be empty (any length is fine) + show as dots
    public string Password { get; set; } = "";

}
