using System.Globalization;
using System.Numerics;


var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// check if numbers are natular
BigInteger? TryGetNatural(string? x)
{
    // NumberStyles.None - allows only decimal digits
    // CultureInfo.InvariantCulture - makes parsing independent of regional settings
    bool result = BigInteger.TryParse(x, NumberStyles.None, 
        CultureInfo.InvariantCulture, 
        out BigInteger number); 

    if (!result || number <= 0)
    {
        return null;
    }

    return number;
}
// home page, just to check the server is alive
app.MapGet("/", () =>
{
    return "Hello World!";
});



// lowest common multiple
BigInteger Lcm(BigInteger x, BigInteger y)
{
    BigInteger gcd = BigInteger.GreatestCommonDivisor(x, y);

    return (x / gcd) * y;
}




// var url = "/my_url_i_guess";
var myEmail = "norbaevmukhammadsaiid_gmail_com";

// MapGet: this route answers only GET requests
// string? = the value may be missing (null)
app.MapGet($"/{myEmail}", (string? x, string? y) =>
{
    BigInteger? num1 = TryGetNatural(x);
    BigInteger? num2 = TryGetNatural(y);

    if (num1 is null || num2 is null)
    {
        return "NaN";
    }
    var result = Lcm(num1.Value, num2.Value);
    return result.ToString();

});

app.Run();
