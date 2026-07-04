namespace Application.DTOs.PaymentDto;

public class CreatePaymentDto
{
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Method { get; set; }
}
