using LogiTrack.Domain.Entities;

namespace LogiTrack.Application.Interfaces;

public interface ISupplierRepository
{
    Task<IEnumerable<Supplier>> GetAllActiveAsync();
    Task<Supplier?> GetByIdAsync(int id);
    Task AddAsync(Supplier supplier);
    Task UpdateAsync(Supplier supplier);
}
