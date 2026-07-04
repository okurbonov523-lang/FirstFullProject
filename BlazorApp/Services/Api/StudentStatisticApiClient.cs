using Application.DTOs.StudentStatisticDto;
using Application.Results;

namespace BlazorApp.Services.Api;

public class StudentStatisticApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<Result<GetStudentStatisticDto>> GetMyAsync() => GetResultAsync<GetStudentStatisticDto>("api/students/me/statistic");

    public Task<Result<GetStudentStatisticDto>> GetByStudentIdAsync(int studentId)
        => GetResultAsync<GetStudentStatisticDto>($"api/students/{studentId}/statistic");
}
