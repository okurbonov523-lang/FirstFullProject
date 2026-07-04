using Microsoft.AspNetCore.Http;

namespace Application.Interfaces.Services;

public interface IFileService
{
    Task<string> UploadThumbnailAsync(IFormFile file, int courseId);
    Task<string> UploadAvatarAsync(IFormFile file, int userId);
    Task<(string Path, long SizeBytes)> UploadLessonMaterialAsync(IFormFile file, int lessonId);
    Task<string> UploadChatFileAsync(IFormFile file, string contextKey);
    Task<bool> DeleteFileAsync(string filePath);
}
