using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Spark.Core.Messages;
using Spark.Core.Models.Common;
using System.Net;

namespace Spark.Libraries.Middlewares
{
    public class GlobalException : IMiddleware
    {
        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            try
            {
                await next(context);
            } catch (FluentValidation.ValidationException ex)
            {
                await HandleValidationException(context, ex);
            } catch (Exception ex)
            {
                await HandleException(context, ex);
            }
        }

        private Task HandleValidationException(HttpContext context, FluentValidation.ValidationException ex)
        {
            var errors = ex.Errors.Select(x => new ErrorValidation()
            {
                PropertyName = x.PropertyName,
                ErrorMessage = x.ErrorMessage
            }).ToArray();
            int statusCode = (int)HttpStatusCode.BadRequest;
            var errorResponse = new ApiResponse()
            {
                Status = HttpStatusCode.BadRequest,
                Message = MessageCommon.SomethingErrors,
                Data = errors
            };
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = statusCode;

            return context.Response.WriteAsync(errorResponse.ToString()!);
        }

        private Task HandleException(HttpContext context, Exception ex)
        {
            var errorResponse = new ApiResponse()
            {
                Status = HttpStatusCode.InternalServerError,
                Message = ex.Message,
                Data = ex.GetType().ToString()
            };
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)errorResponse.Status;

            return context.Response.WriteAsync(errorResponse.ToString());
        }
    }

    public static class ExceptionExtention
    {
        public static void ConfigureExceptionHandler(this IApplicationBuilder app)
        {
            app.UseMiddleware<GlobalException>();
        }
    }
}
