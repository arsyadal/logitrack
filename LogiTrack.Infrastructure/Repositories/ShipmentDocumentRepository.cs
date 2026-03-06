using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;
using LogiTrack.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Repositories;

public class ShipmentDocumentRepository : IShipmentDocumentRepository
{
    private readonly AppDbContext _context;

    public ShipmentDocumentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ShipmentDocument>> GetByShipmentIdAsync(int shipmentId)
        => await _context.ShipmentDocuments
            .Where(d => d.ShipmentId == shipmentId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync();

    public async Task<ShipmentDocument?> GetByIdAsync(int id)
        => await _context.ShipmentDocuments.FindAsync(id);

    public async Task<bool> HasDocumentTypeAsync(int shipmentId, DocumentType documentType)
        => await _context.ShipmentDocuments
            .AnyAsync(d => d.ShipmentId == shipmentId && d.DocumentType == documentType);

    public async Task AddAsync(ShipmentDocument document)
    {
        await _context.ShipmentDocuments.AddAsync(document);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var doc = await _context.ShipmentDocuments.FindAsync(id);
        if (doc != null)
        {
            _context.ShipmentDocuments.Remove(doc);
            await _context.SaveChangesAsync();
        }
    }
}
