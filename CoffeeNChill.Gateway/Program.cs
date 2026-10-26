using CoffeeNChill.Gateway.Clients;
using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.Middleware;
using CoffeeNChill.Gateway.Security;
using CoffeeNChill.Gateway.Services;
using CoffeeNChill.Gateway.Swagger;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Downstream Azure Functions app options & client
builder.Services.Configure<FunctionsApiOptions>(builder.Configuration.GetSection(FunctionsApiOptions.SectionName));
builder.Services.AddHttpClient<IFunctionsApiClient, FunctionsApiClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<FunctionsApiOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

// Direct Table Storage access (PUT /api/orders/status)
builder.Services.AddSingleton<IOrderStatusService, OrderStatusService>();

// ROLE 2: Wired up with real JWT Authentication and Azure Table Storage configuration
builder.Services.AddGatewayAuthentication(builder.Configuration);

// Role 1: Swagger UI Setup
builder.Services.AddGatewaySwagger();

var app = builder.Build();

// Global Exception-Handling Middleware (must be first so it catches everything below)
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Coffee N Chill API Gateway v1");
    options.DocumentTitle = "Coffee N Chill API Gateway";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "Healthy" })).ExcludeFromDescription();

app.Run();