using MediatR;

namespace Spark.Spark.Libraries.Mediatr.Contracts;

public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>;