using System.ComponentModel.DataAnnotations;

namespace Aqar.API.DTOs
{
    public record CreateReviewRequest(
        [Required, Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
        int Rating,

        [Required, MinLength(10, ErrorMessage = "Comment must be at least 10 characters."), MaxLength(1000)]
        string Comment
    );

    public record ReviewResponse(
        Guid ReviewId,
        string AuthorName,
        int Rating,
        string? Comment,
        DateTime CreatedAt
    );

    public record PropertyReviewsResponse(
        double AverageRating,
        int ReviewCount,
        bool CanReview,
        List<ReviewResponse> Reviews
    );

    public enum ReviewErrorType
    {
        NotFound,
        Forbidden,
        Conflict,
        BadRequest
    }

    public record ReviewResult(
        bool IsSuccess,
        ReviewResponse? Data = null,
        string? ErrorMessage = null,
        ReviewErrorType? ErrorType = null
    )
    {
        public static ReviewResult Success(ReviewResponse data) =>
            new(true, Data: data);

        public static ReviewResult Failure(string message, ReviewErrorType type) =>
            new(false, ErrorMessage: message, ErrorType: type);
    }
}
