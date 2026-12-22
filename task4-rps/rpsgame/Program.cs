// create the web app
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Concurrent;
using System.Runtime.Intrinsics.X86;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// UseDefaultFiles: if someone asks for a folder (like "/"),
// change the request to that folders' default file, "index.html"
// it does not send anything itself; it only rewrites the address.
app.UseDefaultFiles(); // when someone opens "/", look for index.html

// UseStaticFiles: if the request matches a file inside wwwroot,
// send that file to the browser exactly as it is (no C# runs on it).
// this is the line that actually send index.thml
app.UseStaticFiles(); // hand out files from the wwwroot folder as they are 


// the rules function
string Rules(int numberOfMoves, int playerMove, int computerMove)
{
    // returns "win", "lose", "draw" for the player

    // steps = how far FORWARD I walk round the circle from MY move to the COMPUTER's move
    // (a distance, not a position). Order matters: computer minus player.
    // "+ numberOfMoves" adds one full lap so the number can't be negative
    // (C#'s % keeps the minus sign; Python's doesn't).
    int steps = (computerMove - playerMove + numberOfMoves) % numberOfMoves;

    // half = how many moves beat me (and how many I beat): (n - 1) / 2,
    // which for odd n is the same as n / 2 with int division (5 / 2 = 2)
    int half = numberOfMoves / 2;
    if (steps == 0) return "draw";

    if (steps <= half) return "lose"; // computer is in the next half, pleayer loses

    return "win"; // the computer is in the previous half, the player wins



}

// function takes a key (bytes) and a move name (text) and returns
// HMAC as hex text\
// key: byte[] = an array of bytes: 32 numbers, each 0-255. Random and secret.
//      it's bytes, not text, because it comes straight from the random generator
// message: the move name as normal text, e.g. "scissors"
string HmacHex(byte[] key, string message)
{
    // text -> bytes (hashes only work on bytes): "Scissors" -> 8 bytes
    byte[] messageBytes = Encoding.UTF8.GetBytes(message);

    // mix key bytes + message bytes with the HMAC-SHA256 recipe -> always 32 bytes out
    byte[] hmacBytes = HMACSHA256.HashData(key, messageBytes);

    // 32 bytes -> 64 hex characters, so we can show it on the page
    return Convert.ToHexStringLower(hmacBytes);
}

// bool Verify(byte[] key, string computerMoveName, string hmacShown)
// {
//     string toCheckString = HmacHex(key, computerMoveName);
//     return toCheckString == hmacShown;
// }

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

// start endpoint
// start a round: the browser sends the move; the server secretly picks its move,
// makes a fresh key, and sends back ONLY the round id adn the HMAC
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
    var found = rounds.TryRemove(roundId, out Round? round);
    if (!found)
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


// Console.WriteLine(ValidateMoves(["Rock", "Paper", "Scissors"]) ?? "OK");
// Console.WriteLine(ValidateMoves(["Rock", "Paper"]) ?? "OK");
// Console.WriteLine(ValidateMoves([]) ?? "OK");
// Console.WriteLine(ValidateMoves(["Rock", "Paper", "Scissors", "Osiris"]) ?? "OK");
// Console.WriteLine(ValidateMoves(["Rock", " ", "Paper"]) ?? "OK");
// Console.WriteLine(ValidateMoves(["Rock", "rock", "Paper"]) ?? "OK");
// Console.WriteLine(ValidateMoves(["Rock", "Paper", "Scissors", "Osiris", "Fire"]) ?? "OK");

// start the server and wait for requests
app.Run();

record StartRequest(string[] Moves); // this tells ASP.NET:
// "the letter has one field called Moves, and it's a list of strings".
// ASP.NET then reads the JSON and fills it in for us, so 
// request.Moves is ["Rock", "Paper", "Scissors"].
// a record describes the shape of some data

// the shape of what we keep for one game
// moves, computer move, key
record Round(string[] Moves, int ComputerMove, byte[] Key);

record PlayRequest(int Move);



//

/*
how the whole thing works:
1. we go to the link 
2. browser asks the server for "/"
3. server (program.cs): "/" rewrite to "/index.html" -> find it in wwwroot -> send it
4. browser reads the html and sees <link ... bootstrap.min.css>
5. browser asks the CDN (jsdelivr.net) for Bootstrap's CSS file
6. browser drows the page using your HTML + Bootstrap's styles

---
---
---
wwwroot is the folder ASP.NET treats as "public files". Anything 
in it can be downloaded by anyone, so never put secrets there


Order matters. UseDefaultFiles must come before UseStaticFiles. 
First "/" becomes "/index.html", then StaticFiles finds and sends it. 
Swap them and StaticFiles sees "/", finds no file called "/", and you get "page not found".


Why we removed Hello World: MapGet("/") would also 
try to answer "/", so two things would compete for the same address. We keep only one.

----------
Your questions, one by one

Is index.html the root page? Yes. It's the default page of a 
folder by convention, and UseDefaultFiles is what makes "/" load it. 
"Rendered" means the browser draws it.

doctype html: tells the browser "use modern HTML rules". 
Look up (just copy it): always line 1. Skip: what happens without it.

lang="en": the language of the page. It helps screen readers and browser translation. Not important for us.

UTF-8: you already know this one. It's the rule for turning text into 
bytes, the same as Encoding.UTF8.GetBytes in Tasks 2 and 3. 
charset="utf-8" tells the browser "decode this file's bytes with UTF-8", 
so characters like "·" or "é" show correctly. Know this.

<head> vs <body>: head is information about the page (not drawn). 
Body is what the user sees. Know this.

<link href=...>: you're mostly right. One correction: Bootstrap is CSS. 
It's a big CSS file someone else already wrote. link loads it, 
href is its address ("hypertext reference"), and rel="stylesheet" 
says "this is a CSS file". Without Bootstrap, you'd write all those styles yourself in your own CSS. Know this.

class: a label you put on an element. CSS uses labels to 
decide how that element looks. Bootstrap has already written styles 
for thousands of labels. So class="bg-dark text-light" means "apply 
Bootstrap's bg-dark style AND its text-light style". Several classes 
are separated by spaces. Know this: what class does. Look up: the names themselves.


div: yes, it stands for "division". It's an empty box with 
no meaning of its own. You use it to group things so you can 
style or position them together. Here it groups the heading, 
paragraph and button, so container and text-center apply to all three. Know this.

h1, p, button: heading level 1 (the biggest, up to h6), paragraph, and button. Know this.
----------



*/