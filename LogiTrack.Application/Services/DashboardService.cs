using LogiTrack.Application.DTOs;
using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Common;
using Microsoft.Extensions.Logging;

namespace LogiTrack.Application.Services;

public class DashboardService
{
    private readonly IShipmentRepository _shipmentRepo;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(IShipmentRepository shipmentRepo, ILogger<DashboardService> logger)
    {
        _shipmentRepo = shipmentRepo;
        _logger = logger;
    }

    public async Task<ServiceResult<DashboardStatsDto>> GetStatsAsync()
    {
        try
        {
            var stats = await _shipmentRepo.GetDashboardStatsAsync();
            return ServiceResult<DashboardStatsDto>.Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting dashboard stats");
            return ServiceResult<DashboardStatsDto>.Fail("Failed to load dashboard: " + ex.Message);
        }
    }
}
