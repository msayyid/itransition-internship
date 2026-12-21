// create the web app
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

Console.WriteLine($"3,0,1 -> {Rules(3, 0, 1)}  (expected Lose)");
Console.WriteLine($"3,0,2 -> {Rules(3, 0, 2)}  (expected Win)");
Console.WriteLine($"3,1,0 -> {Rules(3, 1, 0)}  (expected Win)");
Console.WriteLine($"3,2,1 -> {Rules(3, 2, 1)}  (expected Win)");
Console.WriteLine($"3,2,0 -> {Rules(3, 2, 0)}  (expected Lose)");
Console.WriteLine($"3,1,1 -> {Rules(3, 1, 1)}  (expected Draw)");
Console.WriteLine($"5,0,2 -> {Rules(5, 0, 2)}  (expected Lose)");
Console.WriteLine($"5,0,3 -> {Rules(5, 0, 3)}  (expected Win)");
Console.WriteLine($"5,0,4 -> {Rules(5, 0, 4)}  (expected Win)");
Console.WriteLine($"5,4,1 -> {Rules(5, 4, 1)}  (expected Lose)");
Console.WriteLine($"5,4,2 -> {Rules(5, 4, 2)}  (expected Win)");
Console.WriteLine($"7,0,3 -> {Rules(7, 0, 3)}  (expected Lose)");
Console.WriteLine($"7,0,4 -> {Rules(7, 0, 4)}  (expected Win)");
Console.WriteLine($"7,6,0 -> {Rules(7, 6, 0)}  (expected Lose)");
Console.WriteLine($"7,0,6 -> {Rules(7, 0, 6)}  (expected Win)");

// start the server and wait for requests
app.Run();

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