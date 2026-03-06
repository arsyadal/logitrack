using LogiTrack.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.API.Controllers;

[ApiController]
[Route("api/tracking")]
public class TrackingApiController : ControllerBase
{
    private readonly IShipmentRepository _shipmentRepo;

    public TrackingApiController(IShipmentRepository shipmentRepo)
    {
        _shipmentRepo = shipmentRepo;
    }

    /// <summary>
    /// Public endpoint to track shipment by number. No auth required.
    /// </summary>
    [HttpGet("{shipmentNumber}")]
    public async Task<IActionResult> Track(string shipmentNumber)
    {
        var shipment = await _shipmentRepo.GetByShipmentNumberAsync(shipmentNumber);
        if (shipment == null)
            return NotFound(new { success = false, message = $"Shipment '{shipmentNumber}' not found." });

        var logs = shipment.StatusLogs?.OrderBy(l => l.ChangedAt).Select(l => new
        {
            statusFrom = l.StatusFrom,
            statusTo = l.StatusTo,
            changedAt = l.ChangedAt,
            changedBy = l.ChangedBy
        }) ?? [];

        return Ok(new
        {
            success = true,
            data = new
            {
                shipmentNumber = shipment.ShipmentNumber,
                shipmentType = shipment.ShipmentType.ToString(),
                currentStatus = shipment.CurrentStatus,
                originCountry = shipment.OriginCountry,
                destinationCountry = shipment.DestinationCountry,
                etd = shipment.ETD,
                eta = shipment.ETA,
                actualArrival = shipment.ActualArrival,
                timeline = logs
            }
        });
    }
}
