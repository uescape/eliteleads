using EliteLeads.Application.DTOs;
using EliteLeads.Application.Interfaces;
using EliteLeads.Common.Models;
using EliteLeads.Infrastructure.Data;

namespace EliteLeads.Application.Services;

public class InventoryService : IInventoryService
{
    private readonly EliteLeadsDbContext _context;

    public InventoryService(EliteLeadsDbContext context)
    {
        _context = context;
    }

    public Task<ApiResponse<InventoryLogsPagedDto>> GetLogsAsync(
        string? type, string? search, int page, int pageSize, long userId)
        => throw new NotImplementedException();
}
