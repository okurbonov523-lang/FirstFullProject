namespace Application.DTOs.MeDto;

public class UpdateMeDto
{
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    // Student-only
    public string? Bio { get; set; }
    public DateTime? DateOfBirth { get; set; }

    // Instructor-only
    public string? Specialization { get; set; }
}
