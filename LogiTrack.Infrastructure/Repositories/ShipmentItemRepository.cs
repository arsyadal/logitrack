using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Entities;
using LogiTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Repositories;

public class ShipmentItemRepository : IShipmentItemRepository
{
    private readonly AppDbContext _context;

    public ShipmentItemRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ShipmentItem>> GetByShipmentIdAsync(int shipmentId)
        => await _context.ShipmentItems
            .Include(i => i.Part)
            .Where(i => i.ShipmentId == shipmentId)
            .ToListAsync();

    public async Task AddAsync(ShipmentItem item)
    {
        await _context.ShipmentItems.AddAsync(item);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ShipmentItem item)
    {
        _context.ShipmentItems.Update(item);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var item = await _context.ShipmentItems.FindAsync(id);
        if (item != null)
        {
            _context.ShipmentItems.Remove(item);
            await _context.SaveChangesAsync();
        }
    }
}
