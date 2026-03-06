using LogiTrack.Domain.Entities;

namespace LogiTrack.Application.Interfaces;

public interface IPartRepository
{
    Task<IEnumerable<Part>> GetAllActiveAsync();
    Task<Part?> GetByIdAsync(int id);
    Task<Part?> GetByPartNumberAsync(string partNumber);
    Task AddAsync(Part part);
    Task UpdateAsync(Part part);
}
