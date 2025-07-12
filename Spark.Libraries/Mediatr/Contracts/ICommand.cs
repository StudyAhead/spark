using MediatR;
using Spark.Libraries.Mediatr.Contracts;

namespace Spark.Spark.Libraries.Mediatr.Contracts;

public interface ICommand<out TResponse> : IRequest<TResponse>, ITxRequest;