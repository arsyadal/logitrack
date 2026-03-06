using LogiTrack.Domain.Entities;

namespace LogiTrack.Application.Interfaces;

public interface IBuyerRepository
{
    Task<IEnumerable<Buyer>> GetAllActiveAsync();
    Task<Buyer?> GetByIdAsync(int id);
    Task AddAsync(Buyer buyer);
    Task UpdateAsync(Buyer buyer);
}
