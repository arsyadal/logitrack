using LogiTrack.Domain.Entities;

namespace LogiTrack.Application.Interfaces;

public interface IShipmentItemRepository
{
    Task<IEnumerable<ShipmentItem>> GetByShipmentIdAsync(int shipmentId);
    Task AddAsync(ShipmentItem item);
    Task UpdateAsync(ShipmentItem item);
    Task DeleteAsync(int id);
}
