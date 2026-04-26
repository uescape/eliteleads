using EliteLeads.Application.DTOs;
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="DuplicateDetectionService"/>.
/// Uses EF Core InMemory database; no external dependencies.
/// </summary>
public class DuplicateDetectionServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly DuplicateDetectionService _sut;

    public DuplicateDetectionServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);
        _sut = new DuplicateDetectionService(_context, NullLogger<DuplicateDetectionService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task SeedLeadAsync(string? email = null, string? phone = null,
        long? agencyId = null, bool isDeleted = false)
    {
        _context.Leads.Add(new Lead
        {
            OwnerId = 1,
            StatusId = 1,
            Email = email,
            Phone = phone,
            AgencyId = agencyId,
            IsDeleted = isDeleted,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync();
    }

    private static List<Dictionary<string, string>> MakeRows(params (string key, string value)[][] rows) =>
        rows.Select(r => r.ToDictionary(kv => kv.key, kv => kv.value)).ToList();

    // ── Email duplicate detection (DB match) ─────────────────────────────────

    [Fact]
    public async Task FindDuplicates_EmailMatchesExistingLead_ReportsMatch()
    {
        await SeedLeadAsync(email: "test@example.com");
        var rows = MakeRows([("Email", "test@example.com"), ("FirstName", "John")]);

        var result = await _sut.FindDuplicatesAsync(agencyId: null, userId: 1, rows);

        Assert.Equal(1, result.TotalDuplicates);
        Assert.Equal("EmailMatch", result.Matches[0].Reason);
        Assert.Equal("test@example.com", result.Matches[0].MatchedValue);
        Assert.Equal(1, result.Matches[0].IncomingRowNumber);
    }

    [Fact]
    public async Task FindDuplicates_EmailCaseInsensitive_ReportsMatch()
    {
        await SeedLeadAsync(email: "Test@Example.COM");
        var rows = MakeRows([("Email", "test@example.com")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(1, result.TotalDuplicates);
    }

    [Fact]
    public async Task FindDuplicates_EmailNoMatch_ReturnsZeroDuplicates()
    {
        await SeedLeadAsync(email: "other@example.com");
        var rows = MakeRows([("Email", "newlead@example.com")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(0, result.TotalDuplicates);
    }

    // ── Phone duplicate detection ────────────────────────────────────────────

    [Fact]
    public async Task FindDuplicates_PhoneMatchesExistingLead_ReportsMatch()
    {
        await SeedLeadAsync(phone: "+1-555-0100");
        var rows = MakeRows([("Phone", "+1-555-0100"), ("FirstName", "Jane")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(1, result.TotalDuplicates);
        Assert.Equal("PhoneMatch", result.Matches[0].Reason);
    }

    [Fact]
    public async Task FindDuplicates_PhoneDuplicateSkippedWhenEmailAlreadyFlagged()
    {
        await SeedLeadAsync(email: "a@b.com", phone: "+1-555-0100");
        // Row has both email and phone matching the same lead — should only report once
        var rows = MakeRows([("Email", "a@b.com"), ("Phone", "+1-555-0100")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        // Only email match reported (phone skipped per implementation logic)
        Assert.Equal(1, result.TotalDuplicates);
        Assert.Equal("EmailMatch", result.Matches[0].Reason);
    }

    // ── Within-CSV duplicates ────────────────────────────────────────────────

    [Fact]
    public async Task FindDuplicates_DuplicateEmailWithinCsv_ReportsSecondOccurrence()
    {
        var rows = MakeRows(
            [("Email", "dup@test.com")],
            [("Email", "dup@test.com")]   // duplicate
        );

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(1, result.TotalDuplicates);
        Assert.Equal(2, result.Matches[0].IncomingRowNumber);  // second occurrence flagged
    }

    [Fact]
    public async Task FindDuplicates_ThreeRowsSameEmail_FlagsTwoOfThem()
    {
        var rows = MakeRows(
            [("Email", "dup@test.com")],
            [("Email", "dup@test.com")],
            [("Email", "dup@test.com")]
        );

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        // First occurrence is not flagged; rows 2 and 3 are
        Assert.Equal(2, result.TotalDuplicates);
    }

    // ── Multi-tenant isolation ───────────────────────────────────────────────

    [Fact]
    public async Task FindDuplicates_AgencyScoped_DoesNotMatchOtherAgencyLeads()
    {
        await SeedLeadAsync(email: "lead@acme.com", agencyId: 999);  // different agency
        var rows = MakeRows([("Email", "lead@acme.com")]);

        var result = await _sut.FindDuplicatesAsync(agencyId: 1, userId: 1, rows);

        Assert.Equal(0, result.TotalDuplicates);
    }

    [Fact]
    public async Task FindDuplicates_AgencyScoped_MatchesSameAgencyLead()
    {
        await SeedLeadAsync(email: "lead@acme.com", agencyId: 42);
        var rows = MakeRows([("Email", "lead@acme.com")]);

        var result = await _sut.FindDuplicatesAsync(agencyId: 42, userId: 1, rows);

        Assert.Equal(1, result.TotalDuplicates);
    }

    // ── Soft-deleted leads not matched ───────────────────────────────────────

    [Fact]
    public async Task FindDuplicates_SoftDeletedLead_NotMatched()
    {
        await SeedLeadAsync(email: "deleted@example.com", isDeleted: true);
        var rows = MakeRows([("Email", "deleted@example.com")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(0, result.TotalDuplicates);
    }

    // ── Empty / null inputs ──────────────────────────────────────────────────

    [Fact]
    public async Task FindDuplicates_EmptyRowList_ReturnsZero()
    {
        var result = await _sut.FindDuplicatesAsync(null, 1, Array.Empty<Dictionary<string, string>>());

        Assert.Equal(0, result.TotalDuplicates);
        Assert.Empty(result.Matches);
    }

    [Fact]
    public async Task FindDuplicates_RowsWithNoEmailOrPhone_ReturnsZero()
    {
        await SeedLeadAsync(email: "x@x.com");
        var rows = MakeRows([("FirstName", "John"), ("LastName", "Doe")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(0, result.TotalDuplicates);
    }

    [Fact]
    public async Task FindDuplicates_SuggestedStrategyIsSkip()
    {
        await SeedLeadAsync(email: "s@s.com");
        var rows = MakeRows([("Email", "s@s.com")]);

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal("Skip", result.Matches[0].SuggestedStrategy);
    }

    // ── Batch of multiple rows ───────────────────────────────────────────────

    [Fact]
    public async Task FindDuplicates_MultipleDatabaseMatches_AllReported()
    {
        await SeedLeadAsync(email: "a@x.com");
        await SeedLeadAsync(email: "b@x.com");

        var rows = MakeRows(
            [("Email", "a@x.com")],
            [("Email", "unrelated@x.com")],
            [("Email", "b@x.com")]
        );

        var result = await _sut.FindDuplicatesAsync(null, 1, rows);

        Assert.Equal(2, result.TotalDuplicates);
        var rowNumbers = result.Matches.Select(m => m.IncomingRowNumber).OrderBy(n => n).ToList();
        Assert.Equal([1, 3], rowNumbers);
    }

    // ── Constructor guards ───────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new DuplicateDetectionService(null!, NullLogger<DuplicateDetectionService>.Instance));
    }
}
