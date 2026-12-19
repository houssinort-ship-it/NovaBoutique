using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Manager")]
public class CustomersAdminController : Controller
{
    private readonly AppDbContext context;

    public CustomersAdminController(AppDbContext context)
    {
        this.context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await context.Users
            .AsNoTracking()
            .Select(u => new { u.Id, u.Email, u.UserName })
            .ToListAsync(cancellationToken);

        var orders = await context.Orders
            .AsNoTracking()
            .Select(o => new { o.UserId, o.TotalAmount, o.OrderDate })
            .ToListAsync(cancellationToken);

        var rows = users
            .Select(u =>
            {
                var mine = orders.Where(o => o.UserId == u.Id).ToList();
                return new CustomerRow(
                    u.Id,
                    u.Email ?? u.UserName ?? "—",
                    mine.Count,
                    (decimal)mine.Sum(o => o.TotalAmount),
                    mine.Count == 0 ? null : mine.Max(o => o.OrderDate));
            })
            .OrderByDescending(r => r.TotalSpent)
            .ThenBy(r => r.Email)
            .ToList();

        return View(rows);
    }
}
