using TaskManager.Application.DTOs;
using System.Text.Json;

namespace TaskManager.API.Middleware;

/// <summary>
/// Global exception handling middleware for standardized error responses
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the ExceptionHandlingMiddleware class
    /// </summary>
    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the middleware to handle exceptions
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = new ApiResponse();

        switch (exception)
        {
            case ArgumentException argEx:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                response.Success = false;
                response.Message = "Invalid argument provided";
                response.Errors.Add(argEx.Message);
                break;

            case KeyNotFoundException keyEx:
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                response.Success = false;
                response.Message = "Resource not found";
                response.Errors.Add(keyEx.Message);
                break;

            case UnauthorizedAccessException unAuthEx:
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                response.Success = false;
                response.Message = "Unauthorized access";
                response.Errors.Add(unAuthEx.Message);
                break;

            default:
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                response.Success = false;
                response.Message = "An internal server error occurred";
                response.Errors.Add("Please contact the administrator");
                break;
        }

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        return context.Response.WriteAsJsonAsync(response, options);
    }
}
