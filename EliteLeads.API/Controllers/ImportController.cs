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
        _importService = importService ?? throw new ArgumentNullException(nameof(importService));
    }

    /// <summary>
    /// Get the import history for the authenticated user.
    /// </summary>
    /// <param name="page">Page number (1-based), default 1</param>
    /// <param name="pageSize">Number of records per page, default 20</param>
    /// <returns>Paged list of import logs</returns>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");
        var (items, totalCount) = await _importService.GetImportHistoryAsync(null, userId, page, pageSize);

        return Ok(new
        {
            success = true,
            data = new
            {
                items,
                totalCount,
                page,
                pageSize
            },
            message = ""
        });
    }

    /// <summary>
    /// Upload and import a CSV file.
    /// </summary>
    /// <param name="file">The CSV file to import</param>
    /// <param name="columnMapId">Optional column mapping profile ID</param>
    /// <returns>Import result with success/failure counts</returns>
    [HttpPost("upload")]
    [RequestSizeLimit(10_000_000)] // 10 MB limit
    [RequestFormLimits(MultipartBodyLengthLimit = 10_000_000)]
    public async Task<IActionResult> UploadCsv(IFormFile? file, [FromQuery] long? columnMapId = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file provided" });

        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");

        try
        {
            var result = await _importService.ImportCsvAsync(null, userId, file, columnMapId);
            return Ok(new
            {
                success = true,
                data = result,
                message = "Import completed"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Retry a previously failed or partial import.
    /// </summary>
    /// <param name="id">The import ID to retry</param>
    /// <returns>Retry result</returns>
    [HttpPost("{id}/retry")]
    public async Task<IActionResult> RetryImport(long id)
    {
        var userId = long.Parse(User.FindFirst("sub")?.Value ?? "0");

        try
        {
            var result = await _importService.RetryImportAsync(null, userId, id);
            return Ok(new
            {
                success = true,
                data = result,
                message = "Import retry completed"
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { success = false, message = "Import not found" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
