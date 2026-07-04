using Application.Common;
using Application.DTOs.LessonDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class LessonApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetLessonDto>> GetByCourseAsync(int courseId, int page = 1, int pageSize = 50) =>
        GetPagedAsync<GetLessonDto>($"api/courses/{courseId}/lessons?CourseId={courseId}&Page={page}&PageSize={pageSize}");

    public Task<Result<string>> CreateAsync(int courseId, CreateLessonDto dto) =>
        PostAsync($"api/courses/{courseId}/lessons", dto);

    public Task<Result<string>> UpdateAsync(int courseId, int lessonId, UpdateLessonDto dto) =>
        PutAsync($"api/courses/{courseId}/lessons/{lessonId}", dto);

    public Task<Result<string>> DeleteAsync(int courseId, int lessonId) =>
        DeleteAsync($"api/courses/{courseId}/lessons/{lessonId}");
}
