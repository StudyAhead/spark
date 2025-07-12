using Spark.Libraries.Mediatr.Contracts;
using MediatR;
using Microsoft.Extensions.Logging;
using Spark.Core.SeedWorks.Abstractions;
using System.Diagnostics;

namespace RookieShop.Persistence;

[DebuggerStepThrough]
public sealed class TxBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
                                    where TRequest : IRequest<TResponse>
                                        where TResponse : notnull
{
    private readonly IBaseUnitOfWork _unitOfWork;
    private readonly ILogger<TxBehavior<TRequest, TResponse>> _logger;

    public TxBehavior(
        IBaseUnitOfWork unitOfWork,
        ILogger<TxBehavior<TRequest, TResponse>> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ITxRequest) return await next();

        const string behavior = nameof(TxBehavior<TRequest, TResponse>);

        _logger.LogInformation("[{Behavior}] {Request} handled command {CommandName}", behavior, request,
            request.GetType().Name);
        _logger.LogDebug("[{Behavior}] {Request} handled command {CommandName} with {CommandData}", behavior, request,
            request.GetType().Name, request);
        _logger.LogInformation("[{Behavior}]  {Request} begin transaction for command {CommandName}", behavior, request,
            request.GetType().Name);


        return await _unitOfWork.ExecuteTransactionalAsync(async () =>
        {
            var response = await next();

            _logger.LogInformation("[{Behavior}] {Request} transaction begin for command {CommandName}",
                behavior, request, request.GetType().Name);

            return response;
        }, cancellationToken);
    }
}
