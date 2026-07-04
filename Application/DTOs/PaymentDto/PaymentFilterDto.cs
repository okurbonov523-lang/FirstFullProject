namespace Application.DTOs.PaymentDto;

public class PaymentFilterDto
{
    public int? StudentId { get; set; }
    public int? CourseId { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
