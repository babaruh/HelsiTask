using HelsiTask.Api.Middleware;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace HelsiTask.Api.Swagger;

public class AddCurrentUserHeaderOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var relativePath = context.ApiDescription.RelativePath;
        if (relativePath is null || !relativePath.StartsWith("api/", StringComparison.OrdinalIgnoreCase))
            return;

        operation.Parameters ??= [];
        if (operation.Parameters.Any(x =>
                x.In == ParameterLocation.Header &&
                string.Equals(x.Name, CurrentUserMiddleware.HeaderName, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = CurrentUserMiddleware.HeaderName,
            In = ParameterLocation.Header,
            Required = true,
            Description = "Current user identifier.",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Format = "uuid"
            }
        });
    }
}
