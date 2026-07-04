using Application.Common;
using Application.DTOs.ReviewDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class ReviewApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetReviewDto>> GetFilteredAsync(ReviewFilterDto filter) =>
        GetPagedAsync<GetReviewDto>($"api/reviews{QueryStringBuilder.Build(filter)}");

    // Delete lives under the course-scoped route on the backend, but only the review id is
    // actually used to locate the row - courseId just needs to be a valid segment.
    public Task<Result<string>> DeleteAsync(int courseId, int reviewId) =>
        DeleteAsync($"api/courses/{courseId}/reviews/{reviewId}");
}
