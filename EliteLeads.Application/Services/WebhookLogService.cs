using EliteLeads.Application.DTOs.DataIntegration;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing webhook activity logs.
/// Tracks inbound webhooks from external systems and outbound webhook delivery attempts.
/// Supports multi-tenancy with AgencyId and UserId filtering.
/// </summary>
public class WebhookLogService : IWebhookLogService
{
    private readonly IRepository<WebhookLog> _logRepository;
    private readonly ILogger<WebhookLogService> _logger;
    private readonly EliteLeadsDbContext _context;

    public WebhookLogService(
        IRepository<WebhookLog> logRepository,
        ILogger<WebhookLogService> logger,
        EliteLeadsDbContext context)
    {
        _logRepository = logRepository ?? throw new ArgumentNullException(nameof(logRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Logs an inbound webhook received from an external system.
    /// </summary>
    public async Task<ApiResponse<WebhookLogDto>> LogInboundWebhookAsync(long? agencyId, long userId, string eventType, string payload)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentException("EventType cannot be null or empty.", nameof(eventType));
        }

        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("Payload cannot be null or empty.", nameof(payload));
        }

        // Create log entry
        var log = new WebhookLog
        {
            AgencyId = agencyId,
            UserId = userId,
            Direction = "Inbound",
            EventType = eventType,
            Payload = payload,
            StatusCode = null,
            IsSuccess = true, // Inbound webhooks are successful if logged
            CreatedAt = DateTime.UtcNow,
            WebhookConfigId = null
        };

        // Save to database
        await _logRepository.AddAsync(log);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Inbound webhook logged: LogId={LogId}, AgencyId={AgencyId}, UserId={UserId}, EventType={EventType}",
            log.LogId, agencyId, userId, eventType);

        return ApiResponse<WebhookLogDto>.Ok(MapToDto(log), "Inbound webhook logged successfully");
    }

    /// <summary>
    /// Logs an outbound webhook delivery attempt.
    /// This is a consistency wrapper; WebhookService creates entries directly.
    /// </summary>
    public async Task<ApiResponse<WebhookLogDto>> LogOutboundWebhookAsync(long? agencyId, long userId, long? webhookConfigId, int? statusCode, bool isSuccess, string payload)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(payload))
        {
            throw new ArgumentException("Payload cannot be null or empty.", nameof(payload));
        }

        // Create log entry
        var log = new WebhookLog
        {
            AgencyId = agencyId,
            UserId = userId,
            Direction = "Outbound",
            EventType = "WebhookDelivery", // Generic event type for outbound delivery tracking
            Payload = payload,
            StatusCode = statusCode,
            IsSuccess = isSuccess,
            CreatedAt = DateTime.UtcNow,
            WebhookConfigId = webhookConfigId
        };

        // Save to database
        await _logRepository.AddAsync(log);
        await _context.SaveChangesAsync();

        var logLevel = isSuccess ? LogLevel.Information : LogLevel.Warning;
        _logger.Log(
            logLevel,
            "Outbound webhook logged: LogId={LogId}, AgencyId={AgencyId}, UserId={UserId}, WebhookId={WebhookId}, StatusCode={StatusCode}, IsSuccess={IsSuccess}",
            log.LogId, agencyId, userId, webhookConfigId, statusCode, isSuccess);

        var message = isSuccess ? "Outbound webhook logged successfully" : "Failed outbound webhook logged";
        return ApiResponse<WebhookLogDto>.Ok(MapToDto(log), message);
    }

    /// <summary>
    /// Retrieves recent webhook activity logs for an agency and user.
    /// </summary>
    public async Task<ApiResponse<List<WebhookLogDto>>> GetLogsAsync(long? agencyId, long userId, int days = 7)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        if (days < 1)
        {
            throw new ArgumentException("Days must be greater than 0.", nameof(days));
        }

        // Calculate cutoff date
        var cutoffDate = DateTime.UtcNow.AddDays(-days);

        // Query database with multi-tenancy filters
        var logs = await _context.WebhookLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId &&
                        (agencyId == null || l.AgencyId == agencyId) &&
                        l.CreatedAt >= cutoffDate)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();

        _logger.LogInformation(
            "Retrieved webhook logs: AgencyId={AgencyId}, UserId={UserId}, Days={Days}, Count={Count}",
            agencyId, userId, days, logs.Count);

        var logDtos = logs.Select(MapToDto).ToList();
        return ApiResponse<List<WebhookLogDto>>.Ok(logDtos, $"Retrieved {logDtos.Count} webhook logs");
    }

    /// <summary>
    /// Retrieves failed outbound webhook deliveries that need retrying.
    /// </summary>
    public async Task<ApiResponse<List<FailedDeliveryDto>>> GetFailedDeliveriesAsync(long? agencyId, long userId)
    {
        // Validate input
        if (userId <= 0)
        {
            throw new ArgumentException("UserId must be greater than 0.", nameof(userId));
        }

        // Query failed outbound webhooks with eager loading of WebhookConfig (no N+1)
        var failedDeliveries = await _context.WebhookLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId &&
                        (agencyId == null || l.AgencyId == agencyId) &&
                        l.IsSuccess == false &&
                        l.Direction == "Outbound" &&
                        l.WebhookConfigId.HasValue)
            .Include(l => l.WebhookConfig)  // Eager load all configs in one query
            .GroupBy(l => l.WebhookConfigId!)
            .Select(g => new FailedDeliveryDto
            {
                WebhookId = g.First().WebhookConfig!.WebhookId,
                LastFailedAt = g.Max(l => l.CreatedAt),
                FailureCount = g.Count(),
                Url = g.First().WebhookConfig!.Url
            })
            .ToListAsync();

        var result = failedDeliveries
            .Where(x => x.WebhookId > 0)  // Filter soft-deleted if needed
            .ToList();

        _logger.LogInformation(
            "Retrieved failed webhook deliveries: AgencyId={AgencyId}, UserId={UserId}, Count={Count}",
            agencyId, userId, result.Count);

        return ApiResponse<List<FailedDeliveryDto>>.Ok(result, $"Retrieved {result.Count} failed webhook deliveries");
    }

    /// <summary>
    /// Maps a WebhookLog entity to a WebhookLogDto.
    /// </summary>
    private static WebhookLogDto MapToDto(WebhookLog log)
    {
        return new WebhookLogDto
        {
            LogId = log.LogId,
            Direction = log.Direction,
            EventType = log.EventType,
            Payload = log.Payload,
            StatusCode = log.StatusCode,
            IsSuccess = log.IsSuccess,
            CreatedAt = log.CreatedAt
        };
    }
}
