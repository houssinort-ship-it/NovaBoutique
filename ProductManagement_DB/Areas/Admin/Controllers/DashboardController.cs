using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Manager")]
public class DashboardController : Controller
{
    private readonly IAdminDashboardService dashboardService;

    public DashboardController(IAdminDashboardService dashboardService)
    {
        this.dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // Le Manager ne voit pas le chiffre d'affaires.
        var showRevenue = User.IsInRole("Admin");
        var model = await dashboardService.GetAsync(showRevenue, cancellationToken);
        return View(model);
    }
}
