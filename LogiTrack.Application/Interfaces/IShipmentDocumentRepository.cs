using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;

namespace LogiTrack.Application.Interfaces;

public interface IShipmentDocumentRepository
{
    Task<IEnumerable<ShipmentDocument>> GetByShipmentIdAsync(int shipmentId);
    Task<ShipmentDocument?> GetByIdAsync(int id);
    Task<bool> HasDocumentTypeAsync(int shipmentId, DocumentType documentType);
    Task AddAsync(ShipmentDocument document);
    Task DeleteAsync(int id);
}
