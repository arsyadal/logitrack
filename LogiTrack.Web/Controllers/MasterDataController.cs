using LogiTrack.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Web.Controllers;

public class MasterDataController : Controller
{
    private readonly ISupplierRepository _supplierRepo;
    private readonly IBuyerRepository _buyerRepo;

    public MasterDataController(ISupplierRepository supplierRepo, IBuyerRepository buyerRepo)
    {
        _supplierRepo = supplierRepo;
        _buyerRepo = buyerRepo;
    }

    public async Task<IActionResult> Suppliers()
    {
        var suppliers = await _supplierRepo.GetAllActiveAsync();
        return View(suppliers);
    }

    public async Task<IActionResult> Buyers()
    {
        var buyers = await _buyerRepo.GetAllActiveAsync();
        return View(buyers);
    }
}
