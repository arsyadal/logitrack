using LogiTrack.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace LogiTrack.Web.Controllers;

public class HomeController : Controller
{
    private readonly DashboardService _dashboardService;

    public HomeController(DashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        var result = await _dashboardService.GetStatsAsync();
        if (!result.Success)
        {
            ViewBag.Error = result.Message;
            return View(new LogiTrack.Application.DTOs.DashboardStatsDto());
        }
        return View(result.Data);
    }
}
