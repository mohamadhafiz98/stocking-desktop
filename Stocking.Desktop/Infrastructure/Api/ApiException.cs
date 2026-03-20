using System.Net;

namespace Stocking.Desktop.Infrastructure.Api;

public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public string UserMessage { get; }

    public ApiException(HttpStatusCode statusCode, string message, string userMessage)
        : base(message)
    {
        StatusCode = statusCode;
        UserMessage = userMessage;
    }
}

public sealed class ApiUnauthorizedException : ApiException
{
    public ApiUnauthorizedException(string message = "Request was not authorized.")
        : base(HttpStatusCode.Unauthorized, message, "Your session expired. Please sign in again.")
    {
    }
}
