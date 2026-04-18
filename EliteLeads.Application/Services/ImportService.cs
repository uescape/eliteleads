using CsvHelper;
using CsvHelper.Configuration;
using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EliteLeads.Application.Services;

/// <summary>
/// Service for managing CSV import operations, column mapping, and import history.
/// Supports retrying failed imports and tracking detailed import metrics.
/// </summary>
public class ImportService : IImportService
{
    private readonly EliteLeadsDbContext _context;
    private readonly IUserService _userService;
    private readonly ISourceMappingService _sourceMappingService;
    private readonly ILogger<ImportService> _logger;

    // CSV storage directory (relative to app data folder)
    private readonly string _csvStoragePath;

    // Security constants for file validation
    private const int MaxCsvFileSizeMb = 50;
    private const int MaxCsvFileSizeBytes = MaxCsvFileSizeMb * 1024 * 1024;
    private const int CsvFileRetentionDays = 30;
    private const int MaxRowsPerImport = 10_000;

    // CSV Storage
    private const string CsvStorageSubdir = "imports";
    private const string CsvFileTimestampFormat = "yyyyMMddHHmmss";
    private const string CsvFileExtension = "csv";

    // Field Truncation Limits
    private const int MaxFirstNameLength = 100;
    private const int MaxLastNameLength = 100;
    private const int MaxPhoneLength = 20;
    private const int MaxEmailLength = 255;
    private const int MaxCompanyLength = 255;
    private const int MaxNotesLength = 1000;

    // CSV Parsing Defaults
    private const string DefaultColumnPrefix = "Column";

    // Validation Regex
    private const string EmailRegexPattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";

    public ImportService(
        EliteLeadsDbContext context,
        IUserService userService,
        ISourceMappingService sourceMappingService,
        ILogger<ImportService> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _sourceMappingService = sourceMappingService ?? throw new ArgumentNullException(nameof(sourceMappingService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Set CSV storage path
        var dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", CsvStorageSubdir);
        _csvStoragePath = dataDir;

        // Ensure directory exists
        if (!Directory.Exists(_csvStoragePath))
        {
            Directory.CreateDirectory(_csvStoragePath);
        }
    }

    /// <summary>
    /// Cleans up CSV files older than the retention period to prevent disk bloat.
    /// </summary>
    private async Task CleanupOldCsvFilesAsync()
    {
        try
        {
            var csvDir = new DirectoryInfo(_csvStoragePath);
            if (!csvDir.Exists) return;

            var cutoffDate = DateTime.UtcNow.AddDays(-CsvFileRetentionDays);
            var deletedCount = 0;

            foreach (var file in csvDir.GetFiles("*.csv"))
            {
                if (file.LastWriteTimeUtc < cutoffDate)
                {
                    try
                    {
                        file.Delete();
                        deletedCount++;
                        _logger.LogInformation($"Deleted expired CSV file: {file.Name}");
                    }
                    catch (IOException ex)
                    {
                        _logger.LogWarning($"Failed to delete CSV file {file.Name}: {ex.Message}");
                    }
                }
            }

            if (deletedCount > 0)
            {
                _logger.LogInformation("Cleanup completed: Deleted {Count} expired CSV files", deletedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during CSV cleanup");
            // Don't throw - cleanup failure should not block imports
        }
    }

    /// <summary>
    /// Retrieves the import history for the specified user with pagination.
    /// </summary>
    public async Task<PagedResult<ImportLogDto>> GetImportHistoryAsync(long userId, int page, int pageSize)
    {
        _logger.LogInformation("Retrieving import history for UserId={UserId}, Page={Page}, PageSize={PageSize}", userId, page, pageSize);

        try
        {
            // Query import logs for the user
            var query = _context.ImportLogs
                .Where(i => i.UserId == userId && i.IsDeleted != true)
                .OrderByDescending(i => i.ImportTime)
                .AsNoTracking();

            var totalCount = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(i => new ImportLogDto
                {
                    ImportId = i.ImportId,
                    FileName = i.FileName ?? "Unknown",
                    ImportTime = i.ImportTime ?? DateTime.UtcNow,
                    TotalRecords = i.TotalRecords ?? 0,
                    FailedRecords = i.FailedRecords ?? 0
                })
                .ToListAsync();

            var result = new PagedResult<ImportLogDto>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };

            _logger.LogInformation("Import history retrieved: Count={Count}, Total={Total}", items.Count, totalCount);
            return result;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Invalid operation retrieving import history for UserId={UserId}", userId);
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error retrieving import history for UserId={UserId}", userId);
            throw new InvalidOperationException("Failed to retrieve import history.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error retrieving import history for UserId={UserId}", userId);
            throw;
        }
    }

    /// <summary>
    /// Imports leads from a CSV file with optional column mapping.
    /// </summary>
    public async Task<ImportResultDto> ImportCsvAsync(long userId, IFormFile file, long? columnMapId)
    {
        if (file == null || file.Length == 0)
        {
            _logger.LogWarning("Invalid file provided for ImportCsvAsync: UserId={UserId}", userId);
            throw new ArgumentException("File cannot be null or empty.");
        }

        // Validate file size
        if (file.Length > MaxCsvFileSizeBytes)
        {
            _logger.LogWarning("File size exceeds limit: UserId={UserId}, FileName={FileName}, Size={Size}",
                userId, file.FileName, file.Length);
            throw new ArgumentException($"File size exceeds {MaxCsvFileSizeMb}MB limit.", nameof(file));
        }

        // Validate file type
        var allowedMimeTypes = new[] { "text/csv", "application/vnd.ms-excel", "text/plain" };
        if (!allowedMimeTypes.Contains(file.ContentType))
        {
            _logger.LogWarning("Invalid file type: UserId={UserId}, FileName={FileName}, ContentType={ContentType}",
                userId, file.FileName, file.ContentType);
            throw new ArgumentException($"Invalid file type. Allowed types: {string.Join(", ", allowedMimeTypes)}", nameof(file));
        }

        _logger.LogInformation("Starting CSV import: UserId={UserId}, FileName={FileName}, ColumnMapId={ColumnMapId}",
            userId, file.FileName, columnMapId);

        // Cleanup old CSV files before processing
        await CleanupOldCsvFilesAsync();

        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // Get user to verify exists and get agency ID
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                _logger.LogWarning("User not found for import: UserId={UserId}", userId);
                throw new KeyNotFoundException("User not found.");
            }

            var agencyId = user.AgencyId;

            // Load column mapping if provided
            var columnMapping = await LoadColumnMappingAsync(columnMapId, agencyId);

            // Parse CSV file
            var csvData = await ParseCsvFileAsync(file);

            // Validate row count
            if (csvData.Count > MaxRowsPerImport)
            {
                _logger.LogWarning("CSV exceeds row limit: UserId={UserId}, FileName={FileName}, RowCount={RowCount}, MaxRows={MaxRows}",
                    userId, file.FileName, csvData.Count, MaxRowsPerImport);
                throw new ArgumentException($"CSV exceeds {MaxRowsPerImport} rows. Current: {csvData.Count} rows.", nameof(file));
            }

            // Process lead records
            var (successCount, failedCount) = await ProcessLeadsAsync(csvData, columnMapping, userId, agencyId);

            // Create import log entry
            var importLog = new ImportLog
            {
                UserId = userId,
                AgencyId = agencyId,
                FileName = file.FileName,
                ImportTime = DateTime.UtcNow,
                ImportType = "CSV",
                TotalRecords = csvData.Count,
                SuccessfulRecords = successCount,
                FailedRecords = failedCount,
                ColumnMapId = columnMapId,
                FilePath = await SaveCsvFileAsync(file, userId),
                IsDeleted = false,
                Status = failedCount == 0 ? "Success" : "PartialSuccess"
            };

            await _context.ImportLogs.AddAsync(importLog);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            _logger.LogInformation("CSV import completed: ImportId={ImportId}, Success={Success}, Failed={Failed}",
                importLog.ImportId, successCount, failedCount);

            return new ImportResultDto
            {
                TotalRows = csvData.Count,
                Succeeded = successCount,
                Failed = failedCount,
                ImportId = importLog.ImportId
            };
        }
        catch (ArgumentException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning(ex, "Validation error during CSV import: UserId={UserId}, FileName={FileName}",
                userId, file.FileName);
            throw;
        }
        catch (KeyNotFoundException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning(ex, "Resource not found during CSV import: UserId={UserId}", userId);
            throw;
        }
        catch (IOException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "File I/O error during CSV import: UserId={UserId}, FileName={FileName}",
                userId, file.FileName);
            throw new InvalidOperationException("Failed to process file due to I/O error.", ex);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Database error during CSV import: UserId={UserId}, FileName={FileName}",
                userId, file.FileName);
            throw new InvalidOperationException("Failed to save imported leads to database.", ex);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Unexpected error during CSV import: UserId={UserId}, FileName={FileName}",
                userId, file.FileName);
            throw;
        }
    }

    /// <summary>
    /// Retries a previously failed import using the original file.
    /// </summary>
    public async Task<ImportResultDto> RetryImportAsync(long userId, long importId)
    {
        _logger.LogInformation("Retrying import: UserId={UserId}, ImportId={ImportId}", userId, importId);

        using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            // Load original import log
            var originalImport = await _context.ImportLogs
                .FirstOrDefaultAsync(i => i.ImportId == importId && i.IsDeleted != true);

            if (originalImport == null)
            {
                _logger.LogWarning("Import not found for retry: ImportId={ImportId}", importId);
                throw new KeyNotFoundException("Import not found.");
            }

            // Verify ownership
            if (originalImport.UserId != userId)
            {
                _logger.LogWarning("User not authorized to retry import: UserId={UserId}, ImportId={ImportId}",
                    userId, importId);
                throw new UnauthorizedAccessException("User is not authorized to retry this import.");
            }

            // Read CSV file from storage
            if (string.IsNullOrWhiteSpace(originalImport.FilePath) || !File.Exists(originalImport.FilePath))
            {
                _logger.LogWarning("Original CSV file not found for retry: FilePath={FilePath}, ImportId={ImportId}",
                    originalImport.FilePath, importId);
                throw new FileNotFoundException("Original CSV file not found.");
            }

            // Load column mapping
            var columnMapping = await LoadColumnMappingAsync(originalImport.ColumnMapId, originalImport.AgencyId);

            // Parse CSV from stored file
            var csvData = await ParseCsvFileFromPathAsync(originalImport.FilePath);

            // Process lead records
            var (successCount, failedCount) = await ProcessLeadsAsync(
                csvData, columnMapping, userId, originalImport.AgencyId);

            // Create new import log entry for the retry
            var retryImport = new ImportLog
            {
                UserId = userId,
                AgencyId = originalImport.AgencyId,
                FileName = $"{originalImport.FileName} (Retry)",
                ImportTime = DateTime.UtcNow,
                ImportType = "CSV",
                TotalRecords = csvData.Count,
                SuccessfulRecords = successCount,
                FailedRecords = failedCount,
                ColumnMapId = originalImport.ColumnMapId,
                FilePath = originalImport.FilePath,
                IsDeleted = false,
                Status = failedCount == 0 ? "Success" : "PartialSuccess"
            };

            await _context.ImportLogs.AddAsync(retryImport);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            _logger.LogInformation("Import retry completed: OriginalImportId={OriginalId}, RetryImportId={RetryId}, Success={Success}, Failed={Failed}",
                importId, retryImport.ImportId, successCount, failedCount);

            return new ImportResultDto
            {
                TotalRows = csvData.Count,
                Succeeded = successCount,
                Failed = failedCount,
                ImportId = retryImport.ImportId
            };
        }
        catch (KeyNotFoundException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning(ex, "Resource not found during retry import: UserId={UserId}, ImportId={ImportId}",
                userId, importId);
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning(ex, "Unauthorized retry attempt: UserId={UserId}, ImportId={ImportId}",
                userId, importId);
            throw;
        }
        catch (FileNotFoundException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogWarning(ex, "CSV file not found for retry: ImportId={ImportId}", importId);
            throw;
        }
        catch (IOException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "File I/O error during retry import: ImportId={ImportId}", importId);
            throw new InvalidOperationException("Failed to read CSV file.", ex);
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Database error during retry import: ImportId={ImportId}", importId);
            throw new InvalidOperationException("Failed to save retried leads to database.", ex);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Unexpected error during retry import: UserId={UserId}, ImportId={ImportId}",
                userId, importId);
            throw;
        }
    }

    /// <summary>
    /// Loads column mapping from SourceMapping if available.
    /// </summary>
    private async Task<Dictionary<string, string>?> LoadColumnMappingAsync(long? columnMapId, long? agencyId)
    {
        if (!columnMapId.HasValue || columnMapId.Value <= 0)
        {
            return null;
        }

        try
        {
            var mapping = await _context.SourceMappings
                .FirstOrDefaultAsync(m => m.MappingId == columnMapId.Value &&
                    m.MappingType == "CsvProfile" &&
                    m.IsDeleted != true &&
                    (!agencyId.HasValue || m.AgencyId == agencyId));

            if (mapping == null)
            {
                _logger.LogWarning("Column mapping not found: MappingId={MappingId}", columnMapId);
                return null;
            }

            var columnMap = JsonSerializer.Deserialize<Dictionary<string, string>>(mapping.ConfigJson)
                ?? new Dictionary<string, string>();

            _logger.LogInformation("Column mapping loaded: MappingId={MappingId}, MappingCount={Count}",
                columnMapId, columnMap.Count);

            return columnMap;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Invalid JSON in column mapping: MappingId={MappingId}", columnMapId);
            return null;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error loading column mapping: MappingId={MappingId}", columnMapId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error loading column mapping: MappingId={MappingId}", columnMapId);
            return null;
        }
    }

    /// <summary>
    /// Parses CSV file and returns list of dictionaries (column name -> value).
    /// </summary>
    private async Task<List<Dictionary<string, object>>> ParseCsvFileAsync(IFormFile file)
    {
        var result = new List<Dictionary<string, object>>();

        try
        {
            using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            // Read header
            await csv.ReadAsync();
            var headers = csv.HeaderRecord ?? Array.Empty<string>();

            if (headers.Length == 0)
            {
                _logger.LogWarning("CSV file has no headers: FileName={FileName}", file.FileName);
                throw new ArgumentException("CSV file must contain headers.");
            }

            // Read data rows
            while (await csv.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < headers.Length; i++)
                {
                    var header = headers[i]?.Trim() ?? $"{DefaultColumnPrefix}{i}";
                    var value = csv.GetField(i) ?? string.Empty;
                    row[header] = value;
                }

                // Skip empty rows
                if (row.Values.Any(v => !string.IsNullOrWhiteSpace(v.ToString())))
                {
                    result.Add(row);
                }
            }

            _logger.LogInformation("CSV parsed successfully: FileName={FileName}, RowCount={RowCount}",
                file.FileName, result.Count);

            return result;
        }
        catch (CsvHelperException ex)
        {
            _logger.LogWarning(ex, "CSV parsing error: FileName={FileName}, Row={Row}",
                file.FileName, ex.Context?.Row ?? -1);
            throw new ArgumentException($"Invalid CSV format at row {ex.Context?.Row}: {ex.Message}", nameof(file), ex);
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "File I/O error while parsing CSV: FileName={FileName}", file.FileName);
            throw new InvalidOperationException("Failed to read file.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error parsing CSV file: FileName={FileName}", file.FileName);
            throw new ArgumentException("Failed to parse CSV file.", ex);
        }
    }

    /// <summary>
    /// Parses CSV file from file path (for retry operations).
    /// </summary>
    private async Task<List<Dictionary<string, object>>> ParseCsvFileFromPathAsync(string filePath)
    {
        var result = new List<Dictionary<string, object>>();

        try
        {
            using var reader = new StreamReader(filePath);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            // Read header
            await csv.ReadAsync();
            var headers = csv.HeaderRecord ?? Array.Empty<string>();

            if (headers.Length == 0)
            {
                _logger.LogWarning("CSV file has no headers: FilePath={FilePath}", filePath);
                throw new ArgumentException("CSV file must contain headers.");
            }

            // Read data rows
            while (await csv.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < headers.Length; i++)
                {
                    var header = headers[i]?.Trim() ?? $"{DefaultColumnPrefix}{i}";
                    var value = csv.GetField(i) ?? string.Empty;
                    row[header] = value;
                }

                // Skip empty rows
                if (row.Values.Any(v => !string.IsNullOrWhiteSpace(v.ToString())))
                {
                    result.Add(row);
                }
            }

            _logger.LogInformation("CSV parsed from file: FilePath={FilePath}, RowCount={RowCount}",
                filePath, result.Count);

            return result;
        }
        catch (FileNotFoundException ex)
        {
            _logger.LogWarning(ex, "CSV file not found: FilePath={FilePath}", filePath);
            throw new InvalidOperationException("CSV file not found.", ex);
        }
        catch (CsvHelperException ex)
        {
            _logger.LogWarning(ex, "CSV parsing error in file: FilePath={FilePath}, Row={Row}",
                filePath, ex.Context?.Row ?? -1);
            throw new ArgumentException($"Invalid CSV format at row {ex.Context?.Row}: {ex.Message}", nameof(filePath), ex);
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "File I/O error while reading CSV: FilePath={FilePath}", filePath);
            throw new InvalidOperationException("Failed to read file.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error parsing CSV from file: FilePath={FilePath}", filePath);
            throw new ArgumentException("Failed to parse CSV file.", ex);
        }
    }

    /// <summary>
    /// Processes lead records and inserts them into the database with optimized batching.
    /// Pre-loads all unique companies once to avoid N+1 queries, then batches all SaveChangesAsync calls.
    /// Returns (successCount, failedCount).
    /// </summary>
    private async Task<(int SuccessCount, int FailedCount)> ProcessLeadsAsync(
        List<Dictionary<string, object>> csvData,
        Dictionary<string, string>? columnMapping,
        long userId,
        long? agencyId)
    {
        int successCount = 0;
        int failedCount = 0;

        // Get or create default LeadSource
        var defaultSource = await _context.LeadSources
            .FirstOrDefaultAsync(s => s.SourceName == "CSV Import")
            ?? new LeadSource
            {
                SourceName = "CSV Import",
                CreatedAt = DateTime.UtcNow
            };

        if (defaultSource.SourceId == 0)
        {
            await _context.LeadSources.AddAsync(defaultSource);
            await _context.SaveChangesAsync();
        }

        // Pre-load all unique companies to avoid N+1 queries
        var uniqueCompanyNames = new HashSet<string>();
        foreach (var row in csvData)
        {
            var (_, _, _, _, company, _, _) = MapCsvRowToLeadFields(row, columnMapping);
            if (!string.IsNullOrWhiteSpace(company))
            {
                var truncatedCompany = TruncateField(company, MaxCompanyLength);
                if (!string.IsNullOrEmpty(truncatedCompany))
                {
                    uniqueCompanyNames.Add(truncatedCompany);
                }
            }
        }

        var companyLookup = new Dictionary<string, long>();
        if (uniqueCompanyNames.Any())
        {
            var existingCompanies = await _context.Companies
                .Where(c => uniqueCompanyNames.Contains(c.CompanyName) && c.IsDeleted != true)
                .AsNoTracking()
                .ToListAsync();

            foreach (var company in existingCompanies)
            {
                companyLookup[company.CompanyName] = company.CompanyId;
            }
        }

        var leadsToInsert = new List<Lead>();
        var companiesToCreate = new Dictionary<string, Company>();

        foreach (var row in csvData)
        {
            try
            {
                // Map CSV columns to lead fields
                var (firstName, lastName, phone, email, company, notes, sourceLabel) =
                    MapCsvRowToLeadFields(row, columnMapping);

                // Validate required fields
                if (!ValidateLeadData(firstName, lastName, email, phone))
                {
                    _logger.LogWarning("Invalid lead data (missing required fields): Row={Row}",
                        string.Join(", ", row.Keys));
                    failedCount++;
                    continue;
                }

                // Validate email format
                if (!string.IsNullOrWhiteSpace(email) && !IsValidEmail(email))
                {
                    _logger.LogWarning("Invalid email format: Email={Email}", email);
                    failedCount++;
                    continue;
                }

                // Truncate long fields
                firstName = TruncateField(firstName, MaxFirstNameLength);
                lastName = TruncateField(lastName, MaxLastNameLength);
                phone = TruncateField(phone, MaxPhoneLength);
                email = TruncateField(email, MaxEmailLength);
                company = TruncateField(company, MaxCompanyLength);
                notes = TruncateField(notes, MaxNotesLength);

                // Create lead entity
                var lead = new Lead
                {
                    UserId = userId,
                    AgencyId = agencyId,
                    FirstName = firstName,
                    LastName = lastName,
                    Phone = phone,
                    Email = email,
                    SourceId = defaultSource.SourceId,
                    Notes = notes,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                // Handle company reference if provided
                if (!string.IsNullOrWhiteSpace(company))
                {
                    if (companyLookup.TryGetValue(company, out var companyId))
                    {
                        // Company already exists, use its ID
                        lead.CompanyId = companyId;
                    }
                    else if (companiesToCreate.TryGetValue(company, out var newCompany))
                    {
                        // Company is queued for creation, use its reference
                        lead.CompanyId = newCompany.CompanyId;
                    }
                    else
                    {
                        // Create new company
                        var createdCompany = new Company
                        {
                            CompanyName = company,
                            AgencyId = agencyId,
                            CreatedAt = DateTime.UtcNow,
                            IsDeleted = false
                        };
                        companiesToCreate[company] = createdCompany;
                        lead.CompanyId = createdCompany.CompanyId; // Will be assigned after SaveChanges
                    }
                }

                leadsToInsert.Add(lead);
                successCount++;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error processing lead row: Row={Row}",
                    string.Join(", ", row.Values.Take(3)));
                failedCount++;
            }
        }

        // Batch insert new companies first
        if (companiesToCreate.Any())
        {
            _context.Companies.AddRange(companiesToCreate.Values);
            await _context.SaveChangesAsync();

            _logger.LogDebug("Batch created {Count} new companies", companiesToCreate.Count);
        }

        // Batch insert all leads at once
        if (leadsToInsert.Any())
        {
            _context.Leads.AddRange(leadsToInsert);
            await _context.SaveChangesAsync();

            _logger.LogDebug("Batch imported {Count} leads", leadsToInsert.Count);
        }

        return (successCount, failedCount);
    }

    /// <summary>
    /// Maps CSV row to lead fields using the provided column mapping or auto-detection.
    /// </summary>
    private (string? FirstName, string? LastName, string? Phone, string? Email, string? Company, string? Notes, string? SourceLabel)
        MapCsvRowToLeadFields(
            Dictionary<string, object> row,
            Dictionary<string, string>? columnMapping)
    {
        string? firstName = null;
        string? lastName = null;
        string? phone = null;
        string? email = null;
        string? company = null;
        string? notes = null;
        string? sourceLabel = null;

        if (columnMapping != null && columnMapping.Count > 0)
        {
            // Use provided mapping
            foreach (var (leadField, csvColumn) in columnMapping)
            {
                // Find matching column (case-insensitive)
                var matchingKey = row.Keys.FirstOrDefault(k =>
                    k.Equals(csvColumn, StringComparison.OrdinalIgnoreCase));

                if (matchingKey != null)
                {
                    var value = row[matchingKey]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        switch (leadField.ToLower())
                        {
                            case "firstname": firstName = value; break;
                            case "lastname": lastName = value; break;
                            case "phone": phone = value; break;
                            case "email": email = value; break;
                            case "company": company = value; break;
                            case "notes": notes = value; break;
                            case "sourcelabel": sourceLabel = value; break;
                        }
                    }
                }
            }
        }
        else
        {
            // Auto-detect columns
            DetectAndMapColumns(row, ref firstName, ref lastName, ref phone, ref email, ref company, ref notes, ref sourceLabel);
        }

        return (firstName, lastName, phone, email, company, notes, sourceLabel);
    }

    /// <summary>
    /// Auto-detects CSV columns and maps them to lead fields.
    /// </summary>
    private void DetectAndMapColumns(
        Dictionary<string, object> row,
        ref string? firstName,
        ref string? lastName,
        ref string? phone,
        ref string? email,
        ref string? company,
        ref string? notes,
        ref string? sourceLabel)
    {
        foreach (var (key, value) in row)
        {
            var normalizedKey = key.ToLower().Replace(" ", "").Replace("_", "");
            var stringValue = value?.ToString()?.Trim();

            if (string.IsNullOrWhiteSpace(stringValue))
                continue;

            if (normalizedKey.Contains("firstname") || normalizedKey == "first")
                firstName = stringValue;
            else if (normalizedKey.Contains("lastname") || normalizedKey == "last")
                lastName = stringValue;
            else if (normalizedKey.Contains("phone") || normalizedKey.Contains("mobile") || normalizedKey.Contains("tel"))
                phone = stringValue;
            else if (normalizedKey.Contains("email") || normalizedKey.Contains("mail"))
                email = stringValue;
            else if (normalizedKey.Contains("company") || normalizedKey.Contains("organization") || normalizedKey.Contains("org"))
                company = stringValue;
            else if (normalizedKey.Contains("notes") || normalizedKey.Contains("comment") || normalizedKey.Contains("description"))
                notes = stringValue;
            else if (normalizedKey.Contains("source") || normalizedKey.Contains("label"))
                sourceLabel = stringValue;
        }
    }

    /// <summary>
    /// Validates that a lead has at least one of the required fields.
    /// </summary>
    private bool ValidateLeadData(string? firstName, string? lastName, string? email, string? phone)
    {
        return !string.IsNullOrWhiteSpace(firstName) ||
               !string.IsNullOrWhiteSpace(lastName) ||
               !string.IsNullOrWhiteSpace(email) ||
               !string.IsNullOrWhiteSpace(phone);
    }

    /// <summary>
    /// Validates email format using regex and length constraints.
    /// </summary>
    private bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return true; // Email is optional

        try
        {
            var regex = new Regex(EmailRegexPattern);
            return regex.IsMatch(email) && email.Length <= MaxEmailLength;
        }
        catch (RegexMatchTimeoutException ex)
        {
            _logger.LogWarning("Email validation regex timeout: {Message}", ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Email validation error: {Message}", ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Truncates a field to the specified maximum length.
    /// </summary>
    private string? TruncateField(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.Length > maxLength ? value.Substring(0, maxLength) : value;
    }

    /// <summary>
    /// Saves CSV file to disk for future retry operations.
    /// </summary>
    private async Task<string> SaveCsvFileAsync(IFormFile file, long userId)
    {
        try
        {
            // Create unique filename
            var filename = $"{userId}_{DateTime.UtcNow.ToString(CsvFileTimestampFormat)}_{Guid.NewGuid():N}.{CsvFileExtension}";
            var filePath = Path.Combine(_csvStoragePath, filename);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            _logger.LogInformation("CSV file saved: FilePath={FilePath}", filePath);
            return filePath;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Access denied saving CSV file: FilePath={FilePath}", _csvStoragePath);
            throw new InvalidOperationException("Permission denied saving file to storage directory.", ex);
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "I/O error saving CSV file: FileName={FileName}", file.FileName);
            throw new InvalidOperationException("Failed to save CSV file due to I/O error.", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error saving CSV file: FileName={FileName}", file.FileName);
            throw;
        }
    }
}
