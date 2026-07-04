namespace Application.DTOs.Dashboard;

public class MonthlyTrendDto
{
    public string Label { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Revenue { get; set; }
    public int Sales { get; set; }
    public int NewStudents { get; set; }
    public int NewEnrollments { get; set; }
}
