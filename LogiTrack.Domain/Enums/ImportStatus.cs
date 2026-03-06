namespace LogiTrack.Domain.Enums;

public enum ImportStatus
{
    Draft = 1,
    Confirmed = 2,
    InTransit = 3,
    ArrivedAtPort = 4,
    CustomsClearance = 5,
    WarehouseReceived = 6,
    Completed = 7
}
