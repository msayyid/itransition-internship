using usersapp.Enums;

namespace usersapp.Models;

public class User
{
    public int Id {get; set;}
    public string Name {get; set;} = ""; // non-nullable

    public string Email {get; set;} = "";
    public string PasswordHash {get; set;} = "";

    public UserStatus Status {get; set;} = UserStatus.Unverified;
    public DateTime RegisteredAt {get; set;}

    public DateTime? LastLoginAt {get; set;} // nullable
    public string? ConfirmationToken {get; set;} // nullable
}
