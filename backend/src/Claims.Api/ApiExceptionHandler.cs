using Claims.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api;

/// <summary>Turns expected failures into answers the caller can act on. Anything else stays a 500.</summary>
public sealed class ApiExceptionHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        ProblemDetails? problem = exception switch
        {
            ClaimRuleException rule => new()
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "That isn't allowed",
                Detail = rule.Message
            },
            DbUpdateConcurrencyException => new()
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Someone else changed this claim",
                Detail = "Reload the claim and try again."
            },
            BadHttpRequestException bad => new()
            {
                Status = bad.StatusCode,
                Title = "Invalid request",
                Detail = "The request couldn't be read. Check that every value has the right format."
            },
            _ => null
        };
        if (problem is null) return false;

        context.Response.StatusCode = problem.Status!.Value;
        await problems.WriteAsync(new() { HttpContext = context, ProblemDetails = problem });
        return true;
    }
}
