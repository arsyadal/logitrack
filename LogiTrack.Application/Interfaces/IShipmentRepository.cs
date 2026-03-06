using LogiTrack.Application.DTOs;
using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;

namespace LogiTrack.Application.Interfaces;

public interface IShipmentRepository
{
    Task<Shipment?> GetByIdAsync(int id);
    Task<Shipment?> GetByIdWithDetailsAsync(int id);
    Task<Shipment?> GetByShipmentNumberAsync(string number);
    Task<IEnumerable<Shipment>> GetAllAsync(ShipmentType? type = null);
    Task<IEnumerable<Shipment>> GetActiveAsync();
    Task<IEnumerable<Shipment>> GetOverdueAsync();
    Task AddAsync(Shipment shipment);
    Task UpdateAsync(Shipment shipment);
    Task<bool> UpdateStatusAsync(int shipmentId, string newStatus, string changedBy, string notes);
    Task<DashboardStatsDto> GetDashboardStatsAsync();
    Task<string> GenerateShipmentNumberAsync(ShipmentType type);
}
