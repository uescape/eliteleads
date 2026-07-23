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

        var searchResult = await _sut.SearchLeadsAsync(new LeadSearchDto { AgencyId = 42 });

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
}
