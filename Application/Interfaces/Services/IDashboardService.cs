using Application.DTOs.Dashboard;

namespace Application.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync();
    Task<List<TopCourseDto>> GetTopCoursesAsync(int count = 10);
    Task<List<MonthlyTrendDto>> GetMonthlyTrendsAsync(int months = 6);
}