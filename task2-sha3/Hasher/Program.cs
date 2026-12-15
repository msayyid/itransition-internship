// import BouncyCastle's hash classes so we can write Sha3Digest without the full name
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Utilities;


// a byte is a number from 0 to 255; a file is a list of them
// new byte[0] = a list with zero bytes = the empty input (our test case)
// byte[] data = new byte[0];
// byte[] data = File.ReadAllBytes("../files/file_00.data");
// Console.WriteLine(data);

using System.Numerics;

BigInteger Key(string hash)
{
    BigInteger key = 1;
    foreach (char c in hash)
    {
        key = key * (Convert.ToInt32(c.ToString(), 16) + 1);

    }
    return key;
}
// Console.WriteLine(Key("63a6ba9e5de66b11ad6c6d3d1b39a5456f65f918fde6250565e365d89a5196c6"));

// var hashes = new List<string>(); // will hold all 256 hash strings
// foreach (var path in Directory.GetFiles("../files")) // path = each file's path, one at a time
// {
//     byte[] data = File.ReadAllBytes(path);
//     var d = new Sha3Digest(256);
//     d.BlockUpdate(data, 0, data.Length);

//     var hash = new byte[32];
//     d.DoFinal(hash, 0);
//     hashes.Add(Convert.ToHexStringLower(hash));
//     // d.DoFinal(hash, 0)
//     // Console.WriteLine(Convert.ToHexStringLower(hash));
// }
string HashHex(byte[] data)
{
    var d = new Sha3Digest(256);
    d.BlockUpdate(data, 0, data.Length);
    var result = new byte[32];
    d.DoFinal(result, 0);
    return Convert.ToHexStringLower(result);
}
var hashes = new List<string>();
foreach (var path in Directory.GetFiles("../files"))
{
    hashes.Add(HashHex(File.ReadAllBytes(path)));
}

var sorted = hashes.OrderBy(h => Key(h)).ToList();

Console.WriteLine(hashes.Count);

foreach (var h in sorted.Take(3)) Console.WriteLine(Key(h) + " " + h);
Console.WriteLine(hashes.Select(Key).Distinct().Count());


string FinalFunc(List<string> sortedHashes)
{
    string joined = string.Concat(sortedHashes);
    string withEmail = joined + "norbaevmukhammadsaiid@gmail.com";
    byte[] bytes = System.Text.Encoding.UTF8.GetBytes(withEmail);
    return HashHex(bytes);
}

Console.WriteLine(FinalFunc(sorted));


// create the hash machine. 256 = the result will be 256 bits long
// "Digest" is anothe rword for hash. d is the machine
// var d = new Sha3Digest(256);

// feed bytes into the machine: take data.length bytes from data, starting at position 0;
// for the empty input that is zero bytes. for a file, it will be the whole file 
// d.BlockUpdate(data, 0, data.Length);

// an empty tray to hold the result: 256 bits / 8 bits per byte = 32 bytes
// var hash = new byte[32];

// "i'm done feeding": calculate the result and write it into the tray from slot 0 
// d.DoFinal(hash, 0);

// bytes are just numbers; turn the 32 bytes into 64 lowercase hex characters
// (each byte becomes 2 hex digits) and print them
// Console.WriteLine(Convert.ToHexStringLower(hash));