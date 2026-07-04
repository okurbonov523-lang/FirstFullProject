using Application.DTOs.Dashboard;

namespace BlazorApp.Services.Api;

public class DashboardApiClient(HttpClient http) : ApiClientBase(http)
{
    public Task<DashboardSummaryDto?> GetSummaryAsync() =>
        GetRawAsync<DashboardSummaryDto>("api/dashboard/summary");

    public async Task<List<TopCourseDto>> GetTopCoursesAsync(int count = 10) =>
        await GetRawAsync<List<TopCourseDto>>($"api/dashboard/top-courses?count={count}") ?? [];

    public async Task<List<MonthlyTrendDto>> GetTrendsAsync(int months = 6) =>
        await GetRawAsync<List<MonthlyTrendDto>>($"api/dashboard/trends?months={months}") ?? [];
}
