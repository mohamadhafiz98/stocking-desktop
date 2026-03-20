using System.Net;
using System.Net.Http;
using Stocking.Desktop.Infrastructure.Api;

namespace Stocking.Desktop.Infrastructure.Errors;

public sealed class ErrorMessageService : IErrorMessageService
{
    public string SessionExpiredMessage => "Your session expired or access was denied. Please sign in again.";

    public string ForStatusCode(HttpStatusCode statusCode)
    {
        return statusCode switch
        {
            HttpStatusCode.BadRequest => "The request data is invalid. Please review your input.",
            HttpStatusCode.NotFound => "Requested data was not found.",
            HttpStatusCode.Conflict => "This item was changed by someone else. Please refresh and try again.",
            HttpStatusCode.RequestTimeout => "The server took too long to respond. Please try again.",
            HttpStatusCode.InternalServerError => "Server error occurred. Please try again shortly.",
            HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout
                => "Service is temporarily unavailable. Please try again shortly.",
            _ => "Unexpected server response. Please try again."
        };
    }

    public string ForException(Exception exception)
    {
        return exception switch
        {
            ApiException apiException => apiException.UserMessage,
            UnauthorizedAccessException => "Invalid username/password.",
            HttpRequestException => "Cannot reach server. Please check your network or contact IT.",
            TaskCanceledException => "Request timed out. Please try again.",
            _ => "Something went wrong. Please try again."
        };
    }
}
