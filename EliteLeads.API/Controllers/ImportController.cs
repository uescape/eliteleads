using System.Security.Claims;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

[ApiController]
[Route("api/import")]
[Authorize]
public class ImportController : ControllerBase
{
    private readonly IImportService _importService;

    public ImportController(IImportService importService)
    {
        _importService = importService;
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetImportHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var userId = GetCurrentUserId();
        var history = await _importService.GetImportHistoryAsync(userId, page, pageSize);
        return Ok(new { success = true, data = history });
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadCsv(IFormFile file, [FromQuery] long? columnMapId = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file provided" });

        var userId = GetCurrentUserId();
        var result = await _importService.ImportCsvAsync(userId, file, columnMapId);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("{id}/retry")]
    public async Task<IActionResult> RetryImport(long id)
    {
        var userId = GetCurrentUserId();
        var result = await _importService.RetryImportAsync(userId, id);
        return Ok(new { success = true, data = result });
    }

    private long GetCurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.Parse(claim!);
    }
}
