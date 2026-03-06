using LogiTrack.Application.DTOs;
using LogiTrack.Application.Interfaces;
using LogiTrack.Application.Services;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Enums;
using LogiTrack.Web.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace LogiTrack.Web.Controllers;

public class ShipmentController : Controller
{
    private readonly ShipmentService _shipmentService;
    private readonly IShipmentItemRepository _itemRepo;
    private readonly ISupplierRepository _supplierRepo;
    private readonly IBuyerRepository _buyerRepo;
    private readonly IHubContext<ShipmentHub> _hub;

    public ShipmentController(
        ShipmentService shipmentService,
        IShipmentItemRepository itemRepo,
        ISupplierRepository supplierRepo,
        IBuyerRepository buyerRepo,
        IHubContext<ShipmentHub> hub)
    {
        _shipmentService = shipmentService;
        _itemRepo = itemRepo;
        _supplierRepo = supplierRepo;
        _buyerRepo = buyerRepo;
        _hub = hub;
    }

    public async Task<IActionResult> Index(ShipmentType? type = null, string? search = null)
    {
        var result = await _shipmentService.GetAllShipmentsAsync(type);
        var shipments = result.Data ?? Enumerable.Empty<ShipmentListDto>();

        if (!string.IsNullOrEmpty(search))
        {
            search = search.ToLower();
            shipments = shipments.Where(s =>
                s.ShipmentNumber.ToLower().Contains(search) ||
                (s.SupplierName?.ToLower().Contains(search) ?? false) ||
                (s.BuyerName?.ToLower().Contains(search) ?? false) ||
                s.CurrentStatus.ToLower().Contains(search));
        }

        ViewBag.CurrentType = type?.ToString();
        ViewBag.Search = search;
        return View(shipments.ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Create(ShipmentType type = ShipmentType.Import)
    {
        ViewBag.ShipmentType = type;
        ViewBag.Suppliers = await _supplierRepo.GetAllActiveAsync();
        ViewBag.Buyers = await _buyerRepo.GetAllActiveAsync();
        return View(new CreateShipmentDto { ShipmentType = type });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateShipmentDto dto)
    {
        dto.CreatedBy = User.Identity?.Name ?? "admin";

        ServiceResult<Domain.Entities.Shipment> result;
        if (dto.ShipmentType == ShipmentType.Import)
            result = await _shipmentService.CreateImportShipmentAsync(dto);
        else
            result = await _shipmentService.CreateExportShipmentAsync(dto);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            ViewBag.ShipmentType = dto.ShipmentType;
            ViewBag.Suppliers = await _supplierRepo.GetAllActiveAsync();
            ViewBag.Buyers = await _buyerRepo.GetAllActiveAsync();
            return View(dto);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Detail), new { id = result.Data!.Id });
    }

    public async Task<IActionResult> Detail(int id)
    {
        var result = await _shipmentService.GetShipmentDetailAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> UpdateStatus(int id)
    {
        var result = await _shipmentService.GetShipmentDetailAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
        return View(result.Data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(UpdateStatusDto dto)
    {
        var changedBy = User.Identity?.Name ?? "admin";
        var result = await _shipmentService.UpdateStatusAsync(dto.ShipmentId, dto.NewStatus, changedBy, dto.Notes);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(UpdateStatus), new { id = dto.ShipmentId });
        }

        // Get updated shipment for SignalR broadcast
        var shipmentResult = await _shipmentService.GetShipmentDetailAsync(dto.ShipmentId);
        if (shipmentResult.Success && shipmentResult.Data != null)
        {
            var s = shipmentResult.Data;
            await _hub.Clients.Group($"shipment-{s.ShipmentNumber}").SendAsync("StatusUpdated", new
            {
                shipmentNumber = s.ShipmentNumber,
                newStatus = dto.NewStatus,
                changedAt = DateTime.Now,
                changedBy
            });
            await _hub.Clients.Group("dashboard").SendAsync("DashboardRefresh", new
            {
                message = $"Shipment {s.ShipmentNumber} updated to {dto.NewStatus}"
            });
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Detail), new { id = dto.ShipmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _shipmentService.DeleteShipmentAsync(id);
        if (!result.Success)
            TempData["Error"] = result.Message;
        else
            TempData["Success"] = "Shipment deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddItem(AddShipmentItemDto dto)
    {
        var item = new Domain.Entities.ShipmentItem
        {
            ShipmentId = dto.ShipmentId,
            PartId = dto.PartId,
            PartNumber = dto.PartNumber,
            PartName = dto.PartName,
            Quantity = dto.Quantity,
            UnitWeight = dto.UnitWeight,
            UnitPrice = dto.UnitPrice,
            Currency = dto.Currency,
            CreatedAt = DateTime.UtcNow
        };

        await _itemRepo.AddAsync(item);

        // Recalculate totals
        var allItems = await _itemRepo.GetByShipmentIdAsync(dto.ShipmentId);
        var shipmentResult = await _shipmentService.GetShipmentDetailAsync(dto.ShipmentId);
        if (shipmentResult.Data != null)
        {
            // Update totals by getting shipment from service
        }

        TempData["Success"] = "Item added.";
        return RedirectToAction(nameof(Detail), new { id = dto.ShipmentId });
    }
}
