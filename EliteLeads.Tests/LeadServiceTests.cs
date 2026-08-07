using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Application.Services;
using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace EliteLeads.Tests;

/// <summary>
/// Unit tests for <see cref="LeadService"/>.
/// Uses EF InMemory + mocked INotificationService/IPlanEnforcementService.
/// </summary>
public class LeadServiceTests : IDisposable
{
    private readonly EliteLeadsDbContext _context;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<IPlanEnforcementService> _planEnforcementMock;
    private readonly LeadService _sut;

    public LeadServiceTests()
    {
        var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new EliteLeadsDbContext(options);
        _notificationServiceMock = new Mock<INotificationService>();
        _planEnforcementMock = new Mock<IPlanEnforcementService>();
        _sut = new LeadService(_context, _notificationServiceMock.Object, _planEnforcementMock.Object);
    }

    public void Dispose() => _context.Dispose();

    private async Task<ApplicationUser> SeedAgencyUserAsync(long userId, long agencyId)
    {
        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"user{userId}",
            Email = $"user{userId}@example.com",
            AgencyId = agencyId
        };
        _context.Users.Add(user);

        // Lead.Status is a required (non-nullable) navigation to Lookup; CreateAsync hardcodes StatusId = 1 ("New").
        if (!await _context.Lookups.AnyAsync(l => l.Id == 1))
        {
            _context.Lookups.Add(new Lookup { Id = 1, TypeCode = "LEAD_STATUS", DisplayText = "New" });
        }

        await _context.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task CreateAsync_AgencyMember_SetsLeadAgencyIdFromCreator()
    {
        await SeedAgencyUserAsync(userId: 1, agencyId: 42);

        var result = await _sut.CreateAsync(new CreateLeadDto { FirstName = "Test", LastName = "Lead" }, currentUserId: 1);

        Assert.True(result.Success, result.Message);
        var lead = await _context.Leads.SingleAsync();
        Assert.Equal(42, lead.AgencyId);
    }

    [Fact]
    public async Task CreateAsync_AgencyMember_LeadIsVisibleInAgencyScopedSearch()
    {
        await SeedAgencyUserAsync(userId: 1, agencyId: 42);
        await _sut.CreateAsync(new CreateLeadDto { FirstName = "Test", LastName = "Lead" }, currentUserId: 1);

        var searchResult = await _sut.SearchLeadsAsync(new LeadSearchDto { AgencyId = 42 }, callerUserId: 1);

        Assert.True(searchResult.Success);
        Assert.Equal(1, searchResult.Data!.TotalCount);
        Assert.Contains(searchResult.Data.Items, l => l.FirstName == "Test" && l.LastName == "Lead");
    }

    [Fact]
    public async Task CreateAsync_SoloUserWithNoAgency_LeadAgencyIdStaysNull()
    {
        var user = new ApplicationUser { Id = 1, UserName = "solo", Email = "solo@example.com", AgencyId = null };
        _context.Users.Add(user);
        _context.Lookups.Add(new Lookup { Id = 1, TypeCode = "LEAD_STATUS", DisplayText = "New" });
        await _context.SaveChangesAsync();

        var result = await _sut.CreateAsync(new CreateLeadDto { FirstName = "Solo", LastName = "Lead" }, currentUserId: 1);

        Assert.True(result.Success, result.Message);
        var lead = await _context.Leads.SingleAsync();
        Assert.Null(lead.AgencyId);
    }

    private async Task EnsureLeadStatusLookupAsync()
    {
        if (!await _context.Lookups.AnyAsync(l => l.Id == 1))
            _context.Lookups.Add(new Lookup { Id = 1, TypeCode = "LEAD_STATUS", DisplayText = "New" });
        await _context.SaveChangesAsync();
    }

    private async Task<Lead> SeedLeadAsync(long? agencyId, long? ownerId, string firstName = "Seed")
    {
        await EnsureLeadStatusLookupAsync();
        var lead = new Lead
        {
            FirstName = firstName,
            LastName = "Lead",
            StatusId = 1,
            AgencyId = agencyId,
            OwnerId = ownerId,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow
        };
        _context.Leads.Add(lead);
        await _context.SaveChangesAsync();
        return lead;
    }

    // ---- GetByIdAsync scoping ----

    [Fact]
    public async Task GetByIdAsync_LeadInDifferentAgency_ReturnsNotFound()
    {
        var lead = await SeedLeadAsync(agencyId: 1, ownerId: null);

        var result = await _sut.GetByIdAsync(lead.LeadId, callerUserId: 99, callerAgencyId: 2);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task GetByIdAsync_LeadInSameAgency_ReturnsLead()
    {
        var lead = await SeedLeadAsync(agencyId: 1, ownerId: null);

        var result = await _sut.GetByIdAsync(lead.LeadId, callerUserId: 99, callerAgencyId: 1);

        Assert.True(result.Success, result.Message);
        Assert.Equal(lead.LeadId, result.Data!.LeadId);
    }

    [Fact]
    public async Task GetByIdAsync_SoloCallerOwnLead_ReturnsLead()
    {
        var lead = await SeedLeadAsync(agencyId: null, ownerId: 7);

        var result = await _sut.GetByIdAsync(lead.LeadId, callerUserId: 7, callerAgencyId: null);

        Assert.True(result.Success, result.Message);
        Assert.Equal(lead.LeadId, result.Data!.LeadId);
    }

    [Fact]
    public async Task GetByIdAsync_SoloCallerAnotherUsersLead_ReturnsNotFound()
    {
        var lead = await SeedLeadAsync(agencyId: null, ownerId: 8);

        var result = await _sut.GetByIdAsync(lead.LeadId, callerUserId: 7, callerAgencyId: null);

        Assert.False(result.Success);
    }

    // ---- SearchLeadsAsync solo scoping ----

    [Fact]
    public async Task SearchLeadsAsync_SoloCaller_OnlyReturnsOwnUnassignedAgencyLeads()
    {
        var own = await SeedLeadAsync(agencyId: null, ownerId: 7, firstName: "Own");
        var otherSolo = await SeedLeadAsync(agencyId: null, ownerId: 8, firstName: "OtherSolo");
        var agencyLead = await SeedLeadAsync(agencyId: 1, ownerId: null, firstName: "Agency");

        var result = await _sut.SearchLeadsAsync(new LeadSearchDto { AgencyId = null }, callerUserId: 7);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.TotalCount);
        Assert.Equal("Own", result.Data.Items.Single().FirstName);
    }

    // ---- UpdateAsync scoping ----

    [Fact]
    public async Task UpdateAsync_LeadInDifferentAgency_ReturnsFailureAndDoesNotMutate()
    {
        var lead = await SeedLeadAsync(agencyId: 1, ownerId: null);

        var result = await _sut.UpdateAsync(
            lead.LeadId,
            new UpdateLeadDto { FirstName = "Hacked" },
            currentUserId: 99,
            callerAgencyId: 2);

        Assert.False(result.Success);
        var reloaded = await _context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == lead.LeadId);
        Assert.Equal("Seed", reloaded.FirstName);
    }

    // ---- DeleteAsync scoping ----

    [Fact]
    public async Task DeleteAsync_LeadInDifferentAgency_ReturnsFailureAndDoesNotDelete()
    {
        var lead = await SeedLeadAsync(agencyId: 1, ownerId: null);

        var result = await _sut.DeleteAsync(lead.LeadId, callerUserId: 99, callerAgencyId: 2);

        Assert.False(result.Success);
        var reloaded = await _context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == lead.LeadId);
        Assert.True(reloaded.IsDeleted != true);
    }

    // ---- AssignOwnerAsync scoping ----

    [Fact]
    public async Task AssignOwnerAsync_LeadInDifferentAgency_ReturnsFailure()
    {
        var lead = await SeedLeadAsync(agencyId: 1, ownerId: null);

        var result = await _sut.AssignOwnerAsync(lead.LeadId, ownerId: 5, currentUserId: 99, callerAgencyId: 2);

        Assert.False(result.Success);
        var reloaded = await _context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == lead.LeadId);
        Assert.Null(reloaded.OwnerId);
    }

    // ---- BulkDeleteAsync scoping ----

    /// <summary>
    /// EliteLeadsDbContext maps two unrelated columns (WebhookEventQueue.LeadDataJson,
    /// ImportJob.ErrorMessage) to the SQL-Server-only "nvarchar(max)" type. That's a valid
    /// override for SQL Server but not parseable SQLite DDL ("near 'max': syntax error"), and
    /// EnsureCreatedAsync creates the whole model at once, so it fails before ever reaching the
    /// Leads table. This test-only subclass relaxes just those two columns back to SQLite's
    /// default TEXT affinity; nothing about the production model or Lead/Lookup mapping changes.
    /// </summary>
    private sealed class SqliteEliteLeadsDbContext : EliteLeadsDbContext
    {
        public SqliteEliteLeadsDbContext(DbContextOptions<EliteLeadsDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<WebhookEventQueue>().Property(e => e.LeadDataJson).HasColumnType("TEXT");
            builder.Entity<ImportJob>().Property(e => e.ErrorMessage).HasColumnType("TEXT");
        }
    }

    /// <summary>
    /// BulkDeleteAsync uses EF Core's ExecuteUpdateAsync, which the InMemory provider used by
    /// every other test in this class does not support ("ExecuteUpdate and ExecuteUpdateAsync
    /// are not supported by the current database provider"). SQLite is the lightest provider
    /// that does translate ExecuteUpdateAsync to real SQL, so this one test spins up its own
    /// SQLite in-memory connection/context/service instance rather than sharing the class-level
    /// InMemory _context/_sut used everywhere else.
    /// </summary>
    [Fact]
    public async Task BulkDeleteAsync_MixedInAndOutOfScopeIds_OnlyDeletesInScopeOnes()
    {
        var connection = new Microsoft.Data.Sqlite.SqliteConnection("Filename=:memory:");
        await connection.OpenAsync();
        try
        {
            // Unlike the InMemory provider used everywhere else in this class, SQLite enforces
            // foreign keys by default; this test only needs Lead/Lookup rows and isn't seeding
            // the Agencies referenced by Lead.AgencyId, so FK checks are turned off here.
            await using (var pragma = connection.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = OFF;";
                await pragma.ExecuteNonQueryAsync();
            }

            var options = new DbContextOptionsBuilder<EliteLeadsDbContext>()
                .UseSqlite(connection)
                .Options;
            using var context = new SqliteEliteLeadsDbContext(options);
            await context.Database.EnsureCreatedAsync();

            // CreatedOn/CreatedAt/UpdatedAt must all be set explicitly: their SQL-Server
            // defaults ("(getdate())") are otherwise evaluated by SQLite on insert (columns
            // left unset are omitted from the INSERT and fall back to the DEFAULT expression),
            // and SQLite has no getdate() function.
            context.Lookups.Add(new Lookup { Id = 1, TypeCode = "LEAD_STATUS", DisplayText = "New", CreatedOn = DateTime.UtcNow });
            var inScope = new Lead { FirstName = "InScope", LastName = "Lead", StatusId = 1, AgencyId = 1, IsDeleted = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            var outOfScope = new Lead { FirstName = "OutOfScope", LastName = "Lead", StatusId = 1, AgencyId = 2, IsDeleted = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            context.Leads.AddRange(inScope, outOfScope);
            await context.SaveChangesAsync();

            var sut = new LeadService(context, _notificationServiceMock.Object, _planEnforcementMock.Object);

            var result = await sut.BulkDeleteAsync(
                new BulkDeleteDto { LeadIds = new List<long> { inScope.LeadId, outOfScope.LeadId } },
                callerAgencyId: 1);

            Assert.True(result.Success, result.Message);
            Assert.Equal(1, result.Data);

            var inScopeReloaded = await context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == inScope.LeadId);
            var outOfScopeReloaded = await context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == outOfScope.LeadId);
            Assert.True(inScopeReloaded.IsDeleted);
            Assert.True(outOfScopeReloaded.IsDeleted != true);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }
}
