
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace FitLog.Api.OpenApi;

public class BearerSecuritySchemeTransformer
    : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your JWT token."
            };

        foreach (var description in context.DescriptionGroups
                     .SelectMany(group => group.Items))
        {
            var metadata = description.ActionDescriptor.EndpointMetadata;

            if (metadata.OfType<IAllowAnonymous>().Any() ||
                !metadata.OfType<IAuthorizeData>().Any())
            {
                continue;
            }

            var path = "/" + description.RelativePath;

            if (document.Paths.TryGetValue(path, out var pathItem) &&
                pathItem.Operations != null &&
                pathItem.Operations.TryGetValue(
                    new HttpMethod(description.HttpMethod!),
                    out var operation))
            {
                operation.Security ??= [];

                operation.Security.Add(
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(
                            "Bearer", document)] = []
                    });
            }
        }

        return Task.CompletedTask;
    }
}