using CoffeeNChill.Gateway.Clients;
using CoffeeNChill.Gateway.Middleware;
using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.Security;
using CoffeeNChill.Gateway.Services;
using CoffeeNChill.Gateway.Swagger;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Downstream Azure Functions app
builder.Services.Configure<FunctionsApiOptions>(builder.Configuration.GetSection(FunctionsApiOptions.SectionName));
builder.Services.AddHttpClient<IFunctionsApiClient, FunctionsApiClient>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<FunctionsApiOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

// Direct Table Storage access (PUT /api/orders/status)
builder.Services.AddSingleton<IOrderStatusService, OrderStatusService>();

builder.Services.AddGatewayAuthentication();   // Role 2 replaces this with JWT
builder.Services.AddGatewaySwagger();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();   // must be first so it catches everything below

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
