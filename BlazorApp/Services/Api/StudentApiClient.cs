using Application.Common;
using Application.DTOs.StudentDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class StudentApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<PagedResult<GetStudentDto>> GetFilteredAsync(StudentFilterDto filter) =>
        GetPagedAsync<GetStudentDto>($"api/students{QueryStringBuilder.Build(filter)}");

    public Task<Result<GetStudentDto?>> GetByIdAsync(int id) => GetResultAsync<GetStudentDto?>($"api/students/{id}");

    public Task<Result<string>> UpdateAsync(int id, UpdateStudentDto dto) => PutAsync($"api/students/{id}", dto);

    public Task<Result<string>> DeleteAsync(int id) => DeleteAsync($"api/students/{id}");
}
