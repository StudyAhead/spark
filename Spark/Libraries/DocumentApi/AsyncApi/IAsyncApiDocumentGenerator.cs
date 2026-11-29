using System.Text.Json.Nodes;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    public interface IAsyncApiDocumentGenerator
    {
        bool HasOperations(IServiceProvider serviceProvider);

        JsonObject Generate(IServiceProvider serviceProvider);
    }
}
