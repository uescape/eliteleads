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
/// Unit tests for <see cref="WebhookEventService.RaiseEventAsync"/> queue insertion logic.
/// HTTP delivery is not tested here (requires live server); we test queue population,
/// retry backoff scheduling, and error resilience.
/// </summary>
public class WebhookEventServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly Mock<IWebhookSignatureService> _signatureMock;
    private readonly WebhookEventService _sut;

    public WebhookEventServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);

        _signatureMock = new Mock<IWebhookSignatureService>();
        _signatureMock
            .Setup(s => s.ComputeSignature(It.IsAny<string>(), It.IsAny<string?>()))
            .Returns("sha256=testhash");

        // IHttpClientFactory mock — not used in RaiseEventAsync, only in delivery
        var httpFactory = new Mock<IHttpClientFactory>();

        _sut = new WebhookEventService(
            _context,
            httpFactory.Object,
            _signatureMock.Object,
            NullLogger<WebhookEventService>.Instance);
    }

    public void Dispose() => _context.Dispose();

    // ── Helpers ──────────────────────────────────────────────────────────────

    private async Task<WebhookConfig> SeedWebhookAsync(
        long? agencyId = null,
        string? eventTypesJson = null,
        bool isActive = true,
        bool isDeleted = false)
    {
        var wh = new WebhookConfig
        {
            Url = "https://webhook.example.com",
            AgencyId = agencyId,
            UserId = 1,
            IsActive = isActive,
            IsDeleted = isDeleted,
            EventTypes = eventTypesJson ?? "[\"LeadAcquired\"]",
            Secret = "sec",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.WebhookConfigs.Add(wh);
        await _context.SaveChangesAsync();
        return wh;
    }

    private static Lead MakeLead(long? agencyId = null) => new()
    {
        LeadId = 1,
        FirstName = "Test",
        LastName = "Lead",
        Email = "test@example.com",
        OwnerId = 1,
        StatusId = 1,
        AgencyId = agencyId
    };

    // ── RaiseEventAsync — queue insertion ────────────────────────────────────

    [Fact]
    public async Task RaiseEvent_ActiveWebhookSubscribed_CreatesQueueItem()
    {
        await SeedWebhookAsync(eventTypesJson: "[\"LeadAcquired\"]");

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        var item = await _context.WebhookEventQueues.SingleAsync();
        Assert.Equal("LeadAcquired", item.EventType);
        Assert.Equal("Pending", item.Status);
        Assert.Equal(0, item.AttemptCount);
    }

    [Fact]
    public async Task RaiseEvent_QueueItemHasLeadDataJson()
    {
        await SeedWebhookAsync();

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        var item = await _context.WebhookEventQueues.SingleAsync();
        Assert.Contains("test@example.com", item.LeadDataJson);
    }

    [Fact]
    public async Task RaiseEvent_NextRetryAtIsApproximatelyNow()
    {
        await SeedWebhookAsync();
        var before = DateTime.UtcNow;

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        var item = await _context.WebhookEventQueues.SingleAsync();
        Assert.True(item.NextRetryAt >= before.AddSeconds(-1));
        Assert.True(item.NextRetryAt <= DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public async Task RaiseEvent_TwoActiveWebhooks_CreatesTwoQueueItems()
    {
        await SeedWebhookAsync();
        await SeedWebhookAsync();

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        var count = await _context.WebhookEventQueues.CountAsync();
        Assert.Equal(2, count);
    }

    // ── RaiseEventAsync — filtering ──────────────────────────────────────────

    [Fact]
    public async Task RaiseEvent_WebhookNotSubscribedToEventType_NoQueueItemCreated()
    {
        await SeedWebhookAsync(eventTypesJson: "[\"LeadStatusChanged\"]");

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        Assert.Equal(0, await _context.WebhookEventQueues.CountAsync());
    }

    [Fact]
    public async Task RaiseEvent_InactiveWebhook_NoQueueItemCreated()
    {
        await SeedWebhookAsync(isActive: false);

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        Assert.Equal(0, await _context.WebhookEventQueues.CountAsync());
    }

    [Fact]
    public async Task RaiseEvent_SoftDeletedWebhook_NoQueueItemCreated()
    {
        await SeedWebhookAsync(isDeleted: true);

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead());

        Assert.Equal(0, await _context.WebhookEventQueues.CountAsync());
    }

    [Fact]
    public async Task RaiseEvent_AgencyScopedWebhook_MatchesCorrectAgency()
    {
        await SeedWebhookAsync(agencyId: 42);  // agency 42's webhook

        // Lead belongs to agency 42
        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead(agencyId: 42));

        Assert.Equal(1, await _context.WebhookEventQueues.CountAsync());
    }

    [Fact]
    public async Task RaiseEvent_AgencyScopedWebhook_DoesNotMatchOtherAgency()
    {
        await SeedWebhookAsync(agencyId: 42);  // agency 42's webhook

        // Lead belongs to agency 99
        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead(agencyId: 99));

        Assert.Equal(0, await _context.WebhookEventQueues.CountAsync());
    }

    // ── RaiseEventAsync — error resilience ───────────────────────────────────

    [Fact]
    public async Task RaiseEvent_NoWebhooksExist_DoesNotThrow()
    {
        var ex = await Record.ExceptionAsync(() =>
            _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead()));

        Assert.Null(ex);
    }

    [Fact]
    public async Task RaiseEvent_MalformedEventTypesJson_DoesNotThrow()
    {
        await SeedWebhookAsync(eventTypesJson: "NOT_VALID_JSON");

        var ex = await Record.ExceptionAsync(() =>
            _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, MakeLead()));

        Assert.Null(ex);
    }

    // ── Payload serialization ────────────────────────────────────────────────

    [Fact]
    public async Task RaiseEvent_LeadDataJsonContainsAllKeyFields()
    {
        await SeedWebhookAsync();
        var lead = new Lead
        {
            LeadId = 99,
            FirstName = "Alice",
            LastName = "Wonder",
            Email = "alice@wonder.com",
            Phone = "+1-555-9999",
            OwnerId = 1,
            StatusId = 1,
            AgencyId = null
        };

        await _sut.RaiseEventAsync(WebhookEventType.LeadAcquired, lead);

        var item = await _context.WebhookEventQueues.SingleAsync();
        Assert.Contains("alice@wonder.com", item.LeadDataJson);
        Assert.Contains("Alice", item.LeadDataJson);
    }

    // ── ProcessPendingEventsAsync — empty queue ───────────────────────────────

    [Fact]
    public async Task ProcessPendingEvents_EmptyQueue_DoesNotThrow()
    {
        var ex = await Record.ExceptionAsync(() =>
            _sut.ProcessPendingEventsAsync(batchSize: 10));

        Assert.Null(ex);
    }

    // ── Constructor guards ───────────────────────────────────────────────────

    [Fact]
    public void Constructor_NullContext_Throws()
    {
        var httpFactory = new Mock<IHttpClientFactory>();
        Assert.Throws<ArgumentNullException>(() =>
            new WebhookEventService(null!, httpFactory.Object, _signatureMock.Object,
                NullLogger<WebhookEventService>.Instance));
    }

    [Fact]
    public void Constructor_NullSignatureService_Throws()
    {
        var httpFactory = new Mock<IHttpClientFactory>();
        Assert.Throws<ArgumentNullException>(() =>
            new WebhookEventService(_context, httpFactory.Object, null!,
                NullLogger<WebhookEventService>.Instance));
    }
}
