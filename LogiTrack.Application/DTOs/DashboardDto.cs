namespace LogiTrack.Application.DTOs;

public class DashboardStatsDto
{
    public int TotalImportActive { get; set; }
    public int TotalExportActive { get; set; }
    public int TotalImportToday { get; set; }
    public int TotalExportToday { get; set; }
    public int TotalOverdue { get; set; }
    public List<ShipmentListDto> RecentShipments { get; set; } = new();
}
