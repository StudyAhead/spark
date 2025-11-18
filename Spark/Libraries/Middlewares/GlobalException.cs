using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Spark.Core.Extensions;
using Spark.Core.Messages;
using Spark.Core.Models.Common;
using System.Net;
using System.Text.Json;

namespace Spark.Libraries.Middlewares
{
    /// <summary>
    /// Global exception handling middleware with improved error handling and logging
    /// </summary>
    public class GlobalException : IMiddleware
    {
        private readonly ILogger<GlobalException> _logger;
        private readonly IHostEnvironment _env;

        public GlobalException(ILogger<GlobalException> logger, IHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                await next(context);
            }
            catch (FluentValidation.ValidationException ex)
            {
                await HandleValidationExceptionAsync(context, ex);
            }
            catch (AppException ex)
            {
                await HandleAppExceptionAsync(context, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                await HandleUnauthorizedExceptionAsync(context, ex);
            }
            catch (KeyNotFoundException ex)
            {
                await HandleNotFoundExceptionAsync(context, ex);
            }
            catch (InvalidOperationException ex)
            {
                await HandleBadRequestExceptionAsync(context, ex);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        /// <summary>
        /// Handle custom application exceptions
        /// </summary>
        private Task HandleAppExceptionAsync(HttpContext context, AppException ex)
        {
            var logLevel = ex.StatusCode >= HttpStatusCode.InternalServerError
                ? LogLevel.Error
                : LogLevel.Warning;

            _logger.Log(logLevel, ex,
                LogMessages.ApplicationExceptionOccurred,
                context.Request.Path,
                ex.StatusCode,
                ex.Message);

            var errorResponse = new ApiResponse
            {
                Status = ex.StatusCode,
                Message = ex.Message,
                Data = _env.IsDevelopment() ? ex.Details ?? BuildDetailedError(ex) : ex.Details
            };

            return WriteResponseAsync(context, errorResponse, (int)ex.StatusCode);
        }

        /// <summary>
        /// Handle FluentValidation errors
        /// </summary>
        private Task HandleValidationExceptionAsync(HttpContext context, FluentValidation.ValidationException ex)
        {
            _logger.LogWarning(ex,
                LogMessages.ValidationErrorOccurred,
                context.Request.Path,
                ex.Errors.Count());

            var errors = ex.Errors.Select(x => new ErrorValidation
            {
                PropertyName = x.PropertyName,
                ErrorMessage = x.ErrorMessage
            }).ToArray();

            var errorResponse = new ApiResponse
            {
                Status = HttpStatusCode.BadRequest,
                Message = ExceptionMessages.ValidationError,
                Data = errors
            };

            return WriteResponseAsync(context, errorResponse, (int)HttpStatusCode.BadRequest);
        }

        /// <summary>
        /// Handle 401 Unauthorized errors
        /// </summary>
        private Task HandleUnauthorizedExceptionAsync(HttpContext context, UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex,
                LogMessages.UnauthorizedAccessAttempt,
                context.Request.Path,
                context.User?.Identity?.Name ?? "Anonymous");

            var errorResponse = new ApiResponse
            {
                Status = HttpStatusCode.Unauthorized,
                Message = ExceptionMessages.Unauthorized,
                Data = _env.IsDevelopment() ? new { Detail = ex.Message } : null
            };

            return WriteResponseAsync(context, errorResponse, (int)HttpStatusCode.Unauthorized);
        }

        /// <summary>
        /// Handle 404 Not Found errors
        /// </summary>
        private Task HandleNotFoundExceptionAsync(HttpContext context, KeyNotFoundException ex)
        {
            _logger.LogWarning(ex,
                LogMessages.ResourceNotFound,
                context.Request.Path);

            var errorResponse = new ApiResponse
            {
                Status = HttpStatusCode.NotFound,
                Message = ExceptionMessages.ResourceNotFound,
                Data = _env.IsDevelopment() ? new { Detail = ex.Message } : null
            };

            return WriteResponseAsync(context, errorResponse, (int)HttpStatusCode.NotFound);
        }

        /// <summary>
        /// Handle 400 Bad Request errors
        /// </summary>
        private Task HandleBadRequestExceptionAsync(HttpContext context, InvalidOperationException ex)
        {
            _logger.LogWarning(ex,
                LogMessages.BadRequest,
                context.Request.Path,
                ex.Message);

            var errorResponse = new ApiResponse
            {
                Status = HttpStatusCode.BadRequest,
                Message = ExceptionMessages.InvalidOperation,
                Data = _env.IsDevelopment() ? new { Detail = ex.Message } : null
            };

            return WriteResponseAsync(context, errorResponse, (int)HttpStatusCode.BadRequest);
        }

        /// <summary>
        /// Handle all other unhandled exceptions (500 Internal Server Error)
        /// </summary>
        private Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            // Log with full exception details using centralized log message
            _logger.LogError(ex,
                LogMessages.UnhandledExceptionOccurred,
                context.Request.Path,
                context.Request.Method,
                context.User?.Identity?.Name ?? "Anonymous",
                context.TraceIdentifier);

            // Build error response
            var errorResponse = new ApiResponse
            {
                Status = HttpStatusCode.InternalServerError,
                Message = _env.IsDevelopment()
                    ? ex.Message
                    : ExceptionMessages.InternalServerError,
                Data = _env.IsDevelopment()
                    ? BuildDetailedError(ex)
                    : new { TraceId = context.TraceIdentifier }
            };

            return WriteResponseAsync(context, errorResponse, (int)HttpStatusCode.InternalServerError);
        }

        /// <summary>
        /// Build detailed error object for development environment
        /// </summary>
        private static object BuildDetailedError(Exception ex)
        {
            return new
            {
                Type = ex.GetType().Name,
                Message = ex.Message,
                StackTrace = ex.StackTrace?.Split(Environment.NewLine).Take(10).ToArray(),
                InnerException = ex.InnerException != null ? new
                {
                    Type = ex.InnerException.GetType().Name,
                    Message = ex.InnerException.Message,
                    StackTrace = ex.InnerException.StackTrace?.Split(Environment.NewLine).Take(5).ToArray()
                } : null
            };
        }

        /// <summary>
        /// Write error response as JSON
        /// </summary>
        private static async Task WriteResponseAsync(HttpContext context, ApiResponse errorResponse, int statusCode)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = statusCode;

            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            };

            var json = JsonSerializer.Serialize(errorResponse, options);
            await context.Response.WriteAsync(json);
        }
    }

    /// <summary>
    /// Error validation model for FluentValidation errors
    /// </summary>
    public class ErrorValidation
    {
        public string PropertyName { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
    }
}
