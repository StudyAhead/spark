using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.AsyncApi.DevPlayground
{
    internal static class DevEventPlaygroundEndpoints
    {
        public static bool IsPlaygroundEnabled(IServiceProvider serviceProvider)
        {
            var environment = serviceProvider.GetService<IHostEnvironment>();
            if (environment is null || !environment.IsDevelopment())
            {
                return false;
            }

            var setting = serviceProvider.GetService<IOptions<DocumentApiSetting>>()?.Value;
            if (setting is { EnableDevEventPlayground: false })
            {
                return false;
            }

            var operationProviders = serviceProvider.GetServices<IAsyncApiOperationProvider>();
            return operationProviders
                .SelectMany(p => p.GetOperations(serviceProvider))
                .Any(o => o.EnableTest);
        }

        public static void MapDevEventPlayground(this WebApplication app)
        {
            if (!app.Environment.IsDevelopment())
            {
                return;
            }

            app.MapGet(DevEventPlaygroundDocumentGenerator.DocumentRoute, (HttpContext httpContext) =>
            {
                if (!IsPlaygroundEnabled(httpContext.RequestServices))
                {
                    return Results.NotFound();
                }

                var generator = httpContext.RequestServices.GetRequiredService<IDevEventPlaygroundDocumentGenerator>();
                return Results.Json(generator.Generate(httpContext));
            }).ExcludeFromDescription();

            app.MapPost($"{DevEventPlaygroundDocumentGenerator.EndpointBasePath}/{{operationId}}", async (
                string operationId,
                HttpContext httpContext,
                CancellationToken cancellationToken) =>
            {
                if (!IsPlaygroundEnabled(httpContext.RequestServices))
                {
                    return Results.NotFound();
                }

                var operationProviders = httpContext.RequestServices.GetServices<IAsyncApiOperationProvider>();
                var operation = operationProviders
                    .SelectMany(p => p.GetOperations(httpContext.RequestServices))
                    .FirstOrDefault(o =>
                        o.EnableTest &&
                        string.Equals(o.OperationId, operationId, StringComparison.OrdinalIgnoreCase));

                if (operation is null)
                {
                    return Results.NotFound(new { error = $"Unknown async event operation '{operationId}'." });
                }

                object? payload;
                try
                {
                    payload = await JsonSerializer.DeserializeAsync(
                        httpContext.Request.Body,
                        operation.MessageType,
                        AsyncApiSchemaFactory.SerializerOptions,
                        cancellationToken);
                }
                catch (JsonException ex)
                {
                    return Results.BadRequest(new
                    {
                        error = $"Invalid JSON payload for {operation.MessageName}.",
                        detail = ex.Message
                    });
                }

                if (payload is null)
                {
                    return Results.BadRequest(new { error = $"Request body cannot be empty for {operation.MessageName}." });
                }

                var publisher = httpContext.RequestServices
                    .GetServices<IDevEventPublisher>()
                    .FirstOrDefault(p => p.CanHandle(operation.Protocol));

                if (publisher is null)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status503ServiceUnavailable,
                        title: "No publisher available",
                        detail: $"No IDevEventPublisher registered for protocol '{operation.Protocol}'.");
                }

                try
                {
                    await publisher.PublishAsync(operation, payload, httpContext.RequestServices, cancellationToken);
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status503ServiceUnavailable,
                        title: "Message broker publisher unavailable",
                        detail: ex.Message);
                }

                return Results.Accepted(value: new
                {
                    published = true,
                    protocol = operation.Protocol,
                    channel = operation.ChannelAddress,
                    operationId = operation.OperationId,
                    messageType = operation.MessageName,
                    payload
                });
            }).ExcludeFromDescription();
        }
    }
}
