using Application.Common;
using Application.DTOs.EnrollmentDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class EnrollmentApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetEnrollmentDto>> GetFilteredAsync(EnrollmentFilterDto filter) =>
        GetPagedAsync<GetEnrollmentDto>($"api/enrollments{QueryStringBuilder.Build(filter)}");

    public Task<PagedResult<GetEnrollmentDto>> GetMyAsync(EnrollmentFilterDto filter) =>
        GetPagedAsync<GetEnrollmentDto>($"api/enrollments/my{QueryStringBuilder.Build(filter)}");

    public Task<Result<string>> CreateAsync(CreateEnrollmentDto dto) => PostAsync("api/enrollments", dto);

    public Task<Result<string>> DeleteAsync(int id) => DeleteAsync($"api/enrollments/{id}");
}
