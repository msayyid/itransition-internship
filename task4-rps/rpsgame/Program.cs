
using System.Security.Cryptography;
using System.Text;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles(); // "/" => look for index.html

app.UseStaticFiles(); // hand out files from the wwwroot folder as they are 


// the rules function
string Rules(int numberOfMoves, int playerMove, int computerMove)
{
    int steps = (computerMove - playerMove + numberOfMoves) % numberOfMoves;


    int half = numberOfMoves / 2;
    if (steps == 0) return "draw";

    if (steps <= half) return "lose"; // computer is in the next half, pleayer loses

    return "win"; // the computer is in the previous half, the player wins



}

string HmacHex(byte[] key, string message)
{
    // text -> bytes (hashes only work on bytes): "Scissors" -> 8 bytes
    byte[] messageBytes = Encoding.UTF8.GetBytes(message);

    // mix key bytes + message bytes with the HMAC-SHA256 recipe -> always 32 bytes out
    byte[] hmacBytes = HMACSHA256.HashData(key, messageBytes);

    // 32 bytes -> 64 hex characters, so we can show it on the page
    return Convert.ToHexStringLower(hmacBytes);
}

// validate moves
string? ValidateMoves(string[]? moves)
{
    if (moves is null || moves.Length < 3) return "Needs at least 3 moves";

    if (moves.Length % 2 == 0) return "Number of moves must be odd";

    foreach(var move in moves)
    {
        if (string.IsNullOrWhiteSpace(move)) return "Move names can't be empty";
    }

    // compare names, ignoring capital letters
    int uniqueCount = moves.Distinct(StringComparer.OrdinalIgnoreCase).Count();
    if (uniqueCount != moves.Length) return "Move names must be different";
    return null;
    
} 

var rounds = new ConcurrentDictionary<Guid, Round>();


app.MapPost("/api/round", (StartRequest request) =>
{
    
    string[] moves = request.Moves;
    var error = ValidateMoves(moves);
    if (error != null)
    {
        return Results.BadRequest(error);
    }

    // the computer picks a random position: 0, 1 or 2
    int computerMove = RandomNumberGenerator.GetInt32(moves.Length);

    // make a new secret key
    byte[] key = RandomNumberGenerator.GetBytes(32); 

    // lock the computer's move name in the box
    string hmac = HmacHex(key, moves[computerMove]);

    Guid roundId = Guid.NewGuid(); // unique random id
    rounds[roundId] = new Round(moves, computerMove, key);

    return Results.Ok(new {roundId, hmac});
});


// play endpoint 
app.MapPost("/api/round/{roundId}/play", (Guid roundId, PlayRequest request) =>
{
    if (!rounds.TryRemove(roundId, out Round? round))
    {
        return Results.NotFound("Round not found or already played");
    }

    if (request.Move < 0 || request.Move >= round.Moves.Length)
    {
        return Results.BadRequest("Invalid move");
    }

    string result = Rules(round.Moves.Length, request.Move, round.ComputerMove);
    var computerMove = round.Moves[round.ComputerMove];
    
    return Results.Ok(new{ computerMove, result, key = Convert.ToHexStringLower(round.Key)});
});


// start the server and wait for requests
app.Run();

record StartRequest(string[] Moves); 

record Round(string[] Moves, int ComputerMove, byte[] Key);

record PlayRequest(int Move);