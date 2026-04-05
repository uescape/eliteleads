using System.Net;
using System.Text.Json;
using EliteLeads.Application.DTOs;
using EliteLeads.Common.Exceptions;
using EliteLeads.Common.Models;

namespace EliteLeads.API.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        string json;

        switch (exception)
        {
            case QuotaExceededException qe:
                context.Response.StatusCode = 402; // Payment Required
                var quotaResponse = new ApiResponse<UpgradePromptDto>
                {
                    Success = false,
                    Message = qe.Message,
                    Data = new UpgradePromptDto
                    {
                        CurrentPlan = qe.CurrentPlan,
                        QuotaUsed = qe.QuotaUsed,
                        QuotaMax = qe.QuotaMax,
                        UpgradeMessage = $"Upgrade your plan to acquire more leads. Current quota: {qe.QuotaUsed}/{qe.QuotaMax}."
                    }
                };
                json = JsonSerializer.Serialize(quotaResponse, JsonOptions);
                break;

            case FeatureNotAvailableException fe:
                context.Response.StatusCode = 403;
                var featureResponse = new ApiResponse<UpgradePromptDto>
                {
                    Success = false,
                    Message = fe.Message,
                    Data = new UpgradePromptDto
                    {
                        CurrentPlan = fe.CurrentPlan,
                        Feature = fe.Feature,
                        UpgradeMessage = $"The '{fe.Feature}' feature requires a higher plan. You are on the {fe.CurrentPlan} plan."
                    }
                };
                json = JsonSerializer.Serialize(featureResponse, JsonOptions);
                break;

            default:
                var (statusCode, message) = exception switch
                {
                    UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "Unauthorized access."),
                    KeyNotFoundException => (HttpStatusCode.NotFound, "Resource not found."),
                    ArgumentException => (HttpStatusCode.BadRequest, exception.Message),
                    _ => (HttpStatusCode.InternalServerError, "An unexpected error occurred.")
                };
                context.Response.StatusCode = (int)statusCode;
                json = JsonSerializer.Serialize(ApiResponse.Fail(message), JsonOptions);
                break;
        }

        await context.Response.WriteAsync(json);
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
