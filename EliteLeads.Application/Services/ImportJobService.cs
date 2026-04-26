using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EliteLeads.Application.Services;

/// <summary>
/// Manages the lifecycle of asynchronous import jobs stored in the
/// <c>ImportJobs</c> table.  Background processing is delegated to
/// <see cref="IImportService.ImportCsvFromStreamAsync"/>.
/// </summary>
public class ImportJobService : IImportJobService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IImportService _importService;
    private readonly ILogger<ImportJobService> _logger;

    public ImportJobService(
        EliteLeadsDbContext context,
        IImportService importService,
        ILogger<ImportJobService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _importService = importService ?? throw new ArgumentNullException(nameof(importService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public async Task<long> CreateImportJobAsync(
        string fileName,
        string filePath,
        int totalRows,
        long userId,
        long? agencyId)
    {
        var job = new ImportJob
        {
            FileName = fileName,
            FilePath = filePath,
            TotalRows = totalRows,
            UserId = userId,
            AgencyId = agencyId,
            Status = "Queued",
            CreatedAt = DateTime.UtcNow
        };

        _context.ImportJobs.Add(job);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created ImportJob {JobId} for file '{FileName}' ({Rows} rows)",
            job.ImportJobId, fileName, totalRows);

        return job.ImportJobId;
    }

    /// <inheritdoc/>
    public async Task ProcessImportJobAsync(long jobId)
    {
        var job = await _context.ImportJobs.FindAsync(jobId);
        if (job == null)
        {
            _logger.LogWarning("ImportJob {JobId} not found — skipping processing.", jobId);
            return;
        }

        if (job.Status == "Cancelled")
        {
            _logger.LogInformation("ImportJob {JobId} is cancelled — skipping.", jobId);
            return;
        }

        job.Status = "Running";
        job.StartedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        try
        {
            if (string.IsNullOrWhiteSpace(job.FilePath) || !File.Exists(job.FilePath))
                throw new FileNotFoundException($"Temporary file for ImportJob {jobId} not found at '{job.FilePath}'.");

            await using var stream = File.OpenRead(job.FilePath);
            var result = await _importService.ImportCsvFromStreamAsync(
                job.AgencyId,
                job.UserId,
                stream,
                job.FileName,
                jobId);

            job.SuccessCount = result.Succeeded;
            job.FailureCount = result.Failed;
            job.ProcessedRows = result.TotalRows;
            job.Status = "Completed";
            job.CompletedAt = DateTime.UtcNow;

            _logger.LogInformation(
                "ImportJob {JobId} completed: {Succeeded} succeeded, {Failed} failed.",
                jobId, result.Succeeded, result.Failed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ImportJob {JobId} failed.", jobId);
            job.Status = "Failed";
            job.ErrorMessage = ex.Message;
            job.CompletedAt = DateTime.UtcNow;
        }
        finally
        {
            await _context.SaveChangesAsync();

            // Clean up the temporary file.
            if (!string.IsNullOrWhiteSpace(job.FilePath) && File.Exists(job.FilePath))
            {
                try { File.Delete(job.FilePath); }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not delete temporary file '{Path}'.", job.FilePath);
                }
            }
        }
    }

    /// <inheritdoc/>
    public async Task<ImportJobDto?> GetImportJobStatusAsync(long jobId, long userId, long? agencyId)
    {
        var query = _context.ImportJobs
            .Where(j => j.ImportJobId == jobId && j.UserId == userId)
            .AsNoTracking();

        if (agencyId.HasValue)
            query = query.Where(j => j.AgencyId == agencyId);

        var job = await query.FirstOrDefaultAsync();
        return job == null ? null : MapToDto(job);
    }

    /// <inheritdoc/>
    public async Task<bool> CancelImportJobAsync(long jobId, long userId, long? agencyId)
    {
        var query = _context.ImportJobs
            .Where(j => j.ImportJobId == jobId && j.UserId == userId);

        if (agencyId.HasValue)
            query = query.Where(j => j.AgencyId == agencyId);

        var job = await query.FirstOrDefaultAsync();
        if (job == null) return false;

        if (job.Status is not ("Queued" or "Running"))
            return false;   // Already terminal — cannot cancel.

        job.Status = "Cancelled";
        job.CompletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("ImportJob {JobId} cancelled by user {UserId}.", jobId, userId);
        return true;
    }

    /// <inheritdoc/>
    public async Task<(List<ImportJobDto> Items, int TotalCount)> GetImportJobsAsync(
        long userId, long? agencyId, int page = 1, int pageSize = 20)
    {
        var query = _context.ImportJobs
            .Where(j => j.UserId == userId)
            .AsNoTracking();

        if (agencyId.HasValue)
            query = query.Where(j => j.AgencyId == agencyId);

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(j => j.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items.Select(MapToDto).ToList(), totalCount);
    }

    // ── Mapping ─────────────────────────────────────────────────────────────

    private static ImportJobDto MapToDto(ImportJob job) => new()
    {
        ImportJobId = job.ImportJobId,
        FileName = job.FileName,
        Status = job.Status,
        TotalRows = job.TotalRows,
        ProcessedRows = job.ProcessedRows,
        SuccessCount = job.SuccessCount,
        FailureCount = job.FailureCount,
        DuplicateCount = job.DuplicateCount,
        ErrorMessage = job.ErrorMessage,
        CreatedAt = job.CreatedAt,
        StartedAt = job.StartedAt,
        CompletedAt = job.CompletedAt
    };
}
