namespace MakePay.AspNetCore.Starter.MakePay;

public sealed class MakePayOptions
{
    public Uri BaseUrl { get; set; } = new("https://www.makecrypto.io");

    public Uri CheckoutBaseUrl { get; set; } = new("https://makepay.io");

    public string KeyId { get; set; } = string.Empty;

    public string KeySecret { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;

    public string UserAgent { get; set; } = "MakePayAspNetCoreStarter/0.1.0";
}
