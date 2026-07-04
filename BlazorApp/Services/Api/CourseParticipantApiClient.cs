using Application.DTOs.CourseParticipantDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class CourseParticipantApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<Result<List<GetCourseParticipantDto>>> GetByCourseAsync(int courseId)
        => GetResultAsync<List<GetCourseParticipantDto>>($"api/courses/{courseId}/participants");
}
