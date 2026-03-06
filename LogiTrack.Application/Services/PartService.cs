using LogiTrack.Application.Interfaces;
using LogiTrack.Domain.Common;
using LogiTrack.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace LogiTrack.Application.Services;

public class PartService
{
    private readonly IPartRepository _partRepo;
    private readonly ILogger<PartService> _logger;

    public PartService(IPartRepository partRepo, ILogger<PartService> logger)
    {
        _partRepo = partRepo;
        _logger = logger;
    }

    public async Task<ServiceResult<IEnumerable<Part>>> GetAllPartsAsync()
    {
        try
        {
            var parts = await _partRepo.GetAllActiveAsync();
            return ServiceResult<IEnumerable<Part>>.Ok(parts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting parts");
            return ServiceResult<IEnumerable<Part>>.Fail("Failed to get parts: " + ex.Message);
        }
    }

    public async Task<ServiceResult<Part>> CreatePartAsync(Part part)
    {
        try
        {
            var existing = await _partRepo.GetByPartNumberAsync(part.PartNumber);
            if (existing != null)
                return ServiceResult<Part>.Fail($"Part number {part.PartNumber} already exists.");

            await _partRepo.AddAsync(part);
            return ServiceResult<Part>.Ok(part, "Part created.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating part");
            return ServiceResult<Part>.Fail("Failed to create part: " + ex.Message);
        }
    }
}
