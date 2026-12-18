using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PromptVault.Api.Exceptions;
using PromptVault.Shared;

namespace PromptVault.Api;

public class ExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public ExceptionHandler(ILogger<ExceptionHandler> logger, IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = CreateProblem(exception);
        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled error on {Path}", context.Request.Path);
        }

        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static ProblemDetails CreateProblem(Exception exception)
    {
        return exception switch
        {
            NotFoundException => Problem(StatusCodes.Status404NotFound, "Not found", exception.Message),
            ConflictException => Problem(StatusCodes.Status409Conflict, "Conflict", exception.Message),
            ValidationException => Problem(StatusCodes.Status400BadRequest, "Invalid request", exception.Message),
            ModelUnavailableException => Problem(StatusCodes.Status503ServiceUnavailable, "Model unavailable", exception.Message),
            MissingVariablesException missing => MissingVariablesProblem(missing),
            _ => Problem(StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred.")
        };
    }

    private static ProblemDetails MissingVariablesProblem(MissingVariablesException exception)
    {
        var problem = Problem(StatusCodes.Status400BadRequest, "Missing variables", exception.Message);
        problem.Extensions["missing"] = exception.Missing;
        return problem;
    }

    private static ProblemDetails Problem(int status, string title, string detail)
    {
        return new ProblemDetails { Status = status, Title = title, Detail = detail };
    }
}
