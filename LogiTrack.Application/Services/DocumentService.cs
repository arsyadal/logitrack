using LogiTrack.Application.DTOs;
using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Entities;
using LogiTrack.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LogiTrack.Application.Services;

public class DocumentService
{
    private readonly IShipmentDocumentRepository _documentRepo;
    private readonly IShipmentRepository _shipmentRepo;
    private readonly IConfiguration _config;
    private readonly ILogger<DocumentService> _logger;

    private static readonly string[] AllowedExtensions = [".pdf", ".jpg", ".jpeg", ".png", ".xlsx"];
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10MB

    public DocumentService(
        IShipmentDocumentRepository documentRepo,
        IShipmentRepository shipmentRepo,
        IConfiguration config,
        ILogger<DocumentService> logger)
    {
        _documentRepo = documentRepo;
        _shipmentRepo = shipmentRepo;
        _config = config;
        _logger = logger;
    }

    public async Task<ServiceResult<ShipmentDocument>> UploadDocumentAsync(
        int shipmentId, IFormFile file, DocumentType documentType, string uploadedBy)
    {
        try
        {
            var shipment = await _shipmentRepo.GetByIdAsync(shipmentId);
            if (shipment == null)
                return ServiceResult<ShipmentDocument>.Fail("Shipment not found.");

            if (file.Length > MaxFileSizeBytes)
                return ServiceResult<ShipmentDocument>.Fail("File size exceeds 10MB limit.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return ServiceResult<ShipmentDocument>.Fail($"File extension {ext} is not allowed. Allowed: .pdf, .jpg, .png, .xlsx");

            var uploadPath = _config["FileStorage:UploadPath"] ?? "wwwroot/uploads";
            var shipmentFolder = Path.Combine(uploadPath, shipmentId.ToString());
            Directory.CreateDirectory(shipmentFolder);

            var fileName = $"{documentType}_{shipmentId}_{DateTime.UtcNow:yyyyMMddHHmmss}{ext}";
            var filePath = Path.Combine(shipmentFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var document = new ShipmentDocument
            {
                ShipmentId = shipmentId,
                DocumentType = documentType,
                FileName = file.FileName,
                FilePath = filePath,
                FileSize = file.Length,
                UploadedAt = DateTime.UtcNow,
                UploadedBy = uploadedBy
            };

            await _documentRepo.AddAsync(document);
            _logger.LogInformation("Document {DocumentType} uploaded for shipment {ShipmentId}", documentType, shipmentId);
            return ServiceResult<ShipmentDocument>.Ok(document, "Document uploaded successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading document for shipment {ShipmentId}", shipmentId);
            return ServiceResult<ShipmentDocument>.Fail("Failed to upload document: " + ex.Message);
        }
    }

    public async Task<ServiceResult<IEnumerable<DocumentDto>>> GetDocumentsByShipmentAsync(int shipmentId)
    {
        try
        {
            var docs = await _documentRepo.GetByShipmentIdAsync(shipmentId);
            var dtos = docs.Select(d => new DocumentDto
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
            });
            return ServiceResult<IEnumerable<DocumentDto>>.Ok(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting documents for shipment {ShipmentId}", shipmentId);
            return ServiceResult<IEnumerable<DocumentDto>>.Fail("Failed to get documents: " + ex.Message);
        }
    }

    public async Task<ServiceResult<bool>> DeleteDocumentAsync(int documentId, string deletedBy)
    {
        try
        {
            var doc = await _documentRepo.GetByIdAsync(documentId);
            if (doc == null)
                return ServiceResult<bool>.Fail("Document not found.");

            if (File.Exists(doc.FilePath))
                File.Delete(doc.FilePath);

            await _documentRepo.DeleteAsync(documentId);
            _logger.LogInformation("Document {DocumentId} deleted by {DeletedBy}", documentId, deletedBy);
            return ServiceResult<bool>.Ok(true, "Document deleted.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting document {DocumentId}", documentId);
            return ServiceResult<bool>.Fail("Failed to delete document: " + ex.Message);
        }
    }

    public async Task<ServiceResult<ShipmentDocument>> GetDocumentAsync(int documentId)
    {
        try
        {
            var doc = await _documentRepo.GetByIdAsync(documentId);
            if (doc == null)
                return ServiceResult<ShipmentDocument>.Fail("Document not found.");
            return ServiceResult<ShipmentDocument>.Ok(doc);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting document {DocumentId}", documentId);
            return ServiceResult<ShipmentDocument>.Fail("Failed to get document: " + ex.Message);
        }
    }
}
