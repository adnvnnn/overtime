using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Overtime.Data;
using Overtime.Data.Entities.Catalog;
using Overtime.Data.Entities.Users;
using Overtime.Web.Resources;

namespace Overtime.Web.Services.Catalog;

public record ReviewLine(int Id, int UserId, string ReviewerName, int Rating, string? Comment, DateTime CreatedAt, ReviewStatus Status);

public class ReviewService(IDbContextFactory<AppDbContext> dbFactory, IStringLocalizer<AppStrings> localizer)
{
    public async Task<List<ReviewLine>> GetProductReviewsAsync(int productId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var reviews = await db.Reviews
            .Where(r => r.ProductId == productId && r.Status == ReviewStatus.Approved)
            .Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return reviews.Select(ToLine).ToList();
    }

    public async Task<ReviewLine?> GetUserReviewAsync(int productId, int userId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var review = await db.Reviews.Include(r => r.User)
            .FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId);
        return review is null ? null : ToLine(review);
    }

    public async Task<bool> SubmitReviewAsync(int productId, int userId, int rating, string? comment)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        db.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment,
            Status = ReviewStatus.Pending,
            CreatedAt = DateTime.UtcNow,
        });

        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            // The unique product/user index also protects against simultaneous submissions.
            return false;
        }
    }

    public async Task<bool> CancelPendingAsync(int reviewId, int productId, int userId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        return await db.Reviews.Where(r => r.Id == reviewId && r.ProductId == productId
            && r.UserId == userId && r.Status == ReviewStatus.Pending).ExecuteDeleteAsync() == 1;
    }

    private ReviewLine ToLine(Review review) =>
        new(review.Id, review.UserId, DisplayName(review.User), review.Rating, review.Comment, review.CreatedAt, review.Status);

    private string DisplayName(User? user)
    {
        if (user is null)
            return localizer["Service_AnonymousUser"];
        if (!string.IsNullOrWhiteSpace(user.FullName))
            return user.FullName;

        var phone = user.PhoneNumber;
        var suffix = phone.Length >= 4 ? phone[^4..] : phone;
        return localizer["Service_UserWithPhoneSuffix", suffix];
    }
}
