using System.Net;
using System.Text.Json;
using MakePay.AspNetCore.Starter.MakePay;
using Microsoft.Extensions.Options;
using Xunit;

namespace MakePay.AspNetCore.Starter.Tests;

public sealed class MakePayClientTests
{
    [Fact]
    public async Task CreatePaymentLinkSendsPartnerHeadersAndPayload()
    {
        var handler = new CapturingHandler(new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = new StringContent("{\"paymentLink\":{\"uid\":\"pay_123\"}}")
        });

        var httpClient = new HttpClient(handler);
        var makePay = CreateClient(httpClient);

        using var response = await makePay.CreatePaymentLinkAsync(new CreatePaymentLinkRequest
        {
            SendPaymentRequestEmail = true,
            Payload = new PaymentLinkPayload
            {
                Title = "Order #1042",
                Amount = "129.99",
                Currency = "USDT",
                CustomerEmail = "buyer@example.com"
            }
        });

        Assert.Equal(HttpMethod.Post, handler.Request?.Method);
        Assert.Equal("https://api.example/api/partner/v1/makepay/payment-links", handler.Request?.RequestUri?.ToString());
        Assert.Equal("mk_test", handler.Request?.Headers.GetValues("X-MakeCrypto-Key-Id").Single());
        Assert.Equal("mksec_test", handler.Request?.Headers.GetValues("X-MakeCrypto-Key-Secret").Single());

        using var body = JsonDocument.Parse(handler.RequestBody);
        Assert.True(body.RootElement.GetProperty("sendPaymentRequestEmail").GetBoolean());
        Assert.Equal("Order #1042", body.RootElement.GetProperty("payload").GetProperty("title").GetString());
        Assert.True(MakePayClient.TryGetPaymentUid(response.RootElement, out var uid));
        Assert.Equal("pay_123", uid);
    }

    [Fact]
    public void BuildHostedCheckoutUrlUsesConfiguredCheckoutHost()
    {
        var makePay = CreateClient(new HttpClient(new CapturingHandler(new HttpResponseMessage(HttpStatusCode.OK))));

        var url = makePay.BuildHostedCheckoutUrl("pay_123");

        Assert.Equal("https://checkout.example/payment/pay_123", url);
    }

    private static MakePayClient CreateClient(HttpClient httpClient)
    {
        return new MakePayClient(
            httpClient,
            Options.Create(new MakePayOptions
            {
                BaseUrl = new Uri("https://api.example"),
                CheckoutBaseUrl = new Uri("https://checkout.example"),
                KeyId = "mk_test",
                KeySecret = "mksec_test"
            }));
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage response;

        public CapturingHandler(HttpResponseMessage response)
        {
            this.response = response;
        }

        public HttpRequestMessage? Request { get; private set; }

        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);

            return response;
        }
    }
}
