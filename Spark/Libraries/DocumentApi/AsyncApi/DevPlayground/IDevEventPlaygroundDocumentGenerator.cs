using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

namespace Spark.Libraries.DocumentApi.AsyncApi.DevPlayground
{
    public interface IDevEventPlaygroundDocumentGenerator
    {
        JsonObject Generate(HttpContext httpContext);
    }
}
