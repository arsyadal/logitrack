using Microsoft.AspNetCore.SignalR;

namespace LogiTrack.Web.Hubs;

public class ShipmentHub : Hub
{
    public async Task JoinShipmentGroup(string shipmentNumber)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"shipment-{shipmentNumber}");
    }

    public async Task LeaveShipmentGroup(string shipmentNumber)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"shipment-{shipmentNumber}");
    }

    public async Task JoinDashboardGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "dashboard");
    }
}
