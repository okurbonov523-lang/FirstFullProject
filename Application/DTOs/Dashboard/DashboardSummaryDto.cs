namespace Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public int TotalCourses { get; set; }
    public int PublishedCourses { get; set; }
    public int TotalStudents { get; set; }
    public int TotalInstructors { get; set; }
    public int TotalEnrollments { get; set; }
    public int ActiveEnrollments { get; set; }
    public int CompletedEnrollments { get; set; }
    public decimal TotalRevenue { get; set; }
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }

    public int NewStudentsThisMonth { get; set; }
    public double StudentGrowthPercent { get; set; }

    public int NewCoursesThisMonth { get; set; }
    public double CourseGrowthPercent { get; set; }

    public decimal RevenueThisMonth { get; set; }
    public double RevenueGrowthPercent { get; set; }

    public int SalesToday { get; set; }
    public double SalesGrowthPercent { get; set; }
}
