using System.Text.Json;
using MakePay.AspNetCore.Starter.MakePay;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddOptions<MakePayOptions>()
    .Bind(builder.Configuration.GetSection("MakePay"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.KeyId), "MakePay:KeyId is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.KeySecret), "MakePay:KeySecret is required.")
    .ValidateOnStart();

builder.Services.AddHttpClient<MakePayClient>();
builder.Services.AddProblemDetails();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errorApp =>
    {
        errorApp.Run(async context =>
        {
            await Results.Problem(statusCode: StatusCodes.Status500InternalServerError).ExecuteAsync(context);
        });
    });
}

app.MapGet("/", () => Results.Redirect("/health"));

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "makepay-aspnetcore-starter"
}));

var api = app.MapGroup("/api");

api.MapPost("/payment-links", async (
    CreatePaymentLinkRequest request,
    MakePayClient makePay,
    CancellationToken cancellationToken) =>
{
    using var document = await makePay.CreatePaymentLinkAsync(request, cancellationToken);
    var response = document.RootElement.Clone();
    var checkoutUrl = MakePayClient.TryGetPaymentUid(response, out var uid)
        ? makePay.BuildHostedCheckoutUrl(uid)
        : null;

    return Results.Created(checkoutUrl ?? "/api/payment-links", new
    {
        makePay = response,
        checkoutUrl
    });
});

api.MapGet("/payment-links/{uid}", async (
    string uid,
    MakePayClient makePay,
    CancellationToken cancellationToken) =>
{
    using var document = await makePay.GetPaymentLinkAsync(uid, cancellationToken);
    return Results.Ok(document.RootElement.Clone());
});

api.MapGet("/checkout/{uid}", (string uid, MakePayClient makePay) =>
{
    return Results.Redirect(makePay.BuildHostedCheckoutUrl(uid));
});

api.MapGet("/bookkeeping/summary", async (
    MakePayClient makePay,
    CancellationToken cancellationToken) =>
{
    using var document = await makePay.GetBookkeepingSummaryAsync(cancellationToken);
    return Results.Ok(document.RootElement.Clone());
});

api.MapPost("/bookkeeping/invoices", async (
    JsonElement payload,
    MakePayClient makePay,
    CancellationToken cancellationToken) =>
{
    using var document = await makePay.CreateBookkeepingInvoiceAsync(payload, cancellationToken);
    return Results.Created("/api/bookkeeping/invoices", document.RootElement.Clone());
});

api.MapPost("/bookkeeping/invoices/{invoiceId}/payment-link", async (
    string invoiceId,
    CreateInvoicePaymentLinkRequest request,
    MakePayClient makePay,
    CancellationToken cancellationToken) =>
{
    using var document = await makePay.CreateBookkeepingInvoicePaymentLinkAsync(
        invoiceId,
        request.SendPaymentRequestEmail,
        cancellationToken);

    return Results.Ok(document.RootElement.Clone());
});

api.MapPost("/webhooks/makepay", async (
    HttpRequest request,
    IOptions<MakePayOptions> options,
    CancellationToken cancellationToken) =>
{
    using var memory = new MemoryStream();
    await request.Body.CopyToAsync(memory, cancellationToken);
    var rawBody = memory.ToArray();
    var signature = request.Headers["X-MakePay-Signature"].FirstOrDefault()
        ?? request.Headers["MakePay-Signature"].FirstOrDefault();

    if (!MakePayWebhookVerifier.Verify(rawBody, signature, options.Value.WebhookSecret))
    {
        return Results.Unauthorized();
    }

    using var document = JsonDocument.Parse(rawBody);
    return Results.Ok(new
    {
        received = true,
        type = ExtractWebhookType(document.RootElement)
    });
});

app.Run();

static string? ExtractWebhookType(JsonElement root)
{
    if (root.TryGetProperty("event", out var eventElement) &&
        eventElement.ValueKind == JsonValueKind.Object &&
        eventElement.TryGetProperty("type", out var nestedType) &&
        nestedType.ValueKind == JsonValueKind.String)
    {
        return nestedType.GetString();
    }

    if (root.TryGetProperty("type", out var topLevelType) && topLevelType.ValueKind == JsonValueKind.String)
    {
        return topLevelType.GetString();
    }

    return null;
}

public partial class Program
{
}
