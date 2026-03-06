namespace LogiTrack.Application.DTOs;

public class ShipmentItemDto
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public int? PartId { get; set; }
    public string PartNumber { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitWeight { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal TotalWeight { get; set; }
    public decimal TotalPrice { get; set; }
}

public class AddShipmentItemDto
{
    public int ShipmentId { get; set; }
    public int? PartId { get; set; }
    public string PartNumber { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitWeight { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "USD";
}
