using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Data;

public static class SeedData
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Suppliers.IgnoreQueryFilters().AnyAsync()) return;

        // Suppliers
        var suppliers = new List<Supplier>
        {
            new() { Name = "Denso Corporation", Country = "JP", Email = "denso@supplier.com", IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { Name = "Aisin Seiki Co.", Country = "JP", Email = "aisin@supplier.com", IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { Name = "Sumitomo Electric", Country = "JP", Email = "sumitomo@supplier.com", IsActive = true, CreatedAt = DateTime.UtcNow }
        };
        context.Suppliers.AddRange(suppliers);

        // Buyers
        var buyers = new List<Buyer>
        {
            new() { Name = "Toyota Motor Manufacturing Indonesia (TMMIN)", City = "Karawang", Country = "ID", IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { Name = "Toyota Astra Motor (TAM)", City = "Jakarta", Country = "ID", IsActive = true, CreatedAt = DateTime.UtcNow }
        };
        context.Buyers.AddRange(buyers);

        // Parts
        var parts = new List<Part>
        {
            new() { PartNumber = "PN-001", PartName = "Brake Pad Set", Category = "Brakes", UnitWeight = 2.5m, StandardPrice = 45.00m, IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { PartNumber = "PN-002", PartName = "Engine Oil Filter", Category = "Engine", UnitWeight = 0.3m, StandardPrice = 12.00m, IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { PartNumber = "PN-003", PartName = "Air Filter", Category = "Engine", UnitWeight = 0.5m, StandardPrice = 18.00m, IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { PartNumber = "PN-004", PartName = "Spark Plug Set", Category = "Ignition", UnitWeight = 0.2m, StandardPrice = 35.00m, IsActive = true, CreatedAt = DateTime.UtcNow },
            new() { PartNumber = "PN-005", PartName = "Timing Belt", Category = "Engine", UnitWeight = 0.8m, StandardPrice = 65.00m, IsActive = true, CreatedAt = DateTime.UtcNow }
        };
        context.Parts.AddRange(parts);

        await context.SaveChangesAsync();

        // Shipments
        var now = DateTime.UtcNow;
        var shipments = new List<Shipment>
        {
            new()
            {
                ShipmentNumber = "IMP-202603-0001",
                ShipmentType = ShipmentType.Import,
                SupplierId = suppliers[0].Id,
                OriginCountry = "JP",
                DestinationCountry = "ID",
                ImportStatus = ImportStatus.WarehouseReceived,
                ETD = new DateTime(2026, 2, 15, 0, 0, 0, DateTimeKind.Utc),
                ETA = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                ActualArrival = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
                TotalWeight = 50m,
                TotalValue = 2250m,
                Currency = "USD",
                CreatedAt = now.AddDays(-20),
                CreatedBy = "admin"
            },
            new()
            {
                ShipmentNumber = "IMP-202603-0002",
                ShipmentType = ShipmentType.Import,
                SupplierId = suppliers[1].Id,
                OriginCountry = "JP",
                DestinationCountry = "ID",
                ImportStatus = ImportStatus.InTransit,
                ETD = new DateTime(2026, 2, 28, 0, 0, 0, DateTimeKind.Utc),
                ETA = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
                TotalWeight = 30m,
                TotalValue = 1500m,
                Currency = "USD",
                CreatedAt = now.AddDays(-7),
                CreatedBy = "admin"
            },
            new()
            {
                ShipmentNumber = "IMP-202603-0003",
                ShipmentType = ShipmentType.Import,
                SupplierId = suppliers[2].Id,
                OriginCountry = "JP",
                DestinationCountry = "ID",
                ImportStatus = ImportStatus.Draft,
                ETD = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
                ETA = new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc),
                TotalWeight = 0m,
                TotalValue = 0m,
                Currency = "USD",
                CreatedAt = now.AddDays(-2),
                CreatedBy = "admin"
            },
            new()
            {
                ShipmentNumber = "EXP-202603-0001",
                ShipmentType = ShipmentType.Export,
                BuyerId = buyers[0].Id,
                OriginCountry = "ID",
                DestinationCountry = "ID",
                ExportStatus = ExportStatus.Delivered,
                ETD = new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc),
                ETA = new DateTime(2026, 3, 4, 0, 0, 0, DateTimeKind.Utc),
                TotalWeight = 25m,
                TotalValue = 1125m,
                Currency = "USD",
                CreatedAt = now.AddDays(-5),
                CreatedBy = "admin"
            },
            new()
            {
                ShipmentNumber = "EXP-202603-0002",
                ShipmentType = ShipmentType.Export,
                BuyerId = buyers[1].Id,
                OriginCountry = "ID",
                DestinationCountry = "ID",
                ExportStatus = ExportStatus.Dispatched,
                ETD = new DateTime(2026, 3, 5, 0, 0, 0, DateTimeKind.Utc),
                ETA = new DateTime(2026, 3, 6, 0, 0, 0, DateTimeKind.Utc),
                TotalWeight = 15m,
                TotalValue = 750m,
                Currency = "USD",
                CreatedAt = now.AddDays(-3),
                CreatedBy = "admin"
            }
        };
        context.Shipments.AddRange(shipments);
        await context.SaveChangesAsync();

        // ShipmentItems for IMP-202603-0001
        var items = new List<ShipmentItem>
        {
            new() { ShipmentId = shipments[0].Id, PartId = parts[0].Id, PartNumber = "PN-001", PartName = "Brake Pad Set", Quantity = 10, UnitWeight = 2.5m, UnitPrice = 45.00m, Currency = "USD", CreatedAt = now.AddDays(-20) },
            new() { ShipmentId = shipments[0].Id, PartId = parts[1].Id, PartNumber = "PN-002", PartName = "Engine Oil Filter", Quantity = 20, UnitWeight = 0.3m, UnitPrice = 12.00m, Currency = "USD", CreatedAt = now.AddDays(-20) },
            new() { ShipmentId = shipments[1].Id, PartId = parts[2].Id, PartNumber = "PN-003", PartName = "Air Filter", Quantity = 30, UnitWeight = 0.5m, UnitPrice = 18.00m, Currency = "USD", CreatedAt = now.AddDays(-7) },
            new() { ShipmentId = shipments[3].Id, PartId = parts[3].Id, PartNumber = "PN-004", PartName = "Spark Plug Set", Quantity = 25, UnitWeight = 0.2m, UnitPrice = 35.00m, Currency = "USD", CreatedAt = now.AddDays(-5) },
            new() { ShipmentId = shipments[4].Id, PartId = parts[4].Id, PartNumber = "PN-005", PartName = "Timing Belt", Quantity = 10, UnitWeight = 0.8m, UnitPrice = 65.00m, Currency = "USD", CreatedAt = now.AddDays(-3) }
        };
        context.ShipmentItems.AddRange(items);

        // Status Logs for IMP-202603-0001
        var logs1 = new List<ShipmentStatusLog>
        {
            new() { ShipmentId = shipments[0].Id, StatusFrom = "", StatusTo = "Draft", ChangedAt = now.AddDays(-20), ChangedBy = "admin", Notes = "Created" },
            new() { ShipmentId = shipments[0].Id, StatusFrom = "Draft", StatusTo = "Confirmed", ChangedAt = now.AddDays(-18), ChangedBy = "admin" },
            new() { ShipmentId = shipments[0].Id, StatusFrom = "Confirmed", StatusTo = "InTransit", ChangedAt = now.AddDays(-15), ChangedBy = "admin" },
            new() { ShipmentId = shipments[0].Id, StatusFrom = "InTransit", StatusTo = "ArrivedAtPort", ChangedAt = now.AddDays(-10), ChangedBy = "admin" },
            new() { ShipmentId = shipments[0].Id, StatusFrom = "ArrivedAtPort", StatusTo = "CustomsClearance", ChangedAt = now.AddDays(-7), ChangedBy = "admin" },
            new() { ShipmentId = shipments[0].Id, StatusFrom = "CustomsClearance", StatusTo = "WarehouseReceived", ChangedAt = now.AddDays(-3), ChangedBy = "admin" }
        };
        context.ShipmentStatusLogs.AddRange(logs1);

        // Status Logs for IMP-202603-0002
        var logs2 = new List<ShipmentStatusLog>
        {
            new() { ShipmentId = shipments[1].Id, StatusFrom = "", StatusTo = "Draft", ChangedAt = now.AddDays(-7), ChangedBy = "admin", Notes = "Created" },
            new() { ShipmentId = shipments[1].Id, StatusFrom = "Draft", StatusTo = "Confirmed", ChangedAt = now.AddDays(-6), ChangedBy = "admin" },
            new() { ShipmentId = shipments[1].Id, StatusFrom = "Confirmed", StatusTo = "InTransit", ChangedAt = now.AddDays(-5), ChangedBy = "admin" }
        };
        context.ShipmentStatusLogs.AddRange(logs2);

        // Status Logs for IMP-202603-0003
        context.ShipmentStatusLogs.Add(new() { ShipmentId = shipments[2].Id, StatusFrom = "", StatusTo = "Draft", ChangedAt = now.AddDays(-2), ChangedBy = "admin", Notes = "Created" });

        // Status Logs for EXP-202603-0001
        var logs4 = new List<ShipmentStatusLog>
        {
            new() { ShipmentId = shipments[3].Id, StatusFrom = "", StatusTo = "Draft", ChangedAt = now.AddDays(-5), ChangedBy = "admin", Notes = "Created" },
            new() { ShipmentId = shipments[3].Id, StatusFrom = "Draft", StatusTo = "Confirmed", ChangedAt = now.AddDays(-4), ChangedBy = "admin" },
            new() { ShipmentId = shipments[3].Id, StatusFrom = "Confirmed", StatusTo = "Dispatched", ChangedAt = now.AddDays(-3), ChangedBy = "admin" },
            new() { ShipmentId = shipments[3].Id, StatusFrom = "Dispatched", StatusTo = "InTransit", ChangedAt = now.AddDays(-2), ChangedBy = "admin" },
            new() { ShipmentId = shipments[3].Id, StatusFrom = "InTransit", StatusTo = "Delivered", ChangedAt = now.AddDays(-1), ChangedBy = "admin" }
        };
        context.ShipmentStatusLogs.AddRange(logs4);

        // Status Logs for EXP-202603-0002
        var logs5 = new List<ShipmentStatusLog>
        {
            new() { ShipmentId = shipments[4].Id, StatusFrom = "", StatusTo = "Draft", ChangedAt = now.AddDays(-3), ChangedBy = "admin", Notes = "Created" },
            new() { ShipmentId = shipments[4].Id, StatusFrom = "Draft", StatusTo = "Confirmed", ChangedAt = now.AddDays(-2), ChangedBy = "admin" },
            new() { ShipmentId = shipments[4].Id, StatusFrom = "Confirmed", StatusTo = "Dispatched", ChangedAt = now.AddDays(-1), ChangedBy = "admin" }
        };
        context.ShipmentStatusLogs.AddRange(logs5);

        await context.SaveChangesAsync();
    }
}
