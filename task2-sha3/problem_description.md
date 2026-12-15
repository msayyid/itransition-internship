# Task #2: SHA3-256 of the archive files

**Deadline:** Friday 18 Dec 2026 (UTC; pass/fail, you can submit several times and only a correct one counts)
**Language:** any (we use C#). You submit only the final hash, not the code.
**Archive:** https://www.dropbox.com/s/oy2668zp1lsuseh/task2.zip?dl=1

## What the task is about
Practise the everyday skills of processing files, calculating checksums and following a step-by-step specification exactly. The instructor says the only real difficulty is implementing the requirements one at a time and debugging them. Nothing needs optimising.

## The steps (do them in this order)
1. Take the **256 files** from the archive. Use exactly these files and nothing else from the folder.
2. Compute the **SHA3-256** hash of the contents of **each file separately**. Read the files as **raw bytes**.
3. Write each hash as **64 hex digits in lowercase**.
4. **Sort** the 256 hashes in **ascending** order of their **sort key**.
   - The sort key of a hash is the product of (each hex digit's value + 1), over all 64 digits.
   - Digit values: `0`-`9` are 0-9, and `a`-`f` are 10-15. So the value + 1 is 1-16.
   - Example: the hash `63a6ba9e5de66b11ad6c6d3d1b39a5456f65f918fde6250565e365d89a5196c6` has the sort key `71365623100112242680609229940949951316513259520000000000`.
5. **Join** the sorted hashes into one string, with **no separator**. Join the hashes themselves, not the sort keys.
6. **Append your registration email** in lowercase to the **end** of that string.
7. Compute the **SHA3-256** of the whole resulting string.
8. The result (64 lowercase hex digits) is your answer.

## How to submit
In the `submit-1-2-3` channel on Discord:

```
!task2 your.registration.email@here.com 64hexdigitshere
```

## Checklist of common mistakes (from the instructor)
- [ ] It is **SHA3-256**, not SHA-256, and not Keccak-256. Some old libraries call Keccak "SHA-3".
- [ ] Exactly **256 files** processed. No extra files from the folder (`.DS_Store`, `__MACOSX`, project files).
- [ ] Files read as **bytes**, never as text. Never open the binary files in a text editor or IDE.
- [ ] A **separate hash per file**. Don't keep feeding one hash object with every file.
- [ ] Hashes joined with **no separator**.
- [ ] Email in **lowercase** and at the **end** of the string.
- [ ] Sort key kept as a **big integer**. It can reach about 16^64, which doesn't fit in `long` or `double`.
- [ ] Hex output in **lowercase**.

## Self-checks
- SHA3-256 of the **empty input** is `a7ffc6f8bf1ed76651c14756a061d662f580ff4de43b49fa82d80a4b80f8434a`. If your program gives something else, it is the wrong algorithm.
- Keccak-256 of the empty input (the wrong one) is `c5d2460186f7233c927e7db2dcc703c0e500b653ca82273b7bfad8045d85a470`.
- Check one file against Python: `python3 -c "import hashlib,sys;print(hashlib.sha3_256(open(sys.argv[1],'rb').read()).hexdigest())" FILE`
- Check the sort key of the example hash above against the number given in step 4.

## Notes for macOS and .NET
- .NET's built-in `SHA3_256` is not supported on macOS, so use the `BouncyCastle.Cryptography` package and `Sha3Digest(256)`.
- Don't create a project folder whose name differs from an existing folder only in capital letters (macOS treats `Task2` and `task2` as the same name).

## Folder layout
```
task2-sha3/
├── files/     <- the 256 data files, nothing else
└── Hasher/    <- the C# project
```

## My notes and questions
-