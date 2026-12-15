# Task 2 revision notes: SHA3-256 of 256 files (C#)

These notes cover **everything** we did for Task 2 of the Itransition .NET internship: what the task was, the ideas behind it, how we built the solution piece by piece, the full commented code, the mistakes I made along the way, and questions to test myself. Read it top to bottom once, then use the self-test at the end for revision.

**Result:** the bot accepted the solution (Tue 15 Dec 2026).

---

## 1. The task in plain words

I was given a zip file containing **256 binary files**. The steps:

1. Compute the **SHA3-256 hash** of each file (each file on its own).
2. Write each hash as **64 lowercase hex characters**.
3. **Sort** the 256 hashes by a *sort key* (explained in section 4).
4. **Join** the sorted hashes into one long string with **no separator**.
5. **Add my registration email** (lowercase) to the end of that string.
6. Compute the **SHA3-256 of that whole string**.
7. Send the resulting 64 characters to the Discord bot: `!task2 <email> <64 hex characters>`.

I submit **only the final 64 characters**, not the code. The bot repeats the same steps and compares. If one byte is wrong anywhere, the final result is completely different, so a match proves every step was done correctly.

**What the instructor said the task is really for:** following a precise step-by-step specification and debugging each step when something doesn't match. The grade is pass/fail.

---

## 2. The flow at a glance

```
256 files on disk
      |  File.ReadAllBytes            (file -> list of bytes)
      v
256 lists of bytes
      |  SHA3-256 (BouncyCastle)      (bytes -> 32 bytes -> 64 hex characters)
      v
256 hash strings  ("hashes")
      |  OrderBy(Key)                 (sort by product of (digit + 1))
      v
256 hash strings, sorted  ("sorted")
      |  string.Concat + email        (glue together, add email at the end)
      v
one long string (16384 characters + email)
      |  UTF8.GetBytes                (text -> list of bytes)
      v
list of bytes
      |  SHA3-256 again
      v
final answer: 64 hex characters  -> send to the bot
```

I built it in **six small pieces**, each with its own check, so that if something went wrong I always knew which piece to look at.

| # | Piece | How I checked it |
|---|---|---|
| 1 | Hash the **empty input** with the library | result starts `a7ffc6f8...` |
| 2 | Hash **one real file** | same result as the Python one-liner |
| 3 | Hash **all files** into a list | the list has exactly 256 items |
| 4 | Compute the **sort key** of one hash | gives the number from the task's example |
| 5 | **Sort** the hashes by key | keys go up; 256 distinct keys (no ties) |
| 6 | **Join + email + hash again** | 64 lowercase hex characters |

---

## 3. Ideas to understand (the "know this" list)

### Byte
A **byte** is a whole number from **0 to 255**. A file, of any kind, is just a long list of bytes. In C#, `byte[]` means "a list of bytes". It's like Python's `bytes`.

| Python | C# | Meaning |
|---|---|---|
| `b''` | `new byte[0]` | list with zero bytes (empty input) |
| `bytes([72, 105])` | `new byte[] {72, 105}` | list with two bytes |
| `bytes(3)` | `new byte[3]` | list of 3 bytes, all 0 for now |

Text is stored as bytes too: `'Hi world'.encode()` gives `[72, 105, 32, 119, 111, 114, 108, 100]`. The letter `H` is the byte with value 72, and the space is 32. Capital and lowercase letters are different numbers (`H` = 72, `h` = 104).

### Hash
A **hash** (or "digest") is a fingerprint of data:
- Any input, big or small, gives a result of the **same fixed size**. SHA3-256 always gives **32 bytes**, which is **256 bits**, which is **64 hex characters**.
- The **same input always gives the same result**, on any computer.
- Change **one letter** and the result is **completely different**. For example `hello` and `hellp` have totally different hashes.
- You **can't work backwards** from the result to the input.

### Hex
**Hexadecimal** writes numbers using 16 symbols: `0-9` and `a-f` (`a`=10, `b`=11, `c`=12, `d`=13, `e`=14, `f`=15). One byte is written as **2 hex characters**. So 32 bytes become 64 characters. The hash is really 32 numbers, and hex is just a way of writing them as text.

### Text versus bytes (the most important idea of the task)
The hash machine **only accepts bytes**, never text.
- A file is already bytes when you read it with `File.ReadAllBytes`.
- Text (like my long string with the email) must be turned into bytes first with `Encoding.UTF8.GetBytes(text)`. Each character becomes its number, like `H` becoming 72.
- Never read the task's binary files as text. Some bytes can't be turned into characters, so they get changed or lost, and the hash comes out wrong. The instructor calls that conversion "stupid activity".

### The hash "machine" in BouncyCastle
Three steps, like Python's `hashlib.sha3_256()`, then `.update(data)`, then `.digest()`:
1. `new Sha3Digest(256)`: create the machine (256 = the result will be 256 bits).
2. `BlockUpdate(data, 0, data.Length)`: feed it bytes (from position 0, `data.Length` bytes).
3. `DoFinal(result, 0)`: "I'm done feeding": it writes the 32-byte result into the array `result`, from position 0.

The machine is created **inside the loop**, so every file gets a **fresh** one. If I created it once outside the loop and kept feeding it, I'd get one hash of everything, not 256 separate hashes (the instructor's warning).

### Libraries and NuGet
A **library** is a bundle of ready-made code I add to my project. In .NET, `dotnet add package <name>` installs one (like `pip install` in Python). I needed `BouncyCastle.Cryptography` because **.NET's built-in `SHA3_256` doesn't work on macOS** (`SHA3_256.IsSupported` is false there).

### SHA3 vs SHA-256 vs Keccak
- **SHA-256** is a different algorithm.
- **Keccak-256** is the older version that SHA-3 was based on; it pads differently. Some libraries wrongly call it "SHA-3".
- Test vector to tell them apart, the hash of **empty input**:
  - SHA3-256: `a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a`  (correct)
  - Keccak-256: `c5d2460186f7233c927e7db2dcc703c0e500b653ca82273b7bfad8045d85a470`  (wrong)

### BigInteger
Normal numbers have a size limit (`long` is about 9 x 10^18). The sort key can be up to 16^64, which has about 77 digits. `System.Numerics.BigInteger` has **no size limit**, so use it. A `double` would lose precision and silently put hashes in the wrong order.

---

## 4. The sort key

For a hash like `63a6ba9e5de66b11ad6c6d3d1b39a5456f65f918fde6250565e365d89a5196c6`:

1. Go through its 64 characters.
2. Turn each into its number (0 to 15). `a` is 10.
3. **Add 1** to each (so the values are 1 to 16, and a `0` doesn't make the whole product zero).
4. **Multiply** all 64 results together.

For that example hash, the key is `71365623100112242680609229940949951316513259520000000000`. The task gives this number, so it's a ready-made test.

Two things I got wrong at first:
- The `+ 1` must be **inside the brackets**: `key * (digit + 1)`, not `key * digit + 1`.
- The key is **not** "the hash read as one big number". It's a **product of 64 small numbers**.

Sorting by key only decides the order. The list `sorted` still holds the **hash strings**, not the keys. The keys are calculated on the fly while sorting and thrown away.

---

## 5. Setup

### Folder layout
```
itransition-internship/
└── task2-sha3/
    ├── files/     <- the 256 data files, nothing else in here
    └── Hasher/    <- the C# project
```

### Commands
```bash
cd task2-sha3
unzip -q task2.zip -d files          # unzip once, by hand (the instructor says not to write code for this)
find files -type f | wc -l           # must print 256
dotnet new console -n Hasher         # create the project
cd Hasher
dotnet add package BouncyCastle.Cryptography
dotnet run                           # run it
```

### .gitignore lines that matter here
```
bin/
obj/
.idea/
.DS_Store
*.zip
task2-sha3/files/
```
The 256 binary files and the build output are not committed to Git.

### macOS gotcha: names are not case-sensitive
My data folder was `task2`, and I created a project called `Task2`. On macOS those are **the same name**, so the project's files went into the data folder and the count became 261. I fixed it by renaming the data folder to `files`, deleting the project files, and creating the project under a different name (`Hasher`). **Lesson:** don't give two things names that differ only in capital letters.

---

## 6. Building it piece by piece

### Piece 1: hash the empty input (checks the library)
```csharp
using Org.BouncyCastle.Crypto.Digests;

byte[] data = new byte[0];            // empty input: zero bytes
var d = new Sha3Digest(256);          // the hash machine
d.BlockUpdate(data, 0, data.Length);  // feed it the bytes
var hash = new byte[32];              // empty tray for the 32-byte result
d.DoFinal(hash, 0);                   // finish: result goes into the tray
Console.WriteLine(Convert.ToHexStringLower(hash));   // 32 bytes -> 64 lowercase hex characters
```
Expected output: `a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a`.

No file is involved here. I made the data myself, and it was empty.

### Piece 2: hash one real file
Only the source of `data` changes:
```csharp
byte[] data = File.ReadAllBytes("../files/file_00.data");
```
To check, compare with Python (run from `task2-sha3/`):
```bash
python3 -c "import hashlib,sys;print(hashlib.sha3_256(open(sys.argv[1],'rb').read()).hexdigest())" files/file_00.data
```
Both gave `a2441864092c02e573e14285f57ea6cb4c7f9c9dd6f4e24c10b168c10c1e9fed`. **Comparing with an independent tool is a good habit**: if the two agree, the hashing code is right.

### Piece 3: all the files
```csharp
var hashes = new List<string>();                       // will hold the 256 hash strings
foreach (var path in Directory.GetFiles("../files"))   // path = each file's path, one at a time
{
    byte[] data = File.ReadAllBytes(path);
    // ...new machine, feed, finish, hex... then:
    hashes.Add(hexText);
}
Console.WriteLine(hashes.Count);                       // must print 256
```
`Directory.GetFiles` returns the files in **no guaranteed order**, which doesn't matter because I sort them afterwards. The count must be exactly 256. If it isn't, something extra is in the folder (`.DS_Store`, `__MACOSX`, `obj/`...).

### Piece 4: the sort key of one hash
```csharp
BigInteger Key(string hash)
{
    BigInteger key = 1;                    // start the product at 1
    foreach (char c in hash)               // the 64 characters
    {
        key = key * (Convert.ToInt32(c.ToString(), 16) + 1);   // (digit value + 1), multiplied in
    }
    return key;
}
```
Test: `Key("63a6ba9e5de66b11ad6c6d3d1b39a5456f65f918fde6250565e365d89a5196c6")` must print `71365623100112242680609229940949951316513259520000000000`.

`Convert.ToInt32("a", 16)` means "read the text `a` as a base-16 number", and gives 10.

### Piece 5: sort
```csharp
var sorted = hashes.OrderBy(h => Key(h)).ToList();
```
`OrderBy` sorts ascending by whatever value the lambda returns. `h => Key(h)` reads "for each hash `h`, the value to sort by is `Key(h)`". Checks:
```csharp
foreach (var h in sorted.Take(3)) Console.WriteLine(Key(h) + " " + h);   // keys must go UP
Console.WriteLine(hashes.Select(Key).Distinct().Count());                // 256 = no two keys equal
```
Why check for ties? If two hashes had the same key, the task wouldn't say which comes first, and the order could depend on the (random) order the files were read in.

### Piece 6: join, email, hash
```csharp
string FinalFunc(List<string> sortedHashes)
{
    string joined = string.Concat(sortedHashes);        // 256 x 64 = 16384 characters, nothing in between
    string withEmail = joined + "your.email@here.com";  // registered email, lowercase, at the END
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(withEmail);   // text -> bytes
    return HashHex(bytes);                              // hash those bytes
}
```
Check before adding the email: `string.Concat(sorted).Length` should be **16384**.

---

## 7. The full program

`Hasher/Program.cs`:

```csharp
// Task 2: SHA3-256 of the 256 files, sort by key, join, add email, hash again.
//
// This is a "top-level statements" program: no Main method needed. The three
// helper functions are declared first, and the main flow is at the bottom.
// (System.Linq is available automatically through the project's implicit usings.)

using System.Numerics;                     // BigInteger
using Org.BouncyCastle.Crypto.Digests;     // Sha3Digest (from the BouncyCastle NuGet package)

// Takes bytes, gives back their SHA3-256 hash as 64 lowercase hex characters (text).
string HashHex(byte[] data)
{
    var d = new Sha3Digest(256);               // new hash machine; 256 = result is 256 bits
    d.BlockUpdate(data, 0, data.Length);       // feed in all the bytes, from position 0
    var result = new byte[32];                 // empty tray: 256 bits / 8 = 32 bytes
    d.DoFinal(result, 0);                      // finish: the answer is written into the tray
    return Convert.ToHexStringLower(result);   // 32 bytes -> 64 lowercase hex characters
}

// The sort key of a hash: the product of (value of each hex digit + 1).
// BigInteger, because the result is far too big for long or double.
BigInteger Key(string hash)
{
    BigInteger key = 1;                        // start the product at 1
    foreach (char c in hash)                   // each of the 64 characters
    {
        // "a" -> 10, "7" -> 7, etc.; add 1; multiply into the key.
        // The +1 is INSIDE the brackets, and the result is stored BACK into key.
        key = key * (Convert.ToInt32(c.ToString(), 16) + 1);
    }
    return key;
}

// Join the sorted hashes, add the email, and hash the whole text.
string FinalFunc(List<string> sortedHashes)
{
    string joined = string.Concat(sortedHashes);    // no separator between hashes
    string withEmail = joined + "your.email@here.com";   // CHANGE: registered email, lowercase, at the END
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(withEmail);   // the hash machine takes bytes, not text
    return HashHex(bytes);
}

// ---- main flow ----

// 1. Hash every file separately (a fresh machine per file, because HashHex creates its own).
var hashes = new List<string>();
foreach (var path in Directory.GetFiles("../files"))
{
    hashes.Add(HashHex(File.ReadAllBytes(path)));   // read as BYTES, never as text
}
Console.WriteLine(hashes.Count);                    // must be 256

// 2. Sort by key (ascending). "sorted" holds the hash strings, not the keys.
var sorted = hashes.OrderBy(h => Key(h)).ToList();

// 3. Sanity checks while developing: the first keys go up, and no two keys are equal.
foreach (var h in sorted.Take(3)) Console.WriteLine(Key(h) + " " + h);
Console.WriteLine(hashes.Select(Key).Distinct().Count());   // 256 = no ties

// 4. The final answer: submit this with  !task2 <email> <this line>
Console.WriteLine(FinalFunc(sorted));
```

---

## 8. Mistakes I made (and what each taught me)

| Mistake | What happened | Lesson |
|---|---|---|
| `Task2` project inside a `task2` data folder | macOS treats the names as the same; count became 261 | Names that differ only by capitals clash on macOS. When a count is off by a few, look at what's extra. |
| Typed `ojb` instead of `obj` in the `rm` command | the `obj/` folder stayed behind (5 extra files) | Read terminal commands carefully before pressing Enter. |
| `var cur = key * ... + 1` and never stored `cur` | the key printed `1` | A loop that builds a result must **assign back** to the variable each time. Calculating a value and not storing it gives no error, only the starting value. |
| `+ 1` outside the brackets | wrong product | `key * (digit + 1)` is not `key * digit + 1`. Use brackets to say what happens first. |
| `OrderBy(h => h = Key(h))` | can't assign a number into a string | `OrderBy` only wants the value to sort by. Don't assign inside the lambda. |
| `FinalFunc(byte[] sorted)` | wrong parameter type (`sorted` is a list of strings) | Always know whether you're holding **bytes** or **text**. `string.Concat` on bytes would glue their numbers together. |
| `GetBytes(...)` called but the result thrown away | nothing used the bytes | The same as the key mistake: store the result in a variable (`byte[] bytes = ...`). |
| A stray `using Org.BouncyCastle.Asn1.Tsp;` | harmless, but unneeded | Autocomplete can add imports by accident. Delete unused ones. |

---

## 9. Debugging checklist (from the instructor)

If the bot says the answer is wrong, check:
- [ ] It's **SHA3-256**: the empty input gives `a7ffc6f8...`, not `c5d24601...`.
- [ ] Exactly **256 files** were processed (no hidden files, no project files).
- [ ] Files are read as **bytes**, not text.
- [ ] A **separate hash per file** (a new machine each time).
- [ ] Hashes are **lowercase hex**.
- [ ] The sort key matches the task's example, and the sort is **ascending**.
- [ ] Hashes are joined with **no separator**; the joined string is **16384** characters.
- [ ] The email is **lowercase**, at the **end**, and is the **same one used in the submission**.
- [ ] The final text was turned into bytes before hashing.

Method: **trace the requirements into the code line by line** and compare each stage with an independent check (like the Python one-liner).

---

## 10. What to know, what to look up, what to skip

| | Examples |
|---|---|
| **Know this** | what a byte is; text versus bytes; what a hash is (fixed size, same input gives the same output, one change alters everything); hash as bytes then hex; create-machine / feed / finish; `BigInteger` and why; libraries via `dotnet add package`; build in small pieces with a check after each; assign loop results back; names that differ by capitals clash on macOS |
| **Look up when needed** | `BlockUpdate`, `DoFinal`, `new Sha3Digest(256)`; `Directory.GetFiles`; `Convert.ToInt32(x, 16)`; `Convert.ToHexStringLower`; `string.Concat`; `OrderBy` |
| **Skip** | how SHA3 works inside; the `info :` lines in the NuGet output; the exact version number of the package |

---

## 11. Self-test (answer out loud, then check above)

1. What is a byte? What's the byte for the letter `H`?
2. Why is a SHA3-256 hash 32 bytes, and why do we see 64 characters?
3. Why does the hash machine need bytes and not text?
4. Why must the machine be created inside the loop?
5. Why do we use `BigInteger` for the key?
6. What is the sort key of a hash, and what does `sorted` actually contain?
7. Why do we check that there are 256 distinct keys?
8. Why does `FinalFunc` turn the text into bytes before hashing?
9. Why can't we use .NET's built-in `SHA3_256` on my Mac?
10. How did I know the library was really doing SHA3-256 and not Keccak?
11. What went wrong with `Task2` and `task2`, and how did I fix it?
12. If the bot said "wrong", what would I check first?

## 12. How I'd explain it at the defense

> I computed a SHA3-256 hash for each of the 256 files, reading them as raw bytes with a fresh hash for each file. I sorted the hashes by a key: the product of each hex digit's value plus one, using BigInteger because it overflows normal numbers. Then I joined the sorted hashes with no separator, added my lowercase email, converted that text to bytes, and hashed it. I built it in small pieces and checked each one: the empty-input test vector for the algorithm, a Python comparison for one file, the file count of 256, the example sort key from the task, and the order of the keys. On macOS I used BouncyCastle because .NET's built-in SHA3 isn't supported there.
