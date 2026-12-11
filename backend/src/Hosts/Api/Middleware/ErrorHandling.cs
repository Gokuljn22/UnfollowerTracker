using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Unfollowers.SharedKernel;

namespace Unfollowers.Api.Middleware;

public static class ErrorMapping
{
    public static IResult ToProblem(this Error error) => Results.Problem(
        statusCode: error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError,
        },
        title: error.Message,
        extensions: new Dictionary<string, object?> { ["code"] = error.Code });

    public static IResult ToHttp(this Result result) => result.IsSuccess ? Results.NoContent() : result.Error!.ToProblem();
    public static IResult ToHttp<T>(this Result<T> result, Func<T, IResult>? ok = null) =>
        result.IsSuccess ? (ok is null ? Results.Ok(result.Value) : ok(result.Value)) : result.Error!.ToProblem();
}

/// <summary>Central unexpected-exception handler: generic RFC 9457 body, no internals, trace id included.</summary>
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        if (ex is BadHttpRequestException bad)
        {
            ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
            await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = 400, Title = "The request is malformed.", Extensions = { ["code"] = "request.malformed", ["traceId"] = ctx.TraceIdentifier } }, ct);
            return true;
        }
        if (ex is Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            ctx.Response.StatusCode = StatusCodes.Status409Conflict;
            await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = 409, Title = "The resource was modified by someone else. Reload and try again.", Extensions = { ["code"] = "conflict.concurrent_update", ["traceId"] = ctx.TraceIdentifier } }, ct);
            return true;
        }
        logger.LogError(ex, "Unhandled exception. TraceId={TraceId}", ctx.TraceIdentifier);
        ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = 500, Title = "An unexpected error occurred.", Extensions = { ["code"] = "server.unexpected", ["traceId"] = ctx.TraceIdentifier } }, ct);
        return true;
    }
}
