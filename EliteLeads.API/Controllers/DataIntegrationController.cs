using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

/// <summary>
/// API controller for data integration operations.
/// Provides endpoints for CSV mapping, data validation, and import functionality.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DataIntegrationController : ControllerBase
{
    private readonly IDataIntegrationService _dataIntegrationService;
    private readonly ILogger<DataIntegrationController> _logger;

    public DataIntegrationController(
        IDataIntegrationService dataIntegrationService,
        ILogger<DataIntegrationController> logger)
    {
        _dataIntegrationService = dataIntegrationService ?? throw new ArgumentNullException(nameof(dataIntegrationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Maps CSV column headers to EliteLeads Lead schema fields using Claude API.
    /// </summary>
    /// <remarks>
    /// This endpoint intelligently analyzes CSV headers and suggests the best matching
    /// EliteLeads Lead fields. It uses Claude API for semantic analysis of column names.
    ///
    /// The response includes:
    /// - Mapped fields with confidence scores
    /// - Token usage information for cost tracking
    /// - Success/failure status with error details
    /// </remarks>
    /// <param name="request">CSV mapping request containing column headers from the user's CSV file</param>
    /// <returns>
    /// 200 OK: Successful mapping with results and token usage
    /// 400 Bad Request: Invalid request or mapping failed
    /// 500 Internal Server Error: Unexpected server error
    /// </returns>
    [HttpPost("map-csv")]
    public async Task<IActionResult> MapCsvHeaders([FromBody] CsvMappingRequestDto request)
    {
        // Extract userId and agencyId from JWT claims
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(userIdStr, out var userId))
        {
            _logger.LogWarning("Invalid or missing user ID in JWT token");
            return Unauthorized(new { success = false, message = "Invalid authentication token" });
        }

        // For now, agencyId is null; in a multi-tenant scenario, extract from claims
        long? agencyId = null;

        try
        {
            _logger.LogInformation("Processing CSV mapping request for UserId={UserId}", userId);

            // Validate request
            if (request == null)
            {
                _logger.LogWarning("CSV mapping request is null for UserId={UserId}", userId);
                return BadRequest(new { success = false, message = "CSV mapping request cannot be null" });
            }

            if (request.CsvHeaders == null || request.CsvHeaders.Count == 0)
            {
                _logger.LogWarning("CSV headers list is empty for UserId={UserId}", userId);
                return BadRequest(new { success = false, message = "CSV headers list cannot be empty" });
            }

            // Call service to perform mapping
            var result = await _dataIntegrationService.MapCsvHeadersAsync(request, userId, agencyId);

            // Handle service response
            if (!result.Success)
            {
                _logger.LogWarning(
                    "CSV mapping failed for UserId={UserId}: {ErrorMessage}",
                    userId,
                    result.ErrorMessage);

                return BadRequest(new
                {
                    success = false,
                    message = result.ErrorMessage ?? "CSV mapping failed"
                });
            }

            _logger.LogInformation(
                "CSV mapping succeeded for UserId={UserId}, MappingCount={MappingCount}",
                userId,
                result.Mappings.Count);

            // Return successful response with mappings and token usage
            return Ok(new
            {
                success = true,
                data = result.Mappings,
                tokenUsage = new
                {
                    inputTokens = result.InputTokens,
                    outputTokens = result.OutputTokens,
                    totalTokens = result.TotalTokens
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error in MapCsvHeaders for UserId={UserId}",
                userId);

            return StatusCode(500, new
            {
                success = false,
                message = "An error occurred while mapping CSV headers"
            });
        }
    }
}
