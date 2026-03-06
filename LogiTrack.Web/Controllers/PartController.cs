using LogiTrack.Application.Services;
using LogiTrack.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Web.Controllers;

public class PartController : Controller
{
    private readonly PartService _partService;

    public PartController(PartService partService)
    {
        _partService = partService;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _partService.GetAllPartsAsync();
        return View(result.Data ?? Enumerable.Empty<Part>());
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Part());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Part part)
    {
        part.CreatedAt = DateTime.UtcNow;
        part.CreatedBy = User.Identity?.Name ?? "admin";
        var result = await _partService.CreatePartAsync(part);

        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return View(part);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
