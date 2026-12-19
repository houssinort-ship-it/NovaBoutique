using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.Services;

namespace ProductManagement_DB.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin,Manager")]
public class OrdersAdminController : Controller
{
    private readonly AppDbContext context;
    private readonly IAuditService audit;
    private readonly IInvoiceService invoiceService;
    private readonly IOrderExportService exportService;

    public OrdersAdminController(
        AppDbContext context,
        IAuditService audit,
        IInvoiceService invoiceService,
        IOrderExportService exportService)
    {
        this.context = context;
        this.audit = audit;
        this.invoiceService = invoiceService;
        this.exportService = exportService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status, int page, CancellationToken cancellationToken)
    {
        var query = context.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();

        OrderStatus? filter = null;
        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status, true, out var parsed))
        {
            filter = parsed;
            query = query.Where(o => o.Status == parsed);
        }

        var total = await query.CountAsync(cancellationToken);
        var pageSize = 20;
        var currentPage = Math.Max(1, page);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        currentPage = Math.Min(currentPage, totalPages);

        var orders = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        ViewData["Status"] = filter;
        ViewData["Statuses"] = Enum.GetValues<OrderStatus>();
        ViewData["Page"] = currentPage;
        ViewData["TotalPages"] = totalPages;
        ViewData["Total"] = total;

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return NotFound();
        }

        ViewData["Statuses"] = Enum.GetValues<OrderStatus>();
        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, OrderStatus status, CancellationToken cancellationToken)
    {
        var order = await context.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        var previous = order.Status;
        order.Status = status;
        order.StatusUpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);

        await audit.LogAsync(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, User.Identity?.Name,
            "Statut de commande modifié", "Commande", order.Id.ToString(),
            $"{previous.Label()} → {status.Label()}", cancellationToken);

        TempData["SuccessMessage"] = $"Commande {order.OrderNumber ?? order.Id.ToString()} : statut « {status.Label()} ».";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Invoice(int id, CancellationToken cancellationToken)
    {
        var order = await context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return NotFound();
        }

        var pdf = invoiceService.BuildInvoice(order);
        var reference = order.OrderNumber ?? $"NOVA-{order.Id:D6}";
        return File(pdf, "application/pdf", $"facture-{reference}.pdf");
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(CancellationToken cancellationToken)
    {
        var bytes = await exportService.ToCsvAsync(cancellationToken);
        return File(bytes, "text/csv", $"commandes-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(CancellationToken cancellationToken)
    {
        var bytes = await exportService.ToExcelAsync(cancellationToken);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"commandes-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }
}
