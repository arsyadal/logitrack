using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LogiTrack.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStoredProceduresAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Indexes (using IF NOT EXISTS pattern for idempotency)
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Shipments_ShipmentNumber' AND object_id=OBJECT_ID('Shipments')) CREATE UNIQUE INDEX IX_Shipments_ShipmentNumber ON Shipments(ShipmentNumber);");
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Shipments_Type_Status' AND object_id=OBJECT_ID('Shipments')) CREATE INDEX IX_Shipments_Type_Status ON Shipments(ShipmentType, ImportStatus, ExportStatus);");
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Shipments_ETA' AND object_id=OBJECT_ID('Shipments')) CREATE INDEX IX_Shipments_ETA ON Shipments(ETA) WHERE IsDeleted = 0;");
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_ShipmentItems_ShipmentId' AND object_id=OBJECT_ID('ShipmentItems')) CREATE INDEX IX_ShipmentItems_ShipmentId ON ShipmentItems(ShipmentId);");
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_ShipmentDocuments_ShipmentId_Type' AND object_id=OBJECT_ID('ShipmentDocuments')) CREATE INDEX IX_ShipmentDocuments_ShipmentId_Type ON ShipmentDocuments(ShipmentId, DocumentType);");
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_StatusLogs_ShipmentId_ChangedAt' AND object_id=OBJECT_ID('ShipmentStatusLogs')) CREATE INDEX IX_StatusLogs_ShipmentId_ChangedAt ON ShipmentStatusLogs(ShipmentId, ChangedAt DESC);");

            // SP 1: sp_UpdateShipmentStatus
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE sp_UpdateShipmentStatus
    @ShipmentId INT,
    @NewStatus NVARCHAR(50),
    @ChangedBy NVARCHAR(100),
    @Notes NVARCHAR(500) = NULL,
    @Result INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Result = 0;

    DECLARE @CurrentImportStatus INT;
    DECLARE @CurrentExportStatus INT;
    DECLARE @ShipmentType INT;
    DECLARE @CurrentStatusName NVARCHAR(50);
    DECLARE @NewStatusInt INT;

    SELECT
        @ShipmentType = ShipmentType,
        @CurrentImportStatus = ImportStatus,
        @CurrentExportStatus = ExportStatus
    FROM Shipments
    WHERE Id = @ShipmentId AND IsDeleted = 0;

    IF @ShipmentType IS NULL
    BEGIN
        RAISERROR('Shipment not found.', 16, 1);
        RETURN;
    END

    IF @ShipmentType = 1
    BEGIN
        SET @CurrentStatusName = CASE @CurrentImportStatus
            WHEN 1 THEN 'Draft' WHEN 2 THEN 'Confirmed' WHEN 3 THEN 'InTransit'
            WHEN 4 THEN 'ArrivedAtPort' WHEN 5 THEN 'CustomsClearance'
            WHEN 6 THEN 'WarehouseReceived' WHEN 7 THEN 'Completed' ELSE 'Unknown'
        END;
        SET @NewStatusInt = CASE @NewStatus
            WHEN 'Draft' THEN 1 WHEN 'Confirmed' THEN 2 WHEN 'InTransit' THEN 3
            WHEN 'ArrivedAtPort' THEN 4 WHEN 'CustomsClearance' THEN 5
            WHEN 'WarehouseReceived' THEN 6 WHEN 'Completed' THEN 7 ELSE 0
        END;
        IF @NewStatusInt != @CurrentImportStatus + 1
        BEGIN
            RAISERROR('Import status must advance one step. Current: %s, Requested: %s', 16, 1, @CurrentStatusName, @NewStatus);
            RETURN;
        END;
        UPDATE Shipments SET ImportStatus = @NewStatusInt, UpdatedAt = GETUTCDATE() WHERE Id = @ShipmentId;
    END
    ELSE IF @ShipmentType = 2
    BEGIN
        SET @CurrentStatusName = CASE @CurrentExportStatus
            WHEN 1 THEN 'Draft' WHEN 2 THEN 'Confirmed' WHEN 3 THEN 'Dispatched'
            WHEN 4 THEN 'InTransit' WHEN 5 THEN 'Delivered'
            WHEN 6 THEN 'ConfirmedByReceiver' WHEN 7 THEN 'Completed' ELSE 'Unknown'
        END;
        SET @NewStatusInt = CASE @NewStatus
            WHEN 'Draft' THEN 1 WHEN 'Confirmed' THEN 2 WHEN 'Dispatched' THEN 3
            WHEN 'InTransit' THEN 4 WHEN 'Delivered' THEN 5
            WHEN 'ConfirmedByReceiver' THEN 6 WHEN 'Completed' THEN 7 ELSE 0
        END;
        IF @NewStatusInt != @CurrentExportStatus + 1
        BEGIN
            RAISERROR('Export status must advance one step. Current: %s, Requested: %s', 16, 1, @CurrentStatusName, @NewStatus);
            RETURN;
        END;
        UPDATE Shipments SET ExportStatus = @NewStatusInt, UpdatedAt = GETUTCDATE() WHERE Id = @ShipmentId;
    END;

    INSERT INTO ShipmentStatusLogs (ShipmentId, StatusFrom, StatusTo, ChangedAt, ChangedBy, Notes, CreatedAt, IsDeleted)
    VALUES (@ShipmentId, @CurrentStatusName, @NewStatus, GETUTCDATE(), @ChangedBy, @Notes, GETUTCDATE(), 0);

    SET @Result = 1;
END
");

            // SP 2: sp_GetShipmentSummary
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE sp_GetShipmentSummary
    @ShipmentId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT s.Id, s.ShipmentNumber, s.ShipmentType, s.ImportStatus, s.ExportStatus,
        s.OriginCountry, s.DestinationCountry, s.ETD, s.ETA, s.ActualArrival,
        s.TotalWeight, s.TotalValue, s.Currency, s.Notes, s.CreatedAt,
        sup.Name AS SupplierName, b.Name AS BuyerName,
        COUNT(DISTINCT si.Id) AS ItemCount,
        COUNT(DISTINCT sd.Id) AS DocumentCount
    FROM Shipments s
    LEFT JOIN Suppliers sup ON s.SupplierId = sup.Id
    LEFT JOIN Buyers b ON s.BuyerId = b.Id
    LEFT JOIN ShipmentItems si ON s.Id = si.ShipmentId
    LEFT JOIN ShipmentDocuments sd ON s.Id = sd.ShipmentId
    WHERE s.Id = @ShipmentId
    GROUP BY s.Id, s.ShipmentNumber, s.ShipmentType, s.ImportStatus, s.ExportStatus,
        s.OriginCountry, s.DestinationCountry, s.ETD, s.ETA, s.ActualArrival,
        s.TotalWeight, s.TotalValue, s.Currency, s.Notes, s.CreatedAt, sup.Name, b.Name;

    SELECT StatusFrom, StatusTo, ChangedAt, ChangedBy, Notes
    FROM ShipmentStatusLogs
    WHERE ShipmentId = @ShipmentId
    ORDER BY ChangedAt DESC;
END
");

            // SP 3: sp_GetDashboardStats
            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE sp_GetDashboardStats
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM Shipments WHERE ShipmentType = 1 AND ImportStatus NOT IN (1,7) AND IsDeleted = 0) AS TotalImportActive,
        (SELECT COUNT(*) FROM Shipments WHERE ShipmentType = 2 AND ExportStatus NOT IN (1,7) AND IsDeleted = 0) AS TotalExportActive,
        (SELECT COUNT(*) FROM Shipments WHERE ShipmentType = 1 AND CAST(CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE) AND IsDeleted = 0) AS TotalImportToday,
        (SELECT COUNT(*) FROM Shipments WHERE ShipmentType = 2 AND CAST(CreatedAt AS DATE) = CAST(GETUTCDATE() AS DATE) AND IsDeleted = 0) AS TotalExportToday,
        (SELECT COUNT(*) FROM Shipments WHERE ETA < GETUTCDATE() AND ImportStatus != 7 AND ExportStatus != 7 AND IsDeleted = 0) AS TotalOverdue;

    SELECT TOP 10 s.Id, s.ShipmentNumber, s.ShipmentType, s.ImportStatus, s.ExportStatus,
        s.OriginCountry, s.DestinationCountry, s.ETA, s.TotalWeight, s.TotalValue, s.Currency, s.CreatedAt,
        sup.Name AS SupplierName, b.Name AS BuyerName
    FROM Shipments s
    LEFT JOIN Suppliers sup ON s.SupplierId = sup.Id
    LEFT JOIN Buyers b ON s.BuyerId = b.Id
    WHERE s.IsDeleted = 0
    ORDER BY s.CreatedAt DESC;
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_UpdateShipmentStatus;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_GetShipmentSummary;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS sp_GetDashboardStats;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_Shipments_ShipmentNumber ON Shipments;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_Shipments_Type_Status ON Shipments;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_Shipments_ETA ON Shipments;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_ShipmentItems_ShipmentId ON ShipmentItems;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_ShipmentDocuments_ShipmentId_Type ON ShipmentDocuments;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_StatusLogs_ShipmentId_ChangedAt ON ShipmentStatusLogs;");
        }
    }
}
