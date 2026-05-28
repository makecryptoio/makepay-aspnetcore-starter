using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace MakePay.AspNetCore.Starter.MakePay;

public sealed class MakePayClient
{
    private static readonly HttpMethod Patch = new("PATCH");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient httpClient;
    private readonly MakePayOptions options;

    public MakePayClient(HttpClient httpClient, IOptions<MakePayOptions> options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.Value.KeyId))
        {
            throw new MakePayException("MakePay KeyId is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Value.KeySecret))
        {
            throw new MakePayException("MakePay KeySecret is required.");
        }

        this.httpClient = httpClient;
        this.options = options.Value;
    }

    public Task<JsonDocument> CreatePaymentLinkAsync(
        CreatePaymentLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return SendJsonAsync(
            HttpMethod.Post,
            "/api/partner/v1/makepay/payment-links",
            new
            {
                status = request.Status,
                sendPaymentRequestEmail = request.SendPaymentRequestEmail,
                payload = request.Payload
            },
            cancellationToken);
    }

    public Task<JsonDocument> GetPaymentLinkAsync(string uid, CancellationToken cancellationToken = default)
    {
        return SendJsonAsync(
            HttpMethod.Get,
            $"/api/partner/v1/makepay/payment-links/{Escape(uid, nameof(uid))}",
            null,
            cancellationToken);
    }

    public Task<JsonDocument> UpdatePaymentLinkAsync(
        string uid,
        object payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync(
            Patch,
            $"/api/partner/v1/makepay/payment-links/{Escape(uid, nameof(uid))}",
            payload,
            cancellationToken);
    }

    public Task<JsonDocument> GetBookkeepingSummaryAsync(CancellationToken cancellationToken = default)
    {
        return SendJsonAsync(HttpMethod.Get, "/api/partner/v1/makepay/bookkeeping", null, cancellationToken);
    }

    public Task<JsonDocument> CreateBookkeepingInvoiceAsync(
        object payload,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync(
            HttpMethod.Post,
            "/api/partner/v1/makepay/bookkeeping/invoices",
            payload,
            cancellationToken);
    }

    public Task<JsonDocument> CreateBookkeepingInvoicePaymentLinkAsync(
        string invoiceId,
        bool sendPaymentRequestEmail = false,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync(
            HttpMethod.Post,
            $"/api/partner/v1/makepay/bookkeeping/invoices/{Escape(invoiceId, nameof(invoiceId))}/payment-link",
            new { sendPaymentRequestEmail },
            cancellationToken);
    }

    public string BuildHostedCheckoutUrl(string paymentUid)
    {
        return BuildCheckoutUrl($"/payment/{Escape(paymentUid, nameof(paymentUid))}");
    }

    public string BuildEmbeddedCheckoutUrl(string paymentUid, string? parentOrigin = null)
    {
        var query = parentOrigin is null
            ? null
            : new Dictionary<string, string?> { ["parentOrigin"] = parentOrigin };

        return BuildCheckoutUrl($"/embed/payment/{Escape(paymentUid, nameof(paymentUid))}", query);
    }

    public static bool TryGetPaymentUid(JsonElement root, out string uid)
    {
        if (root.TryGetProperty("paymentLink", out var paymentLink) && TryGetUidFromObject(paymentLink, out uid))
        {
            return true;
        }

        return TryGetUidFromObject(root, out uid);
    }

    private async Task<JsonDocument> SendJsonAsync(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, BuildPartnerUri(path));
        request.Headers.TryAddWithoutValidation("Accept", "application/json");
        request.Headers.TryAddWithoutValidation("User-Agent", options.UserAgent);
        request.Headers.TryAddWithoutValidation("X-MakeCrypto-Key-Id", options.KeyId);
        request.Headers.TryAddWithoutValidation("X-MakeCrypto-Key-Secret", options.KeySecret);

        if (body is not null && method != HttpMethod.Get)
        {
            var json = JsonSerializer.Serialize(body, JsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var responseBody = response.Content is null
            ? string.Empty
            : await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new MakePayException(
                $"MakePay API request failed with {(int)response.StatusCode}.",
                response.StatusCode,
                responseBody);
        }

        return string.IsNullOrWhiteSpace(responseBody)
            ? JsonDocument.Parse("{}")
            : JsonDocument.Parse(responseBody);
    }

    private Uri BuildPartnerUri(string path)
    {
        return BuildUri(options.BaseUrl, path);
    }

    private string BuildCheckoutUrl(string path, IReadOnlyDictionary<string, string?>? query = null)
    {
        return BuildUri(options.CheckoutBaseUrl, path, query).ToString();
    }

    private static Uri BuildUri(Uri baseUri, string path, IReadOnlyDictionary<string, string?>? query = null)
    {
        var normalizedBase = baseUri.ToString().TrimEnd('/') + "/";
        var builder = new UriBuilder(new Uri(new Uri(normalizedBase), path.TrimStart('/')));

        if (query is not null && query.Count > 0)
        {
            var parts = new List<string>();
            foreach (var item in query)
            {
                if (item.Value is null)
                {
                    continue;
                }

                parts.Add(Uri.EscapeDataString(item.Key) + "=" + Uri.EscapeDataString(item.Value));
            }

            builder.Query = string.Join("&", parts);
        }

        return builder.Uri;
    }

    private static bool TryGetUidFromObject(JsonElement element, out string uid)
    {
        uid = string.Empty;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        foreach (var propertyName in new[] { "uid", "id", "paymentUid" })
        {
            if (element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String)
            {
                uid = value.GetString() ?? string.Empty;
                return !string.IsNullOrWhiteSpace(uid);
            }
        }

        return false;
    }

    private static string Escape(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return Uri.EscapeDataString(value);
    }
}
