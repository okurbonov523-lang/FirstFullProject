namespace Application.DTOs.StudentDto;

public class CreateStudentDto
{
    public int UserId { get; set; }
    public string? Bio { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public DateTime? DateOfBirth { get; set; }
}