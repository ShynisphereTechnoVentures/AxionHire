using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AxiCore.Api;

public static class ApiErrorHandling
{
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<ApiExceptionHandler>();
        return services;
    }

    public static IApplicationBuilder UseApiErrorHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        // Fill only empty error responses (e.g. authentication challenges and missing routes).
        // Explicit validation/business response bodies retain their existing API contracts.
        app.UseStatusCodePages(async context =>
            await WriteProblemAsync(context.HttpContext, context.HttpContext.Response.StatusCode));
        return app;
    }

    internal static Task WriteProblemAsync(HttpContext context, int status)
    {
        var (title, detail) = status switch
        {
            400 => ("Invalid request", "The request could not be processed. Check the submitted values."),
            401 => ("Authentication required", "Sign in to access this resource."),
            403 => ("Access denied", "You do not have permission to access this resource."),
            404 => ("Resource not found", "The requested resource was not found."),
            405 => ("Method not allowed", "This HTTP method is not supported for this resource."),
            409 => ("Update conflict", "The record changed while your request was being processed. Reload it before trying again."),
            429 => ("Too many requests", "Wait before trying again."),
            _ when status >= 500 => ("Server error", "The request could not be completed. Contact support with the trace ID if the problem persists."),
            _ => ("Request failed", "The request could not be completed.")
        };
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = "about:blank"
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = status;
        // Always write the safe contract, even if the caller asks for HTML or another unsupported type.
        return context.Response.WriteAsJsonAsync(problem, options: null,
            contentType: "application/problem+json", cancellationToken: context.RequestAborted);
    }
}

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // ExceptionHandlerMiddleware records the original exception in server logs.
        // Do not copy exception messages, query strings, stack traces, or data into the response.
        var status = exception switch
        {
            DbUpdateConcurrencyException => StatusCodes.Status409Conflict,
            UnauthorizedAccessException => context.User.Identity?.IsAuthenticated == true
                ? StatusCodes.Status403Forbidden : StatusCodes.Status401Unauthorized,
            BadHttpRequestException badRequest => badRequest.StatusCode,
            _ => StatusCodes.Status500InternalServerError
        };
        // Correlate the public trace ID even when a logging provider omits request scopes.
        logger.LogWarning("API request failed with HTTP {StatusCode}. Trace ID: {TraceId}", status, context.TraceIdentifier);
        await ApiErrorHandling.WriteProblemAsync(context, status);
        return true;
    }
}
