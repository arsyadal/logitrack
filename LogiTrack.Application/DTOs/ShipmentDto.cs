using LogiTrack.Domain.Enums;

namespace LogiTrack.Application.DTOs;

public class CreateShipmentDto
{
    public ShipmentType ShipmentType { get; set; }
    public int? SupplierId { get; set; }
    public int? BuyerId { get; set; }
    public string? OriginCountry { get; set; }
    public string? DestinationCountry { get; set; }
    public DateTime? ETD { get; set; }
    public DateTime? ETA { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public string? CreatedBy { get; set; }
}

public class UpdateStatusDto
{
    public int ShipmentId { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public string ChangedBy { get; set; } = "System";
    public string? Notes { get; set; }
}

public class ShipmentListDto
{
    public int Id { get; set; }
    public string ShipmentNumber { get; set; } = string.Empty;
    public string ShipmentType { get; set; } = string.Empty;
    public string? SupplierName { get; set; }
    public string? BuyerName { get; set; }
    public string? OriginCountry { get; set; }
    public string? DestinationCountry { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public DateTime? ETA { get; set; }
    public decimal TotalWeight { get; set; }
    public decimal TotalValue { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime CreatedAt { get; set; }
    public bool IsOverdue { get; set; }
}

public class ShipmentDetailDto
{
    public int Id { get; set; }
    public string ShipmentNumber { get; set; } = string.Empty;
    public string ShipmentType { get; set; } = string.Empty;
    public int? SupplierId { get; set; }
    public int? BuyerId { get; set; }
    public string? SupplierName { get; set; }
    public string? BuyerName { get; set; }
    public string? OriginCountry { get; set; }
    public string? DestinationCountry { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
    public string? NextStatus { get; set; }
    public DateTime? ETD { get; set; }
    public DateTime? ETA { get; set; }
    public DateTime? ActualArrival { get; set; }
    public decimal TotalWeight { get; set; }
    public decimal TotalValue { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool CanDelete { get; set; }
    public List<ShipmentItemDto> Items { get; set; } = new();
    public List<DocumentDto> Documents { get; set; } = new();
    public List<StatusLogDto> StatusLogs { get; set; } = new();
    public List<string> AllStatuses { get; set; } = new();
    public List<string> CompletedStatuses { get; set; } = new();
}

public class StatusLogDto
{
    public string StatusFrom { get; set; } = string.Empty;
    public string StatusTo { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    public string? Notes { get; set; }
}
