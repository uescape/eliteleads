using EliteLeads.Domain.Entities;
using EliteLeads.Domain.Interfaces.Repositories;

public interface ILeadRepository : IRepository<Lead>
{
    Task<IReadOnlyList<Lead>> GetByStatusAsync(long statusId);
}