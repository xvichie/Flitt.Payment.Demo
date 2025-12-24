using FlittSDK;
using FlittSDK.Checkout;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(p => p
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()
        .SetIsOriginAllowed(origin =>
            origin == "http://localhost:5173" || origin == "http://localhost:3000"));
});

var app = builder.Build();

app.UseCors();

app.MapPost("/api/flitt/create-token", () =>
{
    try
    {
        var secretKey = "test";
        var merchantId = 1549901;

        Config.MerchantId = merchantId;
        Config.SecretKey = secretKey;

        var orderId = Guid.NewGuid().ToString("N");

        var req = new TokenRequest
        {
            order_id = orderId,
            amount = 500,
            currency = "GEL",
            order_desc = "Flitt SDK demo",
            server_callback_url = "https://e789f0de6010.ngrok-free.app/api/flitt/callback",
            lifetime = 600,
            response_url = $"http://localhost:5173/order-payment={orderId}"
        };

        var resp = new Token().Post(req);

        if (resp.Error != null)
        {
            return Results.BadRequest(new
            {
                message = resp.Error.Message ?? "Flitt token creation failed"
            });
        }

        return Results.Ok(new
        {
            token = resp.token,
            orderId
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex);
        return Results.Problem("Payment initialization failed");
    }
});

app.MapPost("/api/flitt/callback", async (HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync();

    Console.WriteLine("FLITT CALLBACK:");
    Console.WriteLine(body);

    var rawSignatureBase = ExtractRawResponseSignatureString(body);

    var json = JsonSerializer.Deserialize<JsonElement>(body);
    var receivedSignature = json.GetProperty("signature").GetString();

    var secretKey = "test";

    var calculated = Sha1($"{rawSignatureBase}|{secretKey}");

    Console.WriteLine($"Expected: {calculated}");
    Console.WriteLine($"Received: {receivedSignature}");

    var status = json.GetProperty("response_status").GetString();
    var orderId = json.GetProperty("order_id").GetString();

    if (status == "success")
    {
        Console.WriteLine($"PAYMENT SUCCESS for order {orderId}");
    }

    return Results.Ok();
});

static string Sha1(string input)
{
    using var sha1 = SHA1.Create();
    var hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(input));
    return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
}

static string ExtractRawResponseSignatureString(string body)
{
    var match = Regex.Match(
        body,
        "\"response_signature_string\"\\s*:\\s*\"(.*?)\"",
        RegexOptions.Singleline
    );

    if (!match.Success)
        throw new Exception("response_signature_string not found");

    return match.Groups[1].Value;
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
