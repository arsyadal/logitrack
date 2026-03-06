using LogiTrack.Domain.Enums;

namespace LogiTrack.Application.DTOs;

public class DocumentDto
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string DocumentTypeName { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? UploadedBy { get; set; }
    public string? Notes { get; set; }
}

public class UploadDocumentDto
{
    public int ShipmentId { get; set; }
    public DocumentType DocumentType { get; set; }
    public string? Notes { get; set; }
    public string UploadedBy { get; set; } = "System";
}
