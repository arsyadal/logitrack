using LogiTrack.Domain.Common;
using LogiTrack.Domain.Enums;

namespace LogiTrack.Domain.Entities;

public class Shipment : BaseEntity
{
    public string ShipmentNumber { get; set; } = string.Empty;
    public ShipmentType ShipmentType { get; set; }

    public int? SupplierId { get; set; }
    public int? BuyerId { get; set; }

    public string? OriginCountry { get; set; }
    public string? DestinationCountry { get; set; }

    public ImportStatus? ImportStatus { get; set; }
    public ExportStatus? ExportStatus { get; set; }

    public DateTime? ETD { get; set; }
    public DateTime? ETA { get; set; }
    public DateTime? ActualArrival { get; set; }

    public decimal TotalWeight { get; set; }
    public decimal TotalValue { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }

    // Navigation
    public Supplier? Supplier { get; set; }
    public Buyer? Buyer { get; set; }
    public ICollection<ShipmentItem> Items { get; set; } = new List<ShipmentItem>();
    public ICollection<ShipmentDocument> Documents { get; set; } = new List<ShipmentDocument>();
    public ICollection<ShipmentStatusLog> StatusLogs { get; set; } = new List<ShipmentStatusLog>();

    // Computed
    public string CurrentStatus => ShipmentType == ShipmentType.Import
        ? (ImportStatus?.ToString() ?? "Unknown")
        : (ExportStatus?.ToString() ?? "Unknown");

    public bool CanDelete => ShipmentType == ShipmentType.Import
        ? ImportStatus == Enums.ImportStatus.Draft
        : ExportStatus == Enums.ExportStatus.Draft;
}
