using System.Text;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace CoffeeNChill.Gateway.Security
{
    public static class AuthSetup
    {
        public static IServiceCollection AddGatewayAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            // 1. Register Azure TableServiceClient for user profile storage
            services.AddSingleton(x => new TableServiceClient(
                configuration.GetConnectionString("AzureWebJobsStorage") ?? "UseDevelopmentStorage=true"
            ));

            // 2. Configure Real JWT Bearer Authentication (Role 2)
            var jwtKey = configuration["Jwt:Key"] ?? "SuperSecretKeyForCoffeeNChillGateway2026!";
            var jwtIssuer = configuration["Jwt:Issuer"] ?? "CoffeeNChillGateway";
            var jwtAudience = configuration["Jwt:Audience"] ?? "CoffeeNChillUsers";

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtIssuer,
                        ValidAudience = jwtAudience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                    };
                });

            services.AddAuthorization();
            return services;
        }
    }
}