using System.Reflection;
using Microsoft.OpenApi.Models;

namespace CoffeeNChill.Gateway.Swagger;

public static class SwaggerSetup
{
    public static IServiceCollection AddGatewaySwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Coffee N Chill API Gateway",
                Version = "v1",
                Description = "Single entry point for the Coffee N Chill back end. Routes menu, staff document and order " +
                              "requests to the Azure Functions app and Azure Storage (Tables, Blobs, Queues). " +
                              "Padlock endpoints need a Bearer token with the Admin or Staff role."
            });

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste the JWT only (Swagger adds the word Bearer for you)."
            });

            options.OperationFilter<AuthorizeOperationFilter>();
        });

        return services;
    }
}
