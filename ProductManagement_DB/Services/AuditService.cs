using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;

namespace ProductManagement_DB.Services;

/// <summary>Journal d'audit des actions du back-office.</summary>
public interface IAuditService
{
    Task LogAsync(string? userId, string? userEmail, string action, string entityType, string? entityId, string? details, CancellationToken cancellationToken);

    Task<IReadOnlyList<AuditLog>> RecentAsync(int take, CancellationToken cancellationToken);
}

public sealed class AuditService : IAuditService
{
    private readonly AppDbContext context;

    public AuditService(AppDbContext context)
    {
        this.context = context;
    }

    public async Task LogAsync(string? userId, string? userEmail, string action, string entityType, string? entityId, string? details, CancellationToken cancellationToken)
    {
        context.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            UserEmail = userEmail,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details
        });

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AuditLog>> RecentAsync(int take, CancellationToken cancellationToken) =>
        await context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync(cancellationToken);
}
