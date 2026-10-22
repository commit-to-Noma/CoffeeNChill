using Azure;
using CoffeeNChill.Gateway.Clients;
using Microsoft.AspNetCore.WebUtilities;

namespace CoffeeNChill.Gateway.Middleware;

/// <summary>
/// Global exception handler. Turns any unhandled exception into an RFC 7807 problem response
/// so clients always get consistent JSON and never a stack trace.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client went away; nothing to send.
            _logger.LogInformation("Request {Path} was cancelled by the client.", context.Request.Path);
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(ex, "Exception after the response started for {Path}.", context.Request.Path);
                throw;
            }

            await WriteProblemAsync(context, ex);
        }
    }

    private async Task WriteProblemAsync(HttpContext context, Exception ex)
    {
        var (status, title, detail) = Classify(ex);

        if (status >= 500)
            _logger.LogError(ex, "Unhandled error on {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            _logger.LogWarning("Request {Method} {Path} failed with {Status}: {Message}",
                context.Request.Method, context.Request.Path, status, ex.Message);

        // Only reveal internals while developing.
        if (status >= 500 && _env.IsDevelopment())
            detail = $"{detail} ({ex.GetType().Name}: {ex.Message})";

        context.Response.Clear();

        await Results.Problem(
            detail: detail,
            instance: context.Request.Path,
            statusCode: status,
            title: title,
            extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier })
            .ExecuteAsync(context);
    }

    private static (int Status, string Title, string Detail) Classify(Exception ex) => ex switch
    {
        FunctionsApiException f when (int)f.StatusCode is >= 400 and < 500 =>
            ((int)f.StatusCode, ReasonPhrases.GetReasonPhrase((int)f.StatusCode), f.Message),

        FunctionsApiException =>
            (StatusCodes.Status502BadGateway, "Bad Gateway", "The Functions backend returned an error."),

        TaskCanceledException =>
            (StatusCodes.Status504GatewayTimeout, "Gateway Timeout", "The Functions backend did not respond in time."),

        HttpRequestException =>
            (StatusCodes.Status503ServiceUnavailable, "Service Unavailable", "The Functions backend could not be reached."),

        RequestFailedException =>
            (StatusCodes.Status503ServiceUnavailable, "Storage Unavailable", "Azure Storage could not be reached."),

        BadHttpRequestException b =>
            (b.StatusCode, "Bad Request", b.Message),

        _ =>
            (StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred.")
    };
}
