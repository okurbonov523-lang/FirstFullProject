namespace Application.DTOs.MeDto;

public class GetMeDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public DateTime RegisteredAt { get; set; }

    public string? Bio { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Specialization { get; set; }
}
