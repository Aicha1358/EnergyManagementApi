using EnergyManagementApi.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace EnergyManagementApi.Middleware
{
    /// <summary>
    /// Turns exceptions into RFC 7807 problem responses. Business errors keep their message;
    /// unexpected errors are logged and returned as a generic 500.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (AppException exception)
            {
                var problem = exception is ValidationFailedException validation
                    ? new ValidationProblemDetails(validation.Errors)
                    : new ProblemDetails();
                problem.Status = exception.StatusCode;
                problem.Title = exception.Message;
                await WriteProblemAsync(context, problem);
            }
            catch (Exception exception) when (!context.RequestAborted.IsCancellationRequested)
            {
                _logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
                await WriteProblemAsync(context, new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "An unexpected error occurred."
                });
            }
        }

        private static async Task WriteProblemAsync(HttpContext context, ProblemDetails problem)
        {
            context.Response.Clear();
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem, problem.GetType());
        }
    }
}
