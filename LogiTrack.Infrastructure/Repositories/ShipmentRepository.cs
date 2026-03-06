using LogiTrack.Application.DTOs;
using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;
using LogiTrack.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LogiTrack.Infrastructure.Repositories;

public class ShipmentRepository : IShipmentRepository
{
    private readonly AppDbContext _context;

    public ShipmentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Shipment?> GetByIdAsync(int id)
        => await _context.Shipments.FirstOrDefaultAsync(s => s.Id == id);

    public async Task<Shipment?> GetByIdWithDetailsAsync(int id)
        => await _context.Shipments
            .Include(s => s.Supplier)
            .Include(s => s.Buyer)
            .Include(s => s.Items).ThenInclude(i => i.Part)
            .Include(s => s.Documents)
            .Include(s => s.StatusLogs)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<Shipment?> GetByShipmentNumberAsync(string number)
        => await _context.Shipments
            .Include(s => s.Supplier)
            .Include(s => s.Buyer)
            .Include(s => s.StatusLogs)
            .FirstOrDefaultAsync(s => s.ShipmentNumber == number);

    public async Task<IEnumerable<Shipment>> GetAllAsync(ShipmentType? type = null)
    {
        var query = _context.Shipments
            .Include(s => s.Supplier)
            .Include(s => s.Buyer)
            .AsQueryable();

        if (type.HasValue)
            query = query.Where(s => s.ShipmentType == type.Value);

        return await query.OrderByDescending(s => s.CreatedAt).ToListAsync();
    }

    public async Task<IEnumerable<Shipment>> GetActiveAsync()
        => await _context.Shipments
            .Include(s => s.Supplier)
            .Include(s => s.Buyer)
            .Where(s =>
                (s.ShipmentType == ShipmentType.Import && s.ImportStatus != ImportStatus.Completed && s.ImportStatus != ImportStatus.Draft) ||
                (s.ShipmentType == ShipmentType.Export && s.ExportStatus != ExportStatus.Completed && s.ExportStatus != ExportStatus.Draft))
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

    public async Task<IEnumerable<Shipment>> GetOverdueAsync()
        => await _context.Shipments
            .Include(s => s.Supplier)
            .Include(s => s.Buyer)
            .Where(s => s.ETA < DateTime.UtcNow &&
                s.ImportStatus != ImportStatus.Completed &&
                s.ExportStatus != ExportStatus.Completed)
            .OrderBy(s => s.ETA)
            .ToListAsync();

    public async Task AddAsync(Shipment shipment)
    {
        await _context.Shipments.AddAsync(shipment);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Shipment shipment)
    {
        _context.Shipments.Update(shipment);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateStatusAsync(int shipmentId, string newStatus, string changedBy, string notes)
    {
        try
        {
            var shipmentIdParam = new SqlParameter("@ShipmentId", shipmentId);
            var newStatusParam = new SqlParameter("@NewStatus", newStatus);
            var changedByParam = new SqlParameter("@ChangedBy", changedBy);
            var notesParam = new SqlParameter("@Notes", notes ?? (object)DBNull.Value);
            var resultParam = new SqlParameter("@Result", System.Data.SqlDbType.Int)
            {
                Direction = System.Data.ParameterDirection.Output
            };

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC sp_UpdateShipmentStatus @ShipmentId, @NewStatus, @ChangedBy, @Notes, @Result OUTPUT",
                shipmentIdParam, newStatusParam, changedByParam, notesParam, resultParam);

            return (int)resultParam.Value == 1;
        }
        catch
        {
            return false;
        }
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var today = DateTime.UtcNow.Date;

        var totalImportActive = await _context.Shipments
            .Where(s => s.ShipmentType == ShipmentType.Import &&
                s.ImportStatus != ImportStatus.Completed &&
                s.ImportStatus != ImportStatus.Draft)
            .CountAsync();

        var totalExportActive = await _context.Shipments
            .Where(s => s.ShipmentType == ShipmentType.Export &&
                s.ExportStatus != ExportStatus.Completed &&
                s.ExportStatus != ExportStatus.Draft)
            .CountAsync();

        var totalImportToday = await _context.Shipments
            .Where(s => s.ShipmentType == ShipmentType.Import && s.CreatedAt.Date == today)
            .CountAsync();

        var totalExportToday = await _context.Shipments
            .Where(s => s.ShipmentType == ShipmentType.Export && s.CreatedAt.Date == today)
            .CountAsync();

        var totalOverdue = await _context.Shipments
            .Where(s => s.ETA < DateTime.UtcNow &&
                s.ImportStatus != ImportStatus.Completed &&
                s.ExportStatus != ExportStatus.Completed)
            .CountAsync();

        var recentShipments = await _context.Shipments
            .Include(s => s.Supplier)
            .Include(s => s.Buyer)
            .OrderByDescending(s => s.CreatedAt)
            .Take(10)
            .ToListAsync();

        return new DashboardStatsDto
        {
            TotalImportActive = totalImportActive,
            TotalExportActive = totalExportActive,
            TotalImportToday = totalImportToday,
            TotalExportToday = totalExportToday,
            TotalOverdue = totalOverdue,
            RecentShipments = recentShipments.Select(s => new ShipmentListDto
            {
                Id = s.Id,
                ShipmentNumber = s.ShipmentNumber,
                ShipmentType = s.ShipmentType.ToString(),
                SupplierName = s.Supplier?.Name,
                BuyerName = s.Buyer?.Name,
                OriginCountry = s.OriginCountry,
                DestinationCountry = s.DestinationCountry,
                CurrentStatus = s.CurrentStatus,
                ETA = s.ETA,
                TotalWeight = s.TotalWeight,
                TotalValue = s.TotalValue,
                Currency = s.Currency,
                CreatedAt = s.CreatedAt,
                IsOverdue = s.ETA.HasValue && s.ETA.Value < DateTime.UtcNow && s.CurrentStatus != "Completed"
            }).ToList()
        };
    }

    public async Task<string> GenerateShipmentNumberAsync(ShipmentType type)
    {
        var prefix = type == ShipmentType.Import ? "IMP" : "EXP";
        var yearMonth = DateTime.UtcNow.ToString("yyyyMM");
        var pattern = $"{prefix}-{yearMonth}-%";

        var lastNumber = await _context.Shipments
            .IgnoreQueryFilters()
            .Where(s => EF.Functions.Like(s.ShipmentNumber, pattern))
            .OrderByDescending(s => s.ShipmentNumber)
            .Select(s => s.ShipmentNumber)
            .FirstOrDefaultAsync();

        int sequence = 1;
        if (lastNumber != null)
        {
            var parts = lastNumber.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out var lastSeq))
                sequence = lastSeq + 1;
        }

        return $"{prefix}-{yearMonth}-{sequence:D4}";
    }
}
