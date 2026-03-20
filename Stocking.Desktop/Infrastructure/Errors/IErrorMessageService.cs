using System.Net;

namespace Stocking.Desktop.Infrastructure.Errors;

public interface IErrorMessageService
{
    string ForStatusCode(HttpStatusCode statusCode);

    string ForException(Exception exception);

    string SessionExpiredMessage { get; }
}
