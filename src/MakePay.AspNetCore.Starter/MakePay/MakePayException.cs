using System.Net;

namespace MakePay.AspNetCore.Starter.MakePay;

public sealed class MakePayException : Exception
{
    public MakePayException(string message, HttpStatusCode? statusCode = null, string? responseBody = null)
        : base(message)
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    public HttpStatusCode? StatusCode { get; }

    public string? ResponseBody { get; }
}
