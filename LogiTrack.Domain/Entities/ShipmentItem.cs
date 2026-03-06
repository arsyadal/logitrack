using LogiTrack.Domain.Common;

namespace LogiTrack.Domain.Entities;

public class ShipmentItem : BaseEntity
{
    public int ShipmentId { get; set; }
    public int? PartId { get; set; }
    public string PartNumber { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitWeight { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "USD";

    // Computed
    public decimal TotalWeight => Quantity * UnitWeight;
    public decimal TotalPrice => Quantity * UnitPrice;

    // Navigation
    public Shipment Shipment { get; set; } = null!;
    public Part? Part { get; set; }
}
