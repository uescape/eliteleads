using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EliteLeads.API.Controllers;

/// <summary>
/// Handles CSV import operations: preview, upload (sync and async), and job
/// tracking for large-file background imports.
/// </summary>
[ApiController]
[Route("api/import")]
[Authorize(Roles = "Admin,Sales Manager")]
public class ImportController : ControllerBase
{
    private readonly IImportService _importService;
    private readonly IImportJobService _importJobService;

    public ImportController(
        IImportService importService,
        IImportJobService importJobService)
    {
        _importService = importService ?? throw new ArgumentNullException(nameof(importService));
        _importJobService = importJobService ?? throw new ArgumentNullException(nameof(importJobService));
    }

    // ── History ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the CSV import history for the authenticated user.
    /// </summary>
    /// <param name="page">Page number (1-based). Default: 1.</param>
    /// <param name="pageSize">Records per page. Default: 20.</param>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        var (items, totalCount) = await _importService.GetImportHistoryAsync(null, userId, page, pageSize);

        return Ok(new
        {
            success = true,
            data = new { items, totalCount, page, pageSize },
            message = ""
        });
    }

    // ── Preview ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Parses the first 10 rows of a CSV file, validates each row, and checks
    /// for potential duplicates — without creating any leads.
    /// </summary>
    /// <param name="file">The CSV file to preview (multipart/form-data).</param>
    [HttpPost("preview")]
    [RequestSizeLimit(10_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 10_000_000)]
    public async Task<IActionResult> PreviewCsv(IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file provided." });

        var userId = GetUserId();

        try
        {
            var preview = await _importService.PreviewCsvAsync(null, userId, file);
            var message = $"Preview complete. {preview.ValidRowCount} valid rows, " +
                          $"{preview.InvalidRowCount} invalid, {preview.DuplicateCount} duplicates.";

            return Ok(new { success = true, data = preview, message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { success = false, message = "An error occurred while processing the file." });
        }
    }

    // ── Upload ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Uploads and imports a CSV file.
    /// Files with fewer than 1 000 rows are imported synchronously.
    /// Larger files are accepted immediately and processed as a background job;
    /// in that case the response body contains an <c>importJobId</c> and a
    /// <c>pollUrl</c> to track progress.
    /// </summary>
    /// <param name="file">The CSV file to import (multipart/form-data).</param>
    /// <param name="columnMapId">Optional column mapping profile ID.</param>
    [HttpPost("upload")]
    [RequestSizeLimit(10_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 10_000_000)]
    public async Task<IActionResult> UploadCsv(
        IFormFile? file,
        [FromQuery] long? columnMapId = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file provided." });

        var userId = GetUserId();

        try
        {
            var result = await _importService.ImportCsvAsync(null, userId, file, columnMapId);

            if (result is AsyncImportAcceptedDto asyncResult)
            {
                return Accepted(new
                {
                    success = true,
                    data = asyncResult,
                    message = asyncResult.Message
                });
            }

            var syncResult = (ImportResultDto)result;
            return Ok(new
            {
                success = true,
                data = syncResult,
                message = $"Import completed. {syncResult.Succeeded} succeeded, {syncResult.Failed} failed."
            });
        }
        catch (Exception)
        {
            return StatusCode(500, new { success = false, message = "An error occurred while processing the import." });
        }
    }

    // ── Retry ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Retries a previously failed or partial import by its log ID.
    /// </summary>
    /// <param name="id">The ImportLog ID to retry.</param>
    [HttpPost("{id}/retry")]
    public async Task<IActionResult> RetryImport(long id)
    {
        var userId = GetUserId();

        try
        {
            var result = await _importService.RetryImportAsync(null, userId, id);
            return Ok(new
            {
                success = true,
                data = result,
                message = $"Retry completed. {result.Succeeded} succeeded, {result.Failed} failed."
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { success = false, message = "Import not found." });
        }
        catch (Exception)
        {
            return StatusCode(500, new { success = false, message = "An error occurred while retrying the import." });
        }
    }

    // ── Background Job Status ─────────────────────────────────────────────────

    /// <summary>
    /// Returns a paged list of async import jobs for the authenticated user.
    /// </summary>
    /// <param name="page">Page number (1-based). Default: 1.</param>
    /// <param name="pageSize">Records per page. Default: 20.</param>
    [HttpGet("jobs")]
    public async Task<IActionResult> GetJobs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();
        var (items, totalCount) = await _importJobService.GetImportJobsAsync(userId, null, page, pageSize);

        return Ok(new
        {
            success = true,
            data = new { items, totalCount, page, pageSize },
            message = ""
        });
    }

    /// <summary>
    /// Returns the current status and progress of a specific background import job.
    /// </summary>
    /// <param name="id">ImportJob primary key.</param>
    [HttpGet("jobs/{id:long}")]
    public async Task<IActionResult> GetJobStatus(long id)
    {
        var userId = GetUserId();
        var job = await _importJobService.GetImportJobStatusAsync(id, userId, null);

        if (job == null)
            return NotFound(new { success = false, message = "Import job not found." });

        return Ok(new { success = true, data = job, message = "" });
    }

    /// <summary>
    /// Cancels a background import job that is still in Queued or Running state.
    /// </summary>
    /// <param name="id">ImportJob primary key.</param>
    [HttpPost("jobs/{id:long}/cancel")]
    public async Task<IActionResult> CancelJob(long id)
    {
        var userId = GetUserId();
        var cancelled = await _importJobService.CancelImportJobAsync(id, userId, null);

        if (!cancelled)
            return BadRequest(new { success = false, message = "Job not found or already in a terminal state." });

        return Ok(new { success = true, data = new { importJobId = id }, message = "Job cancelled." });
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private long GetUserId() =>
        long.Parse(User.FindFirst("sub")?.Value ?? "0");
}
