using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CoffeeNChill.Gateway.Swagger;

/// <summary>Shows the padlock, 401/403 responses and required roles only on endpoints that need a token.</summary>
public class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAllowAnonymous>().Any()) return;

        var authorize = metadata.OfType<IAuthorizeData>().ToList();
        if (authorize.Count == 0) return;

        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing or invalid bearer token." });
        operation.Responses.TryAdd("403", new OpenApiResponse { Description = "Authenticated, but the role is not allowed." });

        var roles = authorize
            .Where(a => !string.IsNullOrWhiteSpace(a.Roles))
            .Select(a => a.Roles!)
            .Distinct()
            .ToList();

        if (roles.Count > 0)
        {
            var note = $"**Requires role:** {string.Join(" / ", roles)}";
            operation.Description = string.IsNullOrWhiteSpace(operation.Description)
                ? note
                : $"{operation.Description}\n\n{note}";
        }

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            }] = Array.Empty<string>()
        });
    }
}
