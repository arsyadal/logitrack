using LogiTrack.Application.DTOs;
using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace LogiTrack.Application.Services;

public class ShipmentService
{
    private readonly IShipmentRepository _shipmentRepo;
    private readonly IShipmentDocumentRepository _documentRepo;
    private readonly ILogger<ShipmentService> _logger;

    public ShipmentService(
        IShipmentRepository shipmentRepo,
        IShipmentDocumentRepository documentRepo,
        ILogger<ShipmentService> logger)
    {
        _shipmentRepo = shipmentRepo;
        _documentRepo = documentRepo;
        _logger = logger;
    }

    public async Task<ServiceResult<Shipment>> CreateImportShipmentAsync(CreateShipmentDto dto)
    {
        try
        {
            var shipmentNumber = await _shipmentRepo.GenerateShipmentNumberAsync(ShipmentType.Import);
            var shipment = new Shipment
            {
                ShipmentNumber = shipmentNumber,
                ShipmentType = ShipmentType.Import,
                SupplierId = dto.SupplierId,
                OriginCountry = dto.OriginCountry,
                DestinationCountry = dto.DestinationCountry ?? "ID",
                ImportStatus = ImportStatus.Draft,
                ETD = dto.ETD,
                ETA = dto.ETA,
                Currency = dto.Currency,
                Notes = dto.Notes,
                CreatedBy = dto.CreatedBy
            };

            await _shipmentRepo.AddAsync(shipment);
            _logger.LogInformation("Created import shipment {ShipmentNumber}", shipmentNumber);
            return ServiceResult<Shipment>.Ok(shipment, $"Import shipment {shipmentNumber} created.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating import shipment");
            return ServiceResult<Shipment>.Fail("Failed to create import shipment: " + ex.Message);
        }
    }

    public async Task<ServiceResult<Shipment>> CreateExportShipmentAsync(CreateShipmentDto dto)
    {
        try
        {
            var shipmentNumber = await _shipmentRepo.GenerateShipmentNumberAsync(ShipmentType.Export);
            var shipment = new Shipment
            {
                ShipmentNumber = shipmentNumber,
                ShipmentType = ShipmentType.Export,
                BuyerId = dto.BuyerId,
                OriginCountry = dto.OriginCountry ?? "ID",
                DestinationCountry = dto.DestinationCountry,
                ExportStatus = ExportStatus.Draft,
                ETD = dto.ETD,
                ETA = dto.ETA,
                Currency = dto.Currency,
                Notes = dto.Notes,
                CreatedBy = dto.CreatedBy
            };

            await _shipmentRepo.AddAsync(shipment);
            _logger.LogInformation("Created export shipment {ShipmentNumber}", shipmentNumber);
            return ServiceResult<Shipment>.Ok(shipment, $"Export shipment {shipmentNumber} created.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating export shipment");
            return ServiceResult<Shipment>.Fail("Failed to create export shipment: " + ex.Message);
        }
    }

    public async Task<ServiceResult<bool>> UpdateStatusAsync(int shipmentId, string newStatus, string changedBy, string? notes)
    {
        try
        {
            var shipment = await _shipmentRepo.GetByIdWithDetailsAsync(shipmentId);
            if (shipment == null)
                return ServiceResult<bool>.Fail("Shipment not found.");

            // BR-08: Validate required documents
            if (shipment.ShipmentType == ShipmentType.Import && newStatus == ImportStatus.InTransit.ToString())
            {
                var hasInvoice = await _documentRepo.HasDocumentTypeAsync(shipmentId, DocumentType.Invoice);
                var hasPackingList = await _documentRepo.HasDocumentTypeAsync(shipmentId, DocumentType.PackingList);
                if (!hasInvoice || !hasPackingList)
                    return ServiceResult<bool>.Fail("Invoice and Packing List documents are required before moving to In Transit.");
            }

            if (shipment.ShipmentType == ShipmentType.Export && newStatus == ExportStatus.Dispatched.ToString())
            {
                var hasDeliveryNote = await _documentRepo.HasDocumentTypeAsync(shipmentId, DocumentType.DeliveryNote);
                if (!hasDeliveryNote)
                    return ServiceResult<bool>.Fail("Delivery Note document is required before dispatching.");
            }

            var success = await _shipmentRepo.UpdateStatusAsync(shipmentId, newStatus, changedBy, notes ?? "");
            if (!success)
                return ServiceResult<bool>.Fail("Status update failed. Ensure the new status is one step ahead of current.");

            return ServiceResult<bool>.Ok(true, $"Status updated to {newStatus}.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for shipment {ShipmentId}", shipmentId);
            return ServiceResult<bool>.Fail("Failed to update status: " + ex.Message);
        }
    }

    public async Task<ServiceResult<ShipmentDetailDto>> GetShipmentDetailAsync(int id)
    {
        try
        {
            var shipment = await _shipmentRepo.GetByIdWithDetailsAsync(id);
            if (shipment == null)
                return ServiceResult<ShipmentDetailDto>.Fail("Shipment not found.");

            var dto = MapToDetailDto(shipment);
            return ServiceResult<ShipmentDetailDto>.Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting shipment detail {ShipmentId}", id);
            return ServiceResult<ShipmentDetailDto>.Fail("Failed to get shipment detail: " + ex.Message);
        }
    }

    public async Task<ServiceResult<IEnumerable<ShipmentListDto>>> GetAllShipmentsAsync(ShipmentType? type = null)
    {
        try
        {
            var shipments = await _shipmentRepo.GetAllAsync(type);
            var dtos = shipments.Select(MapToListDto);
            return ServiceResult<IEnumerable<ShipmentListDto>>.Ok(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all shipments");
            return ServiceResult<IEnumerable<ShipmentListDto>>.Fail("Failed to get shipments: " + ex.Message);
        }
    }

    public async Task<ServiceResult<bool>> DeleteShipmentAsync(int id)
    {
        try
        {
            var shipment = await _shipmentRepo.GetByIdAsync(id);
            if (shipment == null)
                return ServiceResult<bool>.Fail("Shipment not found.");

            if (!shipment.CanDelete)
                return ServiceResult<bool>.Fail("Shipment cannot be deleted after Draft status.");

            shipment.IsDeleted = true;
            shipment.UpdatedAt = DateTime.UtcNow;
            await _shipmentRepo.UpdateAsync(shipment);
            return ServiceResult<bool>.Ok(true, "Shipment deleted.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting shipment {ShipmentId}", id);
            return ServiceResult<bool>.Fail("Failed to delete shipment: " + ex.Message);
        }
    }

    private ShipmentDetailDto MapToDetailDto(Shipment s)
    {
        var allStatuses = s.ShipmentType == ShipmentType.Import
            ? Enum.GetNames<ImportStatus>().ToList()
            : Enum.GetNames<ExportStatus>().ToList();

        var completedStatuses = s.StatusLogs
            .OrderBy(l => l.ChangedAt)
            .Select(l => l.StatusTo)
            .Distinct()
            .ToList();

        // Determine next status
        string? nextStatus = null;
        if (s.ShipmentType == ShipmentType.Import && s.ImportStatus.HasValue)
        {
            var next = (int)s.ImportStatus.Value + 1;
            if (Enum.IsDefined(typeof(ImportStatus), next))
                nextStatus = ((ImportStatus)next).ToString();
        }
        else if (s.ShipmentType == ShipmentType.Export && s.ExportStatus.HasValue)
        {
            var next = (int)s.ExportStatus.Value + 1;
            if (Enum.IsDefined(typeof(ExportStatus), next))
                nextStatus = ((ExportStatus)next).ToString();
        }

        return new ShipmentDetailDto
        {
            Id = s.Id,
            ShipmentNumber = s.ShipmentNumber,
            ShipmentType = s.ShipmentType.ToString(),
            SupplierId = s.SupplierId,
            BuyerId = s.BuyerId,
            SupplierName = s.Supplier?.Name,
            BuyerName = s.Buyer?.Name,
            OriginCountry = s.OriginCountry,
            DestinationCountry = s.DestinationCountry,
            CurrentStatus = s.CurrentStatus,
            NextStatus = nextStatus,
            ETD = s.ETD,
            ETA = s.ETA,
            ActualArrival = s.ActualArrival,
            TotalWeight = s.TotalWeight,
            TotalValue = s.TotalValue,
            Currency = s.Currency,
            Notes = s.Notes,
            CreatedAt = s.CreatedAt,
            CanDelete = s.CanDelete,
            AllStatuses = allStatuses,
            CompletedStatuses = completedStatuses,
            Items = s.Items.Select(i => new ShipmentItemDto
            {
                Id = i.Id,
                ShipmentId = i.ShipmentId,
                PartId = i.PartId,
                PartNumber = i.PartNumber,
                PartName = i.PartName,
                Quantity = i.Quantity,
                UnitWeight = i.UnitWeight,
                UnitPrice = i.UnitPrice,
                Currency = i.Currency,
                TotalWeight = i.TotalWeight,
                TotalPrice = i.TotalPrice
            }).ToList(),
            Documents = s.Documents.Select(d => new DocumentDto
            {
                Id = d.Id,
                ShipmentId = d.ShipmentId,
                DocumentType = d.DocumentType,
                DocumentTypeName = d.DocumentType.ToString(),
                FileName = d.FileName,
                FileSize = d.FileSize,
                UploadedAt = d.UploadedAt,
                UploadedBy = d.UploadedBy,
                Notes = d.Notes
            }).ToList(),
            StatusLogs = s.StatusLogs.OrderByDescending(l => l.ChangedAt).Select(l => new StatusLogDto
            {
                StatusFrom = l.StatusFrom,
                StatusTo = l.StatusTo,
                ChangedAt = l.ChangedAt,
                ChangedBy = l.ChangedBy,
                Notes = l.Notes
            }).ToList()
        };
    }

    private ShipmentListDto MapToListDto(Shipment s) => new()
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
    };
}
