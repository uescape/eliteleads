using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="ApiKeyAuditService"/>.
/// Uses EF Core InMemory provider — no real database required.
/// </summary>
public class ApiKeyAuditServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly ApiKeyAuditService _sut;

    public ApiKeyAuditServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);
        _sut = new ApiKeyAuditService(_context, NullLogger<ApiKeyAuditService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    // ── RecordAsync happy-path ───────────────────────────────────────────────

    [Fact]
    public async Task RecordAsync_ValidInput_PersistsAuditRecord()
    {
        await _sut.RecordAsync(apiKeyId: 1, endpoint: "POST /api/inbound/leads",
            statusCode: 201, responseTimeMs: 45, ipAddress: "192.168.1.1");

        var record = await _context.ApiKeyAudits.SingleAsync();
        Assert.Equal(1, record.ApiKeyId);
        Assert.Equal("POST /api/inbound/leads", record.Endpoint);
        Assert.Equal(201, record.StatusCode);
        Assert.Equal(45, record.ResponseTimeMs);
        Assert.Equal("192.168.1.1", record.IpAddress);
    }

    [Fact]
    public async Task RecordAsync_SetsRequestTimestamp()
    {
        var before = DateTime.UtcNow;
        await _sut.RecordAsync(apiKeyId: 1, endpoint: "GET /api/inbound/leads/1",
            statusCode: 200, responseTimeMs: 10, ipAddress: null);
        var after = DateTime.UtcNow;

        var record = await _context.ApiKeyAudits.SingleAsync();
        Assert.InRange(record.RequestTimestamp, before, after);
    }

    [Fact]
    public async Task RecordAsync_WithNullIpAddress_StillPersists()
    {
        await _sut.RecordAsync(apiKeyId: 2, endpoint: "POST /api/inbound/leads",
            statusCode: 400, responseTimeMs: 5, ipAddress: null);

        var record = await _context.ApiKeyAudits.SingleAsync();
        Assert.Null(record.IpAddress);
        Assert.Equal(400, record.StatusCode);
    }

    [Fact]
    public async Task RecordAsync_MultipleCalls_CreatesMultipleRecords()
    {
        await _sut.RecordAsync(1, "POST /api/inbound/leads", 201, 30, "10.0.0.1");
        await _sut.RecordAsync(1, "POST /api/inbound/leads", 429, 5, "10.0.0.1");
        await _sut.RecordAsync(2, "GET /api/inbound/leads/99", 404, 8, "10.0.0.2");

        var count = await _context.ApiKeyAudits.CountAsync();
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task RecordAsync_StoredCorrectStatusCodes()
    {
        int[] codes = [200, 201, 400, 401, 404, 429, 500];
        foreach (var code in codes)
            await _sut.RecordAsync(1, "/test", code, 1, null);

        var stored = await _context.ApiKeyAudits.Select(a => a.StatusCode).ToListAsync();
        Assert.Equal(codes.OrderBy(x => x), stored.OrderBy(x => x));
    }

    [Fact]
    public async Task RecordAsync_LargeResponseTime_Stored()
    {
        await _sut.RecordAsync(1, "/slow", 200, 29_000, "1.1.1.1");

        var record = await _context.ApiKeyAudits.SingleAsync();
        Assert.Equal(29_000, record.ResponseTimeMs);
    }

    [Fact]
    public async Task RecordAsync_LongEndpointPath_Stored()
    {
        var endpoint = "POST /api/inbound/leads/with/very/long/path/that/is/valid";
        await _sut.RecordAsync(1, endpoint, 201, 20, null);

        var record = await _context.ApiKeyAudits.SingleAsync();
        Assert.Equal(endpoint, record.Endpoint);
    }

    // ── Error resilience ─────────────────────────────────────────────────────

    [Fact]
    public async Task RecordAsync_DoesNotThrowOnException()
    {
        // Dispose the context so SaveChanges will throw — service must swallow it
        _context.Dispose();
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase("disposed-test")
            .Options;
        var disposedContext = new EliteLeadsDbContext(options);
        disposedContext.Dispose();

        var auditService = new ApiKeyAuditService(disposedContext, NullLogger<ApiKeyAuditService>.Instance);

        // Must not throw
        var exception = await Record.ExceptionAsync(() =>
            auditService.RecordAsync(1, "/test", 200, 10, null));

        Assert.Null(exception);
    }

    // ── Constructor guards ───────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApiKeyAuditService(null!, NullLogger<ApiKeyAuditService>.Instance));
    }

    [Fact]
    public void Constructor_NullLogger_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new ApiKeyAuditService(_context, null!));
    }
}
