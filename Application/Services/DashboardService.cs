using Application.DTOs.Dashboard;
using Application.Interfaces.Repository;
using Application.Interfaces.Services;
using Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace Application.Services;

public class DashboardService(
    ICourseRepository courseRepository,
    IEnrollmentRepository enrollmentRepository,
    IReviewRepository reviewRepository,
    IUserRepository userRepository,
    IPaymentRepository paymentRepository,
    ILogger<DashboardService> logger) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        try
        {
            var coursesQuery = await courseRepository.GetAllAsync();
            var enrollmentsQuery = await enrollmentRepository.GetAllAsync();
            var usersQuery = await userRepository.GetAllAsync();
            var reviewsQuery = await reviewRepository.GetAllAsync();
            var paymentsQuery = await paymentRepository.GetAllAsync();

            var totalCourses = await coursesQuery.CountAsync();
            var publishedCourses = await coursesQuery.CountAsync(c => c.IsPublished);

            var totalEnrollments = await enrollmentsQuery.CountAsync();
            var activeEnrollments = await enrollmentsQuery.CountAsync(e => e.Status == EnrollmentStatus.Active);
            var completedEnrollments = await enrollmentsQuery.CountAsync(e => e.Status == EnrollmentStatus.Completed);

            var totalStudents = await usersQuery.CountAsync(u => u.Role == "Student");
            var totalInstructors = await usersQuery.CountAsync(u => u.Role == "Instructor");

            var totalReviews = await reviewsQuery.CountAsync();
            var averageRating = totalReviews > 0 ? await reviewsQuery.AverageAsync(r => r.Rating) : 0;

            var totalRevenue = await paymentsQuery
                .Where(p => p.Status == PaymentStatus.Paid)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            var now = DateTime.UtcNow;
            var startOfThisMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var startOfLastMonth = startOfThisMonth.AddMonths(-1);
            var today = now.Date;
            var yesterday = today.AddDays(-1);

            var newStudentsThisMonth = await usersQuery.CountAsync(u => u.Role == "Student" && u.RegisteredAt >= startOfThisMonth);
            var newStudentsLastMonth = await usersQuery.CountAsync(u => u.Role == "Student" && u.RegisteredAt >= startOfLastMonth && u.RegisteredAt < startOfThisMonth);

            var newCoursesThisMonth = await coursesQuery.CountAsync(c => c.CreatedAt >= startOfThisMonth);
            var newCoursesLastMonth = await coursesQuery.CountAsync(c => c.CreatedAt >= startOfLastMonth && c.CreatedAt < startOfThisMonth);

            var revenueThisMonth = await paymentsQuery
                .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= startOfThisMonth)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;
            var revenueLastMonth = await paymentsQuery
                .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= startOfLastMonth && p.PaidAt < startOfThisMonth)
                .SumAsync(p => (decimal?)p.Amount) ?? 0;

            var salesToday = await paymentsQuery.CountAsync(p => p.Status == PaymentStatus.Paid && p.PaidAt >= today);
            var salesYesterday = await paymentsQuery.CountAsync(p => p.Status == PaymentStatus.Paid && p.PaidAt >= yesterday && p.PaidAt < today);

            return new DashboardSummaryDto
            {
                TotalCourses = totalCourses,
                PublishedCourses = publishedCourses,
                TotalStudents = totalStudents,
                TotalInstructors = totalInstructors,
                TotalEnrollments = totalEnrollments,
                ActiveEnrollments = activeEnrollments,
                CompletedEnrollments = completedEnrollments,
                TotalReviews = totalReviews,
                AverageRating = Math.Round(averageRating, 2),
                TotalRevenue = totalRevenue,
                NewStudentsThisMonth = newStudentsThisMonth,
                StudentGrowthPercent = GrowthPercent(newStudentsThisMonth, newStudentsLastMonth),
                NewCoursesThisMonth = newCoursesThisMonth,
                CourseGrowthPercent = GrowthPercent(newCoursesThisMonth, newCoursesLastMonth),
                RevenueThisMonth = revenueThisMonth,
                RevenueGrowthPercent = GrowthPercent((double)revenueThisMonth, (double)revenueLastMonth),
                SalesToday = salesToday,
                SalesGrowthPercent = GrowthPercent(salesToday, salesYesterday)
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting dashboard summary");
            return new DashboardSummaryDto();
        }
    }

    public async Task<List<TopCourseDto>> GetTopCoursesAsync(int count = 10)
    {
        try
        {
            var enrollmentsQuery = await enrollmentRepository.GetAllAsync();

            // Grouping by the CourseId scalar (rather than the Course navigation itself) keeps this
            // translatable to SQL. Per-course aggregates that touch other navigations (Reviews,
            // Payments) are computed in a second query directly off Course, the same pattern already
            // used successfully in CourseService - grouping by an entity and then reaching into a
            // *different* related collection from the group key does not translate in EF Core.
            var counts = await enrollmentsQuery
                .GroupBy(e => e.CourseId)
                .Select(g => new
                {
                    CourseId = g.Key,
                    EnrollmentCount = g.Count(),
                    CompletedCount = g.Count(e => e.Status == EnrollmentStatus.Completed)
                })
                .OrderByDescending(x => x.EnrollmentCount)
                .Take(count)
                .ToListAsync();

            var courseIds = counts.Select(c => c.CourseId).ToList();

            var coursesQuery = await courseRepository.GetAllAsync();
            var courseDetails = await coursesQuery
                .Where(c => courseIds.Contains(c.Id))
                .Select(c => new
                {
                    c.Id,
                    c.Title,
                    c.ThumbnailPath,
                    c.Price,
                    InstructorName = c.Instructor.FullName,
                    AverageRating = c.Reviews.Any() ? c.Reviews.Average(r => r.Rating) : 0,
                    Revenue = c.Payments.Where(p => p.Status == PaymentStatus.Paid).Sum(p => (decimal?)p.Amount) ?? 0
                })
                .ToListAsync();

            var topCourses = counts
                .Join(courseDetails, c => c.CourseId, d => d.Id, (c, d) => new TopCourseDto
                {
                    CourseId = d.Id,
                    Title = d.Title,
                    ThumbnailPath = d.ThumbnailPath,
                    Price = d.Price,
                    InstructorName = d.InstructorName,
                    EnrollmentCount = c.EnrollmentCount,
                    CompletedCount = c.CompletedCount,
                    AverageRating = d.AverageRating,
                    Revenue = d.Revenue,
                    CompletionRate = c.EnrollmentCount > 0
                        ? Math.Round((double)c.CompletedCount / c.EnrollmentCount * 100, 1)
                        : 0
                })
                .OrderByDescending(x => x.EnrollmentCount)
                .ToList();

            return topCourses;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting top courses");
            return new List<TopCourseDto>();
        }
    }

    public async Task<List<MonthlyTrendDto>> GetMonthlyTrendsAsync(int months = 6)
    {
        try
        {
            months = Math.Clamp(months, 1, 24);

            var now = DateTime.UtcNow;
            var rangeStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-(months - 1));

            var paymentsQuery = await paymentRepository.GetAllAsync();
            var payments = await paymentsQuery
                .Where(p => p.Status == PaymentStatus.Paid && p.PaidAt >= rangeStart)
                .Select(p => new { p.PaidAt, p.Amount })
                .ToListAsync();

            var usersQuery = await userRepository.GetAllAsync();
            var students = await usersQuery
                .Where(u => u.Role == "Student" && u.RegisteredAt >= rangeStart)
                .Select(u => u.RegisteredAt)
                .ToListAsync();

            var enrollmentsQuery = await enrollmentRepository.GetAllAsync();
            var enrollments = await enrollmentsQuery
                .Where(e => e.EnrolledAt >= rangeStart)
                .Select(e => e.EnrolledAt)
                .ToListAsync();

            var trends = new List<MonthlyTrendDto>();
            for (var i = months - 1; i >= 0; i--)
            {
                var bucket = rangeStart.AddMonths(months - 1 - i);

                trends.Add(new MonthlyTrendDto
                {
                    Year = bucket.Year,
                    Month = bucket.Month,
                    Label = bucket.ToString("MMM yyyy"),
                    Revenue = payments
                        .Where(p => p.PaidAt!.Value.Year == bucket.Year && p.PaidAt.Value.Month == bucket.Month)
                        .Sum(p => p.Amount),
                    Sales = payments
                        .Count(p => p.PaidAt!.Value.Year == bucket.Year && p.PaidAt.Value.Month == bucket.Month),
                    NewStudents = students
                        .Count(d => d.Year == bucket.Year && d.Month == bucket.Month),
                    NewEnrollments = enrollments
                        .Count(d => d.Year == bucket.Year && d.Month == bucket.Month)
                });
            }

            return trends;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting monthly trends");
            return [];
        }
    }

    private static double GrowthPercent(double current, double previous)
    {
        if (previous == 0)
            return current > 0 ? 100 : 0;

        return Math.Round((current - previous) / previous * 100, 1);
    }
}
