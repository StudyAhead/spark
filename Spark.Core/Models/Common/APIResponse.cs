using System.Net;
using System.Text.Json;

namespace Spark.Core.Models.Common
{
    public class ApiResponse<T>
    {
        public HttpStatusCode Status { get; set; }
        public string? Message { get; set; } = string.Empty;
        public T? Data { get; set; }
        public bool IsSuccess => Status == HttpStatusCode.OK || Status == HttpStatusCode.Created || Status == HttpStatusCode.Accepted;

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }

    public class ApiResponse : ApiResponse<object>
    {
        public ApiResponse() { }
    }

}
