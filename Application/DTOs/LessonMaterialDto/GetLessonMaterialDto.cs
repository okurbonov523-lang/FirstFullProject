namespace Application.DTOs.LessonMaterialDto;

public class GetLessonMaterialDto
{
    public int Id { get; set; }
    public int LessonId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}
