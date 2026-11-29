using Microsoft.AspNetCore.Http;
using Scalar.AspNetCore;

namespace Spark.Libraries.DocumentApi.Scalar
{
    public interface IScalarOptionsConfigurator
    {
        void Configure(ScalarOptions options, HttpContext httpContext);
    }
}
