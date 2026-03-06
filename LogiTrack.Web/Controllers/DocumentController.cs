using LogiTrack.Application.DTOs;
using LogiTrack.Application.Services;
using LogiTrack.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Web.Controllers;

public class DocumentController : Controller
{
    private readonly DocumentService _documentService;

    public DocumentController(DocumentService documentService)
    {
        _documentService = documentService;
    }

    [HttpGet]
    public IActionResult Upload(int shipmentId)
    {
        ViewBag.ShipmentId = shipmentId;
        ViewBag.DocumentTypes = Enum.GetValues<DocumentType>();
        return View(new UploadDocumentDto { ShipmentId = shipmentId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(UploadDocumentDto dto, IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["Error"] = "Please select a file.";
            ViewBag.ShipmentId = dto.ShipmentId;
            ViewBag.DocumentTypes = Enum.GetValues<DocumentType>();
            return View(dto);
        }

        var uploadedBy = User.Identity?.Name ?? "admin";
        var result = await _documentService.UploadDocumentAsync(dto.ShipmentId, file, dto.DocumentType, uploadedBy);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            ViewBag.ShipmentId = dto.ShipmentId;
            ViewBag.DocumentTypes = Enum.GetValues<DocumentType>();
            return View(dto);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction("Detail", "Shipment", new { id = dto.ShipmentId });
    }

    public async Task<IActionResult> Download(int documentId)
    {
        var result = await _documentService.GetDocumentAsync(documentId);
        if (!result.Success || result.Data == null)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction("Index", "Shipment");
        }

        var doc = result.Data;
        if (!System.IO.File.Exists(doc.FilePath))
        {
            TempData["Error"] = "File not found on server.";
            return RedirectToAction("Detail", "Shipment", new { id = doc.ShipmentId });
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(doc.FilePath);
        var contentType = GetContentType(doc.FileName);
        return File(fileBytes, contentType, doc.FileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int documentId, int shipmentId)
    {
        var deletedBy = User.Identity?.Name ?? "admin";
        var result = await _documentService.DeleteDocumentAsync(documentId, deletedBy);

        if (!result.Success)
            TempData["Error"] = result.Message;
        else
            TempData["Success"] = "Document deleted.";

        return RedirectToAction("Detail", "Shipment", new { id = shipmentId });
    }

    private static string GetContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".pdf" => "application/pdf",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => "application/octet-stream"
        };
    }
}
