using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Entities;
using LogiTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Repositories;

public class PartRepository : IPartRepository
{
    private readonly AppDbContext _context;

    public PartRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Part>> GetAllActiveAsync()
        => await _context.Parts.Where(p => p.IsActive).OrderBy(p => p.PartNumber).ToListAsync();

    public async Task<Part?> GetByIdAsync(int id)
        => await _context.Parts.FindAsync(id);

    public async Task<Part?> GetByPartNumberAsync(string partNumber)
        => await _context.Parts.FirstOrDefaultAsync(p => p.PartNumber == partNumber);

    public async Task AddAsync(Part part)
    {
        await _context.Parts.AddAsync(part);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Part part)
    {
        _context.Parts.Update(part);
        await _context.SaveChangesAsync();
    }
}
