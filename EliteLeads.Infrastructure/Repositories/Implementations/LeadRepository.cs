using EliteLeads.Domain.Entities;
using EliteLeads.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class LeadRepository
    : Repository<Lead>, ILeadRepository
{
    public LeadRepository(EliteLeadsDbContext context)
        : base(context)
    {
    }

    public async Task<IReadOnlyList<Lead>> GetByStatusAsync(long statusId)
    {
        return await _dbSet
            .Where(l => l.Status.StatusId == statusId).ToListAsync();
    }
}