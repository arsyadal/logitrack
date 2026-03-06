using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Entities;
using LogiTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Repositories;

public class BuyerRepository : IBuyerRepository
{
    private readonly AppDbContext _context;

    public BuyerRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Buyer>> GetAllActiveAsync()
        => await _context.Buyers.Where(b => b.IsActive).OrderBy(b => b.Name).ToListAsync();

    public async Task<Buyer?> GetByIdAsync(int id)
        => await _context.Buyers.FindAsync(id);

    public async Task AddAsync(Buyer buyer)
    {
        await _context.Buyers.AddAsync(buyer);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Buyer buyer)
    {
        _context.Buyers.Update(buyer);
        await _context.SaveChangesAsync();
    }
}
