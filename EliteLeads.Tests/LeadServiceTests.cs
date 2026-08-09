using ClosedXML.Excel;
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
                callerUserId: 99,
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

    /// <summary>
    /// Regression test for the fix restoring solo-caller bulk-delete: previously BulkDeleteAsync
    /// had no callerUserId parameter and matched nothing (Where(l => false)) whenever
    /// callerAgencyId was null, so a solo (agency-less) Admin/Sales Manager deleting their own
    /// lead always got "No matching leads found." even though the lead was theirs.
    /// </summary>
    [Fact]
    public async Task BulkDeleteAsync_SoloCallerOwnLead_Succeeds()
    {
        var connection = new Microsoft.Data.Sqlite.SqliteConnection("Filename=:memory:");
        await connection.OpenAsync();
        try
        {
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

            context.Lookups.Add(new Lookup { Id = 1, TypeCode = "LEAD_STATUS", DisplayText = "New", CreatedOn = DateTime.UtcNow });
            var ownLead = new Lead { FirstName = "Own", LastName = "Lead", StatusId = 1, AgencyId = null, OwnerId = 7, IsDeleted = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            var otherSoloLead = new Lead { FirstName = "OtherSolo", LastName = "Lead", StatusId = 1, AgencyId = null, OwnerId = 8, IsDeleted = false, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            context.Leads.AddRange(ownLead, otherSoloLead);
            await context.SaveChangesAsync();

            var sut = new LeadService(context, _notificationServiceMock.Object, _planEnforcementMock.Object);

            var result = await sut.BulkDeleteAsync(
                new BulkDeleteDto { LeadIds = new List<long> { ownLead.LeadId, otherSoloLead.LeadId } },
                callerUserId: 7,
                callerAgencyId: null);

            Assert.True(result.Success, result.Message);
            Assert.Equal(1, result.Data);

            var ownReloaded = await context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == ownLead.LeadId);
            var otherReloaded = await context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == otherSoloLead.LeadId);
            Assert.True(ownReloaded.IsDeleted);
            Assert.True(otherReloaded.IsDeleted != true);
        }
        finally
        {
            await connection.CloseAsync();
        }
    }

    // ---- ExportLeadsToExcelAsync scoping ----

    /// <summary>
    /// Regression test for the fix closing the gap in ExportLeadsToExcelAsync: it previously
    /// applied search.AgencyId as a filter only when set, with no else branch for solo (agency-
    /// less) callers, so a solo caller's export contained every agency's leads.
    /// </summary>
    [Fact]
    public async Task ExportLeadsToExcelAsync_SoloCaller_OnlyExportsOwnLead()
    {
        await SeedLeadAsync(agencyId: null, ownerId: 7, firstName: "Own");
        await SeedLeadAsync(agencyId: null, ownerId: 8, firstName: "OtherSolo");
        await SeedLeadAsync(agencyId: 1, ownerId: null, firstName: "Agency");

        var bytes = await _sut.ExportLeadsToExcelAsync(new LeadSearchDto { AgencyId = null }, callerUserId: 7);

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        var ws = workbook.Worksheet(1);
        var lastRowUsed = ws.LastRowUsed();
        Assert.NotNull(lastRowUsed);

        var firstNames = new List<string>();
        for (int r = 2; r <= lastRowUsed!.RowNumber(); r++)
        {
            var value = ws.Cell(r, 1).GetString();
            if (!string.IsNullOrEmpty(value))
                firstNames.Add(value);
        }

        Assert.Single(firstNames);
        Assert.Equal("Own", firstNames[0]);
    }

    // ---- UpdateAsync response-vs-write consistency ----

    /// <summary>
    /// Regression test: UpdateAsync used to rebuild its response DTO via a call to GetByIdAsync,
    /// which re-applies CallerCanAccess against the *already-mutated* lead. For a solo caller
    /// reassigning OwnerId away from themselves, that re-check now correctly fails (the lead's
    /// OwnerId is no longer theirs) even though SaveChangesAsync had already committed the write
    /// — so the caller was told the write failed when it had actually succeeded. The fix builds
    /// the response from the already-loaded, already-mutated entity instead of re-fetching.
    ///
    /// Also validates that when OwnerId changes, the Owner navigation is reloaded so that the
    /// response DTO's OwnerName reflects the new owner's actual name, not stale/null navigation state.
    /// </summary>
    [Fact]
    public async Task UpdateAsync_SoloCallerReassignsOwnerAway_ReturnsSuccessWithNewOwner()
    {
        // Seed the initial owner (user 7) so we can verify the lead was originally theirs
        var initialOwner = new ApplicationUser
        {
            Id = 7,
            UserName = "user7",
            Email = "user7@example.com",
            FullName = "Initial Owner",
            AgencyId = null
        };
        _context.Users.Add(initialOwner);

        // Seed the new owner (user 8) with a distinct name so we can verify the navigation reload
        var newOwner = new ApplicationUser
        {
            Id = 8,
            UserName = "user8",
            Email = "user8@example.com",
            FullName = "New Owner",
            AgencyId = null
        };
        _context.Users.Add(newOwner);

        await _context.SaveChangesAsync();

        var lead = await SeedLeadAsync(agencyId: null, ownerId: 7, firstName: "Mine");

        var result = await _sut.UpdateAsync(
            lead.LeadId,
            new UpdateLeadDto { OwnerId = 8 },
            currentUserId: 7,
            callerAgencyId: null);

        Assert.True(result.Success, result.Message);
        Assert.Equal(8, result.Data!.OwnerId);
        // Verify the navigation was reloaded and OwnerName reflects the new owner, not null or the old owner's name
        Assert.Equal("New Owner", result.Data.OwnerName);

        var reloaded = await _context.Leads.AsNoTracking().SingleAsync(l => l.LeadId == lead.LeadId);
        Assert.Equal(8, reloaded.OwnerId);
    }

    [Fact]
    public async Task ImportPlatformLeadsFromExcelAsync_ValidRows_CreatesUnownedPublicLeadsWithNoCreditTransaction()
    {
        await EnsureLeadStatusLookupAsync(); // existing helper in this file (seeds Lookup Id=1, TypeCode="LEAD_STATUS") — used by this file's other tests for the same StatusId=1 requirement

        using var workbook = new ClosedXML.Excel.XLWorkbook();
        var ws = workbook.Worksheets.Add("Lead_Import_Template");
        string[] headers = {
            "First Name", "Last Name", "Email", "Phone", "Mobile Phone", "Title",
            "Department", "Company Name", "Industry", "Website",
            "City", "State", "Postal Code", "Country",
            "LinkedIn URL", "Lead Rating", "Lead Score", "Budget",
            "Do Not Call", "Do Not Email",
            "UTM Source", "UTM Medium", "UTM Campaign", "Referred By",
            "Annual Revenue"
        };
        for (int i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
        ws.Cell(2, 1).Value = "Jordan";
        ws.Cell(2, 2).Value = "Rivera";
        ws.Cell(2, 3).Value = "jordan.rivera@example.com";
        ws.Cell(2, 8).Value = "Acme Platform Co";

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var result = await _sut.ImportPlatformLeadsFromExcelAsync(stream, superAdminUserId: 500);

        Assert.Equal(1, result.Succeeded);
        Assert.Empty(result.Errors);
        var lead = await _context.Leads.SingleAsync();
        Assert.Null(lead.AgencyId);
        Assert.Null(lead.OwnerId);
        Assert.True(lead.IsPublic);
        Assert.Equal("Jordan", lead.FirstName);
        Assert.False(await _context.LeadCreditTransactions.AnyAsync());
        Assert.False(await _context.LeadAcquisitions.AnyAsync());
    }
}
