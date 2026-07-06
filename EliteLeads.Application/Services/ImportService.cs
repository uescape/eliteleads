using CsvHelper;
using EliteLeads.Application.DTOs;
using Microsoft.Extensions.DependencyInjection;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for importing CSV files and managing import history.
/// Files with fewer than 1 000 rows are processed synchronously.
/// Larger files are written to a temporary path and handed to a Hangfire
/// background job; the method returns an <see cref="AsyncImportAcceptedDto"/>.
/// </summary>
public class ImportService : IImportService
{
    private const int AsyncThreshold = 1000;
    private const int BatchSize = 100;
    private const int PreviewRowCount = 10;

    private readonly IRepository<ImportLog> _importLogRepository;
    private readonly IRepository<Lead> _leadRepository;
    private readonly ISourceMappingService _sourceMappingService;
    private readonly IDuplicateDetectionService _duplicateDetectionService;
    private readonly ILeadTaggingService _taggingService;
    private readonly EliteLeadsDbContext _context;
    private readonly ILogger<ImportService> _logger;

    // Resolved lazily to break the circular dependency:
    // ImportService → IImportJobService → IImportService
    private readonly IServiceProvider _serviceProvider;

    public ImportService(
        IRepository<ImportLog> importLogRepository,
        IRepository<Lead> leadRepository,
        ISourceMappingService sourceMappingService,
        IDuplicateDetectionService duplicateDetectionService,
        ILeadTaggingService taggingService,
        EliteLeadsDbContext context,
        ILogger<ImportService> logger,
        IServiceProvider serviceProvider)
    {
        _importLogRepository       = importLogRepository       ?? throw new ArgumentNullException(nameof(importLogRepository));
        _leadRepository            = leadRepository            ?? throw new ArgumentNullException(nameof(leadRepository));
        _sourceMappingService      = sourceMappingService      ?? throw new ArgumentNullException(nameof(sourceMappingService));
        _duplicateDetectionService = duplicateDetectionService ?? throw new ArgumentNullException(nameof(duplicateDetectionService));
        _taggingService            = taggingService            ?? throw new ArgumentNullException(nameof(taggingService));
        _context                   = context                   ?? throw new ArgumentNullException(nameof(context));
        _logger                    = logger                    ?? throw new ArgumentNullException(nameof(logger));
        _serviceProvider           = serviceProvider           ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    // ── Public Interface ─────────────────────────────────────────────────────

    /// <inheritdoc/>
    public async Task<(List<ImportLogDto> Items, int TotalCount)> GetImportHistoryAsync(
        long? agencyId, long userId, int page = 1, int pageSize = 20)
    {
        var query = _context.ImportLogs
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.ImportTime)
            .AsNoTracking();

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ImportLogDto
            {
                ImportId = x.ImportId,
                FileName = x.FileName ?? string.Empty,
                ImportTime = x.ImportTime != null
                    ? x.ImportTime.Value.ToString("O")
                    : DateTime.UtcNow.ToString("O"),
                TotalRecords = x.TotalRecords,
                FailedRecords = x.FailedRecords
            })
            .ToListAsync();

        return (items, totalCount);
    }

    /// <inheritdoc/>
    public async Task<CsvPreviewDto> PreviewCsvAsync(long? agencyId, long userId, IFormFile file)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("File is empty.", nameof(file));

        ValidateCsvFile(file);

        var allRows = new List<Dictionary<string, string>>();
        var detectedColumns = new List<string>();

        using (var reader = new StreamReader(file.OpenReadStream()))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            csv.Read();
            csv.ReadHeader();
            detectedColumns = (csv.HeaderRecord ?? Array.Empty<string>()).ToList();

            while (csv.Read())
            {
                var row = new Dictionary<string, string>();
                foreach (var header in detectedColumns)
                    row[header] = csv.GetField(header) ?? "";
                allRows.Add(row);
            }
        }

        var totalRows = allRows.Count;
        var preview = allRows.Take(PreviewRowCount).ToList();

        // Run duplicate detection only on the preview rows.
        var duplicateResult = await _duplicateDetectionService.FindDuplicatesAsync(agencyId, userId, preview);
        var duplicateRowNumbers = duplicateResult.Matches
            .Select(m => m.IncomingRowNumber)
            .ToHashSet();

        var previewRows = new List<PreviewRowDto>();
        for (var i = 0; i < preview.Count; i++)
        {
            var row = preview[i];
            var rowNumber = i + 1;

            var errors = ValidateRow(row);
            var isDup = duplicateRowNumbers.Contains(rowNumber);
            var dupMatch = duplicateResult.Matches.FirstOrDefault(m => m.IncomingRowNumber == rowNumber);

            previewRows.Add(new PreviewRowDto
            {
                RowNumber = rowNumber,
                FirstName = GetRecordValue(row, "FirstName", "First Name", "first name"),
                LastName = GetRecordValue(row, "LastName", "Last Name", "last name"),
                Email = GetRecordValue(row, "Email", "email"),
                Phone = GetRecordValue(row, "Phone", "phone"),
                Company = GetRecordValue(row, "Company", "company"),
                Notes = GetRecordValue(row, "Notes", "notes"),
                IsValid = errors.Count == 0,
                Errors = errors,
                IsDuplicate = isDup,
                DuplicateReason = dupMatch?.Description
            });
        }

        // Count valid/invalid/duplicate across ALL rows (not just preview).
        // For duplicate count we use a cheaper full-pass without DB query.
        var validCount = 0;
        var invalidCount = 0;
        foreach (var row in allRows)
        {
            if (ValidateRow(row).Count == 0) validCount++;
            else invalidCount++;
        }

        // Rough estimation: assume ~200 rows/second for large files.
        var estimatedSeconds = totalRows / 200.0;
        var estimatedDuration = estimatedSeconds < 60
            ? $"{(int)Math.Ceiling(estimatedSeconds)} seconds"
            : $"{(int)Math.Ceiling(estimatedSeconds / 60)} minutes";

        return new CsvPreviewDto
        {
            FileName = file.FileName,
            TotalRows = totalRows,
            PreviewRows = previewRows,
            ValidRowCount = validCount,
            InvalidRowCount = invalidCount,
            DuplicateCount = duplicateResult.TotalDuplicates,
            EstimatedDuration = estimatedDuration,
            DetectedColumns = detectedColumns
        };
    }

    /// <inheritdoc/>
    public async Task<object> ImportCsvAsync(long? agencyId, long userId, IFormFile file, long? columnMapId = null)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("File is empty.", nameof(file));

        ValidateCsvFile(file);

        // Quick row count without loading all data.
        int rowCount;
        using (var reader = new StreamReader(file.OpenReadStream()))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            csv.Read();
            csv.ReadHeader();
            rowCount = 0;
            while (csv.Read()) rowCount++;
        }

        if (rowCount < AsyncThreshold)
        {
            // ── Synchronous path ─────────────────────────────────────────
            using var stream = file.OpenReadStream();
            var result = await ImportCsvFromStreamAsync(agencyId, userId, stream, file.FileName, null);
            return result;
        }
        else
        {
            // ── Asynchronous path ────────────────────────────────────────
            // Write the file to a temp path so the background job can read it.
            var tempDir = Path.Combine(Path.GetTempPath(), "EliteLeadsImports");
            Directory.CreateDirectory(tempDir);
            var tempPath = Path.Combine(tempDir, $"{Guid.NewGuid()}.csv");

            using (var fs = File.Create(tempPath))
            using (var srcStream = file.OpenReadStream())
                await srcStream.CopyToAsync(fs);

            // Create the job record.
            var jobService = _serviceProvider.GetRequiredService<IImportJobService>();
            var jobId = await jobService.CreateImportJobAsync(file.FileName, tempPath, rowCount, userId, agencyId);

            // Enqueue via Hangfire façade.
            var bgService = _serviceProvider.GetRequiredService<IBackgroundJobService>();
            bgService.EnqueueImport(jobId);

            return new AsyncImportAcceptedDto
            {
                ImportJobId = jobId,
                FileName = file.FileName,
                TotalRows = rowCount,
                Message = $"File queued for background processing. {rowCount} rows will be imported asynchronously.",
                PollUrl = $"/api/import/jobs/{jobId}"
            };
        }
    }

    /// <inheritdoc/>
    public async Task<ImportResultDto> ImportCsvFromStreamAsync(
        long? agencyId,
        long userId,
        Stream csvStream,
        string fileName,
        long? jobId = null)
    {
        var csvRecords = new List<Dictionary<string, string>>();
        try
        {
            using var reader = new StreamReader(csvStream);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            csv.Read();
            csv.ReadHeader();
            var headers = csv.HeaderRecord ?? Array.Empty<string>();

            while (csv.Read())
            {
                var record = new Dictionary<string, string>();
                foreach (var header in headers)
                    record[header] = csv.GetField(header) ?? "";
                csvRecords.Add(record);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing CSV file: {FileName}", fileName);
            throw new InvalidOperationException("Failed to parse CSV file.", ex);
        }

        int succeeded = 0, failed = 0;

        // Process in batches; update ImportJob progress after each batch.
        for (var batchStart = 0; batchStart < csvRecords.Count; batchStart += BatchSize)
        {
            var batch = csvRecords.Skip(batchStart).Take(BatchSize).ToList();

            foreach (var record in batch)
            {
                try
                {
                    var firstName = GetRecordValue(record, "FirstName", "First Name", "first name");
                    var lastName = GetRecordValue(record, "LastName", "Last Name", "last name");
                    var email = GetRecordValue(record, "Email", "email");
                    var phone = GetRecordValue(record, "Phone", "phone");
                    var notes = GetRecordValue(record, "Notes", "notes");

                    if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
                    {
                        failed++;
                        continue;
                    }

                    var lead = new Lead
                    {
                        AgencyId = agencyId,
                        FirstName = firstName ?? "",
                        LastName = lastName ?? "",
                        Email = email,
                        Phone = phone,
                        Notes = notes,
                        CreatedAt = DateTime.UtcNow,
                        CreatedBy = userId,
                        OwnerId = userId,
                        StatusId = 1
                    };

                    await _leadRepository.AddAsync(lead);
                    // SaveChanges here so the lead gets its ID before tagging
                    await _context.SaveChangesAsync();

                    // Auto-tag (non-throwing — a tagging failure must not abort the import)
                    try
                    {
                        await _taggingService.AutoTagLeadAsync(lead, "CSV", agencyId);
                    }
                    catch (Exception tagEx)
                    {
                        _logger.LogWarning(tagEx,
                            "Auto-tagging failed for imported lead LeadId={LeadId}.",
                            lead.LeadId);
                    }

                    succeeded++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to import row.");
                    failed++;
                }
            }

            // Final save for any tag changes not yet flushed
            await _context.SaveChangesAsync();

            // Update job progress if this is a background import.
            if (jobId.HasValue)
            {
                var job = await _context.ImportJobs.FindAsync(jobId.Value);
                if (job != null)
                {
                    // Check for cancellation.
                    if (job.Status == "Cancelled")
                    {
                        _logger.LogInformation("ImportJob {JobId} was cancelled mid-run.", jobId.Value);
                        break;
                    }

                    job.ProcessedRows = batchStart + batch.Count;
                    job.SuccessCount = succeeded;
                    job.FailureCount = failed;
                    await _context.SaveChangesAsync();
                }
            }
        }

        // Write the ImportLog summary record.
        var importLog = new ImportLog
        {
            UserId = userId,
            CreatedBy = userId,
            FileName = fileName,
            ImportTime = DateTime.UtcNow,
            ImportType = "CSV",
            TotalRecords = csvRecords.Count,
            SuccessfulRecords = succeeded,
            FailedRecords = failed,
            Status = failed == 0 ? "Success" : (succeeded > 0 ? "Partial" : "Failed")
        };

        await _importLogRepository.AddAsync(importLog);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Import completed: {FileName}, {Succeeded} succeeded, {Failed} failed.",
            fileName, succeeded, failed);

        return new ImportResultDto
        {
            TotalRows = csvRecords.Count,
            Succeeded = succeeded,
            Failed = failed,
            ImportId = importLog.ImportId
        };
    }

    /// <inheritdoc/>
    public async Task<ImportResultDto> RetryImportAsync(long? agencyId, long userId, long importId)
    {
        var importLog = await _context.ImportLogs
            .FirstOrDefaultAsync(x => x.ImportId == importId && x.UserId == userId);

        if (importLog == null)
            throw new KeyNotFoundException("Import not found.");

        return new ImportResultDto
        {
            TotalRows = importLog.TotalRecords ?? 0,
            Succeeded = importLog.SuccessfulRecords ?? 0,
            Failed = importLog.FailedRecords ?? 0,
            ImportId = importId
        };
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "text/csv", "application/csv", "text/plain", "application/vnd.ms-excel",
        "application/octet-stream"
    };

    private static void ValidateCsvFile(IFormFile file)
    {
        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only CSV files are supported.", nameof(file));

        if (!AllowedContentTypes.Contains(file.ContentType))
            throw new ArgumentException("Invalid file type. Please upload a CSV file.", nameof(file));

        if (file.Length > 10_000_000)
            throw new ArgumentException("File size exceeds the 10 MB limit.", nameof(file));
    }

    private static List<string> ValidateRow(Dictionary<string, string> row)
    {
        var errors = new List<string>();
        var firstName = GetRecordValue(row, "FirstName", "First Name", "first name");
        var lastName = GetRecordValue(row, "LastName", "Last Name", "last name");

        if (string.IsNullOrWhiteSpace(firstName)) errors.Add("FirstName is required.");
        if (string.IsNullOrWhiteSpace(lastName)) errors.Add("LastName is required.");

        var email = GetRecordValue(row, "Email", "email");
        if (!string.IsNullOrWhiteSpace(email) &&
            !System.Text.RegularExpressions.Regex.IsMatch(email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            errors.Add("Email format is invalid.");
        }

        return errors;
    }

    private static string? GetRecordValue(Dictionary<string, string> record, params string[] possibleKeys)
    {
        foreach (var key in possibleKeys)
        {
            if (record.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                return value;
        }
        return null;
    }
}
