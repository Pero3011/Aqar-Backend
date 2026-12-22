using Aqar.API.Data;
using Aqar.API.DTOs;
using Aqar.API.Enums;
using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Services
{
    public interface IReviewService
    {
        Task<PropertyReviewsResponse?> GetPropertyReviewsAsync(Guid propertyId, Guid? userId = null);
        Task<ReviewResult> AddReviewAsync(Guid userId, Guid propertyId, CreateReviewRequest request);
    }

    public class ReviewService : IReviewService
    {
        private readonly AqarDbContext _context;

        public ReviewService(AqarDbContext context)
        {
            _context = context;
        }

        public async Task<PropertyReviewsResponse?> GetPropertyReviewsAsync(Guid propertyId, Guid? userId = null)
        {
            var propertyExists = await _context.Properties
                .AsNoTracking()
                .AnyAsync(p => p.PropertyId == propertyId);

            if (!propertyExists)
                return null;

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.PropertyId == propertyId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewResponse(
                    r.ReviewId,
                    r.Client.FullName,
                    r.Rating,
                    r.Comment,
                    r.CreatedAt))
                .ToListAsync();

            var reviewCount = reviews.Count;
            var averageRating = reviewCount > 0
                ? Math.Round(reviews.Average(r => r.Rating), 1)
                : 0.0;

            var canReview = false;
            if (userId.HasValue)
            {
                var hasConfirmedViewing = await _context.Appointments
                    .AsNoTracking()
                    .AnyAsync(a => a.ClientId == userId.Value
                                && a.PropertyId == propertyId
                                && a.AppointmentStatus == AppointmentStatus.Confirmed);

                if (hasConfirmedViewing)
                {
                    var alreadyReviewed = await _context.Reviews
                        .AsNoTracking()
                        .AnyAsync(r => r.ClientId == userId.Value && r.PropertyId == propertyId);

                    canReview = !alreadyReviewed;
                }
            }

            return new PropertyReviewsResponse(averageRating, reviewCount, canReview, reviews);
        }

        public async Task<ReviewResult> AddReviewAsync(Guid userId, Guid propertyId, CreateReviewRequest request)
        {
            var propertyExists = await _context.Properties
                .AsNoTracking()
                .AnyAsync(p => p.PropertyId == propertyId);

            if (!propertyExists)
                return ReviewResult.Failure("Property not found.", ReviewErrorType.NotFound);

            var hasConfirmedViewing = await _context.Appointments
                .AsNoTracking()
                .AnyAsync(a => a.ClientId == userId
                            && a.PropertyId == propertyId
                            && a.AppointmentStatus == AppointmentStatus.Confirmed);

            if (!hasConfirmedViewing)
            {
                return ReviewResult.Failure(
                    "Only clients with a confirmed viewing for this property can submit a review.",
                    ReviewErrorType.Forbidden);
            }

            var alreadyReviewed = await _context.Reviews
                .AsNoTracking()
                .AnyAsync(r => r.ClientId == userId && r.PropertyId == propertyId);

            if (alreadyReviewed)
            {
                return ReviewResult.Failure(
                    "You have already submitted a review for this property.",
                    ReviewErrorType.Conflict);
            }

            var trimmedComment = request.Comment.Trim();
            if (trimmedComment.Length < 10)
            {
                return ReviewResult.Failure(
                    "Please write at least 10 characters about your experience.",
                    ReviewErrorType.BadRequest);
            }

            var authorName = await _context.Users
                .AsNoTracking()
                .Where(u => u.UserId == userId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync();

            if (authorName == null)
                return ReviewResult.Failure("User not found.", ReviewErrorType.NotFound);

            var review = new Review
            {
                ReviewId = Guid.NewGuid(),
                ClientId = userId,
                PropertyId = propertyId,
                Rating = request.Rating,
                Comment = trimmedComment,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return ReviewResult.Success(new ReviewResponse(
                review.ReviewId,
                authorName,
                review.Rating,
                review.Comment,
                review.CreatedAt));
        }
    }
}
