using Application.Common;
using Application.DTOs.CourseDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class CourseApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetCourseDto>> GetFilteredAsync(CourseFilterDto filter) =>
        GetPagedAsync<GetCourseDto>($"api/courses{QueryStringBuilder.Build(filter)}");

    public Task<Result<GetCourseDto?>> GetByIdAsync(int id) => GetResultAsync<GetCourseDto?>($"api/courses/{id}");

    public Task<Result<string>> CreateAsync(CreateCourseDto dto) => PostAsync("api/courses", dto);

    public Task<Result<string>> UpdateAsync(int id, UpdateCourseDto dto) => PutAsync($"api/courses/{id}", dto);

    public Task<Result<string>> SetPublishedAsync(int id, bool isPublished) =>
        PatchAsync($"api/courses/{id}/publish", isPublished);

    public Task<Result<string>> DeleteAsync(int id) => DeleteAsync($"api/courses/{id}");
}
