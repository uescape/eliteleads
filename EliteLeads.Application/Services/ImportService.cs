using CsvHelper;
using EliteLeads.Application.DTOs;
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
/// Handles CSV parsing, column mapping, and bulk lead creation.
/// </summary>
public class ImportService : IImportService
{
    private readonly IRepository<ImportLog> _importLogRepository;
    private readonly IRepository<Lead> _leadRepository;
    private readonly ISourceMappingService _sourceMappingService;
    private readonly EliteLeadsDbContext _context;
    private readonly ILogger<ImportService> _logger;

    public ImportService(
        IRepository<ImportLog> importLogRepository,
        IRepository<Lead> leadRepository,
        ISourceMappingService sourceMappingService,
        EliteLeadsDbContext context,
        ILogger<ImportService> logger)
    {
        _importLogRepository = importLogRepository ?? throw new ArgumentNullException(nameof(importLogRepository));
        _leadRepository = leadRepository ?? throw new ArgumentNullException(nameof(leadRepository));
        _sourceMappingService = sourceMappingService ?? throw new ArgumentNullException(nameof(sourceMappingService));
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<(List<ImportLogDto> Items, int TotalCount)> GetImportHistoryAsync(long? agencyId, long userId, int page = 1, int pageSize = 20)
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
                FileName = x.FileName,
                ImportTime = x.ImportTime != null ? x.ImportTime.Value.ToString("O") : DateTime.UtcNow.ToString("O"),
                TotalRecords = x.TotalRecords,
                FailedRecords = x.FailedRecords
            })
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<ImportResultDto> ImportCsvAsync(long? agencyId, long userId, IFormFile file, long? columnMapId = null)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("File is empty", nameof(file));

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Only CSV files are supported", nameof(file));

        var csvRecords = new List<Dictionary<string, string>>();
        try
        {
            using (var reader = new StreamReader(file.OpenReadStream()))
            using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
            {
                csv.Read();
                csv.ReadHeader();
                var headers = csv.HeaderRecord ?? Array.Empty<string>();

                while (csv.Read())
                {
                    var record = new Dictionary<string, string>();
                    foreach (var header in headers)
                    {
                        record[header] = csv.GetField(header) ?? "";
                    }
                    csvRecords.Add(record);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing CSV file: {FileName}", file.FileName);
            throw new InvalidOperationException("Failed to parse CSV file", ex);
        }

        int succeeded = 0, failed = 0;
        var importId = 0L;

        foreach (var record in csvRecords)
        {
            try
            {
                // Extract values from the CSV record
                var firstName = GetRecordValue(record, "FirstName", "First Name", "first name");
                var lastName = GetRecordValue(record, "LastName", "Last Name", "last name");
                var email = GetRecordValue(record, "Email", "email");
                var phone = GetRecordValue(record, "Phone", "phone");
                var company = GetRecordValue(record, "Company", "company");
                var notes = GetRecordValue(record, "Notes", "notes");
                var sourceLabel = GetRecordValue(record, "Source", "source", "Source Label");

                if (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName))
                {
                    failed++;
                    continue;
                }

                // Note: Company and SourceLabel would need to be looked up by name
                // For now, we'll import just the basic fields and leave CompanyId and SourceId as null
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
                    StatusId = 1 // Default status - adjust as needed
                };

                await _leadRepository.AddAsync(lead);
                succeeded++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to import row");
                failed++;
            }
        }

        await _context.SaveChangesAsync();

        // Create import log
        var importLog = new ImportLog
        {
            UserId = userId,
            CreatedBy = userId,
            FileName = file.FileName,
            ImportTime = DateTime.UtcNow,
            ImportType = "CSV",
            TotalRecords = csvRecords.Count,
            SuccessfulRecords = succeeded,
            FailedRecords = failed,
            Status = failed == 0 ? "Success" : (succeeded > 0 ? "Partial" : "Failed")
        };

        await _importLogRepository.AddAsync(importLog);
        await _context.SaveChangesAsync();
        importId = importLog.ImportId;

        _logger.LogInformation("Import completed: {FileName}, {Succeeded} succeeded, {Failed} failed",
            file.FileName, succeeded, failed);

        return new ImportResultDto
        {
            TotalRows = csvRecords.Count,
            Succeeded = succeeded,
            Failed = failed,
            ImportId = importId
        };
    }

    public async Task<ImportResultDto> RetryImportAsync(long? agencyId, long userId, long importId)
    {
        var importLog = await _context.ImportLogs
            .FirstOrDefaultAsync(x => x.ImportId == importId && x.UserId == userId);

        if (importLog == null)
            throw new KeyNotFoundException("Import not found");

        // For now, just return the original results
        // In a real scenario, would re-read and re-process the original file
        return new ImportResultDto
        {
            TotalRows = importLog.TotalRecords ?? 0,
            Succeeded = importLog.SuccessfulRecords ?? 0,
            Failed = importLog.FailedRecords ?? 0,
            ImportId = importId
        };
    }

    /// <summary>
    /// Helper to extract a value from CSV record, checking multiple possible column names.
    /// </summary>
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
