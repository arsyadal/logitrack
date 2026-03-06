using LogiTrack.Domain.Common;

namespace LogiTrack.Domain.Entities;

public class Part : BaseEntity
{
    public string PartNumber { get; set; } = string.Empty;
    public string PartName { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? Description { get; set; }
    public decimal UnitWeight { get; set; }
    public decimal StandardPrice { get; set; }
    public bool IsActive { get; set; } = true;
}
