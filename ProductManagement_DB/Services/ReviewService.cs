using Microsoft.EntityFrameworkCore;
using ProductManagement_DB.Models;
using ProductManagement_DB.ViewModels;

namespace ProductManagement_DB.Services;

public sealed record ReviewResult(bool Success, string? Error)
{
    public static ReviewResult Ok() => new(true, null);
    public static ReviewResult Fail(string error) => new(false, error);
}

/// <summary>
/// Avis clients : réservés aux acheteurs vérifiés, un seul par article et par client,
/// publiés après modération. La moyenne de l'article est recalculée à l'approbation.
/// </summary>
public interface IReviewService
{
    Task<bool> HasPurchasedAsync(string userId, int productId, CancellationToken cancellationToken);

    Task<bool> HasReviewedAsync(string userId, int productId, CancellationToken cancellationToken);

    Task<ReviewResult> AddAsync(string userId, int productId, int rating, string? comment, CancellationToken cancellationToken);

    Task<ProductReviewsViewModel> GetForProductAsync(int productId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Review>> GetPendingAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Review>> GetAllAsync(CancellationToken cancellationToken);

    Task<ReviewResult> ApproveAsync(int reviewId, CancellationToken cancellationToken);

    Task<ReviewResult> RejectAsync(int reviewId, CancellationToken cancellationToken);
}

public sealed class ReviewService : IReviewService
{
    private readonly AppDbContext context;

    public ReviewService(AppDbContext context)
    {
        this.context = context;
    }

    public Task<bool> HasPurchasedAsync(string userId, int productId, CancellationToken cancellationToken) =>
        context.Orders.AnyAsync(o => o.UserId == userId && o.Items.Any(i => i.ProductId == productId), cancellationToken);

    public Task<bool> HasReviewedAsync(string userId, int productId, CancellationToken cancellationToken) =>
        context.Reviews.AnyAsync(r => r.UserId == userId && r.ProductId == productId, cancellationToken);

    public async Task<ReviewResult> AddAsync(string userId, int productId, int rating, string? comment, CancellationToken cancellationToken)
    {
        if (rating is < 1 or > 5)
        {
            return ReviewResult.Fail("Choisissez une note entre 1 et 5 étoiles.");
        }

        if (!string.IsNullOrWhiteSpace(comment) && comment.Trim().Length > 1500)
        {
            return ReviewResult.Fail("Votre commentaire est trop long (1500 caractères maximum).");
        }

        if (!await HasPurchasedAsync(userId, productId, cancellationToken))
        {
            return ReviewResult.Fail("Seuls les clients ayant acheté cet article peuvent laisser un avis.");
        }

        if (await HasReviewedAsync(userId, productId, cancellationToken))
        {
            return ReviewResult.Fail("Vous avez déjà laissé un avis sur cet article.");
        }

        context.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            IsApproved = false
        });

        await context.SaveChangesAsync(cancellationToken);
        return ReviewResult.Ok();
    }

    public async Task<ProductReviewsViewModel> GetForProductAsync(int productId, CancellationToken cancellationToken)
    {
        var raw = await context.Reviews
            .AsNoTracking()
            .Where(r => r.ProductId == productId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new { r.Rating, r.Comment, r.CreatedAt, Email = r.User!.Email })
            .ToListAsync(cancellationToken);

        if (raw.Count == 0)
        {
            return ProductReviewsViewModel.Empty;
        }

        var distribution = Enumerable.Range(1, 5).ToDictionary(star => star, star => raw.Count(r => r.Rating == star));

        return new ProductReviewsViewModel
        {
            Reviews = raw.Select(r => new ReviewView(
                    Author: string.IsNullOrWhiteSpace(r.Email) ? "Client NØVA" : MaskEmail(r.Email),
                    Rating: r.Rating,
                    Comment: r.Comment,
                    CreatedAt: r.CreatedAt))
                .ToList(),
            Average = Math.Round(raw.Average(r => r.Rating), 2),
            Count = raw.Count,
            Distribution = distribution
        };
    }

    public async Task<IReadOnlyList<Review>> GetPendingAsync(CancellationToken cancellationToken) =>
        await context.Reviews
            .AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.User)
            .Where(r => !r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Review>> GetAllAsync(CancellationToken cancellationToken) =>
        await context.Reviews
            .AsNoTracking()
            .Include(r => r.Product)
            .Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<ReviewResult> ApproveAsync(int reviewId, CancellationToken cancellationToken)
    {
        var review = await context.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null)
        {
            return ReviewResult.Fail("Avis introuvable.");
        }

        review.IsApproved = true;
        review.ModeratedAt = DateTime.UtcNow;
        await context.SaveChangesAsync(cancellationToken);
        await RecalculateProductRatingAsync(review.ProductId, cancellationToken);
        return ReviewResult.Ok();
    }

    public async Task<ReviewResult> RejectAsync(int reviewId, CancellationToken cancellationToken)
    {
        var review = await context.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review is null)
        {
            return ReviewResult.Fail("Avis introuvable.");
        }

        var productId = review.ProductId;
        context.Reviews.Remove(review);
        await context.SaveChangesAsync(cancellationToken);
        await RecalculateProductRatingAsync(productId, cancellationToken);
        return ReviewResult.Ok();
    }

    private async Task RecalculateProductRatingAsync(int productId, CancellationToken cancellationToken)
    {
        var ratings = await context.Reviews
            .Where(r => r.ProductId == productId && r.IsApproved)
            .Select(r => r.Rating)
            .ToListAsync(cancellationToken);

        var product = await context.Products.FirstOrDefaultAsync(p => p.ProductId == productId, cancellationToken);
        if (product is null)
        {
            return;
        }

        product.RatingCount = ratings.Count;
        product.RatingAverage = ratings.Count == 0 ? 0 : Math.Round(ratings.Average(), 2);
        await context.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Masque l'e-mail pour ne jamais publier l'adresse complète du client.</summary>
    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1)
        {
            return "Client NØVA";
        }

        var visible = email[..1];
        return $"{visible}***{email[at..]}";
    }
}
