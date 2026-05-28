using System.Text.Json;
using System.Text.Json.Serialization;

namespace MakePay.AspNetCore.Starter.MakePay;

public sealed class CreatePaymentLinkRequest
{
    public string Status { get; set; } = "active";

    public bool SendPaymentRequestEmail { get; set; }

    public PaymentLinkPayload Payload { get; set; } = new();
}

public sealed class PaymentLinkPayload
{
    public string? Title { get; set; }

    public string? Label { get; set; }

    public string? Description { get; set; }

    public string? Amount { get; set; }

    public string? Currency { get; set; }

    public string? Asset { get; set; }

    public string? OrderId { get; set; }

    public string? MerchantOrderId { get; set; }

    public string? CustomerEmail { get; set; }

    public string? ReceiptEmail { get; set; }

    public string? ClientId { get; set; }

    public string? ReturnUrl { get; set; }

    public string? SuccessUrl { get; set; }

    public string? FailureUrl { get; set; }

    public string? ExpirationTime { get; set; }

    public IDictionary<string, object?>? Metadata { get; set; }

    [JsonExtensionData]
    public IDictionary<string, object?> AdditionalProperties { get; set; } = new Dictionary<string, object?>();
}

public sealed class CreateInvoicePaymentLinkRequest
{
    public bool SendPaymentRequestEmail { get; set; }
}

public sealed class MakePayApiError
{
    public string Error { get; set; } = "makepay_api_error";

    public string Message { get; set; } = "MakePay API request failed.";

    public JsonElement? Details { get; set; }
}
