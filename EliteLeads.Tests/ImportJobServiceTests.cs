using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="ImportJobService"/>.
/// Uses EF InMemory + mocked IImportService.
/// </summary>
public class ImportJobServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly Mock<IImportService> _importServiceMock;
    private readonly ImportJobService _sut;

    public ImportJobServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);
        _importServiceMock = new Mock<IImportService>();
        _sut = new ImportJobService(_context, _importServiceMock.Object, NullLogger<ImportJobService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    // ── CreateImportJobAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task CreateImportJob_ValidInput_ReturnsNewId()
    {
        var id = await _sut.CreateImportJobAsync("leads.csv", "/tmp/leads.csv", 500, userId: 1, agencyId: null);

        Assert.True(id > 0);
    }

    [Fact]
    public async Task CreateImportJob_PersistsCorrectFields()
    {
        await _sut.CreateImportJobAsync("import.csv", "/tmp/import.csv", 1000, userId: 5, agencyId: 42);

        var job = await _context.ImportJobs.SingleAsync();
        Assert.Equal("import.csv", job.FileName);
        Assert.Equal("/tmp/import.csv", job.FilePath);
        Assert.Equal(1000, job.TotalRows);
        Assert.Equal(5, job.UserId);
        Assert.Equal(42, job.AgencyId);
        Assert.Equal("Queued", job.Status);
    }

    [Fact]
    public async Task CreateImportJob_WithNullAgencyId_StoredAsNull()
    {
        await _sut.CreateImportJobAsync("f.csv", "/tmp/f.csv", 10, userId: 1, agencyId: null);

        var job = await _context.ImportJobs.SingleAsync();
        Assert.Null(job.AgencyId);
    }

    [Fact]
    public async Task CreateImportJob_MultipleCalls_CreatesDistinctIds()
    {
        var id1 = await _sut.CreateImportJobAsync("a.csv", "/tmp/a.csv", 100, 1, null);
        var id2 = await _sut.CreateImportJobAsync("b.csv", "/tmp/b.csv", 200, 1, null);

        Assert.NotEqual(id1, id2);
    }

    // ── GetImportJobStatusAsync ──────────────────────────────────────────────

    [Fact]
    public async Task GetImportJobStatus_ExistingJob_ReturnsDto()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: null);

        var dto = await _sut.GetImportJobStatusAsync(jobId, userId: 1, agencyId: null);

        Assert.NotNull(dto);
        Assert.Equal(jobId, dto!.ImportJobId);
        Assert.Equal("Queued", dto.Status);
        Assert.Equal(50, dto.TotalRows);
    }

    [Fact]
    public async Task GetImportJobStatus_WrongUserId_ReturnsNull()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: null);

        var dto = await _sut.GetImportJobStatusAsync(jobId, userId: 999, agencyId: null);

        Assert.Null(dto);
    }

    [Fact]
    public async Task GetImportJobStatus_NonExistentJob_ReturnsNull()
    {
        var dto = await _sut.GetImportJobStatusAsync(jobId: 9999, userId: 1, agencyId: null);

        Assert.Null(dto);
    }

    [Fact]
    public async Task GetImportJobStatus_WrongAgencyId_ReturnsNull()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: 42);

        var dto = await _sut.GetImportJobStatusAsync(jobId, userId: 1, agencyId: 999);

        Assert.Null(dto);
    }

    // ── CancelImportJobAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task CancelImportJob_QueuedJob_ReturnsTrueAndSetsStatus()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: null);

        var cancelled = await _sut.CancelImportJobAsync(jobId, userId: 1, agencyId: null);

        Assert.True(cancelled);
        var job = await _context.ImportJobs.FindAsync(jobId);
        Assert.Equal("Cancelled", job!.Status);
    }

    [Fact]
    public async Task CancelImportJob_RunningJob_ReturnsTrueAndSetsStatus()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: null);
        // Manually set to Running
        var job = await _context.ImportJobs.FindAsync(jobId);
        job!.Status = "Running";
        await _context.SaveChangesAsync();

        var cancelled = await _sut.CancelImportJobAsync(jobId, userId: 1, agencyId: null);

        Assert.True(cancelled);
        Assert.Equal("Cancelled", (await _context.ImportJobs.FindAsync(jobId))!.Status);
    }

    [Fact]
    public async Task CancelImportJob_CompletedJob_ReturnsFalse()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: null);
        var job = await _context.ImportJobs.FindAsync(jobId);
        job!.Status = "Completed";
        await _context.SaveChangesAsync();

        var cancelled = await _sut.CancelImportJobAsync(jobId, userId: 1, agencyId: null);

        Assert.False(cancelled);
    }

    [Fact]
    public async Task CancelImportJob_NonExistentJob_ReturnsFalse()
    {
        var cancelled = await _sut.CancelImportJobAsync(jobId: 9999, userId: 1, agencyId: null);

        Assert.False(cancelled);
    }

    [Fact]
    public async Task CancelImportJob_WrongUser_ReturnsFalse()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 50, userId: 1, agencyId: null);

        var cancelled = await _sut.CancelImportJobAsync(jobId, userId: 99, agencyId: null);

        Assert.False(cancelled);
    }

    // ── GetImportJobsAsync (pagination) ──────────────────────────────────────

    [Fact]
    public async Task GetImportJobs_ReturnsJobsForUser()
    {
        await _sut.CreateImportJobAsync("a.csv", "/a", 10, userId: 1, agencyId: null);
        await _sut.CreateImportJobAsync("b.csv", "/b", 20, userId: 1, agencyId: null);
        await _sut.CreateImportJobAsync("c.csv", "/c", 30, userId: 2, agencyId: null); // different user

        var (items, total) = await _sut.GetImportJobsAsync(userId: 1, agencyId: null, page: 1, pageSize: 10);

        Assert.Equal(2, total);
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public async Task GetImportJobs_Pagination_RespectsPageSize()
    {
        for (int i = 0; i < 5; i++)
            await _sut.CreateImportJobAsync($"f{i}.csv", $"/f{i}", 10, userId: 1, agencyId: null);

        var (items, total) = await _sut.GetImportJobsAsync(userId: 1, agencyId: null, page: 1, pageSize: 3);

        Assert.Equal(5, total);
        Assert.Equal(3, items.Count);
    }

    [Fact]
    public async Task GetImportJobs_Page2_ReturnsRemainingItems()
    {
        for (int i = 0; i < 5; i++)
            await _sut.CreateImportJobAsync($"f{i}.csv", $"/f{i}", 10, userId: 1, agencyId: null);

        var (items, _) = await _sut.GetImportJobsAsync(userId: 1, agencyId: null, page: 2, pageSize: 3);

        Assert.Equal(2, items.Count);
    }

    // ── PercentComplete computed property ────────────────────────────────────

    [Fact]
    public async Task GetImportJobStatus_PercentCompleteCalculated()
    {
        var jobId = await _sut.CreateImportJobAsync("test.csv", "/tmp/test.csv", 100, userId: 1, agencyId: null);
        var job = await _context.ImportJobs.FindAsync(jobId);
        job!.ProcessedRows = 75;
        await _context.SaveChangesAsync();

        var dto = await _sut.GetImportJobStatusAsync(jobId, userId: 1, agencyId: null);

        Assert.Equal(75, dto!.PercentComplete);
    }

    // ── Constructor guards ───────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ImportJobService(null!, _importServiceMock.Object, NullLogger<ImportJobService>.Instance));
    }

    [Fact]
    public void Constructor_NullImportService_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ImportJobService(_context, null!, NullLogger<ImportJobService>.Instance));
    }
}
