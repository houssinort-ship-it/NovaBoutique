using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Manager")]
public class AuditController : Controller
{
    private readonly IAuditService audit;

    public AuditController(IAuditService audit)
    {
        this.audit = audit;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var logs = await audit.RecentAsync(300, cancellationToken);
        return View(logs);
    }
}
