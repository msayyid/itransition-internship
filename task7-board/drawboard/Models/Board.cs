namespace drawboard.Models;

// one board in the lobby
public class Board
{
    // Guid: a 128-bit random ID, it's unique without asking the database, 
    // and hard to guess in a URL
    public Guid Id {get; set;} // pk, a Guid also goes in the URL
    public string Name {get; set;} = ""; 
    public string CreatedBy {get; set;} = ""; // the nickname of whoever created it
    public DateTime CreatedAt {get; set;} // UTC
    public DateTime UpdatedAt {get; set;} 
}