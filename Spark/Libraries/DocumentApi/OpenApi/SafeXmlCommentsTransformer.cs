using System.Reflection;
using Asp.Versioning.OpenApi.Transformers;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Spark.Libraries.DocumentApi.OpenApi
{
    internal sealed class SafeXmlCommentsTransformer : XmlCommentsTransformer
    {
        private SafeXmlCommentsTransformer(string xmlFilePath)
            : base(xmlFilePath)
        {
        }

        public static SafeXmlCommentsTransformer CreateForEntryAssembly()
        {
            var entryAssemblyName = Assembly.GetEntryAssembly()?.GetName().Name;
            var xmlFilePath = string.IsNullOrWhiteSpace(entryAssemblyName)
                ? string.Empty
                : Path.Combine(AppContext.BaseDirectory, $"{entryAssemblyName}.xml");

            return new SafeXmlCommentsTransformer(File.Exists(xmlFilePath) ? xmlFilePath : string.Empty);
        }

        public override async Task TransformAsync(
            OpenApiOperation operation,
            OpenApiOperationTransformerContext context,
            CancellationToken cancellationToken)
        {
            List<ApiParameterDescription>? patchedParameters = null;

            foreach (var parameterDescription in context.Description.ParameterDescriptions)
            {
                if (parameterDescription.ParameterDescriptor is null)
                {
                    parameterDescription.ParameterDescriptor = new ParameterDescriptor
                    {
                        Name = parameterDescription.Name,
                        ParameterType = parameterDescription.Type
                    };
                    patchedParameters ??= [];
                    patchedParameters.Add(parameterDescription);
                }
            }

            try
            {
                await base.TransformAsync(operation, context, cancellationToken);
            }
            finally
            {
                if (patchedParameters is not null)
                {
                    foreach (var parameterDescription in patchedParameters)
                    {
                        parameterDescription.ParameterDescriptor = null!;
                    }
                }
            }
        }
    }
}
