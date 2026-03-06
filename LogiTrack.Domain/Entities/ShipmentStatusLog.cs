using LogiTrack.Domain.Common;

namespace LogiTrack.Domain.Entities;

public class ShipmentStatusLog : BaseEntity
{
    public int ShipmentId { get; set; }
    public string StatusFrom { get; set; } = string.Empty;
    public string StatusTo { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? ChangedBy { get; set; }
    public string? Notes { get; set; }

    // Navigation
    public Shipment Shipment { get; set; } = null!;
}
