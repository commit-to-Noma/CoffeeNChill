using Microsoft.OpenApi;

namespace CoffeeNChill.Gateway.Swagger
{
    public static class SwaggerSetup
    {
        public static IServiceCollection AddGatewaySwagger(this IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "Coffee N Chill API Gateway",
                    Version = "v1",
                    Description = "Single entry point for the Coffee N Chill backend. Routes menu, staff document and order requests to Azure Functions and Azure Storage."
                });

                // JWT Bearer Security Definition for Swagger UI
                var xmlPath = System.IO.Path.Combine(
                    AppContext.BaseDirectory,
                    "CoffeeNChill.Gateway.xml"
                );

                if (System.IO.File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Paste the token only, without the word Bearer.",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.Http,
                    Scheme = "Bearer",
                    BearerFormat = "JWT"
                });

                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                });
            });

            return services;
        }
    }
}