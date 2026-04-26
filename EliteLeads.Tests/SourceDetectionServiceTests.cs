using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Enums;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="SourceDetectionService"/> detection logic.
///
/// Strategy: the service evaluates <see cref="SourceDetectionRule"/> records loaded
/// from the database (cache is always bypassed by returning null from the mock).
/// Because the InMemory FK enforcement requires a parent <see cref="SourceMapping"/>
/// row for each rule, we seed a mapping row before adding rules.
/// </summary>
public class SourceDetectionServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly Mock<ICacheService> _cacheMock;
    private readonly SourceDetectionService _sut;

    // Seeded mapping IDs used across tests. Each gets its own SourceMapping row.
    private static readonly long AgencyNullMapping1 = 1;
    private static readonly long AgencyNullMapping2 = 2;
    private static readonly long AgencyNullMapping3 = 3;
    private static readonly long AgencyNullMapping4 = 4;
    private static readonly long AgencyNullMapping5 = 5;
    private static readonly long AgencyNullMapping10 = 10;
    private static readonly long AgencyNullMapping20 = 20;
    private static readonly long Agency42Mapping5 = 55;  // unique ID for agency 42

    public SourceDetectionServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);

        // Pre-seed all SourceMapping parent rows used by the tests.
        SeedMappingsSync();

        _cacheMock = new Mock<ICacheService>();
        // Always cache-miss → forces database load
        _cacheMock
            .Setup(c => c.GetAsync<List<SourceDetectionRule>>(It.IsAny<string>()))
            .ReturnsAsync((List<SourceDetectionRule>?)null);
        _cacheMock
            .Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<List<SourceDetectionRule>>(), It.IsAny<TimeSpan>()))
            .Returns(Task.CompletedTask);
        _cacheMock
            .Setup(c => c.DeleteAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        _sut = new SourceDetectionService(_context, _cacheMock.Object, NullLogger<SourceDetectionService>.Instance);
    }

    private void SeedMappingsSync()
    {
        // All SourceMapping rows are seeded up-front so FK constraints are satisfied.
        // UserId=1 is used as a placeholder; it doesn't trigger FK enforcement in InMemory.
        long[] ids = [1, 2, 3, 4, 5, 10, 20, 55, 999];
        foreach (var id in ids)
        {
            _context.SourceMappings.Add(new SourceMapping
            {
                MappingId = id,
                AgencyId = id == 55 ? 42L : null,
                UserId = 1,
                MappingType = "API",
                Name = $"Mapping-{id}",
                ConfigJson = "{}",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    // ── Helper ───────────────────────────────────────────────────────────────

    private async Task<SourceDetectionRule> AddRuleAsync(
        long mappingId,
        string fieldName,
        DetectionOperator op,
        string value,
        int priority = 10,
        long? agencyId = null,
        bool isActive = true)
    {
        var rule = new SourceDetectionRule
        {
            MappingId = mappingId,
            AgencyId = agencyId,
            RuleType = DetectionRuleType.FieldMatch,
            FieldName = fieldName,
            Operator = op,
            Value = value,
            Priority = priority,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.SourceDetectionRules.Add(rule);
        await _context.SaveChangesAsync();
        return rule;
    }

    // ── Equals operator ──────────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_EqualsMatch_ReturnsConfidence1()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.Equals, value: "test@example.com", priority: 10);

        var fields = new Dictionary<string, string?> { ["Email"] = "test@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(AgencyNullMapping1, result.MappingId);
        Assert.Equal(1.0, result.Confidence);
    }

    [Fact]
    public async Task DetectSource_EqualsMatchCaseInsensitive_ReturnsConfidence1()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.Equals, value: "TEST@EXAMPLE.COM");

        var fields = new Dictionary<string, string?> { ["Email"] = "test@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(1.0, result.Confidence);
    }

    [Fact]
    public async Task DetectSource_EqualsNoMatch_ReturnsZeroConfidence()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.Equals, value: "other@example.com");

        var fields = new Dictionary<string, string?> { ["Email"] = "test@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(0, result.Confidence);
        Assert.Null(result.MappingId);
    }

    // ── Contains operator ────────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_ContainsMatch_ReturnsConfidence0Point9()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping2, fieldName: "Email",
            op: DetectionOperator.Contains, value: "@acme");

        var fields = new Dictionary<string, string?> { ["Email"] = "john@acme.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(AgencyNullMapping2, result.MappingId);
        Assert.Equal(0.9, result.Confidence);
    }

    // ── StartsWith operator ──────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_StartsWithMatch_ReturnsConfidence0Point85()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping3, fieldName: "Phone",
            op: DetectionOperator.StartsWith, value: "+1-800");

        var fields = new Dictionary<string, string?> { ["Phone"] = "+1-800-555-1234" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(AgencyNullMapping3, result.MappingId);
        Assert.Equal(0.85, result.Confidence);
    }

    // ── RegexMatch operator ──────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_RegexMatch_ReturnsConfidence1()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping4, fieldName: "Email",
            op: DetectionOperator.RegexMatch, value: @"@salesforce\.com$");

        var fields = new Dictionary<string, string?> { ["Email"] = "user@salesforce.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(AgencyNullMapping4, result.MappingId);
        Assert.Equal(1.0, result.Confidence);
    }

    [Fact]
    public async Task DetectSource_InvalidRegex_ReturnsZeroConfidence()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.RegexMatch, value: "[invalid(regex");

        var fields = new Dictionary<string, string?> { ["Email"] = "test@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(0, result.Confidence);
    }

    // ── Priority ordering ────────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_MultipleRules_LowerPriorityNumberWins()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping10, fieldName: "Email",
            op: DetectionOperator.Equals, value: "user@example.com", priority: 5);
        await AddRuleAsync(mappingId: AgencyNullMapping20, fieldName: "Email",
            op: DetectionOperator.Equals, value: "user@example.com", priority: 1);  // evaluated first

        var fields = new Dictionary<string, string?> { ["Email"] = "user@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        // Priority 1 is evaluated first and short-circuits at confidence=1
        Assert.Equal(AgencyNullMapping20, result.MappingId);
    }

    // ── Multi-tenant isolation ───────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_AgencyScoped_DoesNotMatchOtherAgencyRules()
    {
        // Mapping 999 is seeded for no agency; rule belongs to agency 999
        await AddRuleAsync(mappingId: 999, fieldName: "Email",
            op: DetectionOperator.Equals, value: "user@example.com", agencyId: 999);

        var fields = new Dictionary<string, string?> { ["Email"] = "user@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: 1);  // different agency

        Assert.Equal(0, result.Confidence);
    }

    [Fact]
    public async Task DetectSource_AgencyScoped_MatchesOwnAgencyRules()
    {
        await AddRuleAsync(mappingId: Agency42Mapping5, fieldName: "Email",
            op: DetectionOperator.Equals, value: "user@example.com", agencyId: 42);

        var fields = new Dictionary<string, string?> { ["Email"] = "user@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: 42);

        Assert.Equal(Agency42Mapping5, result.MappingId);
        Assert.Equal(1.0, result.Confidence);
    }

    // ── Inactive rules ───────────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_InactiveRule_IsIgnored()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.Equals, value: "user@example.com", isActive: false);

        var fields = new Dictionary<string, string?> { ["Email"] = "user@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(0, result.Confidence);
    }

    // ── No rules / empty state ───────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_NoRulesExist_ReturnsZeroConfidence()
    {
        var fields = new Dictionary<string, string?> { ["Email"] = "anyone@example.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(0, result.Confidence);
        Assert.Null(result.MappingId);
    }

    [Fact]
    public async Task DetectSource_NullFieldValue_SkipsRule()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.Equals, value: "x@x.com");

        var fields = new Dictionary<string, string?> { ["Email"] = null };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(0, result.Confidence);
    }

    [Fact]
    public async Task DetectSource_MissingFieldKey_SkipsRule()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Phone",
            op: DetectionOperator.Equals, value: "555-0100");

        var fields = new Dictionary<string, string?> { ["Email"] = "test@test.com" };
        var result = await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        Assert.Equal(0, result.Confidence);
    }

    // ── Cache interaction ────────────────────────────────────────────────────

    [Fact]
    public async Task DetectSource_CacheMiss_PopulatesCache()
    {
        await AddRuleAsync(mappingId: AgencyNullMapping1, fieldName: "Email",
            op: DetectionOperator.Equals, value: "a@b.com");

        var fields = new Dictionary<string, string?> { ["Email"] = "a@b.com" };
        await _sut.DetectSourceFromFieldsAsync(fields, agencyId: null);

        // Cache should have been written after DB read
        _cacheMock.Verify(c => c.SetAsync(
            It.IsAny<string>(),
            It.IsAny<List<SourceDetectionRule>>(),
            It.IsAny<TimeSpan>()), Times.Once);
    }

    // ── Constructor guards ───────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SourceDetectionService(null!, _cacheMock.Object, NullLogger<SourceDetectionService>.Instance));
    }

    [Fact]
    public void Constructor_NullCache_Throws()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new SourceDetectionService(_context, null!, NullLogger<SourceDetectionService>.Instance));
    }
}
