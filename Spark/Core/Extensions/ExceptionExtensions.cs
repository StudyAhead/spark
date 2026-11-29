using Spark.Core.Messages;
using System.Net;

namespace Spark.Core.Extensions
{
    /// <summary>
    /// Base exception class for application-specific exceptions
    /// </summary>
    public abstract class AppException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public object? Details { get; }

        protected AppException(string message, HttpStatusCode statusCode = HttpStatusCode.InternalServerError, object? details = null)
            : base(message)
        {
            StatusCode = statusCode;
            Details = details;
        }

        protected AppException(string message, Exception innerException, HttpStatusCode statusCode = HttpStatusCode.InternalServerError)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }

    /// <summary>
    /// Exception for 400 Bad Request
    /// </summary>
    public class BadRequestException : AppException
    {
        public BadRequestException(string message, object? details = null)
            : base(message, HttpStatusCode.BadRequest, details)
        {
        }
    }

    /// <summary>
    /// Exception for 401 Unauthorized
    /// </summary>
    public class UnauthorizedException : AppException
    {
        public UnauthorizedException(string message = "Unauthorized access")
            : base(message, HttpStatusCode.Unauthorized)
        {
        }
    }

    /// <summary>
    /// Exception for 403 Forbidden
    /// </summary>
    public class ForbiddenException : AppException
    {
        public ForbiddenException(string message = "Access forbidden")
            : base(message, HttpStatusCode.Forbidden)
        {
        }
    }

    /// <summary>
    /// Exception for 404 Not Found
    /// </summary>
    public class NotFoundException : AppException
    {
        public NotFoundException(string resource, object key)
            : base($"{resource} with key '{key}' was not found", HttpStatusCode.NotFound)
        {
        }

        public NotFoundException(string message)
            : base(message, HttpStatusCode.NotFound)
        {
        }
    }

    /// <summary>
    /// Exception for 409 Conflict
    /// </summary>
    public class ConflictException : AppException
    {
        public ConflictException(string message, object? details = null)
            : base(message, HttpStatusCode.Conflict, details)
        {
        }
    }

    /// <summary>
    /// Exception for 422 Unprocessable Entity
    /// </summary>
    public class UnprocessableEntityException : AppException
    {
        public UnprocessableEntityException(string message, object? details = null)
            : base(message, HttpStatusCode.UnprocessableEntity, details)
        {
        }
    }

    /// <summary>
    /// Exception for business logic errors
    /// </summary>
    public class BusinessException : AppException
    {
        public BusinessException(string message, object? details = null)
            : base(message, HttpStatusCode.BadRequest, details)
        {
        }
    }

    /// <summary>
    /// Exception for 503 Service Unavailable
    /// </summary>
    public class ServiceUnavailableException : AppException
    {
        public ServiceUnavailableException(string message = CommonMessages.ServiceUnavailable)
            : base(message, HttpStatusCode.ServiceUnavailable)
        {
        }
    }

    /// <summary>
    /// Exception for 500 Internal Server Error
    /// </summary>
    public class ServerErrorException : AppException
    {
        public ServerErrorException(string message = CommonMessages.ServerError)
            : base(message, HttpStatusCode.InternalServerError)
        {
        }
    }
}
