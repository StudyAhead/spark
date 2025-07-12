using MediatR;

namespace Spark.Libraries.Mediatr.Contracts;

public interface IQuery<out TResponse> : IRequest<TResponse>;