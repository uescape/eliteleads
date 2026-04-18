using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EliteLeads.Application.Services;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.DTOs;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/data-integration")]
[Authorize]
public class DataIntegrationController : ControllerBase
{
    private readonly IDataIntegrationService _dataIntegrationService;
    private readonly IApiRateLimitService _rateLimitService;
    private readonly IUserService _userService;

    public DataIntegrationController(
        IDataIntegrationService dataIntegrationService,
        IApiRateLimitService rateLimitService,
        IUserService userService)
    {
        _dataIntegrationService = dataIntegrationService;
        _rateLimitService = rateLimitService;
        _userService = userService;
    }

    // API Connector endpoints
    [HttpGet("api-connectors")]
    public async Task<IActionResult> GetApiConnectors()
    {
        var userId = GetCurrentUserId();
        var connectors = await _dataIntegrationService.GetApiConnectorsAsync(userId);
        return Ok(new { success = true, data = connectors });
    }

    [HttpPost("api-connectors")]
    public async Task<IActionResult> CreateApiConnector([FromBody] UpsertApiConnectorDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _dataIntegrationService.CreateApiConnectorAsync(userId, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpPut("api-connectors/{id}")]
    public async Task<IActionResult> UpdateApiConnector(long id, [FromBody] UpsertApiConnectorDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _dataIntegrationService.UpdateApiConnectorAsync(userId, id, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpDelete("api-connectors/{id}")]
    public async Task<IActionResult> DeleteApiConnector(long id)
    {
        var userId = GetCurrentUserId();
        await _dataIntegrationService.DeleteApiConnectorAsync(userId, id);
        return Ok(new { success = true, message = "Connector deleted" });
    }

    [HttpPost("api-connectors/test")]
    public async Task<IActionResult> TestApiConnector([FromBody] UpsertApiConnectorDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _dataIntegrationService.TestApiConnectorAsync(userId, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("api-connectors/{id}/mapping")]
    public async Task<IActionResult> GetApiMapping(long id)
    {
        var userId = GetCurrentUserId();
        var mapping = await _dataIntegrationService.GetApiMappingAsync(userId, id);
        return Ok(new { success = true, data = mapping });
    }

    [HttpPost("api-connectors/{id}/mapping")]
    public async Task<IActionResult> SaveApiMapping(long id, [FromBody] UpsertApiConnectorMappingDto dto)
    {
        var userId = GetCurrentUserId();
        var result = await _dataIntegrationService.SaveApiMappingAsync(userId, id, dto);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("api-connectors/{id}/fetch")]
    public async Task<IActionResult> FetchFromConnector(long id)
    {
        var userId = GetCurrentUserId();
        var agencyId = await _userService.ResolveAgencyIdAsync(userId);

        var (canFetch, message) = await _rateLimitService.CanFetchAsync(agencyId, id);
        if (!canFetch)
            return StatusCode(429, new { success = false, message });

        var result = await _dataIntegrationService.FetchFromConnectorAsync(userId, id);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("api-connectors/{id}/save-fetch")]
    public async Task<IActionResult> SaveFetchedData(long id, [FromBody] FetchPreviewDto preview)
    {
        var userId = GetCurrentUserId();
        var agencyId = await _userService.ResolveAgencyIdAsync(userId);

        var (canFetch, message) = await _rateLimitService.CanFetchAsync(agencyId, id);
        if (!canFetch)
            return StatusCode(429, new { success = false, message });

        var result = await _dataIntegrationService.SaveFetchedDataAsync(userId, id, preview.Rows);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("fetch-logs")]
    public async Task<IActionResult> GetFetchLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var userId = GetCurrentUserId();
        var agencyId = await _userService.ResolveAgencyIdAsync(userId);
        var logs = await _rateLimitService.GetFetchHistoryAsync(agencyId, page, pageSize);
        return Ok(new { success = true, data = logs });
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
